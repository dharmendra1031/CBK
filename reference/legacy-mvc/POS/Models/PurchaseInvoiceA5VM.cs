using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class PurchaseInvoiceA5VM
    {
        // Header fields (har row me repeat hoga, header wala data sirf pehli row se lena hai)
        public string Ds_InvoiceNo { get; set; }
        
        //public DateTime Ds_Date { get; set; }
        public string Ds_Date { get; set; }
        public string Ds_Time { get; set; }
        public int? Ds_TransNo { get; set; }
        public decimal DiscAmt { get; set; }
        public decimal NetTotal { get; set; }

        public string SUPP_CODE { get; set; }
        public string SUPP_NAME { get; set; }

        // Item / detail fields
        public int Sno { get; set; }
        public string Ds_BarCode { get; set; }
        public decimal Ds_Qty { get; set; }
        public decimal FreeQty { get; set; }
        public decimal Ds_Rate { get; set; }
        public decimal Ds_Total { get; set; }
        public string Ds_PName { get; set; }
        public int? UOM { get; set; }

        // Company / letterhead fields
        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string AddressArb1 { get; set; }
        public string CompanyPhone { get; set; }
    }
}