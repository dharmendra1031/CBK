namespace POS.Models
{
    public class ItemGroupVM
    {
        public string Product_Group { get; set; }
        public decimal? Product_SalePrice { get; set; }
        public decimal? Product_CostPrice { get; set; }
        public string Product_Line { get; set; }
        public string BarCode { get; set; }
        public string Product_No { get; set; }
        public string Product_NameEng { get; set; }
        public string Product_NameArb { get; set; }
        public string GROUP_NAME_Arb { get; set; }
        public string GROUP_NAME_ENG { get; set; }
        public string GROUP_CODE { get; set; }
        public int UOM_ID { get; set; }
        public string UOM { get; set; }

    }
  
}