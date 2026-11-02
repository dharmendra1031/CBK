using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class PrintInvoice
    {
        public int ID { get; set; }
        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchName { get; set; }
        public string BranchNameArb { get; set; }
        public string Phone { get; set; }
        public byte[] Image1 { get; set; }
        public byte[] Image2 { get; set; }
        public string Email { get; set; }
        public string Whatsapp_no { get; set; }
        public string InvMes1 { get; set; }
        public string InvMes2 { get; set; }
        public string DocType { get; set; }
        public string Ds_Cashier { get; set; }
        public Nullable<int> Ds_PosNo { get; set; }
        public Nullable<int> Ds_InvoiceNo { get; set; }
        public string Ds_Date { get; set; }
        public Nullable<int> Ds_DateNo { get; set; }
        public string Ds_Time { get; set; }
        public Nullable<decimal> TaxPer { get; set; }
        public Nullable<decimal> TaxAmt { get; set; }
        public Nullable<decimal> Ds_Cash { get; set; }
        public Nullable<decimal> Ds_Knet { get; set; }
        public Nullable<decimal> Ds_Link { get; set; }
        public Nullable<decimal> Ds_Visa { get; set; }
        public Nullable<decimal> Ds_Amount { get; set; }
        public Nullable<decimal> DiscAmt { get; set; }
        public Nullable<decimal> Ds_Master { get; set; }
        public Nullable<decimal> Ds_AmEx { get; set; }
        public Nullable<decimal> Ds_Coupon { get; set; }
        public Nullable<decimal> Ds_RetAmt { get; set; }

        public Nullable<decimal> Ds_PayAmt { get; set; }
        public Nullable<decimal> AmtWithDisc { get; set; }
        public Nullable<decimal> Ds_Change { get; set; }
        public string DiscRemark { get; set; }
        public Nullable<int> TranNo { get; set; }
        public Nullable<int> Sno { get; set; }
        public string Ds_BarCode { get; set; }
        public string Ds_ProdID { get; set; }
        public string Ds_PName{ get; set; }
        public string Ds_PNameArb { get; set; }
        public string Ds_PnameEng { get; set; }
        public string Ds_Cust { get; set; }
        public string Store_No { get; set; }
        public string SUPP_CODE { get; set; }
        public string Size { get; set; }
        public Nullable<decimal> Ds_Rate { get; set; }
        public Nullable<double> Ds_Qty { get; set; }
        public Nullable<decimal> Ds_Total { get; set; }
        public Nullable<decimal> DeliveryCharges { get; set; }
        public string ItemDiscountMode { get; set; }
        public decimal? ItemDiscountValue { get; set; }
        public decimal? ItemDiscountAmount { get; set; }
        public string ItemDiscountDisplay { get; set; }
        public string InvoiceDiscountDisplay { get; set; }
        public string Ds_PayMode { get; set; }
        public string PaymentModeDisplay { get; set; }

        // Receipt/reprint percentages are derived from the saved invoice, never current setup.
        public static void PrepareDiscountPrint(IList<PrintInvoice> rows)
        {
            if (rows == null || rows.Count == 0) return;
            decimal subtotal = rows.Sum(x => x.Ds_Total ?? 0m);
            decimal invoiceAmount = rows[0].DiscAmt ?? 0m;
            decimal invoicePercent = subtotal > 0 ? invoiceAmount * 100m / subtotal : 0m;
            foreach (var row in rows)
            {
                decimal amount = row.ItemDiscountAmount ?? 0m;
                decimal gross = Math.Round((row.Ds_Rate ?? 0m) * Convert.ToDecimal(row.Ds_Qty ?? 0d), 3);
                decimal percent = row.ItemDiscountMode == "P" && row.ItemDiscountValue.HasValue
                    ? row.ItemDiscountValue.Value : (gross > 0 ? amount * 100m / gross : 0m);
                row.ItemDiscountAmount = amount;
                row.ItemDiscountDisplay = FormatDiscount(amount, percent);
                row.InvoiceDiscountDisplay = FormatDiscount(invoiceAmount, invoicePercent);
                row.PaymentModeDisplay = FormatPaymentModes(row);
            }
        }

        private static string FormatPaymentModes(PrintInvoice row)
        {
            var modes = new List<string>();
            if ((row.Ds_Cash ?? 0m) != 0) modes.Add("Cash");
            if ((row.Ds_Knet ?? 0m) != 0) modes.Add("Knet");
            if ((row.Ds_Link ?? 0m) != 0) modes.Add("LINK");
            if ((row.Ds_Visa ?? 0m) != 0) modes.Add("Visa");
            if ((row.Ds_Master ?? 0m) != 0) modes.Add("Mastercard");
            if ((row.Ds_AmEx ?? 0m) != 0) modes.Add("AmEx");
            if ((row.Ds_Coupon ?? 0m) != 0) modes.Add("Coupon");
            if (modes.Count > 0) return string.Join(" + ", modes);
            var saved = (row.Ds_PayMode ?? "").Trim();
            switch (saved.ToUpperInvariant())
            {
                case "CASH": return "Cash";
                case "CARD": case "KNET": return "Knet";
                case "SPLIT": return "Cash + Knet";
                default: return saved.Length == 0 ? "---" : saved;
            }
        }

        private static string FormatDiscount(decimal amount, decimal percent)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            return amount.ToString("0.000", culture) + " [" + Math.Round(percent, 3).ToString("0.###", culture) + " %]";
        }
    }
}