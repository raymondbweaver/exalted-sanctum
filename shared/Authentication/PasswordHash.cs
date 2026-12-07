using System;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace ExaltedSanctum.Authentication
{
    public static class PasswordHash
    {
        public const int Iterations = 210000;

        public static bool Acceptable(string password)
        {
            return password != null && password.Length >= 8 && password.Length <= 128;
        }

        private static uint Read(byte[] bytes, int offset)
        {
            return ((uint)bytes[offset] << 24) | ((uint)bytes[offset + 1] << 16) | ((uint)bytes[offset + 2] << 8) | bytes[offset + 3];
        }

        private static void Write(byte[] bytes, int offset, uint value)
        {
            for (int index = 3; index >= 0; index--) { bytes[offset + index] = (byte)value; value >>= 8; }
        }

        public static bool IsModern(string value)
        {
            byte[] salt, key;
            int iterations;
            return ReadModern(value, out salt, out key, out iterations);
        }

        private static bool ReadModern(string value, out byte[] salt, out byte[] key, out int iterations)
        {
            salt = new byte[0]; key = new byte[0]; iterations = 0;
            if (value == null || value.Length != 84) return false;
            byte[] bytes;
            try { bytes = Convert.FromBase64String(value); }
            catch (FormatException) { return false; }
            if (bytes.Length != 61 || bytes[0] != 1 || Read(bytes, 1) != 2 || Read(bytes, 9) != 16) return false;
            uint count = Read(bytes, 5);
            if (count < 10000 || count > 1000000) return false;
            iterations = (int)count;
            salt = new byte[16]; key = new byte[32];
            Buffer.BlockCopy(bytes, 13, salt, 0, 16);
            Buffer.BlockCopy(bytes, 29, key, 0, 32);
            return true;
        }

        private static byte[] Derive(string password, byte[] salt, int iterations)
        {
#if NET8_0_OR_GREATER
            return Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA512, 32);
#else
            byte[] key = Cng.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations);
            if (key != null) return key;
            using (var derive = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA512))
                return derive.GetBytes(32);
#endif
        }

#if !NET8_0_OR_GREATER
        private static class Cng
        {
            [System.Runtime.InteropServices.DllImport("bcrypt.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
            private static extern int BCryptOpenAlgorithmProvider(out IntPtr algorithm, string algId, string implementation, uint flags);

            [System.Runtime.InteropServices.DllImport("bcrypt.dll")]
            private static extern int BCryptDeriveKeyPBKDF2(IntPtr prf, byte[] password, int passwordLength, byte[] salt, int saltLength,
                ulong iterations, byte[] derivedKey, int derivedKeyLength, uint flags);

            private const uint HmacFlag = 0x8;
            private static readonly object gate = new object();
            private static IntPtr sha512;
            private static bool failed;

            public static byte[] Pbkdf2(byte[] password, byte[] salt, int iterations)
            {
                IntPtr prf;
                lock (gate)
                {
                    if (failed) return null;
                    if (sha512 == IntPtr.Zero)
                    {
                        try { if (BCryptOpenAlgorithmProvider(out sha512, "SHA512", null, HmacFlag) != 0) sha512 = IntPtr.Zero; }
                        catch (Exception) { sha512 = IntPtr.Zero; }
                        if (sha512 == IntPtr.Zero) { failed = true; return null; }
                    }
                    prf = sha512;
                }
                var key = new byte[32];
                return BCryptDeriveKeyPBKDF2(prf, password.Length == 0 ? new byte[1] : password, password.Length, salt, salt.Length, (ulong)iterations, key, key.Length, 0) == 0 ? key : null;
            }
        }
#endif

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static bool Equal(byte[] left, byte[] right)
        {
            if (left.Length != right.Length) return false;
            int difference = 0;
            for (int index = 0; index < left.Length; index++) difference |= left[index] ^ right[index];
            return difference == 0;
        }

        public static string Create(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length > 256) throw new ArgumentException("Invalid password length.");
            var salt = new byte[16];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
            var bytes = new byte[61]; bytes[0] = 1;
            Write(bytes, 1, 2); Write(bytes, 5, Iterations); Write(bytes, 9, 16);
            Buffer.BlockCopy(salt, 0, bytes, 13, 16);
            Buffer.BlockCopy(Derive(password, salt, Iterations), 0, bytes, 29, 32);
            return Convert.ToBase64String(bytes);
        }

        public static bool Verify(string stored, string password)
        {
            if (password == null || password.Length > 256) return false;
            byte[] salt, key;
            int iterations;
            return ReadModern(stored, out salt, out key, out iterations) && Equal(key, Derive(password, salt, iterations));
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
