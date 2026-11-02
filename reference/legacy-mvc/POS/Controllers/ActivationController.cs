using Newtonsoft.Json;
using POS.Helpers;
using POS.Models;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Web.Mvc;

namespace POS.Controllers
{
    public class ActivationController : Controller
    {
        private static string privateKey = System.IO.File.ReadAllText(System.Web.Hosting.HostingEnvironment.MapPath("~/App_Data/private.key"));

        // GET: Activation
        public ActionResult Index()
        {
            return View();
        }
   
        [HttpPost]
        public JsonResult Activate(ActivationRequest req)
        {
            try
            {
                string strcon = ConfigurationManager.ConnectionStrings["POSReportDB"].ConnectionString;
                using (SqlConnection con = new SqlConnection(strcon))
                {
                    con.Open();

                    // 🔹 Step 1: Check License Exists
                    string query = "SELECT * FROM LicenseKeys WHERE LicenseKey=@key AND IsActive=1";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@key", req.LicenseKey);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                                return Json(new { success = false, message = "Invalid License Key" });

                            DateTime? expiry = reader["ExpiryDate"] as DateTime?;

                            if (expiry != null && expiry < DateTime.UtcNow)
                                return Json(new { success = false, message = "License expired" });
                        }
                    }

                    // 🔹 Step 2: Check Already Activated on Same Machine
                    string checkMachine = @"SELECT COUNT(*) FROM LicenseActivations 
                                    WHERE LicenseKey=@key AND HardwareId=@hw";

                    using (SqlCommand cmd = new SqlCommand(checkMachine, con))
                    {
                        cmd.Parameters.AddWithValue("@key", req.LicenseKey);
                        cmd.Parameters.AddWithValue("@hw", req.HardwareId);

                        int exists = (int)cmd.ExecuteScalar();

                        if (exists > 0)
                        {
                            // ✅ SAME MACHINE → ALLOW
                            return GenerateLicense(req);
                        }
                    }

                    // 🔹 Step 3: Check Total Activations
                    string countQuery = @"SELECT COUNT(*) FROM LicenseActivations 
                                 WHERE LicenseKey=@key";

                    int totalUsed;
                    using (SqlCommand cmd = new SqlCommand(countQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@key", req.LicenseKey);
                        totalUsed = (int)cmd.ExecuteScalar();
                    }

                    int maxAllowed;
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT MaxActivations FROM LicenseKeys WHERE LicenseKey=@key", con))
                    {
                        cmd.Parameters.AddWithValue("@key", req.LicenseKey);
                        maxAllowed = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    if (totalUsed >= maxAllowed)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Activation limit reached"
                        });
                    }

                    // 🔥 Step 4: FIRST TIME on this machine → Insert
                    string insert = @"INSERT INTO LicenseActivations(LicenseKey, HardwareId)
                              VALUES(@key, @hw)";

                    using (SqlCommand cmd = new SqlCommand(insert, con))
                    {
                        cmd.Parameters.AddWithValue("@key", req.LicenseKey);
                        cmd.Parameters.AddWithValue("@hw", req.HardwareId);
                        cmd.ExecuteNonQuery();
                    }
                }

                // ✅ Generate License
                return GenerateLicense(req);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        private JsonResult GenerateLicense(ActivationRequest req)
        {
            var license = new LicenseInfo
            {
                LicenseKey = req.LicenseKey,
                Domain = req.Domain,
                HardwareId = req.HardwareId,
                ExpiryDate = DateTime.UtcNow.AddYears(1)
            };

            string dataJson = JsonConvert.SerializeObject(license);

            byte[] dataBytes = Encoding.UTF8.GetBytes(dataJson);
            byte[] signBytes;

            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.FromXmlString(privateKey);
                signBytes = rsa.SignData(dataBytes, CryptoConfig.MapNameToOID("SHA256"));
            }

            var file = new LicenseFile
            {
                Data = dataJson,
                Signature = Convert.ToBase64String(signBytes)
            };

            string finalJson = JsonConvert.SerializeObject(file);
            string encrypted = TrialSecurity.Encrypt(finalJson);

            return Json(new { success = true, license = encrypted });
        }
    }
}