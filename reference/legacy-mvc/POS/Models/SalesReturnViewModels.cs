using System;
using System.Collections.Generic;

namespace POS.Models
{
    public class SalesReturnPageViewModel
    {
        public bool IsAdmin { get; set; }
        public string Language { get; set; }
        public string Currency { get; set; }
        public string StoreCode { get; set; }
        public string StoreName { get; set; }
        public int ReturnPosNo { get; set; }
        public int NextReturnInvoiceNo { get; set; }
        public string UserName { get; set; }
        public string Today { get; set; }
    }

    public class SalesReturnSaveRequest
    {
        public string StoreCode { get; set; }
        public int ReturnPosNo { get; set; }
        public int OriginalPosNo { get; set; }
        public int OriginalInvoiceNo { get; set; }
        public string RefundMode { get; set; }
        public string ApprovalPassword { get; set; }
        public IList<SalesReturnSaveItemRequest> Items { get; set; }

        public SalesReturnSaveRequest()
        {
            Items = new List<SalesReturnSaveItemRequest>();
        }
    }

    public class SalesReturnSaveItemRequest
    {
        public int SourceSno { get; set; }
        public decimal ReturnQty { get; set; }
    }

    public class SalesReturnInvoiceViewModel
    {
        public string StoreCode { get; set; }
        public int PosNo { get; set; }
        public int InvoiceNo { get; set; }
        public string InvoiceDate { get; set; }
        public string InvoiceTime { get; set; }
        public string Cashier { get; set; }
        public int CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string PaymentMode { get; set; }
        public decimal InvoiceAmount { get; set; }
        public decimal PreviouslyRefundedAmount { get; set; }
        public decimal RefundableAmount { get; set; }
        public IList<SalesReturnLineViewModel> Items { get; set; }

        public SalesReturnInvoiceViewModel()
        {
            Items = new List<SalesReturnLineViewModel>();
        }
    }

    public class SalesReturnHeaderDbRow
    {
        public string StoreCode { get; set; }
        public int PosNo { get; set; }
        public int InvoiceNo { get; set; }
        public string InvoiceDate { get; set; }
        public string InvoiceTime { get; set; }
        public string Cashier { get; set; }
        public int CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string PaymentMode { get; set; }
        public decimal InvoiceAmount { get; set; }
        public decimal PreviouslyRefundedAmount { get; set; }
    }

    public class SalesReturnLineViewModel
    {
        public int SourceSno { get; set; }
        public string ProductNo { get; set; }
        public string Barcode { get; set; }
        public string ItemNameEng { get; set; }
        public string ItemNameArb { get; set; }
        public int UomId { get; set; }
        public string UomNameEng { get; set; }
        public string UomNameArb { get; set; }
        public string Packing { get; set; }
        public decimal SoldQty { get; set; }
        public decimal ReturnedQty { get; set; }
        public decimal BalanceQty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitCost { get; set; }
        public string GroupCode { get; set; }
        public string SupplierCode { get; set; }
        public string SupplierName { get; set; }
        public int ProfitPer { get; set; }
        public int IucId { get; set; }
    }

    public class SalesReturnInvoiceSearchRow
    {
        public string StoreCode { get; set; }
        public int PosNo { get; set; }
        public int InvoiceNo { get; set; }
        public string InvoiceDate { get; set; }
        public string CustomerName { get; set; }
        public string Cashier { get; set; }
        public decimal InvoiceAmount { get; set; }
        public decimal ReturnedAmount { get; set; }
        public decimal BalanceAmount { get; set; }
    }

    public class SalesReturnPrintViewModel
    {
        public string StoreCode { get; set; }
        public int ReturnPosNo { get; set; }
        public int ReturnInvoiceNo { get; set; }
        public int OriginalPosNo { get; set; }
        public int OriginalInvoiceNo { get; set; }
        public string ReturnDate { get; set; }
        public string ReturnTime { get; set; }
        public string Cashier { get; set; }
        public string CustomerName { get; set; }
        public string RefundMode { get; set; }
        public decimal RefundAmount { get; set; }
        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchNameArb { get; set; }
        public string AddressEng { get; set; }
        public string AddressArb { get; set; }
        public string Phone { get; set; }
        public string WhatsappNo { get; set; }
        public string Email { get; set; }
        public string InvoiceMessage1 { get; set; }
        public string InvoiceMessage2 { get; set; }
        public byte[] LogoImage { get; set; }
        public byte[] QrImage { get; set; }
        public IList<SalesReturnPrintLineViewModel> Items { get; set; }

        public SalesReturnPrintViewModel()
        {
            Items = new List<SalesReturnPrintLineViewModel>();
        }
    }

    public class SalesReturnPrintLineViewModel
    {
        public int SNo { get; set; }
        public string ProductNo { get; set; }
        public string Barcode { get; set; }
        public string ItemNameEng { get; set; }
        public string ItemNameArb { get; set; }
        public string UomNameEng { get; set; }
        public string UomNameArb { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class SalesReturnPrintFlatRow
    {
        public string StoreCode { get; set; }
        public int ReturnPosNo { get; set; }
        public int ReturnInvoiceNo { get; set; }
        public int OriginalPosNo { get; set; }
        public int OriginalInvoiceNo { get; set; }
        public string ReturnDate { get; set; }
        public string ReturnTime { get; set; }
        public string Cashier { get; set; }
        public string CustomerName { get; set; }
        public string RefundMode { get; set; }
        public decimal RefundAmount { get; set; }
        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchNameArb { get; set; }
        public string AddressEng { get; set; }
        public string AddressArb { get; set; }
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
        public string UomNameEng { get; set; }
        public string UomNameArb { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
