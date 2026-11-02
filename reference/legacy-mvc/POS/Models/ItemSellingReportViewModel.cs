using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace POS.Models
{
    public class ItemSellingReportViewModel
    {
        public string ReportType { get; set; } = "top";
        public string StoreCode { get; set; }
        public DateTime DateFrom { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        public DateTime DateTo { get; set; } = DateTime.Today;
        public int ItemLimit { get; set; } = 50;
        public bool IncludeUnsold { get; set; } = true;
        public bool IsAdmin { get; set; }
        public List<SelectListItem> Stores { get; set; } = new List<SelectListItem>();
    }
}
