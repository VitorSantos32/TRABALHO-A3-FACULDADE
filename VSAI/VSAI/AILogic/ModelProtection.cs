using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Zyrex.AILogic
{

    [System.Reflection.Obfuscation(Feature = "virtualization", Exclude = false)]
    internal static class ModelProtection
    {
        private const string ProtectedExtension = ".zyrexmodel";
        private const string Magic = "ZYRX";
        private const int FormatVersion = 1;

        private static readonly byte[] MasterSecret =
            System.Text.Encoding.UTF8.GetBytes("ZYREX-MODEL-PROT-2025-$ECRET-KEY!");

        public static bool IsProtected(string filePath)
            => Path.GetExtension(filePath).Equals(ProtectedExtension, StringComparison.OrdinalIgnoreCase)
               || HasMagicHeader(filePath);

        public static string EnsureProtected(string modelPath)
        {
            if (IsProtected(modelPath))
                return modelPath;

            string protectedPath = Encrypt(modelPath);
            try { File.Delete(modelPath); } catch {  }
            return protectedPath;
        }

        public static string Encrypt(string onnxPath)
        {
            byte[] plaintext = File.ReadAllBytes(onnxPath);
            byte[] key = DeriveKey();
            byte[] iv = RandomNumberGenerator.GetBytes(16);
            byte[] ciphertext = AesEncrypt(key, iv, plaintext);
            byte[] mac = ComputeHmac(key, iv, ciphertext);

            string outPath = Path.ChangeExtension(onnxPath, ProtectedExtension);
            using var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var bw = new BinaryWriter(fs, Encoding.ASCII, leaveOpen: false);
            bw.Write(Encoding.ASCII.GetBytes(Magic));
            bw.Write(FormatVersion);
            bw.Write(iv.Length);
            bw.Write(iv);
            bw.Write(mac.Length);
            bw.Write(mac);
            bw.Write(ciphertext.Length);
            bw.Write(ciphertext);
            return outPath;
        }

        public static (byte[] ModelBytes, FileStream LockStream) LoadSecure(string protectedPath)
        {
            Zyrex.Protection.VMProtectSDK.BeginVirtualization("LoadSecure");
            var lockStream = new FileStream(
                protectedPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.None,
                bufferSize: 4096,
                FileOptions.SequentialScan);

            try
            {
                using var br = new BinaryReader(lockStream, Encoding.ASCII, leaveOpen: true);

                string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
                if (magic != Magic)
                    throw new InvalidDataException("Arquivo de modelo invalido ou corrompido.");

                int version = br.ReadInt32();
                if (version != FormatVersion)
                    throw new InvalidDataException($"Versao de modelo nao suportada: {version}");

                byte[] iv         = br.ReadBytes(br.ReadInt32());
                byte[] storedMac  = br.ReadBytes(br.ReadInt32());
                byte[] ciphertext = br.ReadBytes(br.ReadInt32());

                byte[] key = DeriveKey();

                byte[] expectedMac = ComputeHmac(key, iv, ciphertext);
                if (!CryptographicEqual(storedMac, expectedMac))
                    throw new CryptographicException("Assinatura do modelo invalida. O arquivo pode ter sido adulterado.");

                byte[] plaintext = AesDecrypt(key, iv, ciphertext);
                Zyrex.Protection.VMProtectSDK.End();
                return (plaintext, lockStream);
            }
            catch
            {
                lockStream.Dispose();
                Zyrex.Protection.VMProtectSDK.End();
                throw;
            }
        }

        private static bool HasMagicHeader(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return false;
                using var fs = File.OpenRead(filePath);
                var buf = new byte[4];
                return fs.Read(buf, 0, 4) == 4 && Encoding.ASCII.GetString(buf) == Magic;
            }
            catch { return false; }
        }

        private static byte[] DeriveKey()
        {
            Zyrex.Protection.VMProtectSDK.BeginVirtualization("DeriveKey");

            byte[] salt = SHA256.HashData(Encoding.UTF8.GetBytes("ZYREX-SALT-2025-MODELS"));
            using var kdf = new Rfc2898DeriveBytes(MasterSecret, salt, 100_000, HashAlgorithmName.SHA256);
            byte[] key = kdf.GetBytes(32);
            Zyrex.Protection.VMProtectSDK.End();
            return key;
        }

        private static byte[] AesEncrypt(byte[] key, byte[] iv, byte[] plaintext)
        {
            using var aes = Aes.Create();
            aes.Key = key; aes.IV = iv;
            aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
            using var ms = new MemoryStream();
            using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                cs.Write(plaintext, 0, plaintext.Length);
            return ms.ToArray();
        }

        private static byte[] AesDecrypt(byte[] key, byte[] iv, byte[] ciphertext)
        {
            Zyrex.Protection.VMProtectSDK.BeginVirtualization("AesDecrypt");
            using var aes = Aes.Create();
            aes.Key = key; aes.IV = iv;
            aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
            using var msOut = new MemoryStream();
            using var msIn  = new MemoryStream(ciphertext);
            using (var cs = new CryptoStream(msIn, aes.CreateDecryptor(), CryptoStreamMode.Read))
                cs.CopyTo(msOut);
            byte[] decrypted = msOut.ToArray();
            Zyrex.Protection.VMProtectSDK.End();
            return decrypted;
        }

        private static byte[] ComputeHmac(byte[] key, byte[] iv, byte[] ciphertext)
        {
            using var hmac = new HMACSHA256(key);
            var buf = new byte[iv.Length + ciphertext.Length];
            iv.CopyTo(buf, 0);
            ciphertext.CopyTo(buf, iv.Length);
            return hmac.ComputeHash(buf);
        }

        private static bool CryptographicEqual(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            uint diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= (uint)(a[i] ^ b[i]);
            return diff == 0;
        }
    }
}
