using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace POS.Models
{
    public class BusinessDashboardViewModel
    {
        public bool IsAdmin { get; set; }
        public string Branch { get; set; }
        public string BranchName { get; set; }
        public string Period { get; set; }
        public string Month { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public string Error { get; set; }
        public int Products { get; set; }
        public decimal TodaySales { get; set; }
        public List<SelectListItem> Branches { get; set; } = new List<SelectListItem>();
        public List<DashboardDay> Days { get; set; } = new List<DashboardDay>();
        public List<DashboardInvoice> Invoices { get; set; } = new List<DashboardInvoice>();
        public decimal GrossSales { get { return Days.Sum(x => x.GrossSales); } }
        public decimal Returns { get { return Days.Sum(x => x.Returns); } }
        public decimal NetSales { get { return GrossSales - Returns; } }
        public decimal Purchases { get { return Days.Sum(x => x.Purchases); } }
        public decimal PurchaseReturns { get { return Days.Sum(x => x.PurchaseReturns); } }
        public decimal Cash { get { return Days.Sum(x => x.Cash); } }
        public decimal Card { get { return Days.Sum(x => x.Card); } }
        public int InvoiceCount { get { return Days.Sum(x => x.InvoiceCount); } }
        public decimal AverageSale { get { return InvoiceCount == 0 ? 0 : GrossSales / InvoiceCount; } }
    }

    public class DashboardDay
    {
        public DateTime Date { get; set; }
        public decimal GrossSales { get; set; }
        public decimal Returns { get; set; }
        public decimal Purchases { get; set; }
        public decimal PurchaseReturns { get; set; }
        public decimal Cash { get; set; }
        public decimal Card { get; set; }
        public int InvoiceCount { get; set; }
        public decimal NetSales { get { return GrossSales - Returns; } }
    }

    public class DashboardInvoice
    {
        public DateTime Date { get; set; }
        public string Time { get; set; }
        public int? Number { get; set; }
        public int? Pos { get; set; }
        public string Cashier { get; set; }
        public string Payment { get; set; }
        public decimal Amount { get; set; }
    }
}
