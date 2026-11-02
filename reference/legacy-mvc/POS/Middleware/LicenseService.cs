using Newtonsoft.Json;
using POS.Helpers;
using POS.Models;
using System;
using System.Configuration;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace POS.Middleware
{
    public class LicenseService
    {
        private readonly string apiUrl = ConfigurationManager.AppSettings["ActivationApiUrl"];       

        public async Task<bool> Activate(string licenseKey)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    var request = new ActivationRequest
                    {
                        LicenseKey = licenseKey,
                        Domain = HttpContext.Current.Request.Url.Host,
                        HardwareId = HardwareFingerprint.GetHardwareId()
                    };

                    string json = JsonConvert.SerializeObject(request);

                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync(apiUrl, content);

                    if (!response.IsSuccessStatusCode)
                        return false;

                    string resultJson = await response.Content.ReadAsStringAsync();

                    var result = JsonConvert.DeserializeObject<ActivationResponse>(resultJson);

                    if (result != null && result.success)
                    {
                        SaveLicense(result.license);
                        return true;
                    }

                    return false;
                }
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                return false;
            }
        }

        private void SaveLicense(string license)
        {
            string path = HttpContext.Current.Server.MapPath("~/App_Data/License.lic");

            // Optional: encrypt again before saving
            string encrypted = TrialSecurity.Encrypt(license);

            File.WriteAllText(path, encrypted);
        }

        public bool IsLicenseValid()
        {
            string path = HttpContext.Current.Server.MapPath("~/App_Data/License.lic");

            var validator = new LicenseValidator();

            string domain = HttpContext.Current.Request.Url.Host;

            return validator.Validate(path, domain);
        }

        private void LogError(string message)
        {
            try
            {
                string logPath = HttpContext.Current.Server.MapPath("~/App_Data/error.log");
                File.AppendAllText(logPath,
                    DateTime.Now + " - " + message + Environment.NewLine);
            }
            catch
            {
                // ignore logging errors
            }
        }
    }
}