using System;
using System.Collections.Generic;

namespace POS.Models.ViewModels
{
    public class ProfitLossReportViewModel
    {
        public ProfitLossReportViewModel()
        {
            Invoices = new List<ProfitLossInvoiceViewModel>();
        }

        public string DateFrom { get; set; }
        public string DateTo { get; set; }

        public string StoreCode { get; set; }
        public string StoreName { get; set; }

        public int? PosNo { get; set; }

        public decimal GrossSales { get; set; }
        public decimal SalesReturn { get; set; }
        public decimal NetSales { get; set; }

        public decimal SalesCost { get; set; }
        public decimal ReturnCost { get; set; }
        public decimal NetCost { get; set; }

        public decimal GrossProfit { get; set; }
        public decimal ProfitMargin { get; set; }

        public List<ProfitLossInvoiceViewModel> Invoices { get; set; }
    }

    public class ProfitLossInvoiceViewModel
    {
        public int PosNo { get; set; }

        public int InvoiceNo { get; set; }

        public string Date { get; set; }

        public string Time { get; set; }

        public string Cashier { get; set; }

        public string Type { get; set; }

        public decimal SaleAmount { get; set; }

        public decimal CostAmount { get; set; }

        public decimal Profit { get; set; }
    }
}