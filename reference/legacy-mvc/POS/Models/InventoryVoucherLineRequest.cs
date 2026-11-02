using System;
using System.Collections.Generic;

namespace POS.Models
{
    public class InventoryVoucherSaveRequest
    {
        public InventoryVoucherSaveRequest()
        {
            TransType = "New";
            VoucherType = "TRANSFER";
            Items = new List<InventoryVoucherLineRequest>();
        }

        public string TransType { get; set; }
        public int? VoucherNo { get; set; }
        public string VoucherType { get; set; }
        public string VoucherDate { get; set; }
        public string FinancialYear { get; set; }
        public string FromStoreCode { get; set; }
        public string ToStoreCode { get; set; }
        public string SupplierCode { get; set; }
        public string Remarks { get; set; }
        public bool IsChecked { get; set; }
        public List<InventoryVoucherLineRequest> Items { get; set; }
    }

    public class InventoryVoucherLineRequest
    {
        public int SNo { get; set; }
        public string ProductNo { get; set; }
        public string Barcode { get; set; }
        public string ItemName { get; set; }
        public int Uomid { get; set; }
        public string UomName { get; set; }
        public decimal Qty { get; set; }
        public decimal Packing { get; set; }
        public decimal UnitCost { get; set; }
        public decimal UnitPrice { get; set; }
        public string SupplierCode { get; set; }
        public string SupplierName { get; set; }
        public decimal Balance { get; set; }
        public string LineRemarks { get; set; }
    }

    public class InventoryVoucherCancelRequest
    {
        public int VoucherNo { get; set; }
        public string VoucherType { get; set; }
        public string FromStoreCode { get; set; }
        public string ToStoreCode { get; set; }
        public string Remarks { get; set; }
    }

    public class InventoryStoreSearchVm
    {
        public string StoreCode { get; set; }
        public string StoreName { get; set; }
    }

    public class InventoryItemSearchVm
    {
        public string ProductNo { get; set; }
        public string Barcode { get; set; }
        public string ItemName { get; set; }
        public string ItemNameEng { get; set; }
        public string ItemNameArb { get; set; }
        public int Uomid { get; set; }
        public string UomName { get; set; }
        public string UomNameEng { get; set; }
        public string UomNameArb { get; set; }
        public decimal Packing { get; set; }
        public decimal UnitCost { get; set; }
        public decimal UnitPrice { get; set; }
        public string SupplierCode { get; set; }
        public string SupplierName { get; set; }
        public decimal Balance { get; set; }
    }

    public class InventoryVoucherSearchVm
    {
        public int VoucherID { get; set; }
        public int VoucherNo { get; set; }
        public DateTime VoucherDate { get; set; }
        public string FromStoreCode { get; set; }
        public string FromStoreName { get; set; }
        public string ToStoreCode { get; set; }
        public string ToStoreName { get; set; }
        public decimal NetCost { get; set; }
        public decimal NetSale { get; set; }
        public string Status { get; set; }
        public string StatusText { get; set; }
    }

    public class InventoryVoucherGetVm
    {
        public InventoryVoucherGetVm()
        {
            Items = new List<InventoryVoucherLineRequest>();
        }

        public int VoucherID { get; set; }
        public int VoucherNo { get; set; }
        public string VoucherType { get; set; }
        public DateTime VoucherDate { get; set; }
        public string FinancialYear { get; set; }
        public string FromStoreCode { get; set; }
        public string FromStoreName { get; set; }
        public string ToStoreCode { get; set; }
        public string ToStoreName { get; set; }
        public string SupplierCode { get; set; }
        public string Remarks { get; set; }
        public bool IsChecked { get; set; }
        public decimal NetCost { get; set; }
        public decimal NetSale { get; set; }
        public string Status { get; set; }
        public string StatusText { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchName { get; set; }
        public string BranchNameArb { get; set; }
        public string Address1 { get; set; }
        public string AddressArb1 { get; set; }
        public string BranchAddress { get; set; }
        public string Phone { get; set; }
        public string WhatsappNo { get; set; }
        public string Email { get; set; }
        public List<InventoryVoucherLineRequest> Items { get; set; }
    }
}
