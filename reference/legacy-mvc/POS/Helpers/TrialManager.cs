using Newtonsoft.Json;
using POS.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;

namespace POS.Helpers
{
    public static class TrialManager
    {
        private const int TrialDays = 30;

        private static string GetTrialFilePath()
        {
            return HttpContext.Current.Server.MapPath("~/App_Data/trial.dat");
        }
        public static int GetRemainingDays()
        {
            string trialFile = GetTrialFilePath();

            if (!File.Exists(trialFile))
            {
                var trial = new TrialInfo
                {
                    StartDate = DateTime.UtcNow,
                    HardwareId = HardwareFingerprint.GetHardwareId()
                };

                string json = Newtonsoft.Json.JsonConvert.SerializeObject(trial);
                string encrypted = TrialSecurity.Encrypt(json);

                File.WriteAllText(trialFile, encrypted);

                return TrialDays;
            }

            try
            {
                string encrypted = File.ReadAllText(trialFile);
                string json = TrialSecurity.Decrypt(encrypted);

                var trialData = Newtonsoft.Json.JsonConvert.DeserializeObject<TrialInfo>(json);

                // 🔒 Hardware lock
                if (trialData.HardwareId != HardwareFingerprint.GetHardwareId())
                    return 0;

                int usedDays = (int)(DateTime.UtcNow - trialData.StartDate).TotalDays;
                int remaining = TrialDays - usedDays;

                return remaining > 0 ? remaining : 0;
            }
            catch
            {
                // File tampered or corrupt
                return 0;
            }
        }

        public static bool IsTrialExpired()
        {
            return GetRemainingDays() <= 0;
        }
    }
}