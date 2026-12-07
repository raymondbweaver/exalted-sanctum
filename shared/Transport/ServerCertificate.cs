#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace ExaltedSanctum.Transport
{
    public sealed class ServerCertificate
    {
        public readonly X509Certificate2 Certificate;
        public readonly X509Certificate2Collection Chain = new X509Certificate2Collection();
        public readonly string Source;

        private ServerCertificate(X509Certificate2 certificate, string source) { Certificate = certificate; Source = source; }

        public string Describe()
        {
            return Certificate.Subject + " (thumbprint " + Certificate.Thumbprint + ", valid until " + Certificate.NotAfter.ToUniversalTime().ToString("yyyy-MM-dd") + " UTC) from " + Source;
        }

        public static ServerCertificate Load(string baseDir, string certificate, string key, string password)
        {
            if (string.IsNullOrWhiteSpace(certificate)) return null;
            string certPath = Path.GetFullPath(Path.Combine(baseDir ?? "", certificate.Trim()));
            if (!File.Exists(certPath)) throw new FileNotFoundException("The certificate file does not exist: " + certPath);
            string ext = Path.GetExtension(certPath).ToLowerInvariant();
            if (ext == ".pfx" || ext == ".p12") return FromPkcs12(File.ReadAllBytes(certPath), password, Path.GetFileName(certPath));

            string keyPath = string.IsNullOrWhiteSpace(key) ? certPath : Path.GetFullPath(Path.Combine(baseDir ?? "", key.Trim()));
            if (!File.Exists(keyPath)) throw new FileNotFoundException("The certificate key file does not exist: " + keyPath);
            return LoadPem(certPath, keyPath);
        }

        private static ServerCertificate FromPkcs12(byte[] pkcs12, string password, string source)
        {
            X509Certificate2Collection all;
#if NET
            all = X509CertificateLoader.LoadPkcs12Collection(pkcs12, password, X509KeyStorageFlags.DefaultKeySet);
#else
            all = new X509Certificate2Collection();
            all.Import(pkcs12, password, X509KeyStorageFlags.DefaultKeySet);
#endif
            X509Certificate2 leaf = null;
            foreach (var c in all) if (c.HasPrivateKey) { leaf = c; break; }
            if (leaf == null) throw new InvalidDataException("No certificate with a private key in " + source + (string.IsNullOrEmpty(password) ? " (does the file need a certificatePassword?)" : ""));
            var result = new ServerCertificate(leaf, source);
            foreach (var c in all) if (!ReferenceEquals(c, leaf)) result.Chain.Add(c);
            return result;
        }

        private static ServerCertificate LoadPem(string certPath, string keyPath)
        {
            var certBlocks = PemBlocks(File.ReadAllText(certPath), "CERTIFICATE");
            if (certBlocks.Count == 0) throw new InvalidDataException("No BEGIN CERTIFICATE block in " + certPath);
            string keyKind;
            byte[] keyDer = FirstKey(File.ReadAllText(keyPath), out keyKind);
            if (keyDer == null) throw new InvalidDataException("No private key (BEGIN PRIVATE KEY or BEGIN RSA PRIVATE KEY) in " + keyPath);
            if (keyKind == "ENCRYPTED PRIVATE KEY") throw new InvalidDataException("The private key in " + keyPath + " is encrypted; this server needs it unencrypted (or a .pfx with certificatePassword)");
            if (keyKind == "EC PRIVATE KEY") throw new InvalidDataException("The private key in " + keyPath + " is SEC1 (BEGIN EC PRIVATE KEY); convert it to PKCS#8 (BEGIN PRIVATE KEY) or use a .pfx");
            if (keyKind == "RSA PRIVATE KEY") keyDer = WrapPkcs1InPkcs8(keyDer);
            string source = Path.GetFileName(certPath) + " + " + Path.GetFileName(keyPath);
            var result = FromPkcs12(Pkcs12Of(certBlocks[0], keyDer), "", source);
            for (int i = 1; i < certBlocks.Count; i++) result.Chain.Add(LoadDer(certBlocks[i]));
            return result;
        }

        private static X509Certificate2 LoadDer(byte[] der)
        {
#if NET
            return X509CertificateLoader.LoadCertificate(der);
#else
            return new X509Certificate2(der);
#endif
        }

#if NET
        private static byte[] Pkcs12Of(byte[] certDer, byte[] pkcs8)
        {
            var cert = X509CertificateLoader.LoadCertificate(certDer);
            using (var rsa = RSA.Create())
            {
                try { rsa.ImportPkcs8PrivateKey(pkcs8, out _); return cert.CopyWithPrivateKey(rsa).Export(X509ContentType.Pkcs12, ""); }
                catch (CryptographicException) { }
            }
            using (var ecdsa = ECDsa.Create())
            {
                ecdsa.ImportPkcs8PrivateKey(pkcs8, out _);
                return cert.CopyWithPrivateKey(ecdsa).Export(X509ContentType.Pkcs12, "");
            }
        }
#else
        private static byte[] Pkcs12Of(byte[] certDer, byte[] pkcs8)
        {
            using (var cert = new X509Certificate2(certDer))
            using (var key = CngKey.Import(pkcs8, CngKeyBlobFormat.Pkcs8PrivateBlob))
            {
                key.SetProperty(new CngProperty("Export Policy", BitConverter.GetBytes((int)(CngExportPolicies.AllowExport | CngExportPolicies.AllowPlaintextExport)), CngPropertyOptions.None));
                if (key.AlgorithmGroup == CngAlgorithmGroup.Rsa)
                    using (var rsa = new RSACng(key)) using (var withKey = cert.CopyWithPrivateKey(rsa)) return withKey.Export(X509ContentType.Pkcs12, "");
                using (var ecdsa = new ECDsaCng(key)) using (var withKey = cert.CopyWithPrivateKey(ecdsa)) return withKey.Export(X509ContentType.Pkcs12, "");
            }
        }
#endif

        private static List<byte[]> PemBlocks(string text, string label)
        {
            var blocks = new List<byte[]>();
            string begin = "-----BEGIN " + label + "-----", end = "-----END " + label + "-----";
            int at = 0;
            while (true)
            {
                int b = text.IndexOf(begin, at, StringComparison.Ordinal);
                if (b < 0) break;
                int e = text.IndexOf(end, b, StringComparison.Ordinal);
                if (e < 0) break;
                blocks.Add(Convert.FromBase64String(text.Substring(b + begin.Length, e - b - begin.Length)));
                at = e + end.Length;
            }
            return blocks;
        }

        private static byte[] FirstKey(string text, out string kind)
        {
            foreach (var label in new[] { "PRIVATE KEY", "RSA PRIVATE KEY", "EC PRIVATE KEY", "ENCRYPTED PRIVATE KEY" })
            {
                var blocks = PemBlocks(text, label);
                if (blocks.Count > 0) { kind = label; return blocks[0]; }
            }
            kind = null;
            return null;
        }

        private static byte[] WrapPkcs1InPkcs8(byte[] pkcs1)
        {
            byte[] algorithm = { 0x30, 0x0d, 0x06, 0x09, 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x01, 0x01, 0x05, 0x00 };
            var inner = new MemoryStream();
            inner.Write(new byte[] { 0x02, 0x01, 0x00 }, 0, 3);
            inner.Write(algorithm, 0, algorithm.Length);
            inner.WriteByte(0x04); WriteLength(inner, pkcs1.Length); inner.Write(pkcs1, 0, pkcs1.Length);
            var outer = new MemoryStream();
            outer.WriteByte(0x30); WriteLength(outer, (int)inner.Length); inner.WriteTo(outer);
            return outer.ToArray();
        }

        private static void WriteLength(Stream s, int length)
        {
            if (length < 0x80) { s.WriteByte((byte)length); return; }
            var bytes = new List<byte>();
            for (int v = length; v > 0; v >>= 8) bytes.Insert(0, (byte)(v & 0xff));
            s.WriteByte((byte)(0x80 | bytes.Count));
            foreach (var b in bytes) s.WriteByte(b);
        }
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
