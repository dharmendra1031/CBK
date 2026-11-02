using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class CompanyInfo
    {
       
        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string Address1 { get; set; }
        public string AddressArb1 { get; set; }
        public string Phone { get; set; }
        public string BranchName { get; set; }
        public string BranchNameArb { get; set; }
        public string BranchAddress { get; set; }
        public string BranchPhone { get; set; }
        public Nullable<int> PosNo { get; set; }
        public string Store_Name { get; set; }
        public string Store_Code { get; set; }
        public string Email { get; set; }
        public string Whatsapp_no { get; set; }
        public string Invoice_type { get; set; }
        public byte[] Image1 { get; set; }
        public byte[] Image2 { get; set; }

        //App setup
        public string RemoteSite { get; set; }
        public string PoleYn { get; set; }
        public string PolePort { get; set; }
        public string PoleMes1 { get; set; }
        public string PoleMes2 { get; set; }
        public string PrintPort { get; set; }
        public string PrintContinue { get; set; }
        public string PrinterType { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(1000)]
        public string InvMes1 { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(1000)]
        public string InvMes2 { get; set; }
        public string ServerDatabase { get; set; }
        public string ServerPath { get; set; }
        public string DatabasePath { get; set; }      
        public Nullable<double> QtyLimit { get; set; }
        public Nullable<double> PriceLimit { get; set; }
        public Nullable<int> SHolderLimit { get; set; }       
        public string ArabicInv { get; set; }
        public string CustBal_Ans { get; set; }
        public string PoleType { get; set; }
        public string ServerIP { get; set; }
        public Nullable<int> LastInv { get; set; }
        public string Opencash { get; set; }
        public string itemcancel { get; set; }
        public string hold1 { get; set; }
        public string hold2 { get; set; }
        public string hold3 { get; set; }
        public string ReprintInv { get; set; }
        public Nullable<int> Prefix { get; set; }
        public Nullable<int> BARCODE_TYPE_CODE { get; set; }
        public string invoice_cancel { get; set; }
        public string Price_Check { get; set; }
        public Nullable<int> ValidityDays { get; set; }
        public string ServerPWD { get; set; }
        public string ItemDirectory { get; set; }
        public string Stock { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(1)]
        [System.ComponentModel.DataAnnotations.RegularExpression("^[YyNn]$")]
        public string AllowFullDiscount { get; set; } = "N";
        [System.ComponentModel.DataAnnotations.StringLength(1)]
        [System.ComponentModel.DataAnnotations.RegularExpression("^[YyNn]$")]
        public string PerItemDiscountInGrid { get; set; } = "N";
        [System.ComponentModel.DataAnnotations.StringLength(1)]
        [System.ComponentModel.DataAnnotations.RegularExpression("^[YyNn]$")]
        public string AskPwdForInvoiceReprint { get; set; } = "Y";
    }
}