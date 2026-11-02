using System;

namespace POS.Models
{
    public class PurchaseItemViewModel
    {
        public int ID { get; set; }
        public string Ds_InvoiceNo { get; set; }
        public Nullable<int> Ds_TransNo { get; set; }
        public string Ds_Date { get; set; }
        public string Ds_Time { get; set; }
        public Nullable<int> Ds_DateNo { get; set; }
        public string Ds_Cashier { get; set; }
        public Nullable<byte> Transfer_State { get; set; }
        public string SUPP_CODE { get; set; }
        public string SUPP_NAME { get; set; }
        public string Phone { get; set; }
        public string Doc_Type { get; set; }
        public string TransType { get; set; }
        public string InvType { get; set; }       
        public Nullable<decimal> DiscAmt { get; set; }
        public Nullable<decimal> DiscPer { get; set; }
        public Nullable<decimal> FreeAmt { get; set; }
        public Nullable<decimal> FreePer { get; set; }
        public Nullable<decimal> NetTotal { get; set; }
        public Nullable<decimal> NetTotalSale { get; set; }
        public decimal? Product_SalePrice { get; set; }
        public decimal? Product_CostPrice { get; set; }
        public string BarCode { get; set; }
        public string Product_No { get; set; }
        public string Product_NameEng { get; set; }
        public string Product_NameArb { get; set; }
        public string GROUP_NAME_Arb { get; set; }
        public string GROUP_NAME_ENG { get; set; }
        public string GROUP_CODE { get; set; }
        public string UOM { get; set; }
        public int UOM_ID { get; set; }
        public decimal? Ds_Qty { get; set; }
        public decimal? Freeqty { get; set; }
        public decimal? Ds_Total { get; set; }
        public decimal? TotalSale { get; set; }
        public decimal? costforCal { get; set; }


        //
        public decimal? ProfitPer { get; set; }
        public decimal? WholeSalePrice { get; set; }
        public decimal? TotalWholeSale { get; set; }
        public string Packing { get; set; }


    }
 

}