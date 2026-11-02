using POS.Helpers;
using POS.Models;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web;
namespace POS.Middleware
{
    public class LicenseValidator
    {
        private string GetPublicKey()
        {
            string path = HttpContext.Current.Server.MapPath("~/App_Data/public.key");
            return File.ReadAllText(path);
        }

        public bool Validate(string licensePath, string domain)
        {
            try
            {
                if (!File.Exists(licensePath))
                    return false;

                // Step 1: Read encrypted file
                string encrypted = File.ReadAllText(licensePath);

                // Step 2: Decrypt license
                string decryptedJson = TrialSecurity.Decrypt(encrypted);

                // Step 3: Deserialize wrapper
                var file = JsonConvert.DeserializeObject<LicenseFile>(decryptedJson);

                byte[] dataBytes = Encoding.UTF8.GetBytes(file.Data);
                byte[] signBytes = Convert.FromBase64String(file.Signature);

                bool valid;

                using (var rsa = new RSACryptoServiceProvider())
                {
                    rsa.FromXmlString(GetPublicKey());

                    valid = rsa.VerifyData(
                        dataBytes,
                        CryptoConfig.MapNameToOID("SHA256"),
                        signBytes);
                }

                if (!valid)
                    return false;

                var license = JsonConvert.DeserializeObject<LicenseInfo>(file.Data);

                //  Domain lock (ENABLE THIS)
                if (!string.Equals(license.Domain, domain, StringComparison.OrdinalIgnoreCase))
                    return false;

                //  Expiry check
                if (license.ExpiryDate < DateTime.UtcNow)
                    return false;

                // Hardware lock
                if (license.HardwareId != HardwareFingerprint.GetHardwareId())
                    return false;

                return true;
            }
            catch
            {
                // Tampered / corrupt file
                return false;
            }
        }
    }
}