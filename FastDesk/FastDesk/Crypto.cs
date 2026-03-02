using System.Security.Cryptography;
using System.Text;

namespace FastDesk
{
    public static class Crypto
    {
        // ❌ HEX string (buni license uchun ishlatmaymiz)
        public static string Sha256(string input)
        {
            if (input == null) input = "";

            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                var sb = new StringBuilder(bytes.Length * 2);
                for (int i = 0; i < bytes.Length; i++)
                    sb.Append(bytes[i].ToString("x2"));
                return sb.ToString();
            }
        }

        // ✅ LICENSE UCHUN TO‘G‘RI VARIANT
        public static byte[] Sha256Bytes(string input)
        {
            if (input == null) input = "";

            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            }
        }
    }
}
