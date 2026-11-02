using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class LicenseInfo
    {
        public string LicenseKey { get; set; }
        public string Customer { get; set; }
        public string Domain { get; set; }
        public string HardwareId { get; set; }
        public DateTime ExpiryDate { get; set; }
        public int TrialDays { get; set; }
    }
}