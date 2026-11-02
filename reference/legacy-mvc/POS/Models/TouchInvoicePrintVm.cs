using System;
using System.Collections.Generic;

namespace POS.Models
{
    public class TouchInvoicePrintVm
    {
        public int InvoiceNo { get; set; }
        public int PosNo { get; set; }
        public string StoreNo { get; set; }
        public string InvoiceDate { get; set; }
        public string InvoiceTime { get; set; }
        public int ShiftNo { get; set; }
        public string Cashier { get; set; }
        public string CustomerName { get; set; }
        public string PaymentMode { get; set; }

        public decimal GrandTotal { get; set; }
        public decimal CashAmount { get; set; }
        public decimal CardAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal ChangeAmount { get; set; }
        public decimal DiscountAmount { get; set; }

        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchNameArb { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public string WhatsappNo { get; set; }
        public string Email { get; set; }
        public string InvoiceMessage1 { get; set; }
        public string InvoiceMessage2 { get; set; }
        public byte[] LogoImage { get; set; }
        public byte[] QrImage { get; set; }

        public IList<TouchInvoicePrintLineVm> Items { get; set; }

        public TouchInvoicePrintVm()
        {
            Items = new List<TouchInvoicePrintLineVm>();
        }
    }

    public class TouchInvoicePrintLineVm
    {
        public int SNo { get; set; }
        public string ProductNo { get; set; }
        public string Barcode { get; set; }
        public string ItemNameEng { get; set; }
        public string ItemNameArb { get; set; }
        public string UomEng { get; set; }
        public string UomArb { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
    }

    // Flat SQL row used only by SalesController while loading the A5 invoice.
    public class TouchInvoicePrintFlatRow
    {
        public int InvoiceNo { get; set; }
        public int PosNo { get; set; }
        public string StoreNo { get; set; }
        public string InvoiceDate { get; set; }
        public string InvoiceTime { get; set; }
        public int ShiftNo { get; set; }
        public string Cashier { get; set; }
        public string CustomerName { get; set; }
        public string PaymentMode { get; set; }
        public decimal GrandTotal { get; set; }
        public decimal CashAmount { get; set; }
        public decimal CardAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal ChangeAmount { get; set; }

        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchNameArb { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public string WhatsappNo { get; set; }
        public string Email { get; set; }
        public string InvoiceMessage1 { get; set; }
        public string InvoiceMessage2 { get; set; }
        public byte[] LogoImage { get; set; }
        public byte[] QrImage { get; set; }

        public int SNo { get; set; }
        public string ProductNo { get; set; }
        public string Barcode { get; set; }
        public string ItemNameEng { get; set; }
        public string ItemNameArb { get; set; }
        public string UomEng { get; set; }
        public string UomArb { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
