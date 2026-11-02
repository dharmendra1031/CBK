using System;
namespace POS.Models
{
    public class ItemWisePurchaseReportViewModel
    {
        public string StoreCode { get; set; }
        public string StoreName { get; set; }
        public string Barcode { get; set; }
        public string ItemName { get; set; }
        public DateTime DateFrom { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        public DateTime DateTo { get; set; } = DateTime.Today;
        public bool IsAdmin { get; set; }
    }
}
