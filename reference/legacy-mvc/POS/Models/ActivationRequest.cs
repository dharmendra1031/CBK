using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class ActivationRequest
    {
        public string LicenseKey { get; set; }
        public string Domain { get; set; }
        public string HardwareId { get; set; }
    }
}