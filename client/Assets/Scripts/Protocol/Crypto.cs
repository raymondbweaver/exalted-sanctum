using System;
using System.Security.Cryptography;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public sealed class Rc4
    {
        private readonly byte[] s = new byte[256];
        private int i, j;

        public Rc4(byte[] key)
        {
            for (int k = 0; k < 256; k++) s[k] = (byte)k;
            int jj = 0;
            for (int k = 0; k < 256; k++)
            {
                jj = (jj + s[k] + key[k % key.Length]) & 255;
                var t = s[k]; s[k] = s[jj]; s[jj] = t;
            }
        }

        public void Crypt(byte[] data, int offset, int length)
        {
            for (int n = 0; n < length; n++)
            {
                i = (i + 1) & 255;
                j = (j + s[i]) & 255;
                var t = s[i]; s[i] = s[j]; s[j] = t;
                data[offset + n] ^= s[(s[i] + s[j]) & 255];
            }
        }

        public static byte[] FromHex(string hex)
        {
            var b = new byte[hex.Length / 2];
            for (int k = 0; k < b.Length; k++) b[k] = Convert.ToByte(hex.Substring(k * 2, 2), 16);
            return b;
        }
    }

    public static class WireKeys
    {
        public static readonly byte[] ClientToServer = Rc4.FromHex("311f80691451c71b09a13a2a6e");
        public static readonly byte[] ServerToClient = Rc4.FromHex("72c5583cafb6818995cbd74b80");
    }

    public static class CredentialCrypto
    {
        private const string PublicKeyPem =
            "-----BEGIN PUBLIC KEY-----\n" +
            "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAzRQGnNw5kEaIpych+U4J" +
            "ZtuLnMJuQKEyU1FfcyHISNkYhy1jmSMPav+7D3Qg1R6exeeM6LtXvUEQ6Fgris1J" +
            "UVDr5gjII0ti98LvIsF/hgTk2VOvm2QK/1OpyAxni4RZuR8OE0p0Co0yUwhTVjfN" +
            "5Ooh4hntfuwVtk1AZEFudA9oOqdUbNwi98M9VIf+9vJWnx2zAx+1r7Ja/JDeM3Fb" +
            "YW9awMw4d0fpGoN/PfZGqKdgd4jjXLuhatSu13sAU39aPZAI2ku3MQRMQcUBLxDI" +
            "HyEq1NA+BztASjpYr3w+bX85bWZwPOBN95O3z6hbDTv/FZj5tpkVqaVhxqBeEbaR" +
            "ywIDAQAB\n" +
            "-----END PUBLIC KEY-----";

        private static RSAParameters? parameters;

        public static string Encrypt(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            using (var rsa = RSA.Create())
            {
                rsa.ImportParameters(GetParameters());
                return Convert.ToBase64String(rsa.Encrypt(Encoding.UTF8.GetBytes(text), RSAEncryptionPadding.Pkcs1));
            }
        }

        private static RSAParameters GetParameters()
        {
            if (parameters != null) return parameters.Value;
            var b64 = PublicKeyPem.Replace("-----BEGIN PUBLIC KEY-----", "").Replace("-----END PUBLIC KEY-----", "").Replace("\n", "");
            var der = Convert.FromBase64String(b64);
            int p = 0;
            ExpectTag(der, ref p, 0x30); ReadLen(der, ref p);
            ExpectTag(der, ref p, 0x30); int algLen = ReadLen(der, ref p); p += algLen;
            ExpectTag(der, ref p, 0x03); ReadLen(der, ref p); p++;
            ExpectTag(der, ref p, 0x30); ReadLen(der, ref p);
            var n = ReadInteger(der, ref p);
            var e = ReadInteger(der, ref p);
            parameters = new RSAParameters { Modulus = n, Exponent = e };
            return parameters.Value;
        }

        private static void ExpectTag(byte[] d, ref int p, byte tag)
        {
            if (d[p++] != tag) throw new FormatException("Unexpected DER tag");
        }

        private static int ReadLen(byte[] d, ref int p)
        {
            int b = d[p++];
            if ((b & 0x80) == 0) return b;
            int count = b & 0x7f, len = 0;
            for (int k = 0; k < count; k++) len = (len << 8) | d[p++];
            return len;
        }

        private static byte[] ReadInteger(byte[] d, ref int p)
        {
            ExpectTag(d, ref p, 0x02);
            int len = ReadLen(d, ref p);
            int start = p;
            p += len;
            while (len > 1 && d[start] == 0) { start++; len--; }
            var r = new byte[len];
            Buffer.BlockCopy(d, start, r, 0, len);
            return r;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
