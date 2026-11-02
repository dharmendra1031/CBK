using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{

    public class UserLoginViewModel
    {
        public int id { get; set; }
        public string Emp_ID { get; set; }
        public string UserName { get; set; }
        public string UserPass { get; set; }
        public string Store_code { get; set; }
        public string Store_Name { get; set; }
        public Nullable<int> Ds_PosNo { get; set; }
    }
    public class MyViewModel
    {
        public Nullable<int> Ds_PosNo { get; set; }
        public Nullable<int> Ds_InvoiceNo { get; set; }
        public Nullable<int> Ds_CustCode { get; set; }
        public string Ds_CustName { get; set; }
        public string MobileNo { get; set; }
        public Nullable<decimal> Ds_CustBalance { get; set; }
        public Nullable<decimal> Ds_Amount { get; set; }
        public Nullable<decimal> Ds_Amount1 { get; set; }
        public Nullable<decimal> Ds_Amount2 { get; set; }
        public string Userid { get; set; }
        public string Ds_Cashier { get; set; }
        public string Ds_PayMode { get; set; }
        public string Ds_PayMode2 { get; set; }
        public Nullable<decimal> Ds_Change { get; set; }
        public Nullable<int> Ds_Shift { get; set; }
        public Nullable<decimal> Ds_Cash { get; set; }
        public Nullable<decimal> Ds_Knet { get; set; }
        public Nullable<decimal> Ds_Visa { get; set; }
        public Nullable<decimal> Ds_Master { get; set; }
        public Nullable<decimal> Ds_AmEx { get; set; }
        public Nullable<decimal> Ds_Coupon { get; set; }
        public Nullable<decimal> Ds_RetAmt { get; set; }
        public string Store_No { get; set; }
        public Nullable<int> Pre_PosNo { get; set; }
        public Nullable<int> Pre_InvoiceNo { get; set; }
        public Nullable<decimal> Ds_Total { get; set; }
    }
    public class TempDayTranViewModel
    {
        public int id { get; set; }
        public Nullable<int> Sno { get; set; }
        public Nullable<int> Ds_PosNo { get; set; }
        public Nullable<int> Ds_InvoiceNo { get; set; }
        public Nullable<decimal> Ds_Rate { get; set; }
        public Nullable<double> Ds_Qty { get; set; }
        public Nullable<decimal> Ds_Total { get; set; }
        public string Ds_Cashier { get; set; }
        public string Ds_BarCode { get; set; }
        public string Ds_ProdID { get; set; }
        public Nullable<byte> Transfer_State { get; set; }
        public string sup_no { get; set; }
        public string group_code { get; set; }
        public string Ds_PName { get; set; }
        public Nullable<int> ProfitPer { get; set; }
        public Nullable<int> Ds_CustCode { get; set; }
        public Nullable<int> Ds_Zno { get; set; }
        public Nullable<int> Ds_Zflag { get; set; }
        public Nullable<int> tran_tr { get; set; }
        public Nullable<decimal> Ds_Cost { get; set; }
        public Nullable<int> IUC_ID { get; set; }
        public string Store_No { get; set; }
        public Nullable<int> UOM_ID { get; set; }
        public string Packing { get; set; }
        public string SUPP_CODE { get; set; }
        public string SUPP_NAME { get; set; }
        public Nullable<decimal> Product_CostPrice { get; set; }
        public string Ds_PnameEng { get; set; }
    }
    public class RetInvViewModel
    {
        public string Store_No { get; set; }
        public Nullable<int> Ds_PosNo { get; set; }
        public Nullable<int> Ds_InvoiceNo { get; set; }
        public Nullable<decimal> Retqty { get; set; }
        public string Retbarcode { get; set; }
        public string Userid { get; set; }
        public string UserName { get; set; }
        public Nullable<int> Ds_Shift { get; set; }
        public Nullable<int> Ds_CustCode { get; set; }
        public string Ds_CustName { get; set; }
        public Nullable<decimal> Ds_CustBalance { get; set; }
        public Nullable<int> Pre_PosNo { get; set; }
        public Nullable<int> Pre_InvoiceNo { get; set; }
        public Nullable<int> Sno { get; set; }

    }
 
    public class ItemSearchViewModel
    {
        public string BarCode { get; set; }
        public string Product_No { get; set; }
        public string Product_NameEng { get; set; }
        public string Product_NameArb { get; set; }
        public string Store_No { get; set; }
        public string SUPP_NAME { get; set; }
        public decimal? Product_SalePrice { get; set; }
        public decimal? Product_CostPrice { get; set; }
        public string UOM { get; set; }
        public string UOM_AR { get; set; }
        public int? Packing { get; set; }

    }
    public class XReadingViewModel
    {
        public string Store_No { get; set; }
        public Nullable<int> Ds_PosNo { get; set; }
        public Nullable<int> countinv { get; set; }
        public Nullable<int> invfrom { get; set; }
        public Nullable<int> invTo { get; set; }
        public Nullable<decimal> amt { get; set; }
        public Nullable<decimal> amt1 { get; set; }
        public Nullable<decimal> amt2 { get; set; }
        public Nullable<decimal> cash { get; set; }
        public Nullable<decimal> knet { get; set; }
        public Nullable<decimal> LinkAmount { get; set; }
        public Nullable<decimal> visa { get; set; }
        public Nullable<decimal> master { get; set; }
        public Nullable<decimal> amex { get; set; }
        public Nullable<decimal> Coupon { get; set; }
        public Nullable<decimal> Retamt { get; set; }
        public Nullable<decimal> Ds_CostAmount { get; set; }
    }
    public class CustomerViewModel
    {
        public Nullable<decimal> amt { get; set; }
        public string Customerno { get; set; }
        public string Customername { get; set; }
        public string MobileNo { get; set; }
    }
   
    public class CountInvCancelViewModel
    {
        public Nullable<decimal> amt { get; set; }
        public string Cashier { get; set; }
    }
    public class RePrintZReading
    {
        public Nullable<int> Store_No { get; set; }
        public Nullable<int> Ds_PosNo { get; set; }
        public Nullable<int> Shift { get; set; }
        public Nullable<int> countno { get; set; }
    }
    public class ReprintZReadingViewModel
    {
        public int id { get; set; }
        public Nullable<int> Ds_RecNo { get; set; }
        public Nullable<short> Ds_PosNo { get; set; }
        public string Ds_Date { get; set; }
        public Nullable<int> Ds_DateNo { get; set; }
        public string Ds_Time { get; set; }
        public Nullable<decimal> Ds_Amount { get; set; }
        public Nullable<int> Ds_InvFrom { get; set; }
        public Nullable<int> Ds_InvTo { get; set; }
        public string Ds_UserNo { get; set; }
        public Nullable<decimal> Ds_AmtKnet { get; set; }
        public Nullable<decimal> Ds_AmtVisa { get; set; }
        public Nullable<decimal> Ds_AmtMaster { get; set; }
        public Nullable<decimal> Ds_AmtAm { get; set; }
        public Nullable<decimal> Ds_Coupon { get; set; }
        public Nullable<decimal> Ds_AmtVeg { get; set; }
        public Nullable<decimal> Ds_Hand { get; set; }
        public Nullable<decimal> Ds_Sweet { get; set; }
        public Nullable<decimal> Ds_Meat { get; set; }
        public Nullable<decimal> Ds_Meat7001 { get; set; }
        public Nullable<decimal> Ds_Meat7002 { get; set; }
        public Nullable<decimal> Ds_Meat7003 { get; set; }
        public Nullable<decimal> Ds_Fish { get; set; }
        public Nullable<decimal> Ds_Fish8001 { get; set; }
        public Nullable<decimal> Ds_Fish8002 { get; set; }
        public Nullable<decimal> Ds_Nuts { get; set; }
        public Nullable<int> trass { get; set; }
        public Nullable<decimal> Ds_Ret { get; set; }
        public Nullable<decimal> Total_ZAmount { get; set; }
        public string Store_No { get; set; }
        public Nullable<decimal> TotalVegAmt { get; set; }
        public Nullable<decimal> Total_ZAmountCost { get; set; }
        public Nullable<int> Ds_Count { get; set; }

        public Nullable<decimal> PreTotal { get; set; }
        public Nullable<decimal> SalesAmount { get; set; }
        public Nullable<decimal> Ds_Knet { get; set; }
        public Nullable<decimal> Ds_Visa { get; set; }
        public Nullable<decimal> Ds_Master { get; set; }
        public Nullable<decimal> Ds_Am { get; set; }
        public Nullable<decimal> smsDs_Amount { get; set; }     
        public Nullable<decimal> SalesCoupon { get; set; }
        public Nullable<decimal> SalesRet { get; set; }
        public Nullable<decimal> smsDs_Coupon { get; set; }
        public Nullable<decimal> smsDs_Ret { get; set; }
        public string Ds_UserName { get; set; }
        public string Trasfer_State { get; set; }
        public Nullable<int> Ds_CountSH { get; set; }
        public Nullable<int> Ds_CountNonSH { get; set; }
        public Nullable<int> Ds_CountTINV { get; set; }
        public string Ds_AdminName { get; set; }
        public Nullable<decimal> Ds_CostAmount { get; set; }
        public string CompanyNameArb { get; set; }
        public string AddressArb1 { get; set; }
        public byte[] Image1 { get; set; }
        public byte[] Image2 { get; set; }
        public Nullable<int> visit_id { get; set; }
        public string EmpName { get; set; }
        public Nullable<int> Inv { get; set; }
        public string Cashier { get; set; }
        public string Admuser { get; set; }
        public Nullable<decimal> Inv_Amt { get; set; }
        public Nullable<decimal> totalamtRecNo { get; set; }
        public Nullable<decimal> totalamt { get; set; }

    }
    public class leborTranViewModel
    {
        public int id { get; set; }
        public int TranNo { get; set; }
        public Nullable<System.DateTime> Ds_Date { get; set; }
        public Nullable<int> leborno { get; set; }
        public string leborname { get; set; }
        public Nullable<double> leborAmt { get; set; }
        public string Comment { get; set; }
        public Nullable<int> Ds_Zflag { get; set; }
        public string UserNo { get; set; }
        public string UserName { get; set; }
        public Nullable<int> Transfer_State { get; set; }
        public Nullable<int> Ds_RecNo { get; set; }
        public string Ds_DateNo { get; set; }
        public Nullable<int> Store_no { get; set; }
    }
}