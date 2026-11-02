using System;
using System.Collections.Generic;

namespace POS.Models
{
    public class A5VoucherPrintViewModel
    {
        public A5VoucherPrintViewModel()
        {
            Lines = new List<A5VoucherPrintLineViewModel>();
            Currency = "K.D.";
            Status = "POSTED";
        }

        public string DocumentTitleEn { get; set; }
        public string DocumentTitleAr { get; set; }
        public string DocumentNoLabelEn { get; set; }
        public string DocumentNoLabelAr { get; set; }
        public string DocumentNo { get; set; }
        public string ReferenceNo { get; set; }
        public DateTime DocumentDate { get; set; }
        public string PartyLabelEn { get; set; }
        public string PartyLabelAr { get; set; }
        public string PartyCode { get; set; }
        public string PartyName { get; set; }
        public string StoreCode { get; set; }
        public string StoreName { get; set; }
        public string Remarks { get; set; }
        public string Status { get; set; }
        public decimal NetTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public string Currency { get; set; }

        public string CompanyName { get; set; }
        public string CompanyNameAr { get; set; }
        public string CompanySubTitle { get; set; }
        public string CompanySubTitleAr { get; set; }
        public string Phone { get; set; }
        public string SocialName { get; set; }
        public string Address { get; set; }
        public string AddressAr { get; set; }
        public string LogoDataUri { get; set; }
        public string QrDataUri { get; set; }

        public List<A5VoucherPrintLineViewModel> Lines { get; set; }
    }

    public class A5VoucherPrintLineViewModel
    {
        public int SNo { get; set; }
        public string ItemCode { get; set; }
        public string Description { get; set; }
        public string Unit { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }


        public string Barcode { get; set; }
       // public decimal? Packing { get; set; }
        public String Packing { get; set; }
        public decimal? FreeQty { get; set; }
        public decimal? SalePrice { get; set; }
        public decimal? TotalSale { get; set; }






    }

    public class PurchaseA5DbRow
    {
        public string Ds_InvoiceNo { get; set; }
        public int Ds_TransNo { get; set; }
        public DateTime? PurchaseDate { get; set; }
        public string SUPP_CODE { get; set; }
        public string SUPP_NAME { get; set; }
        public string Store_Code { get; set; }
        public string Store_Name { get; set; }
        public decimal DiscAmt { get; set; }
        public decimal NetTotal { get; set; }
        public int Sno { get; set; }
        public string Ds_ProdID { get; set; }
        public string Ds_BarCode { get; set; }
        public string Ds_PName { get; set; }
        public string Packing { get; set; }         
        public decimal? FreeQty { get; set; }
        public string UOM { get; set; }
        public decimal Ds_Qty { get; set; }
        public decimal Product_CostPrice { get; set; }
        public decimal Ds_Total { get; set; }
        public decimal? Ds_Rate { get; set; }         
        public decimal? TotalSale { get; set; }
    }

    public class PurchaseReturnA5DbRow
    {
        public string Ds_InvoiceNo { get; set; }
        public int Ds_TransNo { get; set; }
        public DateTime? ReturnDate { get; set; }
        public string SUPP_CODE { get; set; }
        public string SUPP_NAME { get; set; }
        public string Store_Code { get; set; }
        public string Store_Name { get; set; }
        public decimal NetTotal { get; set; }
        public int Sno { get; set; }
        public string Ds_ProdID { get; set; }
        public string Ds_BarCode { get; set; }
        public string Ds_PName { get; set; }

        public string Packing { get; set; }          
        public decimal? FreeQty { get; set; }
        public string UOM { get; set; }
        public decimal Ds_RetQty { get; set; }
        public decimal Product_CostPrice { get; set; }
        public decimal Ds_Total { get; set; }

        public decimal? Ds_Rate { get; set; }          
        public decimal? TotalSale { get; set; }
    }

}
