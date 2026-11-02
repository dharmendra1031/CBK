using System;
using System.Collections.Generic;
using System.Web.Mvc;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class StockReportViewModel
    {
        public string FinancialYear { get; set; }

        public string ReportType { get; set; }

        public string ItemCode { get; set; }

        public string ItemName { get; set; }

        public string StoreCode { get; set; }

        public string StoreName { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public string ReportMode { get; set; }

        public List<SelectListItem> FinancialYears { get; set; }

        public List<SelectListItem> ReportTypes { get; set; }

        public StockReportViewModel()
        {
            FinancialYears = new List<SelectListItem>();
            ReportTypes = new List<SelectListItem>();
        }
    }
}