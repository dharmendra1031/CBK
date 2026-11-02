using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class ActivationResponse
    {
        public bool success { get; set; }
        public string license { get; set; }
        public string message { get; set; }
    }
}