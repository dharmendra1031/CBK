using System;
using System.Collections.Generic;
namespace POS.Models
{
    [Serializable]
    public class OpeningStockPage
    {
        public string StoreCode { get; set; }
        public string StockDate { get; set; }
        public string Token { get; set; }
        public string Message { get; set; }
        public bool Success { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
        public List<OpeningStockLine> Lines { get; set; } = new List<OpeningStockLine>();
    }
    [Serializable]
    public class OpeningStockLine
    {
        public int Row { get; set; }
        public string Barcode { get; set; }
        public int Uomid { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public string ProductNo { get; set; }
        public string ItemName { get; set; }
        public string UomName { get; set; }
        public string GroupCode { get; set; }
        public decimal FactorToBase { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
