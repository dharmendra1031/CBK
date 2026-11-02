using System;
using System.Collections.Generic;

namespace POS.Models
{
    public class DamageVoucherSaveRequest
    {
        public DamageVoucherSaveRequest()
        {
            TransType = "New";
            VoucherType = "DAMAGE";
            InvoiceType = "Credit";
            Items = new List<InventoryVoucherLineRequest>();
        }

        public string TransType { get; set; }
        public int? VoucherNo { get; set; }
        public string VoucherType { get; set; }
        public string VoucherDate { get; set; }
        public string FinancialYear { get; set; }
        public string FromStoreCode { get; set; }
        public string SupplierCode { get; set; }
        public string SupplierName { get; set; }
        public string ReferenceNo { get; set; }
        public string ReferenceDate { get; set; }
        public string Description { get; set; }
        public string InvoiceType { get; set; }
        public string Remarks { get; set; }
        public bool IsChecked { get; set; }
        public List<InventoryVoucherLineRequest> Items { get; set; }
    }

    public class DamageVoucherCancelRequest
    {
        public int VoucherNo { get; set; }
        public string FromStoreCode { get; set; }
        public string Remarks { get; set; }
    }

    public class DamageSupplierSearchVm
    {
        public string SupplierCode { get; set; }
        public string SupplierName { get; set; }
        public string SupplierNameEng { get; set; }
        public string SupplierNameArb { get; set; }
        public string Phone { get; set; }
    }

    public class DamageVoucherSearchVm
    {
        public int VoucherID { get; set; }
        public int VoucherNo { get; set; }
        public DateTime VoucherDate { get; set; }
        public string FromStoreCode { get; set; }
        public string FromStoreName { get; set; }
        public string SupplierCode { get; set; }
        public string SupplierName { get; set; }
        public string ReferenceNo { get; set; }
        public string Description { get; set; }
        public decimal NetCost { get; set; }
        public decimal NetSale { get; set; }
        public string Status { get; set; }
        public string StatusText { get; set; }
    }

    public class DamageVoucherGetVm
    {
        public DamageVoucherGetVm()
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
        public string SupplierCode { get; set; }
        public string SupplierName { get; set; }
        public string ReferenceNo { get; set; }
        public DateTime? ReferenceDate { get; set; }
        public string Description { get; set; }
        public string InvoiceType { get; set; }
        public string Remarks { get; set; }
        public bool IsChecked { get; set; }
        public decimal NetCost { get; set; }
        public decimal NetSale { get; set; }
        public string Status { get; set; }
        public string StatusText { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }

        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchNameArb { get; set; }
        public string AddressArb1 { get; set; }
        public string Phone { get; set; }
        public string WhatsappNo { get; set; }
        public string Email { get; set; }

        public List<InventoryVoucherLineRequest> Items { get; set; }
    }
}
