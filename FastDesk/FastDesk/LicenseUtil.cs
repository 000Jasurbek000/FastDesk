using System;
using System.Security.Cryptography;
using System.Text;

namespace FastDesk
{
    public static class LicenseUtil
    {
        public static string GetDeviceId()
        {
            // Soddaroq: keyin xohlasang kuchaytiramiz
            return Environment.MachineName + "|" + Environment.UserName + "|" + Environment.OSVersion.VersionString;
        }

        public static byte[] Sha256Bytes(string s)
        {
            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(s ?? ""));
            }
        }
    }
}
