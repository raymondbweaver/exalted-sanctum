using System;

namespace terrain
{
    internal class Rasterizer<T>
    {
        private const float StepFactor = 2f;
        private readonly int h;
        private readonly int w;

        public Rasterizer(int w, int h)
        {
            this.w = w;
            this.h = h;
            Buffer = new T[w, h];
        }

        public T[,] Buffer { get; private set; }

        public T this[int x, int y]
        {
            get { return Buffer[x, y]; }
            set { Buffer[x, y] = value; }
        }

        public int Height
        {
            get { return h; }
        }

        public int Width
        {
            get { return w; }
        }

        public void Plot(double x, double y, T val)
        {
            Buffer[(int) x, (int) y] = val;
        }

        public void Transform(double x, double y, Func<T, T> transform)
        {
            T v = Buffer[(int) x, (int) y];
            Buffer[(int) x, (int) y] = transform(v);
        }

        public void PlotSqr(double x, double y, T val, int w)
        {
            switch (w)
            {
                case 0:
                    return;
                case 1:
                    Buffer[(int) x, (int) y] = val;
                    break;
                case 2:
                    Buffer[(int) x, (int) y] = val;
                    Buffer[(int) x + 1, (int) y] = val;
                    Buffer[(int) x, (int) y + 1] = val;
                    Buffer[(int) x + 1, (int) y + 1] = val;
                    break;
                default:
                    for (int _x = 0; _x < w; _x++)
                        for (int _y = 0; _y < w; _y++)
                        {
                            Buffer[(int) x + _x, (int) y + _y] = val;
                        }
                    break;
            }
        }

        public void TransformSqr(double x, double y, Func<T, T> transform, int w)
        {
            switch (w)
            {
                case 0:
                    return;
                case 1:
                    Buffer[(int) x, (int) y] = transform(Buffer[(int) x, (int) y]);
                    break;
                case 2:
                    Buffer[(int) x, (int) y] = transform(Buffer[(int) x, (int) y]);
                    Buffer[(int) x + 1, (int) y] = transform(Buffer[(int) x + 1, (int) y]);
                    Buffer[(int) x, (int) y + 1] = transform(Buffer[(int) x, (int) y + 1]);
                    Buffer[(int) x + 1, (int) y + 1] = transform(Buffer[(int) x + 1, (int) y + 1]);
                    break;
                default:
                    for (int _x = 0; _x < w; _x++)
                        for (int _y = 0; _y < w; _y++)
                        {
                            Buffer[(int) x + _x, (int) y + _y] = transform(Buffer[(int) x + _x, (int) y + _y]);
                        }
                    break;
            }
        }

        public void Clear(T val)
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    Buffer[x, y] = val;
        }

        public void FillPolygon(double[] points, T val)
        {
            int w = Width;
            int h = Height;
            T[,] pixels = Buffer;
            int pn = points.Length;
            int pnh = points.Length >> 1;
            var intersectionsX = new double[pnh];

            int yMin = h;
            int yMax = 0;
            for (int i = 1; i < pn; i += 2)
            {
                double py = points[i];
                if (py < yMin) yMin = (int) Math.Floor(py);
                if (py > yMax) yMax = (int) Math.Ceiling(py);
            }
            if (yMin < 0) yMin = 0;
            if (yMax >= h) yMax = h - 1;

            for (int y = yMin; y <= yMax; y++)
            {
                double vxi = points[0];
                double vyi = points[1];

                int intersectionCount = 0;
                for (int i = 2; i < pn; i += 2)
                {
                    double vxj = points[i];
                    double vyj = points[i + 1];

                    if (vyi < y && vyj >= y
                        || vyj < y && vyi >= y)
                    {
                        intersectionsX[intersectionCount++] = vxi + (y - vyi)/(vyj - vyi)*(vxj - vxi);
                    }
                    vxi = vxj;
                    vyi = vyj;
                }

                double t;
                int j;
                for (int i = 1; i < intersectionCount; i++)
                {
                    t = intersectionsX[i];
                    j = i;
                    while (j > 0 && intersectionsX[j - 1] > t)
                    {
                        intersectionsX[j] = intersectionsX[j - 1];
                        j = j - 1;
                    }
                    intersectionsX[j] = t;
                }

                for (int i = 0; i < intersectionCount - 1; i += 2)
                {
                    var x0 = (int) Math.Floor(intersectionsX[i]);
                    var x1 = (int) Math.Ceiling(intersectionsX[i + 1]);

                    if (x1 < 0) x1 = 0;
                    if (x1 >= w) x1 = w - 1;
                    if (x0 < 0) x0 = 0;
                    if (x0 >= w) x0 = w - 1;
                    for (int x = x0; x <= x1; x++)
                    {
                        Plot(x, y, val);
                    }
                }
            }
        }

        public void DrawLineBresenham(double x1, double y1, double x2, double y2, T val, int width)
        {
            DrawLineBresenham(x1, y1, x2, y2, t => val, width);
        }

        public void DrawLineBresenham(double x1, double y1, double x2, double y2, Func<T, T> transform, int width)
        {
            int w = Width;
            int h = Height;
            T[,] pixels = Buffer;

            double dx = x2 - x1;
            double dy = y2 - y1;

            int incx = 0;
            if (dx < 0)
            {
                dx = -dx;
                incx = -1;
            }
            else if (dx > 0)
            {
                incx = 1;
            }

            int incy = 0;
            if (dy < 0)
            {
                dy = -dy;
                incy = -1;
            }
            else if (dy > 0)
            {
                incy = 1;
            }

            double pdx, pdy, odx, ody, es, el;
            if (dx > dy)
            {
                pdx = incx;
                pdy = 0;
                odx = incx;
                ody = incy;
                es = dy;
                el = dx;
            }
            else
            {
                pdx = 0;
                pdy = incy;
                odx = incx;
                ody = incy;
                es = dx;
                el = dy;
            }

            double x = x1;
            double y = y1;
            double error = el/2;
            if (y < h && y >= 0 && x < w && x >= 0)
            {
                Transform(x, y, transform);
            }

            double lx, hx, ly, hy;
            if (x1 < x2)
            {
                lx = x1;
                hx = x2;
            }
            else
            {
                lx = x2;
                hx = x1;
            }
            if (y1 < y2)
            {
                ly = y1;
                hy = y2;
            }
            else
            {
                ly = y2;
                hy = y1;
            }

            for (int i = 0; i < el; i++)
            {
                error -= es;

                if (error < 0)
                {
                    error += el;
                    x += odx;
                    y += ody;
                }
                else
                {
                    x += pdx;
                    y += pdy;
                }
                if (x > hx) x = hx;
                else if (x < lx) x = lx;
                if (y > hy) y = hy;
                else if (y < ly) y = ly;

                if (y < h && y >= 0 && x < w && x >= 0)
                {
                    TransformSqr(x, y, transform, width);
                }
            }
        }

        private void DrawCurveSegment(
            double x1, double y1, double x2, double y2,
            double x3, double y3, double x4, double y4,
            double tension, T val, int width)
        {
            DrawCurveSegment(x1, y1, x2, y2, x3, y3, x4, y4, tension, t => val, width);
        }

        private void DrawCurveSegment(
            double x1, double y1, double x2, double y2,
            double x3, double y3, double x4, double y4,
            double tension, Func<T, T> transform, int width)
        {
            double minX = Math.Min(x1, Math.Min(x2, Math.Min(x3, x4)));
            double minY = Math.Min(y1, Math.Min(y2, Math.Min(y3, y4)));
            double maxX = Math.Max(x1, Math.Max(x2, Math.Max(x3, x4)));
            double maxY = Math.Max(y1, Math.Max(y2, Math.Max(y3, y4)));

            double lenx = maxX - minX;
            double len = maxY - minY;
            if (lenx > len)
            {
                len = lenx;
            }

            if (len != 0)
            {
                double step = StepFactor/len;
                double tx1 = x2;
                double ty1 = y2;
                double tx2, ty2;

                double sx1 = tension*(x3 - x1);
                double sy1 = tension*(y3 - y1);
                double sx2 = tension*(x4 - x2);
                double sy2 = tension*(y4 - y2);
                double ax = sx1 + sx2 + 2*x2 - 2*x3;
                double ay = sy1 + sy2 + 2*y2 - 2*y3;
                double bx = -2*sx1 - sx2 - 3*x2 + 3*x3;
                double by = -2*sy1 - sy2 - 3*y2 + 3*y3;

                for (double t = step; t <= 1; t += step)
                {
                    double tSq = t*t;

                    tx2 = ax*tSq*t + bx*tSq + sx1*t + x2;
                    ty2 = ay*tSq*t + by*tSq + sy1*t + y2;

                    DrawLineBresenham(tx1, ty1, tx2, ty2, transform, width);
                    tx1 = tx2;
                    ty1 = ty2;
                }

                DrawLineBresenham(tx1, ty1, x3, y3, transform, width);
            }
        }

        public void DrawCurve(double[] points, double tension, T val, int width)
        {
            DrawCurve(points, tension, t => val, width);
        }

        public void DrawClosedCurve(double[] points, double tension, T val, int width)
        {
            DrawClosedCurve(points, tension, t => val, width);
        }

        public void DrawCurve(double[] points, double tension, Func<T, T> transform, int width)
        {
            int pn = points.Length;

            DrawCurveSegment(points[0], points[1], points[0], points[1], points[2], points[3], points[4], points[5],
                tension, transform, width);

            int i;
            for (i = 2; i < pn - 4; i += 2)
            {
                DrawCurveSegment(points[i - 2], points[i - 1], points[i], points[i + 1], points[i + 2], points[i + 3],
                    points[i + 4], points[i + 5], tension, transform, width);
            }

            DrawCurveSegment(points[i - 2], points[i - 1], points[i], points[i + 1], points[i + 2], points[i + 3],
                points[i + 2], points[i + 3], tension, transform, width);
        }

        public void DrawClosedCurve(double[] points, double tension, Func<T, T> transform, int width)
        {
            int pn = points.Length;

            DrawCurveSegment(points[pn - 2], points[pn - 1], points[0], points[1], points[2], points[3], points[4],
                points[5], tension, transform, width);

            int i;
            for (i = 2; i < pn - 4; i += 2)
            {
                DrawCurveSegment(points[i - 2], points[i - 1], points[i], points[i + 1], points[i + 2], points[i + 3],
                    points[i + 4], points[i + 5], tension, transform, width);
            }

            DrawCurveSegment(points[i - 2], points[i - 1], points[i], points[i + 1], points[i + 2], points[i + 3],
                points[0], points[1], tension, transform, width);

            DrawCurveSegment(points[i], points[i + 1], points[i + 2], points[i + 3], points[0], points[1], points[2],
                points[3], tension, transform, width);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
