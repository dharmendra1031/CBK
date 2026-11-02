using POS.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Web.Mvc;

namespace POS.Controllers
{
    public partial class InventoryModuleController : Controller
    {
        private POSDBMEntities db;
        private readonly string connectionString;

        public InventoryModuleController()
        {
            db = new POSDBMEntities();
            connectionString = ConfigurationManager.ConnectionStrings["POSReportDB"].ConnectionString;
        }

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            ApplyLanguage(GetSessionValue());
            base.OnActionExecuting(filterContext);
        }
        private bool IsArabicLanguage(string value)
        {
            value = (value ?? "en").Trim().ToLowerInvariant();

            return value == "arb"
                || value == "ar"
                || value.StartsWith("ar-");
        }

        [HttpPost]
        public JsonResult setSession(string sessionvalue)
        {
            ApplyLanguage(sessionvalue);
            return Json(true);
        }

        public string GetSessionValue()
        {
            string value = Convert.ToString(Session["lang"] ?? "en");
            return IsArabicLanguage(value) ? "arb" : "en";
        }

        private string NormalizeLang(string value)
        {
            

            return IsArabicLanguage(value) ? "arb" : "en";
           
        }

        private void ApplyLanguage(string selectedLang)
        {
           

            bool isArabic = IsArabicLanguage(selectedLang);
            Session["lang"] = isArabic ? "arb" : "en";
            ViewBag.lang = isArabic ? "ar" : "en";
            ViewBag.Language = isArabic ? "ar" : "en";

            CultureInfo culture = new CultureInfo(
                  isArabic ? "ar" : "en"
              );

            Thread.CurrentThread.CurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
        }

        private bool IsArabic()
        {
            return IsArabicLanguage(
        Convert.ToString(Session["lang"] ?? "en")
    );
           // return GetSessionValue() == "arb";
        }

        private string Msg(string english, string arabic)
        {
            return IsArabic() ? arabic : english;
        }

        private bool IsAdminUser()
        {
            string userType = Convert.ToString(Session["usertype"] ?? string.Empty).Trim();

            return User.IsInRole("Admin")
                || User.IsInRole("SuperAdmin")
                || userType.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                || userType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
        }

        private bool HasLoginSession()
        {
            return Session["UserName"] != null;
        }

        public ActionResult Index()
        {
            return RedirectToAction("TransferVoucher");
        }

        public ActionResult TransferVoucher()
        {
            if (!HasLoginSession())
                return RedirectToAction("Index", "Home");

            bool isAdmin = IsAdminUser();
            string sessionStoreCode = Convert.ToString(Session["StoreCode"] ?? string.Empty).Trim();
            string sessionStoreName = Convert.ToString(Session["StoreName"] ?? string.Empty).Trim();

            if (!isAdmin && !string.IsNullOrWhiteSpace(sessionStoreCode))
            {
                string resolvedStoreName;
                if (TryGetStore(sessionStoreCode, out resolvedStoreName))
                {
                    sessionStoreName = resolvedStoreName;
                    Session["StoreName"] = resolvedStoreName;
                }
            }

            ViewBag.IsAdmin = isAdmin;
            ViewBag.StoreCode = isAdmin ? string.Empty : sessionStoreCode;
            ViewBag.StoreName = isAdmin ? string.Empty : sessionStoreName;
            ViewBag.FinancialYear = GetFinancialYear();
            //ViewBag.Today = DateTime.Now.ToString("dd-MM-yyyy");
            ViewBag.Today = DateTime.Now.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);


            return View();
        }

        public ActionResult DamageVoucher()
        {
            if (!HasLoginSession())
                return RedirectToAction("Index", "Home");

            bool isAdmin = IsAdminUser();
            string sessionStoreCode = Convert.ToString(Session["StoreCode"] ?? string.Empty).Trim();
            string sessionStoreName = Convert.ToString(Session["StoreName"] ?? string.Empty).Trim();

            if (!isAdmin && !string.IsNullOrWhiteSpace(sessionStoreCode))
            {
                string resolvedStoreName;
                if (TryGetStore(sessionStoreCode, out resolvedStoreName))
                {
                    sessionStoreName = resolvedStoreName;
                    Session["StoreName"] = resolvedStoreName;
                }
            }

            ViewBag.VoucherType = "DAMAGE";
            ViewBag.IsAdmin = isAdmin;
            ViewBag.StoreCode = isAdmin ? string.Empty : sessionStoreCode;
            ViewBag.StoreName = isAdmin ? string.Empty : sessionStoreName;
            ViewBag.FinancialYear = GetFinancialYear();
            ViewBag.Today = DateTime.Now.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);

            return View();
        }

        public ActionResult SupplierReturnVoucher()
        {
            ViewBag.VoucherType = "SUPPLIER_RETURN";
            return View();
        }

        public ActionResult FreeVoucher()
        {
            ViewBag.VoucherType = "FREE_ISSUE";
            return View();
        }

        [HttpGet]
        public JsonResult GetNextTransferNo(string fromStoreCode)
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
                const string sql = @"
SELECT ISNULL(MAX(VoucherNo), 0) + 1
FROM dbo.POS_InventoryVoucherHD
WHERE VoucherType = 'TRANSFER'
  AND FromStoreCode = @FromStoreCode;";

                int nextNo = db.Database.SqlQuery<int>(
                    sql,
                    new SqlParameter("@FromStoreCode", effectiveStoreCode)
                ).FirstOrDefault();

                return Json(new
                {
                    success = true,
                    voucherNo = nextNo <= 0 ? 1 : nextNo,
                    fromStoreCode = effectiveStoreCode,
                    fromStoreName = effectiveStoreName
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }


        [HttpGet]
        public JsonResult SearchStores(string code, string name)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            try
            {
                code = (code ?? string.Empty).Trim();
                name = (name ?? string.Empty).Trim();

                const string sql = @"
SELECT TOP 100
    CAST(Store_Code AS NVARCHAR(20)) AS StoreCode,
    CAST(ISNULL(Store_Name, '') AS NVARCHAR(150)) AS StoreName
FROM dbo.POS_Stores_definition
WHERE (@Code = '' OR CAST(Store_Code AS NVARCHAR(20)) LIKE '%' + @Code + '%')
  AND (@Name = '' OR ISNULL(Store_Name, '') LIKE '%' + @Name + '%')
ORDER BY TRY_CONVERT(INT, Store_Code), Store_Code;";

                var data = db.Database.SqlQuery<InventoryStoreSearchVm>(
                    sql,
                    new SqlParameter("@Code", code),
                    new SqlParameter("@Name", name)
                ).ToList();

                return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult ResolveItem(string code, string fromStoreCode, int? editVoucherNo)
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
                var data = GetItemSearchData(
                    effectiveStoreCode,
                    code,
                    string.Empty,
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
        public JsonResult SearchItems(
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
                var data = GetItemSearchData(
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
        public JsonResult SearchItemUoms(string productNo, string fromStoreCode, int? editVoucherNo)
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
                var data = GetItemSearchData(
                    effectiveStoreCode,
                    string.Empty,
                    string.Empty,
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

        private List<InventoryItemSearchVm> GetItemSearchData(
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
              THEN COALESCE(NULLIF(i.SUPP_NAME, ''), NULLIF(i.SUPP_NAME_ENG, ''), '')
              ELSE COALESCE(NULLIF(i.SUPP_NAME_ENG, ''), NULLIF(i.SUPP_NAME, ''), '')
         END AS NVARCHAR(250)) AS SupplierName,
    CAST(ISNULL(stock.CurrentQty, 0) + ISNULL(oldLine.OldQty, 0) AS DECIMAL(18,3)) AS Balance
FROM dbo.POS_ITEM i
INNER JOIN PackingRows p
    ON LTRIM(RTRIM(p.Product_No)) = LTRIM(RTRIM(i.Product_No))
   AND p.rn = 1
INNER JOIN dbo.POS_UOM u
    ON u.UOM_ID = p.UnitID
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
      AND h.VoucherType = 'TRANSFER'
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
  AND (@SupplierCode = '' OR ISNULL(i.SUPP_CODE, '') LIKE '%' + @SupplierCode + '%')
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

        [HttpGet]
        public JsonResult GetStoreBalance(string storeCode, string barcode, int uomid, int? editVoucherNo)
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
                decimal qty = GetBalanceDecimal(effectiveStoreCode, barcode, uomid, editVoucherNo);
                return Json(new { success = true, qty = qty }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult SaveTransferVoucher(InventoryVoucherSaveRequest request)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." });

            if (request == null)
                return Json(new { success = false, message = Msg("Invalid request.", "طلب غير صحيح.") });

            request.VoucherType = "TRANSFER";

            string effectiveFromStoreCode;
            string effectiveFromStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(request.FromStoreCode, out effectiveFromStoreCode, out effectiveFromStoreName, out storeError))
                return Json(new { success = false, message = storeError });

            request.FromStoreCode = effectiveFromStoreCode;

            string toStoreName;
            if (!TryGetStore(request.ToStoreCode, out toStoreName))
                return Json(new { success = false, message = Msg("Invalid To Store Code.", "كود مخزن التحويل إليه غير صحيح.") });

            string validationMessage = ValidateTransferRequest(request);
            if (!string.IsNullOrWhiteSpace(validationMessage))
                return Json(new { success = false, message = validationMessage });

            DateTime voucherDate;
            if (!TryParseVoucherDate(request.VoucherDate, out voucherDate))
                return Json(new { success = false, message = Msg("Invalid Transaction Date.", "تاريخ التحويل غير صحيح.") });

            if (voucherDate.Date > DateTime.Today)
                return Json(new { success = false, message = Msg("Future date is not allowed.", "لا يسمح بتاريخ مستقبلي.") });

            try
            {
                DataTable tvp = BuildInventoryItemDataTable(request.Items);
                string userName = Convert.ToString(Session["UserName"] ?? User.Identity.Name ?? "POS");
                string transType = NormalizeTransType(request.TransType);

                using (var con = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand("dbo.sp_POS_SaveTransferVoucherStoreWise", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@TransType", SqlDbType.NVarChar, 10).Value = transType;
                    cmd.Parameters.Add("@VoucherNo", SqlDbType.Int).Value =
                        transType == "EDIT" && request.VoucherNo.HasValue
                            ? (object)request.VoucherNo.Value
                            : DBNull.Value;
                    cmd.Parameters.Add("@VoucherDate", SqlDbType.DateTime).Value = voucherDate;
                    cmd.Parameters.Add("@FinancialYear", SqlDbType.NVarChar, 20).Value =
                        string.IsNullOrWhiteSpace(request.FinancialYear)
                            ? (object)DBNull.Value
                            : request.FinancialYear.Trim();
                    cmd.Parameters.Add("@FromStoreCode", SqlDbType.NVarChar, 20).Value = request.FromStoreCode;
                    cmd.Parameters.Add("@ToStoreCode", SqlDbType.NVarChar, 20).Value = request.ToStoreCode.Trim();
                    cmd.Parameters.Add("@Remarks", SqlDbType.NVarChar, 300).Value =
                        string.IsNullOrWhiteSpace(request.Remarks)
                            ? (object)DBNull.Value
                            : request.Remarks.Trim();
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
                                fromStoreCode = effectiveFromStoreCode,
                                message = Convert.ToString(reader["Message"])
                            });
                        }
                    }
                }

                return Json(new { success = false, message = Msg("No response received from save procedure.", "لم يتم استلام نتيجة الحفظ.") });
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
        public JsonResult DeleteTransferVoucher(InventoryVoucherCancelRequest request)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." });

            if (request == null || request.VoucherNo <= 0)
                return Json(new { success = false, message = Msg("Voucher No is required.", "رقم السند مطلوب.") });

            string effectiveFromStoreCode;
            string effectiveFromStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(request.FromStoreCode, out effectiveFromStoreCode, out effectiveFromStoreName, out storeError))
                return Json(new { success = false, message = storeError });

            string toStoreName;
            if (!TryGetStore(request.ToStoreCode, out toStoreName))
                return Json(new { success = false, message = Msg("Invalid To Store Code.", "كود مخزن التحويل إليه غير صحيح.") });

            try
            {
                string userName = Convert.ToString(Session["UserName"] ?? User.Identity.Name ?? "POS");

                using (var con = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand("dbo.sp_POS_CancelTransferVoucherStoreWise", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@VoucherNo", SqlDbType.Int).Value = request.VoucherNo;
                    cmd.Parameters.Add("@FromStoreCode", SqlDbType.NVarChar, 20).Value = effectiveFromStoreCode;
                    cmd.Parameters.Add("@ToStoreCode", SqlDbType.NVarChar, 20).Value = request.ToStoreCode.Trim();
                    cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 50).Value = userName;
                    cmd.Parameters.Add("@Remarks", SqlDbType.NVarChar, 300).Value =
                        string.IsNullOrWhiteSpace(request.Remarks)
                            ? (object)DBNull.Value
                            : request.Remarks.Trim();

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

                return Json(new { success = false, message = Msg("No response received from cancel procedure.", "لم يتم استلام نتيجة الإلغاء.") });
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
        public JsonResult SearchTransfers(string transNo, string fromStoreCode)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string effectiveFromStoreCode;
            string effectiveFromStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveFromStoreCode, out effectiveFromStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                int voucherNo;
                int.TryParse(transNo, out voucherNo);

                const string sql = @"
SELECT TOP 100
    VoucherID,
    VoucherNo,
    VoucherDate,
    FromStoreCode,
    FromStoreName,
    ISNULL(ToStoreCode, '') AS ToStoreCode,
    ISNULL(ToStoreName, '') AS ToStoreName,
    NetCost,
    NetSale,
    Status,
    Status AS StatusText
FROM dbo.POS_InventoryVoucherHD
WHERE VoucherType = 'TRANSFER'
  AND FromStoreCode = @FromStoreCode
  AND (@VoucherNo = 0 OR VoucherNo = @VoucherNo)
ORDER BY VoucherNo DESC;";

                var data = db.Database.SqlQuery<InventoryVoucherSearchVm>(
                    sql,
                    new SqlParameter("@FromStoreCode", effectiveFromStoreCode),
                    new SqlParameter("@VoucherNo", voucherNo)
                ).ToList();

                foreach (InventoryVoucherSearchVm row in data)
                    row.StatusText = StatusText(row.Status);

                return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult GetTransferVoucher(int transNo, string fromStoreCode)
        {
            if (!HasLoginSession())
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string effectiveFromStoreCode;
            string effectiveFromStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveFromStoreCode, out effectiveFromStoreName, out storeError))
                return Json(new { success = false, message = storeError }, JsonRequestBehavior.AllowGet);

            try
            {
                const string hdSql = @"
SELECT TOP 1
    VoucherID,
    VoucherNo,
    VoucherType,
    VoucherDate,
    ISNULL(FinancialYear, '') AS FinancialYear,
    FromStoreCode,
    FromStoreName,
    ISNULL(ToStoreCode, '') AS ToStoreCode,
    ISNULL(ToStoreName, '') AS ToStoreName,
    ISNULL(SupplierCode, '') AS SupplierCode,
    ISNULL(Remarks, '') AS Remarks,
    IsChecked,
    NetCost,
    NetSale,
    Status,
    Status AS StatusText
FROM dbo.POS_InventoryVoucherHD
WHERE VoucherType = 'TRANSFER'
  AND VoucherNo = @VoucherNo
  AND FromStoreCode = @FromStoreCode;";

                InventoryVoucherGetVm header = db.Database.SqlQuery<InventoryVoucherGetVm>(
                    hdSql,
                    new SqlParameter("@VoucherNo", transNo),
                    new SqlParameter("@FromStoreCode", effectiveFromStoreCode)
                ).FirstOrDefault();

                if (header == null)
                    return Json(new { success = false, message = Msg("Transfer voucher not found for selected store.", "لم يتم العثور على سند التحويل للمخزن المحدد.") }, JsonRequestBehavior.AllowGet);

                const string detailSql = @"
SELECT
    SNo,
    ProductNo,
    Barcode,
    ISNULL(ItemName, '') AS ItemName,
    Uomid,
    ISNULL(UomName, '') AS UomName,
    Qty,
    Packing,
    UnitCost,
    UnitPrice,
    ISNULL(SupplierCode, '') AS SupplierCode,
    ISNULL(SupplierName, '') AS SupplierName,
    ISNULL(LineRemarks, '') AS LineRemarks,
    CAST(0 AS DECIMAL(18,3)) AS Balance
FROM dbo.POS_InventoryVoucherDTL
WHERE VoucherID = @VoucherID
ORDER BY SNo;";

                header.Items = db.Database.SqlQuery<InventoryVoucherLineRequest>(
                    detailSql,
                    new SqlParameter("@VoucherID", header.VoucherID)
                ).ToList();

                foreach (InventoryVoucherLineRequest line in header.Items)
                {
                    line.Balance = GetBalanceDecimal(
                        header.FromStoreCode,
                        line.Barcode,
                        line.Uomid,
                        header.VoucherNo
                    );
                }

                header.StatusText = StatusText(header.Status);
                return Json(new { success = true, data = header }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public ActionResult PrintTransferVoucher(int transNo, string fromStoreCode)
        {
            if (!HasLoginSession())
                return RedirectToAction("Index", "Home");

            string effectiveFromStoreCode;
            string effectiveFromStoreName;
            string storeError;
            if (!TryResolveEffectiveFromStore(fromStoreCode, out effectiveFromStoreCode, out effectiveFromStoreName, out storeError))
                return Content("<h3 style='color:red;text-align:center;margin-top:40px;'>" + Server.HtmlEncode(storeError) + "</h3>", "text/html");

            const string hdSql = @"
SELECT TOP 1
    h.VoucherID,
    h.VoucherNo,
    h.VoucherType,
    h.VoucherDate,
    ISNULL(h.FinancialYear, '') AS FinancialYear,
    h.FromStoreCode,
    h.FromStoreName,
    ISNULL(h.ToStoreCode, '') AS ToStoreCode,
    ISNULL(h.ToStoreName, '') AS ToStoreName,
    ISNULL(h.SupplierCode, '') AS SupplierCode,
    ISNULL(h.Remarks, '') AS Remarks,
    h.IsChecked,
    h.NetCost,
    h.NetSale,
    h.Status,
    h.Status AS StatusText,
    ISNULL(h.CreatedBy, '') AS CreatedBy,
    h.CreatedDate,
    CAST(ISNULL(c.CompanyName, '') AS NVARCHAR(250)) AS CompanyName,
    CAST(ISNULL(c.CompanyNameArb, '') AS NVARCHAR(250)) AS CompanyNameArb,
    CAST(ISNULL(c.BranchNameArb, '') AS NVARCHAR(250)) AS BranchNameArb,
    CAST(ISNULL(c.AddressArb1, '') AS NVARCHAR(500)) AS AddressArb1,
    CAST(ISNULL(c.Phone, '') AS NVARCHAR(100)) AS Phone,
    CAST(ISNULL(c.Whatsapp_no, '') AS NVARCHAR(100)) AS WhatsappNo,
    CAST(ISNULL(c.Email, '') AS NVARCHAR(150)) AS Email
FROM dbo.POS_InventoryVoucherHD h
OUTER APPLY
(
    SELECT TOP 1
        CompanyName,
        CompanyNameArb,
        BranchNameArb,
        AddressArb1,
        Phone,
        Whatsapp_no,
        Email
    FROM dbo.POS_AppCompany
    WHERE Store_Code = h.FromStoreCode
    ORDER BY PosNo
) c
WHERE h.VoucherType = 'TRANSFER'
  AND h.VoucherNo = @VoucherNo
  AND h.FromStoreCode = @FromStoreCode;";

            InventoryVoucherGetVm header = db.Database.SqlQuery<InventoryVoucherGetVm>(
                hdSql,
                new SqlParameter("@VoucherNo", transNo),
                new SqlParameter("@FromStoreCode", effectiveFromStoreCode)
            ).FirstOrDefault();

            if (header == null)
                return Content("<h3 style='color:red;text-align:center;margin-top:40px;'>Transfer voucher not found for selected store.</h3>", "text/html");

            const string detailSql = @"
SELECT
    SNo,
    ProductNo,
    Barcode,
    ISNULL(ItemName, '') AS ItemName,
    Uomid,
    ISNULL(UomName, '') AS UomName,
    Qty,
    Packing,
    UnitCost,
    UnitPrice,
    ISNULL(SupplierCode, '') AS SupplierCode,
    ISNULL(SupplierName, '') AS SupplierName,
    ISNULL(LineRemarks, '') AS LineRemarks,
    CAST(0 AS DECIMAL(18,3)) AS Balance
FROM dbo.POS_InventoryVoucherDTL
WHERE VoucherID = @VoucherID
ORDER BY SNo;";

            header.Items = db.Database.SqlQuery<InventoryVoucherLineRequest>(
                detailSql,
                new SqlParameter("@VoucherID", header.VoucherID)
            ).ToList();

            header.StatusText = StatusText(header.Status);
            ViewBag.lang = GetSessionValue();
            return View("TransferVoucherPrint", header);
        }

        private string ValidateTransferRequest(InventoryVoucherSaveRequest request)
        {
            request.TransType = NormalizeTransType(request.TransType);
            request.FromStoreCode = (request.FromStoreCode ?? string.Empty).Trim();
            request.ToStoreCode = (request.ToStoreCode ?? string.Empty).Trim();

            if (request.TransType == "EDIT" && (!request.VoucherNo.HasValue || request.VoucherNo.Value <= 0))
                return Msg("Voucher No is required for edit.", "رقم السند مطلوب للتعديل.");

            if (string.IsNullOrWhiteSpace(request.FromStoreCode))
                return Msg("From Store is required.", "مخزن التحويل منه مطلوب.");

            if (string.IsNullOrWhiteSpace(request.ToStoreCode))
                return Msg("To Store is required.", "مخزن التحويل إليه مطلوب.");

            if (request.FromStoreCode.Equals(request.ToStoreCode, StringComparison.OrdinalIgnoreCase))
                return Msg("From Store and To Store cannot be same.", "لا يمكن أن يكون المخزنان نفس المخزن.");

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
            }

            request.Items = validLines;
            return string.Empty;
        }

        private DataTable BuildInventoryItemDataTable(IEnumerable<InventoryVoucherLineRequest> lines)
        {
            var table = new DataTable();
            table.Columns.Add("SNo", typeof(int));
            table.Columns.Add("ProductNo", typeof(string));
            table.Columns.Add("Barcode", typeof(string));
            table.Columns.Add("ItemName", typeof(string));
            table.Columns.Add("Uomid", typeof(int));
            table.Columns.Add("UomName", typeof(string));
            table.Columns.Add("Qty", typeof(decimal));
            table.Columns.Add("Packing", typeof(decimal));
            table.Columns.Add("UnitCost", typeof(decimal));
            table.Columns.Add("UnitPrice", typeof(decimal));
            table.Columns.Add("SupplierCode", typeof(string));
            table.Columns.Add("SupplierName", typeof(string));
            table.Columns.Add("LineRemarks", typeof(string));

            int sno = 1;
            foreach (InventoryVoucherLineRequest line in lines)
            {
                table.Rows.Add(
                    line.SNo > 0 ? line.SNo : sno,
                    line.ProductNo,
                    line.Barcode,
                    DbValue(line.ItemName),
                    line.Uomid,
                    DbValue(line.UomName),
                    line.Qty,
                    line.Packing <= 0 ? 1m : line.Packing,
                    line.UnitCost,
                    line.UnitPrice,
                    DbValue(line.SupplierCode),
                    DbValue(line.SupplierName),
                    DbValue(line.LineRemarks)
                );
                sno++;
            }

            return table;
        }

        private object DbValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim();
        }

        private decimal GetBalanceDecimal(string storeCode, string barcode, int uomid, int? editVoucherNo)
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
              AND h.VoucherType = 'TRANSFER'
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

        private bool TryResolveEffectiveFromStore(
            string requestedStoreCode,
            out string storeCode,
            out string storeName,
            out string message)
        {
            storeCode = string.Empty;
            storeName = string.Empty;
            message = string.Empty;

            if (IsAdminUser())
            {
                storeCode = (requestedStoreCode ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(storeCode))
                {
                    message = Msg("Please select From Store.", "يرجى اختيار مخزن التحويل منه.");
                    return false;
                }
            }
            else
            {
                storeCode = Convert.ToString(Session["StoreCode"] ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(storeCode))
                {
                    message = Msg("Login Store Code is missing. Please login again.", "كود مخزن الدخول غير موجود. يرجى تسجيل الدخول مرة أخرى.");
                    return false;
                }
            }

            if (!TryGetStore(storeCode, out storeName))
            {
                message = Msg("Invalid From Store Code.", "كود مخزن التحويل منه غير صحيح.");
                return false;
            }

            return true;
        }

        private bool TryGetStore(string storeCode, out string storeName)
        {
            storeName = string.Empty;
            storeCode = (storeCode ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(storeCode))
                return false;

            storeName = db.POS_Stores_definition
                .Where(x => x.Store_Code == storeCode)
                .Select(x => x.Store_Name)
                .FirstOrDefault();

            storeName = (storeName ?? string.Empty).Trim();
            return !string.IsNullOrWhiteSpace(storeName);
        }

        private string NormalizeTransType(string transType)
        {
            return string.Equals((transType ?? string.Empty).Trim(), "Edit", StringComparison.OrdinalIgnoreCase)
                ? "EDIT"
                : "NEW";
        }

        private bool TryParseVoucherDate(string value, out DateTime date)
        {
            return DateTime.TryParseExact(
                value,
                new[] { "dd-MM-yyyy", "yyyy-MM-dd", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date
            );
        }

        private string StatusText(string status)
        {
            status = status ?? string.Empty;
            if (!IsArabic())
                return status;

            if (status.Equals("POSTED", StringComparison.OrdinalIgnoreCase))
                return "مرحل";
            if (status.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase))
                return "ملغي";
            return status;
        }

        private string GetFinancialYear()
        {
            int currentYear = DateTime.Now.Year;
            int startYear = DateTime.Now.Month >= 4 ? currentYear : currentYear - 1;
            return startYear + "-" + (startYear + 1);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && db != null)
            {
                db.Dispose();
                db = null;
            }
            base.Dispose(disposing);
        }
    }
}
