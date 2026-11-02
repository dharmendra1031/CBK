using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace POS.Helpers
{
    public static class TrialSecurity
    {
        private static string secretKey = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        public static string Encrypt(string data)
        {
            try
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] key = sha.ComputeHash(Encoding.UTF8.GetBytes(secretKey));

                    using (Aes aes = Aes.Create())
                    {
                        aes.Key = key;
                        aes.GenerateIV();

                        using (MemoryStream ms = new MemoryStream())
                        {
                            // Write IV
                            ms.Write(aes.IV, 0, aes.IV.Length);

                            using (CryptoStream cs = new CryptoStream(ms,
                                aes.CreateEncryptor(),
                                CryptoStreamMode.Write))
                            {
                                byte[] bytes = Encoding.UTF8.GetBytes(data);
                                cs.Write(bytes, 0, bytes.Length);
                                cs.FlushFinalBlock();
                            }

                            return Convert.ToBase64String(ms.ToArray());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Encryption Failed: " + ex.Message);
            }
        }

        public static string Decrypt(string encrypted)
        {
            try
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] key = sha.ComputeHash(Encoding.UTF8.GetBytes(secretKey));

                    byte[] data = Convert.FromBase64String(encrypted);

                    using (Aes aes = Aes.Create())
                    {
                        aes.Key = key;

                        byte[] iv = new byte[16];
                        Array.Copy(data, 0, iv, 0, iv.Length);
                        aes.IV = iv;

                        using (MemoryStream ms = new MemoryStream(data, 16, data.Length - 16))
                        using (CryptoStream cs = new CryptoStream(ms,
                            aes.CreateDecryptor(),
                            CryptoStreamMode.Read))
                        using (StreamReader sr = new StreamReader(cs))
                        {
                            return sr.ReadToEnd();
                        }
                    }
                }
            }
            catch
            {
                return null; // invalid or tampered data
            }
        }
    }
}