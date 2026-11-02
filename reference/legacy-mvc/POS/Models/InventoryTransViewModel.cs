using System;
using System.Collections.Generic;

namespace POS.Models
{
    public class InventoryTransViewModel
    {
        public int ID { get; set; }
        public string Ds_InvoiceNo { get; set; }
        // Original Purchase transaction referenced by Purchase Return.
        public Nullable<int> SourcePurchaseTransNo { get; set; }
        public Nullable<int> Ds_TransNo { get; set; }
        public string Ds_Date { get; set; }
        // Transaction date selected on the purchase form.
        public string Tran_Date { get; set; }
        public string Ds_Time { get; set; }
        public Nullable<int> Ds_DateNo { get; set; }
        public string Ds_Cashier { get; set; }
        public Nullable<byte> Transfer_State { get; set; }
        public string SUPP_CODE { get; set; }
        public string SUPP_NAME { get; set; }

        public string StoreCode { get; set; }
        public string StoreName { get; set; }
        public string Doc_Type { get; set; }
        public string TransType { get; set; }
        public string InvType { get; set; }
        public string Phone { get; set; }
        public Nullable<decimal> DiscAmt { get; set; }
        public Nullable<decimal> DiscPer { get; set; }
        public Nullable<decimal> FreeAmt { get; set; }
        public Nullable<decimal> FreePer { get; set; }
        public Nullable<decimal> NetTotal { get; set; }
        public Nullable<decimal> NetTotalSale { get; set; }
        public decimal? NetTotalWholeSale { get; set; }

        public System.DateTime CreatedAt { get; set; }



        public IEnumerable<POS_PurchaseItem> listDetailViewModel { get; set; }
    }
    public partial class POS_PurchaseItem
    {
        public Nullable<int> Sno { get; set; }
        public Nullable<decimal> StockQty { get; set; }
        public Nullable<decimal> Product_CostPrice { get; set; }
        public Nullable<decimal> Ds_Rate { get; set; }
        public Nullable<double> Ds_Qty { get; set; }
        public Nullable<double> FreeQty { get; set; }
        public Nullable<double> RetQty { get; set; }
        public Nullable<decimal> Ds_Total { get; set; }
        public Nullable<decimal> TotalSale { get; set; }
        public string Ds_BarCode { get; set; }
        public string Ds_ProdID { get; set; }
        public string group_code { get; set; }
        public string Ds_PName { get; set; }
        public Nullable<int> UOM_ID { get; set; }
        public Nullable<decimal> NetTotal { get; set; }
        public Nullable<decimal> costforCal { get; set; }
        // new fields 
        public Nullable<decimal> ProfitPer { get; set; }
        public Nullable<decimal> WholeSalePrice { get; set; }
        public Nullable<decimal> TotalWholeSale { get; set; }


    }
}