using System;

namespace ExaltedSanctum.Protocol
{
    public sealed class ProjectilePath
    {
        public float Speed, LifetimeMS, Amplitude, Frequency = 1f, Magnitude = 3f;
        public bool Wavy, Parametric, Boomerang;
        public float Acceleration, AccelerationDelay, SpeedClamp;
        public float TurnRate, TurnRateDelay, TurnStopTime, TurnAcceleration, TurnAccelerationDelay, TurnClamp;
        public float CircleTurnAngle, CircleTurnDelay;
        public float SpeedMult = 1f;

        private double v0, accel, invAccel, accelDelay, clamp;
        private double turn, turnDelay, turnAccDelay, invTurnAcc, turnClamp, circleAngle, stopMs;
        private bool hasAccel, hasTurn, hasTurnDelay, hasTurnAcc, hasCircle, hasStop;

        public static ProjectilePath Read(Func<string, string> value)
        {
            Func<string, float, float> f = (name, def) =>
            {
                float v;
                string s = value(name);
                return s != null && float.TryParse(s.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : def;
            };
            var p = new ProjectilePath
            {
                Speed = (int)f("Speed", 100f), LifetimeMS = f("LifetimeMS", 1000f),
                Amplitude = f("Amplitude", 0f), Frequency = f("Frequency", 1f), Magnitude = f("Magnitude", 3f),
                Wavy = value("Wavy") != null, Parametric = value("Parametric") != null, Boomerang = value("Boomerang") != null,
                Acceleration = f("Acceleration", 0f), AccelerationDelay = f("AccelerationDelay", 0f), SpeedClamp = f("SpeedClamp", 0f),
                TurnRate = f("TurnRate", 0f), TurnRateDelay = f("TurnRateDelay", 0f), TurnStopTime = f("TurnStopTime", 0f),
                TurnAcceleration = f("TurnAcceleration", 0f), TurnAccelerationDelay = f("TurnAccelerationDelay", 0f), TurnClamp = f("TurnClamp", 0f),
                CircleTurnAngle = f("CircleTurnAngle", 0f), CircleTurnDelay = f("CircleTurnDelay", 0f)
            };
            p.Prepare();
            return p;
        }

        public void Prepare()
        {
            const double rad = Math.PI / 180;
            v0 = Speed / 10.0;
            accelDelay = AccelerationDelay / 1000.0;
            clamp = Math.Max(SpeedClamp, 0f) / 10.0;
            accel = Acceleration / 10.0;
            hasAccel = accel != 0;
            invAccel = hasAccel ? 1 / accel : 0;

            turn = TurnRate * rad;
            hasTurn = turn != 0;
            turnDelay = TurnRateDelay / 1000.0;
            hasTurnDelay = turnDelay != 0;
            hasCircle = CircleTurnDelay != 0;
            circleAngle = hasTurn && hasCircle ? turn : CircleTurnAngle * rad;
            turnAccDelay = TurnAccelerationDelay / 1000.0;
            hasTurnAcc = TurnAcceleration != 0;
            invTurnAcc = hasTurnAcc ? 1 / TurnAcceleration : 0;
            turnClamp = TurnClamp * rad;
            double stopDefault = hasCircle ? CircleTurnDelay : LifetimeMS;
            stopMs = TurnStopTime != 0 ? TurnStopTime : stopDefault;
            hasStop = Math.Abs(stopMs - stopDefault) > 1e-9;
        }

        public double Distance(double ms)
        {
            double t = ms / 1000, m = SpeedMult, d = t * v0 * m;
            if (hasAccel && t >= accelDelay / m)
            {
                double ta = t - accelDelay / m;
                double c = ((invAccel > 0 ? Math.Max(clamp, v0) : Math.Min(clamp, v0)) - v0) * m;
                double tc = c * invAccel;
                d += ta > tc ? 0.5 * tc * c + (ta - tc) * c : 0.5 * accel * m * ta * ta;
            }
            return d;
        }

        public ProjectilePath Boosted(float speedMult, float lifeMult)
        {
            if (Math.Abs(speedMult - 1f) < 1e-6f && Math.Abs(lifeMult - 1f) < 1e-6f) return this;
            var p = (ProjectilePath)MemberwiseClone();
            p.SpeedMult = SpeedMult * speedMult;
            p.LifetimeMS = LifetimeMS * lifeMult;
            p.Prepare();
            return p;
        }

        public double Reach
        {
            get
            {
                double r = Boomerang ? v0 * SpeedMult * LifetimeMS / 2000 : Distance(LifetimeMS);
                if (Parametric) r = Math.Max(r, 2 * Magnitude);
                return r + Math.Abs(Amplitude);
            }
        }

        public void Position(double startX, double startY, double angle, int bulletId, double ms, out double x, out double y)
        {
            double phase = (bulletId & 1) != 0 ? Math.PI : 0;
            double d, a = angle;
            if (Wavy)
            {
                d = Distance(ms);
                a = angle + Math.PI / 64 * Math.Sin(ms * 6 * Math.PI * 0.001 + phase);
            }
            else if (Parametric)
            {
                double s = ms / Math.Max(LifetimeMS, 1) * 2 * Math.PI;
                double p = Math.Sin(s) * ((bulletId & 1) != 0 ? 1 : -1);
                double q = Math.Sin(2 * s) * ((bulletId & 3) < 2 ? 1 : -1);
                double sin = Math.Sin(angle), cos = Math.Cos(angle);
                x = startX + (cos * p - sin * q) * Magnitude;
                y = startY + (sin * p + cos * q) * Magnitude;
                return;
            }
            else if (hasTurn && hasCircle && ms >= CircleTurnDelay)
            {
                d = Distance(CircleTurnDelay);
                a = angle + circleAngle / stopMs * ms;
            }
            else if (hasTurn)
            {
                d = Distance(ms);
                if (hasStop && ms >= stopMs)
                {
                    double d0 = Distance(stopMs), a0 = angle + TurnAt(stopMs, true);
                    double nx = startX + d0 * Math.Cos(a0), ny = startY + d0 * Math.Sin(a0);
                    double d1 = Distance(stopMs + 16), a1 = angle + TurnAt(stopMs + 16, true);
                    a = Math.Atan2(startY + d1 * Math.Sin(a1) - ny, startX + d1 * Math.Cos(a1) - nx);
                    startX = nx; startY = ny; d -= d0;
                    a += TurnAt(ms, false);
                }
                else
                    a = angle + TurnAt(ms, false);
            }
            else if (hasCircle)
            {
                if (ms >= CircleTurnDelay)
                {
                    d = Distance(CircleTurnDelay);
                    a = angle + circleAngle / stopMs * (ms - CircleTurnDelay);
                }
                else
                    d = Distance(ms);
            }
            else
            {
                d = Distance(ms);
                if (Boomerang)
                {
                    double half = Speed * SpeedMult / 10000.0 * LifetimeMS * 0.5;
                    if (d > half) d = half - (d - half);
                }
                x = startX + d * Math.Cos(angle);
                y = startY + d * Math.Sin(angle);
                if (Amplitude != 0)
                {
                    double w = Amplitude * Math.Sin(phase + ms / Math.Max(LifetimeMS, 1) * Frequency * 2 * Math.PI);
                    x -= Math.Sin(angle) * w;
                    y += Math.Cos(angle) * w;
                }
                return;
            }
            x = startX + d * Math.Cos(a);
            y = startY + d * Math.Sin(a);
        }

        public bool TurnsSprite { get { return TurnRate != 0 || CircleTurnDelay != 0; } }

        public double Facing(double startX, double startY, double angle, int bulletId, double ms, bool faceDir)
        {
            if (!faceDir && !TurnsSprite) return angle;
            double x0, y0, x1, y1;
            Position(startX, startY, angle, bulletId, ms, out x0, out y0);
            Position(startX, startY, angle, bulletId, ms + 10, out x1, out y1);
            double dx = x1 - x0, dy = y1 - y0;
            return dx * dx + dy * dy > 1e-12 ? Math.Atan2(dy, dx) : angle;
        }

        private double TurnAt(double ms, bool pastStop)
        {
            if (!pastStop && ms > stopMs) return 0;
            double t = ms / 1000, tt = ms;
            if (hasTurnDelay)
            {
                if (t < turnDelay) return 0;
                tt = ms - turnDelay * 1000;
            }
            double r = turn / stopMs * tt;
            if (!hasTurnAcc || t < turnAccDelay) return r;
            double t2 = t - turnAccDelay;
            double c = (invTurnAcc > 0 ? Math.Max(turnClamp, turn) : Math.Min(turnClamp, turn)) - turn;
            double tc = c * invTurnAcc;
            return r + (t2 > tc ? 0.5 * tc * c + (t2 - tc) * c : 0.5 * TurnAcceleration * t2 * t2);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
