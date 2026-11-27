using System.Runtime.InteropServices;
using System.Text;

namespace Other
{

    internal static class DataProtection
    {

        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Zyrex::license::v1");

        public static string? Protect(string plainText)
        {
            try
            {
                byte[] input = Encoding.UTF8.GetBytes(plainText);
                if (TryProtect(input, out byte[] output))
                    return Convert.ToBase64String(output);
            }
            catch
            {
            }
            return null;
        }

        public static string? Unprotect(string protectedBase64)
        {
            try
            {
                byte[] input = Convert.FromBase64String(protectedBase64);
                if (TryUnprotect(input, out byte[] output))
                    return Encoding.UTF8.GetString(output);
            }
            catch
            {
            }
            return null;
        }

        #region Native DPAPI

        private const int CRYPTPROTECT_UI_FORBIDDEN = 0x1;

        [StructLayout(LayoutKind.Sequential)]
        private struct DATA_BLOB
        {
            public int cbData;
            public IntPtr pbData;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool CryptProtectData(
            ref DATA_BLOB pDataIn, string? szDataDescr, ref DATA_BLOB pOptionalEntropy,
            IntPtr pvReserved, IntPtr pPromptStruct, int dwFlags, ref DATA_BLOB pDataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool CryptUnprotectData(
            ref DATA_BLOB pDataIn, IntPtr ppszDataDescr, ref DATA_BLOB pOptionalEntropy,
            IntPtr pvReserved, IntPtr pPromptStruct, int dwFlags, ref DATA_BLOB pDataOut);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr hMem);

        private static bool TryProtect(byte[] data, out byte[] result)
        {
            result = Array.Empty<byte>();
            DATA_BLOB inBlob = default, entropyBlob = default, outBlob = default;
            try
            {
                MakeBlob(data, ref inBlob);
                MakeBlob(Entropy, ref entropyBlob);

                if (!CryptProtectData(ref inBlob, null, ref entropyBlob, IntPtr.Zero, IntPtr.Zero,
                        CRYPTPROTECT_UI_FORBIDDEN, ref outBlob))
                    return false;

                result = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, result, 0, outBlob.cbData);
                return true;
            }
            finally
            {
                FreeBlob(ref inBlob);
                FreeBlob(ref entropyBlob);
                if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
            }
        }

        private static bool TryUnprotect(byte[] data, out byte[] result)
        {
            result = Array.Empty<byte>();
            DATA_BLOB inBlob = default, entropyBlob = default, outBlob = default;
            try
            {
                MakeBlob(data, ref inBlob);
                MakeBlob(Entropy, ref entropyBlob);

                if (!CryptUnprotectData(ref inBlob, IntPtr.Zero, ref entropyBlob, IntPtr.Zero, IntPtr.Zero,
                        CRYPTPROTECT_UI_FORBIDDEN, ref outBlob))
                    return false;

                result = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, result, 0, outBlob.cbData);
                return true;
            }
            finally
            {
                FreeBlob(ref inBlob);
                FreeBlob(ref entropyBlob);
                if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
            }
        }

        private static void MakeBlob(byte[] data, ref DATA_BLOB blob)
        {
            blob.cbData = data.Length;
            blob.pbData = Marshal.AllocHGlobal(data.Length);
            Marshal.Copy(data, 0, blob.pbData, data.Length);
        }

        private static void FreeBlob(ref DATA_BLOB blob)
        {
            if (blob.pbData != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(blob.pbData);
                blob.pbData = IntPtr.Zero;
            }
        }

        #endregion
    }
}
