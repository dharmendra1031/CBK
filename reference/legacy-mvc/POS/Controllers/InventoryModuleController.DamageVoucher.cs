using POS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;

namespace POS.Controllers
{
    public partial class InventoryModuleController
    {
        [HttpGet]
        public JsonResult GetNextDamageNo(string fromStoreCode)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                int nextNo = db.Database.SqlQuery<int>(
                    "EXEC dbo.sp_POS_GetNextDamageVoucherNo @FromStoreCode",
                    new SqlParameter("@FromStoreCode", effectiveStoreCode)
                ).FirstOrDefault();

                return Json(new
                {
                    success = true,
                    voucherNo = nextNo,
                    storeCode = effectiveStoreCode,
                    storeName = effectiveStoreName
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult SearchDamageSuppliers(string code, string name)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            code = (code ?? string.Empty).Trim();
            name = (name ?? string.Empty).Trim();

            try
            {
                const string sql = @"
SELECT TOP 100
    CAST(ISNULL(SUPP_CODE, '') AS NVARCHAR(20)) AS SupplierCode,
    CAST(CASE WHEN @IsArabic = 1
              THEN COALESCE(NULLIF(SUPP_NAME, ''), NULLIF(SUPP_NAME_ENG, ''), SUPP_CODE)
              ELSE COALESCE(NULLIF(SUPP_NAME_ENG, ''), NULLIF(SUPP_NAME, ''), SUPP_CODE)
         END AS NVARCHAR(250)) AS SupplierName,
    CAST(ISNULL(SUPP_NAME_ENG, '') AS NVARCHAR(250)) AS SupplierNameEng,
    CAST(ISNULL(SUPP_NAME, '') AS NVARCHAR(250)) AS SupplierNameArb,
    CAST(ISNULL(Phone, '') AS NVARCHAR(50)) AS Phone
FROM dbo.POS_Suppliers
WHERE (@Code = '' OR ISNULL(SUPP_CODE, '') LIKE '%' + @Code + '%')
  AND (@Name = '' OR ISNULL(SUPP_NAME, '') LIKE '%' + @Name + '%'
                  OR ISNULL(SUPP_NAME_ENG, '') LIKE '%' + @Name + '%')
ORDER BY SUPP_CODE;";

                var data = db.Database.SqlQuery<DamageSupplierSearchVm>(
                    sql,
                    new SqlParameter("@Code", code),
                    new SqlParameter("@Name", name),
                    new SqlParameter("@IsArabic", IsArabic() ? 1 : 0)
                ).ToList();

                return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult ResolveDamageSupplier(string code)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            code = (code ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(code))
                return Json(new { success = true, data = (object)null }, JsonRequestBehavior.AllowGet);

            try
            {
                const string sql = @"
SELECT TOP 1
    CAST(ISNULL(SUPP_CODE, '') AS NVARCHAR(20)) AS SupplierCode,
    CAST(CASE WHEN @IsArabic = 1
              THEN COALESCE(NULLIF(SUPP_NAME, ''), NULLIF(SUPP_NAME_ENG, ''), SUPP_CODE)
              ELSE COALESCE(NULLIF(SUPP_NAME_ENG, ''), NULLIF(SUPP_NAME, ''), SUPP_CODE)
         END AS NVARCHAR(250)) AS SupplierName,
    CAST(ISNULL(SUPP_NAME_ENG, '') AS NVARCHAR(250)) AS SupplierNameEng,
    CAST(ISNULL(SUPP_NAME, '') AS NVARCHAR(250)) AS SupplierNameArb,
    CAST(ISNULL(Phone, '') AS NVARCHAR(50)) AS Phone
FROM dbo.POS_Suppliers
WHERE LTRIM(RTRIM(ISNULL(SUPP_CODE, ''))) = @Code;";

                DamageSupplierSearchVm supplier = db.Database.SqlQuery<DamageSupplierSearchVm>(
                    sql,
                    new SqlParameter("@Code", code),
                    new SqlParameter("@IsArabic", IsArabic() ? 1 : 0)
                ).FirstOrDefault();

                if (supplier == null)
                    return Json(new { success = false, message = Msg("Invalid Supplier Code.", "كود المورد غير صحيح.") }, JsonRequestBehavior.AllowGet);

                return Json(new { success = true, data = supplier }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult ResolveDamageItem(string code, string fromStoreCode, string supplierCode, int? editVoucherNo)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            code = (code ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(code))
                return Json(new { success = false, message = Msg("Enter Item Code or Barcode.", "أدخل كود الصنف أو الباركود.") }, JsonRequestBehavior.AllowGet);

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                var data = GetDamageItemSearchData(
                    effectiveStoreCode,
                    code,
                    (supplierCode ?? string.Empty).Trim(),
                    null,
                    null,
                    editVoucherNo,
                    true,
                    null
                );

                return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult SearchDamageItems(
            string term,
            string fromStoreCode,
            string supplierCode,
            decimal? cost,
            decimal? sale,
            int? editVoucherNo)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                var data = GetDamageItemSearchData(
                    effectiveStoreCode,
                    (term ?? string.Empty).Trim(),
                    (supplierCode ?? string.Empty).Trim(),
                    cost,
                    sale,
                    editVoucherNo,
                    false,
                    null
                );

                return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult SearchDamageItemUoms(string productNo, string fromStoreCode, string supplierCode, int? editVoucherNo)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            productNo = (productNo ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(productNo))
                return Json(new { success = false, message = Msg("Select item first.", "اختر الصنف أولاً.") }, JsonRequestBehavior.AllowGet);

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                var data = GetDamageItemSearchData(
                    effectiveStoreCode,
                    string.Empty,
                    (supplierCode ?? string.Empty).Trim(),
                    null,
                    null,
                    editVoucherNo,
                    false,
                    productNo
                );

                return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult GetDamageStoreBalance(string storeCode, string barcode, int uomid, int? editVoucherNo)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(storeCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                decimal qty = GetDamageBalanceDecimal(effectiveStoreCode, barcode, uomid, editVoucherNo);
                return Json(new { success = true, qty = qty }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult SaveDamageVoucher(DamageVoucherSaveRequest request)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." });

            if (request == null)
                return Json(new { success = false, message = Msg("Invalid request.", "طلب غير صحيح.") });

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(request.FromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError });

            request.FromStoreCode = effectiveStoreCode;
            request.VoucherType = "DAMAGE";

            // Header supplier and item supplier are reconciled in ValidateDamageRequest.
            // This prevents header/detail mismatch and supports old saved vouchers.

            DateTime voucherDate;
            DateTime? referenceDate;
            string validationMessage = ValidateDamageRequest(request, out voucherDate, out referenceDate);
            if (!string.IsNullOrWhiteSpace(validationMessage))
                return Json(new { success = false, message = validationMessage });

            try
            {
                DataTable tvp = BuildInventoryItemDataTable(request.Items);
                string userName = Convert.ToString(Session["UserName"] ?? User.Identity.Name ?? "POS");
                string transType = NormalizeTransType(request.TransType);

                using (var con = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand("dbo.sp_POS_SaveDamageVoucher", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 120;

                    cmd.Parameters.Add("@TransType", SqlDbType.NVarChar, 10).Value = transType;
                    cmd.Parameters.Add("@VoucherNo", SqlDbType.Int).Value =
                        transType == "EDIT" && request.VoucherNo.HasValue
                            ? (object)request.VoucherNo.Value
                            : DBNull.Value;
                    cmd.Parameters.Add("@VoucherDate", SqlDbType.DateTime).Value = voucherDate;
                    cmd.Parameters.Add("@FinancialYear", SqlDbType.NVarChar, 20).Value = DbValue(request.FinancialYear);
                    cmd.Parameters.Add("@FromStoreCode", SqlDbType.NVarChar, 20).Value = request.FromStoreCode;
                    cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar, 20).Value = DbValue(request.SupplierCode);
                    cmd.Parameters.Add("@ReferenceNo", SqlDbType.NVarChar, 50).Value = DbValue(request.ReferenceNo);
                    cmd.Parameters.Add("@ReferenceDate", SqlDbType.Date).Value =
                        referenceDate.HasValue ? (object)referenceDate.Value.Date : DBNull.Value;
                    cmd.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = request.Description.Trim();
                    cmd.Parameters.Add("@InvoiceType", SqlDbType.NVarChar, 20).Value = request.InvoiceType;
                    cmd.Parameters.Add("@Remarks", SqlDbType.NVarChar, 300).Value = DbValue(request.Remarks);
                    cmd.Parameters.Add("@IsChecked", SqlDbType.Bit).Value = request.IsChecked;
                    cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 50).Value = userName;

                    SqlParameter itemParam = cmd.Parameters.Add("@Items", SqlDbType.Structured);
                    itemParam.TypeName = "dbo.POS_InventoryVoucherItemType";
                    itemParam.Value = tvp;

                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return Json(new
                            {
                                success = Convert.ToInt32(reader["Success"]) == 1,
                                voucherID = Convert.ToInt32(reader["VoucherID"]),
                                voucherNo = Convert.ToInt32(reader["VoucherNo"]),
                                voucherType = Convert.ToString(reader["VoucherType"]),
                                message = Convert.ToString(reader["Message"])
                            });
                        }
                    }
                }

                return Json(new { success = false, message = Msg("No response received from Damage save procedure.", "لم يتم استلام نتيجة حفظ سند التالف.") });
            }
            catch (SqlException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult DeleteDamageVoucher(DamageVoucherCancelRequest request)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." });

            if (request == null || request.VoucherNo <= 0)
                return Json(new { success = false, message = Msg("Voucher No is required.", "رقم السند مطلوب.") });

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(request.FromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError });

            try
            {
                string userName = Convert.ToString(Session["UserName"] ?? User.Identity.Name ?? "POS");

                using (var con = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand("dbo.sp_POS_CancelDamageVoucher", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 120;
                    cmd.Parameters.Add("@VoucherNo", SqlDbType.Int).Value = request.VoucherNo;
                    cmd.Parameters.Add("@FromStoreCode", SqlDbType.NVarChar, 20).Value = effectiveStoreCode;
                    cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 50).Value = userName;
                    cmd.Parameters.Add("@Remarks", SqlDbType.NVarChar, 300).Value = DbValue(request.Remarks);

                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return Json(new
                            {
                                success = Convert.ToInt32(reader["Success"]) == 1,
                                voucherNo = Convert.ToInt32(reader["VoucherNo"]),
                                message = Convert.ToString(reader["Message"])
                            });
                        }
                    }
                }

                return Json(new { success = false, message = Msg("No response received from Damage cancel procedure.", "لم يتم استلام نتيجة إلغاء سند التالف.") });
            }
            catch (SqlException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public JsonResult SearchDamageVouchers(string transNo, string fromStoreCode)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                int voucherNo;
                int.TryParse(transNo, out voucherNo);

                const string sql = @"
SELECT TOP 100
    h.VoucherID,
    h.VoucherNo,
    h.VoucherDate,
    h.FromStoreCode,
    h.FromStoreName,
    ISNULL(h.SupplierCode, '') AS SupplierCode,
    CAST(COALESCE(NULLIF(h.SupplierName, ''),
                  CASE WHEN @IsArabic = 1
                       THEN NULLIF(s.SUPP_NAME, '')
                       ELSE NULLIF(s.SUPP_NAME_ENG, '') END,
                  NULLIF(s.SUPP_NAME_ENG, ''), NULLIF(s.SUPP_NAME, ''), '') AS NVARCHAR(250)) AS SupplierName,
    ISNULL(h.ReferenceNo, '') AS ReferenceNo,
    ISNULL(h.Description, '') AS Description,
    h.NetCost,
    h.NetSale,
    h.Status,
    h.Status AS StatusText
FROM dbo.POS_InventoryVoucherHD h
LEFT JOIN dbo.POS_Suppliers s ON LTRIM(RTRIM(s.SUPP_CODE)) = LTRIM(RTRIM(h.SupplierCode))
WHERE h.VoucherType = 'DAMAGE'
  AND h.FromStoreCode = @FromStoreCode
  AND (@VoucherNo = 0 OR h.VoucherNo = @VoucherNo)
ORDER BY h.VoucherNo DESC;";

                var data = db.Database.SqlQuery<DamageVoucherSearchVm>(
                    sql,
                    new SqlParameter("@FromStoreCode", effectiveStoreCode),
                    new SqlParameter("@VoucherNo", voucherNo),
                    new SqlParameter("@IsArabic", IsArabic() ? 1 : 0)
                ).ToList();

                foreach (DamageVoucherSearchVm row in data)
                    row.StatusText = StatusText(row.Status);

                return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult GetDamageVoucher(int transNo, string fromStoreCode)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                DamageVoucherGetVm voucher = LoadDamageVoucher(transNo, effectiveStoreCode, false);
                if (voucher == null)
                    return Json(new { success = false, message = Msg("Damage voucher not found for selected store.", "لم يتم العثور على سند التالف للمخزن المحدد.") }, JsonRequestBehavior.AllowGet);

                foreach (InventoryVoucherLineRequest line in voucher.Items)
                {
                    line.Balance = GetDamageBalanceDecimal(
                        voucher.FromStoreCode,
                        line.Barcode,
                        line.Uomid,
                        voucher.VoucherNo
                    );
                }

                voucher.StatusText = StatusText(voucher.Status);
                return Json(new { success = true, data = voucher }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public ActionResult PrintDamageVoucher(int transNo, string fromStoreCode)
        {
            if (!HasLoginSession())
                return RedirectToAction("Index", "Home");

            string effectiveStoreCode;
            string effectiveStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveStoreCode, out effectiveStoreName, out storeError))
                return Content("<h3 style='color:red;text-align:center;margin-top:40px;'>" + Server.HtmlEncode(storeError) + "</h3>", "text/html");

            try
            {
                DamageVoucherGetVm voucher = LoadDamageVoucher(transNo, effectiveStoreCode, true);
                if (voucher == null)
                    return Content("<h3 style='color:red;text-align:center;margin-top:40px;'>Damage voucher not found for selected store.</h3>", "text/html");

                voucher.StatusText = StatusText(voucher.Status);
                ViewBag.lang = GetSessionValue();
                return View("DamageVoucherPrint", voucher);
            }
            catch (Exception ex)
            {
                return Content("<h3 style='color:red;text-align:center;margin-top:40px;'>" + Server.HtmlEncode(ex.Message) + "</h3>", "text/html");
            }
        }

        private DamageVoucherGetVm LoadDamageVoucher(int voucherNo, string fromStoreCode, bool includeCompany)
        {
            const string hdSql = @"
SELECT TOP 1
    h.VoucherID,
    h.VoucherNo,
    h.VoucherType,
    h.VoucherDate,
    ISNULL(h.FinancialYear, '') AS FinancialYear,
    h.FromStoreCode,
    h.FromStoreName,
    ISNULL(h.SupplierCode, '') AS SupplierCode,
    CAST(COALESCE(NULLIF(h.SupplierName, ''),
                  CASE WHEN @IsArabic = 1
                       THEN NULLIF(s.SUPP_NAME, '')
                       ELSE NULLIF(s.SUPP_NAME_ENG, '') END,
                  NULLIF(s.SUPP_NAME_ENG, ''), NULLIF(s.SUPP_NAME, ''), '') AS NVARCHAR(250)) AS SupplierName,
    ISNULL(h.ReferenceNo, '') AS ReferenceNo,
    h.ReferenceDate,
    ISNULL(h.Description, '') AS Description,
    ISNULL(h.InvoiceType, 'Credit') AS InvoiceType,
    ISNULL(h.Remarks, '') AS Remarks,
    h.IsChecked,
    h.NetCost,
    h.NetSale,
    h.Status,
    h.Status AS StatusText,
    ISNULL(h.CreatedBy, '') AS CreatedBy,
    h.CreatedDate,
    CAST(CASE WHEN @IncludeCompany = 1 THEN ISNULL(c.CompanyName, '') ELSE '' END AS NVARCHAR(250)) AS CompanyName,
    CAST(CASE WHEN @IncludeCompany = 1 THEN ISNULL(c.CompanyNameArb, '') ELSE '' END AS NVARCHAR(250)) AS CompanyNameArb,
    CAST(CASE WHEN @IncludeCompany = 1 THEN ISNULL(c.BranchNameArb, '') ELSE '' END AS NVARCHAR(250)) AS BranchNameArb,
    CAST(CASE WHEN @IncludeCompany = 1 THEN ISNULL(c.AddressArb1, '') ELSE '' END AS NVARCHAR(500)) AS AddressArb1,
    CAST(CASE WHEN @IncludeCompany = 1 THEN ISNULL(c.Phone, '') ELSE '' END AS NVARCHAR(100)) AS Phone,
    CAST(CASE WHEN @IncludeCompany = 1 THEN ISNULL(c.Whatsapp_no, '') ELSE '' END AS NVARCHAR(100)) AS WhatsappNo,
    CAST(CASE WHEN @IncludeCompany = 1 THEN ISNULL(c.Email, '') ELSE '' END AS NVARCHAR(150)) AS Email
FROM dbo.POS_InventoryVoucherHD h
LEFT JOIN dbo.POS_Suppliers s ON LTRIM(RTRIM(s.SUPP_CODE)) = LTRIM(RTRIM(h.SupplierCode))
OUTER APPLY
(
    SELECT TOP 1
        CompanyName, CompanyNameArb, BranchNameArb, AddressArb1, Phone, Whatsapp_no, Email
    FROM dbo.POS_AppCompany
    WHERE Store_Code = h.FromStoreCode
    ORDER BY PosNo
) c
WHERE h.VoucherType = 'DAMAGE'
  AND h.VoucherNo = @VoucherNo
  AND h.FromStoreCode = @FromStoreCode;";

            DamageVoucherGetVm header = db.Database.SqlQuery<DamageVoucherGetVm>(
                hdSql,
                new SqlParameter("@VoucherNo", voucherNo),
                new SqlParameter("@FromStoreCode", fromStoreCode),
                new SqlParameter("@IsArabic", IsArabic() ? 1 : 0),
                new SqlParameter("@IncludeCompany", includeCompany ? 1 : 0)
            ).FirstOrDefault();

            if (header == null)
                return null;

            //            const string detailSql = @"
            //SELECT
            //    d.SNo,
            //    d.ProductNo,
            //    d.Barcode,
            //    ISNULL(d.ItemName, '') AS ItemName,
            //    d.Uomid,
            //    ISNULL(d.UomName, '') AS UomName,
            //    d.Qty,
            //    d.Packing,
            //    d.UnitCost,
            //    d.UnitPrice,
            //    CAST(COALESCE(NULLIF(LTRIM(RTRIM(d.SupplierCode)), ''),
            //                  NULLIF(LTRIM(RTRIM(i.SUPP_CODE)), ''), '') AS NVARCHAR(20)) AS SupplierCode,
            //    CAST(COALESCE(
            //            CASE WHEN @IsArabic = 1 THEN NULLIF(s.SUPP_NAME, '') ELSE NULLIF(s.SUPP_NAME_ENG, '') END,
            //            NULLIF(s.SUPP_NAME_ENG, ''),
            //            NULLIF(s.SUPP_NAME, ''),
            //            NULLIF(d.SupplierName, ''),
            //            NULLIF(i.SUPP_NAME_ENG, ''),
            //            NULLIF(i.SUPP_NAME, ''),
            //            '') AS NVARCHAR(250)) AS SupplierName,
            //    ISNULL(d.LineRemarks, '') AS LineRemarks,
            //    CAST(0 AS DECIMAL(18,3)) AS Balance
            //FROM dbo.POS_InventoryVoucherDTL d
            //LEFT JOIN dbo.POS_ITEM i
            //    ON LTRIM(RTRIM(i.Product_No)) = LTRIM(RTRIM(d.ProductNo))
            //LEFT JOIN dbo.POS_Suppliers s
            //    ON LTRIM(RTRIM(s.SUPP_CODE)) =
            //       COALESCE(NULLIF(LTRIM(RTRIM(d.SupplierCode)), ''),
            //                NULLIF(LTRIM(RTRIM(i.SUPP_CODE)), ''))
            //WHERE d.VoucherID = @VoucherID
            //ORDER BY d.SNo;";



            const string detailSql = @"
SELECT
    d.SNo,
    d.ProductNo,
    d.Barcode,
    ISNULL(d.ItemName, '') AS ItemName,
    d.Uomid,
    ISNULL(d.UomName, '') AS UomName,
    d.Qty,
    d.Packing,
    d.UnitCost,
    d.UnitPrice,

    CAST
    (
        COALESCE
        (
            NULLIF(LTRIM(RTRIM(d.SupplierCode)), ''),
            NULLIF(LTRIM(RTRIM(@HeaderSupplierCode)), ''),
            ''
        )
        AS NVARCHAR(20)
    ) AS SupplierCode,

    CAST
    (
        COALESCE
        (
            NULLIF(LTRIM(RTRIM(d.SupplierName)), ''),

            CASE
                WHEN @IsArabic = 1
                    THEN NULLIF(LTRIM(RTRIM(s.SUPP_NAME)), '')
                ELSE NULLIF(LTRIM(RTRIM(s.SUPP_NAME_ENG)), '')
            END,

            NULLIF(LTRIM(RTRIM(s.SUPP_NAME_ENG)), ''),
            NULLIF(LTRIM(RTRIM(s.SUPP_NAME)), ''),
            NULLIF(LTRIM(RTRIM(@HeaderSupplierName)), ''),
            ''
        )
        AS NVARCHAR(250)
    ) AS SupplierName,

    ISNULL(d.LineRemarks, '') AS LineRemarks,
    CAST(0 AS DECIMAL(18,3)) AS Balance

FROM dbo.POS_InventoryVoucherDTL d

LEFT JOIN dbo.POS_Suppliers s
    ON LTRIM(RTRIM(s.SUPP_CODE)) =
       COALESCE
       (
           NULLIF(LTRIM(RTRIM(d.SupplierCode)), ''),
           NULLIF(LTRIM(RTRIM(@HeaderSupplierCode)), '')
       )

WHERE d.VoucherID = @VoucherID
ORDER BY d.SNo;";

            header.Items = db.Database.SqlQuery<InventoryVoucherLineRequest>(
                detailSql,
                new SqlParameter("@VoucherID", header.VoucherID),
                 new SqlParameter("@HeaderSupplierCode", header.SupplierCode ?? string.Empty),
                  new SqlParameter("@HeaderSupplierName", header.SupplierName ?? string.Empty),
                new SqlParameter("@IsArabic", IsArabic() ? 1 : 0)
            ).ToList();

            // Old mismatched vouchers: if all detail rows have one supplier,
            // use that supplier in header and every grid row.
            List<string> detailSupplierCodes = header.Items
                .Select(x => (x.SupplierCode ?? string.Empty).Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (detailSupplierCodes.Count == 1)
            {
                DamageSupplierSearchVm detailSupplier = GetDamageSupplierByCode(detailSupplierCodes[0]);
                header.SupplierCode = detailSupplier != null ? detailSupplier.SupplierCode : detailSupplierCodes[0];
                header.SupplierName = detailSupplier != null
                    ? detailSupplier.SupplierName
                    : (header.Items
                        .Select(x => (x.SupplierName ?? string.Empty).Trim())
                        .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? string.Empty);

                foreach (InventoryVoucherLineRequest line in header.Items)
                {
                    line.SupplierCode = header.SupplierCode;
                    line.SupplierName = header.SupplierName;
                }
            }
            else if (detailSupplierCodes.Count == 0 && !string.IsNullOrWhiteSpace(header.SupplierCode))
            {
                DamageSupplierSearchVm headerSupplier = GetDamageSupplierByCode(header.SupplierCode);
                if (headerSupplier != null)
                {
                    header.SupplierCode = headerSupplier.SupplierCode;
                    header.SupplierName = headerSupplier.SupplierName;
                }

                foreach (InventoryVoucherLineRequest line in header.Items)
                {
                    line.SupplierCode = header.SupplierCode;
                    line.SupplierName = header.SupplierName;
                }
            }

            return header;
        }

        private string ValidateDamageRequest(DamageVoucherSaveRequest request, out DateTime voucherDate, out DateTime? referenceDate)
        {
            voucherDate = DateTime.MinValue;
            referenceDate = null;

            request.TransType = NormalizeTransType(request.TransType);
            request.FromStoreCode = (request.FromStoreCode ?? string.Empty).Trim();
            request.SupplierCode = (request.SupplierCode ?? string.Empty).Trim();
            request.SupplierName = (request.SupplierName ?? string.Empty).Trim();
            request.ReferenceNo = (request.ReferenceNo ?? string.Empty).Trim();
            request.Description = (request.Description ?? string.Empty).Trim();
            request.InvoiceType = (request.InvoiceType ?? "Credit").Trim();
            request.Remarks = (request.Remarks ?? string.Empty).Trim();

            if (request.TransType == "EDIT" && (!request.VoucherNo.HasValue || request.VoucherNo.Value <= 0))
                return Msg("Voucher No is required for edit.", "رقم السند مطلوب للتعديل.");

            if (string.IsNullOrWhiteSpace(request.FromStoreCode))
                return Msg("Store is required.", "المخزن مطلوب.");

            if (!TryParseVoucherDate(request.VoucherDate, out voucherDate))
                return Msg("Invalid Transaction Date.", "تاريخ الحركة غير صحيح.");

            if (voucherDate.Date > DateTime.Today)
                return Msg("Future transaction date is not allowed.", "لا يسمح بتاريخ حركة مستقبلي.");

            if (!string.IsNullOrWhiteSpace(request.ReferenceDate))
            {
                DateTime parsedReferenceDate;
                if (!TryParseVoucherDate(request.ReferenceDate, out parsedReferenceDate))
                    return Msg("Invalid Reference Date.", "تاريخ المرجع غير صحيح.");

                if (parsedReferenceDate.Date > DateTime.Today)
                    return Msg("Future reference date is not allowed.", "لا يسمح بتاريخ مرجع مستقبلي.");

                referenceDate = parsedReferenceDate.Date;
            }

            if (string.IsNullOrWhiteSpace(request.Description))
                return Msg("Description is required.", "الوصف مطلوب.");

            if (!request.InvoiceType.Equals("Cash", StringComparison.OrdinalIgnoreCase)
                && !request.InvoiceType.Equals("Credit", StringComparison.OrdinalIgnoreCase))
                return Msg("Invoice Type must be Cash or Credit.", "نوع الفاتورة يجب أن يكون نقدي أو آجل.");

            request.InvoiceType = request.InvoiceType.Equals("Cash", StringComparison.OrdinalIgnoreCase) ? "Cash" : "Credit";

            if (!request.IsChecked)
                return Msg("Please tick Checked before saving.", "يرجى وضع علامة تم الفحص قبل الحفظ.");

            if (request.Items == null)
                return Msg("No item found in voucher.", "لا توجد أصناف في السند.");

            List<InventoryVoucherLineRequest> validLines = request.Items
                .Where(x => x != null &&
                            (!string.IsNullOrWhiteSpace(x.ProductNo)
                             || !string.IsNullOrWhiteSpace(x.Barcode)
                             || x.Qty > 0))
                .ToList();

            if (validLines.Count == 0)
                return Msg("No item found in voucher.", "لا توجد أصناف في السند.");

            var duplicateKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var duplicateStockKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int rowNo = 0;

            foreach (InventoryVoucherLineRequest line in validLines)
            {
                rowNo++;
                line.ProductNo = (line.ProductNo ?? string.Empty).Trim();
                line.Barcode = (line.Barcode ?? string.Empty).Trim();
                line.ItemName = (line.ItemName ?? string.Empty).Trim();
                line.UomName = (line.UomName ?? string.Empty).Trim();
                line.SupplierCode = (line.SupplierCode ?? string.Empty).Trim();
                line.SupplierName = (line.SupplierName ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(line.ProductNo))
                    return Msg("Product No is required in row ", "رقم الصنف مطلوب في الصف ") + rowNo + ".";

                if (string.IsNullOrWhiteSpace(line.Barcode))
                    return Msg("Barcode is required for item ", "الباركود مطلوب للصنف ") + line.ProductNo + ".";

                if (line.Uomid <= 0 || string.IsNullOrWhiteSpace(line.UomName))
                    return Msg("UOM is required for item ", "الوحدة مطلوبة للصنف ") + line.ProductNo + ".";

                if (line.Qty <= 0)
                    return Msg("Qty must be greater than zero for item ", "يجب أن تكون الكمية أكبر من صفر للصنف ") + line.ProductNo + ".";

                string key = line.ProductNo + "|" + line.Barcode + "|" + line.Uomid;
                if (!duplicateKeys.Add(key))
                    return Msg("Duplicate Product/Barcode/UOM is not allowed: ", "لا يسمح بتكرار الصنف/الباركود/الوحدة: ") + line.ProductNo + ".";

                string stockKey = line.Barcode + "|" + line.Uomid;
                if (!duplicateStockKeys.Add(stockKey))
                    return Msg("Duplicate Barcode/UOM stock line is not allowed: ", "لا يسمح بتكرار الباركود/الوحدة في حركة المخزون: ") + line.Barcode + ".";

                decimal availableQty = GetDamageBalanceDecimal(
                    request.FromStoreCode,
                    line.Barcode,
                    line.Uomid,
                    request.TransType == "EDIT" ? request.VoucherNo : null
                );

                if (line.Qty > availableQty)
                {
                    return Msg("Qty cannot be greater than store balance for item ", "لا يمكن أن تكون الكمية أكبر من رصيد المخزن للصنف ")
                           + line.ProductNo + ". "
                           + Msg("Balance: ", "الرصيد: ") + availableQty.ToString("0.000");
                }
            }

            List<string> lineSupplierCodes = validLines
                .Select(x => (x.SupplierCode ?? string.Empty).Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (lineSupplierCodes.Count > 1)
                return Msg("All items in one Damage Voucher must belong to the same supplier.",
                           "يجب أن تنتمي جميع أصناف سند التالف إلى نفس المورد.");

            string itemSupplierCode = lineSupplierCodes.Count == 1
                ? lineSupplierCodes[0]
                : string.Empty;

            if (!string.IsNullOrWhiteSpace(request.SupplierCode)
                && !string.IsNullOrWhiteSpace(itemSupplierCode)
                && !request.SupplierCode.Equals(itemSupplierCode, StringComparison.OrdinalIgnoreCase))
            {
                return Msg("Header Supplier does not match the selected item supplier.",
                           "مورد رأس السند لا يطابق مورد الصنف المحدد.");
            }

            string finalSupplierCode = !string.IsNullOrWhiteSpace(itemSupplierCode)
                ? itemSupplierCode
                : request.SupplierCode;

            if (!string.IsNullOrWhiteSpace(finalSupplierCode))
            {
                DamageSupplierSearchVm supplier = GetDamageSupplierByCode(finalSupplierCode);
                if (supplier == null)
                    return Msg("Invalid Supplier Code.", "كود المورد غير صحيح.");

                request.SupplierCode = supplier.SupplierCode;
                request.SupplierName = supplier.SupplierName;

                foreach (InventoryVoucherLineRequest line in validLines)
                {
                    line.SupplierCode = supplier.SupplierCode;
                    line.SupplierName = supplier.SupplierName;
                }
            }
            else
            {
                request.SupplierCode = string.Empty;
                request.SupplierName = string.Empty;

                foreach (InventoryVoucherLineRequest line in validLines)
                {
                    line.SupplierCode = string.Empty;
                    line.SupplierName = string.Empty;
                }
            }

            request.Items = validLines;
            return string.Empty;
        }

        private DamageSupplierSearchVm GetDamageSupplierByCode(string supplierCode)
        {
            supplierCode = (supplierCode ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(supplierCode))
                return null;

            const string sql = @"
SELECT TOP 1
    CAST(ISNULL(SUPP_CODE, '') AS NVARCHAR(20)) AS SupplierCode,
    CAST(CASE WHEN @IsArabic = 1
              THEN COALESCE(NULLIF(SUPP_NAME, ''), NULLIF(SUPP_NAME_ENG, ''), SUPP_CODE)
              ELSE COALESCE(NULLIF(SUPP_NAME_ENG, ''), NULLIF(SUPP_NAME, ''), SUPP_CODE)
         END AS NVARCHAR(250)) AS SupplierName,
    CAST(ISNULL(SUPP_NAME_ENG, '') AS NVARCHAR(250)) AS SupplierNameEng,
    CAST(ISNULL(SUPP_NAME, '') AS NVARCHAR(250)) AS SupplierNameArb,
    CAST(ISNULL(Phone, '') AS NVARCHAR(50)) AS Phone
FROM dbo.POS_Suppliers
WHERE LTRIM(RTRIM(ISNULL(SUPP_CODE, ''))) = @SupplierCode;";

            return db.Database.SqlQuery<DamageSupplierSearchVm>(
                sql,
                new SqlParameter("@SupplierCode", supplierCode),
                new SqlParameter("@IsArabic", IsArabic() ? 1 : 0)
            ).FirstOrDefault();
        }

        private List<InventoryItemSearchVm> GetDamageItemSearchData(
            string fromStoreCode,
            string term,
            string supplierCode,
            decimal? cost,
            decimal? sale,
            int? editVoucherNo,
            bool exactCode,
            string exactProductNo)
        {
            const string sql = @"
;WITH PackingRows AS
(
    SELECT
        p.*,
        ROW_NUMBER() OVER
        (
            PARTITION BY LTRIM(RTRIM(p.Product_No)), LTRIM(RTRIM(p.BarCode)), p.UnitID
            ORDER BY p.Id DESC
        ) AS rn
    FROM dbo.POS_ItemPacking p
)
SELECT TOP 150
    CAST(i.Product_No AS NVARCHAR(20)) AS ProductNo,
    CAST(p.BarCode AS NVARCHAR(20)) AS Barcode,
    CAST(CASE WHEN @IsArabic = 1
              THEN COALESCE(NULLIF(i.Product_NameArb, ''), NULLIF(i.Product_NameEng, ''), i.Product_No)
              ELSE COALESCE(NULLIF(i.Product_NameEng, ''), NULLIF(i.Product_NameArb, ''), i.Product_No)
         END AS NVARCHAR(250)) AS ItemName,
    CAST(ISNULL(i.Product_NameEng, '') AS NVARCHAR(250)) AS ItemNameEng,
    CAST(ISNULL(i.Product_NameArb, '') AS NVARCHAR(250)) AS ItemNameArb,
    p.UnitID AS Uomid,
    CAST(CASE WHEN @IsArabic = 1
              THEN COALESCE(NULLIF(u.UOM_AR, ''), NULLIF(u.UOM, ''), CONVERT(NVARCHAR(20), p.UnitID))
              ELSE COALESCE(NULLIF(u.UOM, ''), NULLIF(u.UOM_AR, ''), CONVERT(NVARCHAR(20), p.UnitID))
         END AS NVARCHAR(100)) AS UomName,
    CAST(ISNULL(u.UOM, '') AS NVARCHAR(100)) AS UomNameEng,
    CAST(ISNULL(u.UOM_AR, '') AS NVARCHAR(100)) AS UomNameArb,
    CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Packing), 0), 1) AS DECIMAL(18,3)) AS Packing,
    CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.CostLast), 0),
                  NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Cost), 0),
                  TRY_CONVERT(DECIMAL(18,3), i.Product_CostPrice), 0) AS DECIMAL(18,3)) AS UnitCost,
    CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.SaleLast), 0),
                  NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Price), 0),
                  TRY_CONVERT(DECIMAL(18,3), i.Product_SalePrice), 0) AS DECIMAL(18,3)) AS UnitPrice,
    CAST(ISNULL(i.SUPP_CODE, '') AS NVARCHAR(20)) AS SupplierCode,
    CAST(CASE WHEN @IsArabic = 1
              THEN COALESCE(NULLIF(sup.SUPP_NAME, ''), NULLIF(sup.SUPP_NAME_ENG, ''),
                            NULLIF(i.SUPP_NAME, ''), NULLIF(i.SUPP_NAME_ENG, ''), '')
              ELSE COALESCE(NULLIF(sup.SUPP_NAME_ENG, ''), NULLIF(sup.SUPP_NAME, ''),
                            NULLIF(i.SUPP_NAME_ENG, ''), NULLIF(i.SUPP_NAME, ''), '')
         END AS NVARCHAR(250)) AS SupplierName,
    CAST(ISNULL(stock.CurrentQty, 0) + ISNULL(oldLine.OldQty, 0) AS DECIMAL(18,3)) AS Balance
FROM dbo.POS_ITEM i
INNER JOIN PackingRows p
    ON LTRIM(RTRIM(p.Product_No)) = LTRIM(RTRIM(i.Product_No))
   AND p.rn = 1
INNER JOIN dbo.POS_UOM u
    ON u.UOM_ID = p.UnitID
LEFT JOIN dbo.POS_Suppliers sup
    ON LTRIM(RTRIM(sup.SUPP_CODE)) = LTRIM(RTRIM(i.SUPP_CODE))
OUTER APPLY
(
    SELECT SUM(TRY_CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))) AS CurrentQty
    FROM dbo.vw_InventoryAvailableByUom s
    WHERE s.Store_Code = @FromStoreCode
      AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(p.BarCode))
      AND s.uomid = p.UnitID
) stock
OUTER APPLY
(
    SELECT SUM(d.Qty) AS OldQty
    FROM dbo.POS_InventoryVoucherHD h
    INNER JOIN dbo.POS_InventoryVoucherDTL d ON d.VoucherID = h.VoucherID
    WHERE @EditVoucherNo > 0
      AND h.VoucherType = 'DAMAGE'
      AND h.VoucherNo = @EditVoucherNo
      AND h.FromStoreCode = @FromStoreCode
      AND h.Status = 'POSTED'
      AND LTRIM(RTRIM(d.Barcode)) = LTRIM(RTRIM(p.BarCode))
      AND d.Uomid = p.UnitID
) oldLine
WHERE
      (@ExactProductNo = '' OR LTRIM(RTRIM(i.Product_No)) = @ExactProductNo)
  AND
      (
          @ExactCode = 0
          OR LTRIM(RTRIM(i.Product_No)) = @Term
          OR LTRIM(RTRIM(i.BarCode)) = @Term
          OR LTRIM(RTRIM(p.BarCode)) = @Term
      )
  AND
      (
          @ExactCode = 1
          OR @Term = ''
          OR i.Product_No LIKE '%' + @Term + '%'
          OR i.BarCode LIKE '%' + @Term + '%'
          OR p.BarCode LIKE '%' + @Term + '%'
          OR i.Product_NameEng LIKE '%' + @Term + '%'
          OR i.Product_NameArb LIKE '%' + @Term + '%'
      )
  AND (@SupplierCode = '' OR LTRIM(RTRIM(ISNULL(i.SUPP_CODE, ''))) = @SupplierCode)
  AND
      (
          @Cost IS NULL
          OR CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.CostLast), 0),
                           NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Cost), 0),
                           TRY_CONVERT(DECIMAL(18,3), i.Product_CostPrice), 0) AS DECIMAL(18,3)) = @Cost
      )
  AND
      (
          @Sale IS NULL
          OR CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.SaleLast), 0),
                           NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Price), 0),
                           TRY_CONVERT(DECIMAL(18,3), i.Product_SalePrice), 0) AS DECIMAL(18,3)) = @Sale
      )
  AND (ISNULL(stock.CurrentQty, 0) + ISNULL(oldLine.OldQty, 0)) > 0
ORDER BY ItemName, Packing, p.UnitID, Barcode;";
            //FROM dbo.POS_Stock s

            return db.Database.SqlQuery<InventoryItemSearchVm>(
                sql,
                new SqlParameter("@FromStoreCode", fromStoreCode),
                new SqlParameter("@Term", term ?? string.Empty),
                new SqlParameter("@SupplierCode", supplierCode ?? string.Empty),
                new SqlParameter("@Cost", (object)cost ?? DBNull.Value),
                new SqlParameter("@Sale", (object)sale ?? DBNull.Value),
                new SqlParameter("@EditVoucherNo", editVoucherNo.GetValueOrDefault()),
                new SqlParameter("@ExactCode", exactCode ? 1 : 0),
                new SqlParameter("@ExactProductNo", exactProductNo ?? string.Empty),
                new SqlParameter("@IsArabic", IsArabic() ? 1 : 0)
            ).ToList();
        }

        private decimal GetDamageBalanceDecimal(string storeCode, string barcode, int uomid, int? editVoucherNo)
        {
            if (string.IsNullOrWhiteSpace(storeCode) || string.IsNullOrWhiteSpace(barcode) || uomid <= 0)
                return 0m;

            const string sql = @"
SELECT CAST
(
    ISNULL
    (
        (
            SELECT SUM(TRY_CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
            FROM dbo.vw_InventoryAvailableByUom s
            WHERE s.Store_Code = @StoreCode
              AND LTRIM(RTRIM(s.ItemCode)) = @Barcode
              AND s.uomid = @Uomid
        ), 0
    )
    +
    ISNULL
    (
        (
            SELECT SUM(d.Qty)
            FROM dbo.POS_InventoryVoucherHD h
            INNER JOIN dbo.POS_InventoryVoucherDTL d ON d.VoucherID = h.VoucherID
            WHERE @EditVoucherNo > 0
              AND h.VoucherType = 'DAMAGE'
              AND h.VoucherNo = @EditVoucherNo
              AND h.FromStoreCode = @StoreCode
              AND h.Status = 'POSTED'
              AND LTRIM(RTRIM(d.Barcode)) = @Barcode
              AND d.Uomid = @Uomid
        ), 0
    )
AS DECIMAL(18,3));";
            //FROM dbo.POS_Stock s

            return db.Database.SqlQuery<decimal>(
                sql,
                new SqlParameter("@StoreCode", storeCode.Trim()),
                new SqlParameter("@Barcode", barcode.Trim()),
                new SqlParameter("@Uomid", uomid),
                new SqlParameter("@EditVoucherNo", editVoucherNo.GetValueOrDefault())
            ).FirstOrDefault();
        }

        private void SafeRollback(SqlTransaction transaction)
        {
            if (transaction == null)
                return;

            try
            {
                transaction.Rollback();
            }
            catch
            {
                // The stored procedure may already have rolled back the transaction.
            }
        }
    }
}
