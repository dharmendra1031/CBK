using POS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace POS.Controllers
{
    public class PurchaseReturnController : Controller
    {
        private string connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["POSReportDB"].ConnectionString;

        private POSDBMEntities db;
        string lang;
        public PurchaseReturnController()
        {
            this.db = new POSDBMEntities();
            lang = string.Empty;
        }

        [HttpPost]
        public bool setSession(string sessionvalue)
        {
            Session["lang"] = sessionvalue.ToString();
            ViewBag.lang = Session["lang"];
            return true;
        }
        public string GetSessionValue()
        {
            if (Session["lang"] != null)
                return Session["lang"].ToString();
            else
                return "en";
        }
        public void setlang(string lang)
        {
            ViewBag.lang = lang;
            Session["lang"] = lang;
            Thread.CurrentThread.CurrentUICulture = new CultureInfo(Session["lang"].ToString());
            Thread.CurrentThread.CurrentCulture = new CultureInfo(Session["lang"].ToString());
        }
        private bool IsAdminUser()
        {
            string userType = Convert.ToString(Session["usertype"] ?? "").Trim();

            return User.IsInRole("Admin") ||
                   User.IsInRole("SuperAdmin") ||
                   userType.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                   userType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
        }

        private bool TryResolveStore(string requestedStoreCode, out string storeCode, out string storeName, out string errorMessage)
        {
            storeCode = string.Empty;
            storeName = string.Empty;
            errorMessage = string.Empty;

            if (Session["UserName"] == null)
            {
                errorMessage = "Session expired. Please login again.";
                return false;
            }

            bool isAdmin = IsAdminUser();
            storeCode = isAdmin
                ? Convert.ToString(requestedStoreCode ?? "").Trim()
                : Convert.ToString(Session["StoreCode"] ?? "").Trim();

            string localstorecode = storeCode;

            if (string.IsNullOrWhiteSpace(storeCode))
            {
                errorMessage = isAdmin
                    ? "Please select Store Code."
                    : "Login Store Code is missing. Please login again.";
                return false;
            }

            var store = db.POS_Stores_definition
                .Where(x => x.Store_Code == localstorecode)
                .Select(x => new { x.Store_Code, x.Store_Name })
                .FirstOrDefault();

            if (store == null)
            {
                errorMessage = "Invalid Store Code.";
                return false;
            }

            storeCode = Convert.ToString(store.Store_Code ?? "").Trim();
            storeName = Convert.ToString(store.Store_Name ?? "").Trim();

            if (string.IsNullOrWhiteSpace(storeName))
            {
                errorMessage = "Store Name not found for selected Store Code.";
                return false;
            }

            return true;
        }

        // GET: PurchaseReturn
        public ActionResult Index()
        {
            if (Session["UserName"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            string language = GetSessionValue();
            bool isAdmin = IsAdminUser();

            string loginStoreCode = isAdmin ? string.Empty : Convert.ToString(Session["StoreCode"] ?? string.Empty).Trim();
            string loginStoreName = string.Empty;
            if (!isAdmin && !string.IsNullOrWhiteSpace(loginStoreCode))
            {
                loginStoreName = db.POS_Stores_definition
                    .Where(x => x.Store_Code == loginStoreCode)
                    .Select(x => x.Store_Name)
                    .FirstOrDefault() ?? string.Empty;
            }

            ViewBag.IsAdmin = isAdmin;
            ViewBag.StoreCode = loginStoreCode;
            ViewBag.StoreName = loginStoreName;
            ViewBag.lang = language;
            setlang(language);

            return View();
        }
        [HttpGet]
        public JsonResult GetStoreByCode(string storeCode)
        {
            string resolvedCode;
            string resolvedName;
            string error;
            if (!TryResolveStore(storeCode, out resolvedCode, out resolvedName, out error))
            {
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);
            }

            return Json(new
            {
                success = true,
                storeCode = resolvedCode,
                storeName = resolvedName
            }, JsonRequestBehavior.AllowGet);
        }



        [HttpGet]
        public JsonResult SearchStores(string code, string name)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string searchCode = Convert.ToString(code ?? string.Empty).Trim();
            string searchName = Convert.ToString(name ?? string.Empty).Trim();
            IQueryable<POS_Stores_definition> query = db.POS_Stores_definition;

            if (!IsAdminUser())
            {
                string loginStore = Convert.ToString(Session["StoreCode"] ?? string.Empty).Trim();
                query = query.Where(x => x.Store_Code == loginStore);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(searchCode))
                    query = query.Where(x => x.Store_Code.Contains(searchCode));
                if (!string.IsNullOrWhiteSpace(searchName))
                    query = query.Where(x => x.Store_Name.Contains(searchName));
            }

            var stores = query
                .OrderBy(x => x.Store_Code)
                .Take(100)
                .Select(x => new
                {
                    storeCode = x.Store_Code,
                    storeName = x.Store_Name
                })
                .ToList();

            return Json(new { success = true, stores = stores }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult Index(InventoryTransViewModel model)
        {
            string language = GetSessionValue();

            try
            {
                if (Session["UserName"] == null)
                    return Json(new { success = false, message = LocalText(language, "Session expired. Please login again.", "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى.") });

                if (model == null)
                    return Json(new { success = false, message = LocalText(language, "Invalid Purchase Return data.", "بيانات مرتجع الشراء غير صحيحة.") });

                string storeCode;
                string storeName;
                string storeError;
                if (!TryResolveStore(model.StoreCode, out storeCode, out storeName, out storeError))
                    return Json(new { success = false, message = storeError });

                string supplierCode = Convert.ToString(model.SUPP_CODE ?? string.Empty).Trim();
                string supplierName = Convert.ToString(model.SUPP_NAME ?? string.Empty).Trim();
                string purchaseInvoiceNo = Convert.ToString(model.Ds_InvoiceNo ?? string.Empty).Trim();
                int sourcePurchaseTransNo = model.SourcePurchaseTransNo ?? 0;
                string transType = string.Equals(Convert.ToString(model.TransType), "Edit", StringComparison.OrdinalIgnoreCase) ? "Edit" : "New";

                bool returnTransactionExists =
                    model.Ds_TransNo.HasValue &&
                    model.Ds_TransNo.Value > 0 &&
                    PurchaseReturnTransactionExists(model.Ds_TransNo.Value, storeCode);

                if (transType == "New" && returnTransactionExists)
                    return Json(new
                    {
                        success = false,
                        message = LocalText(
                            language,
                            "This Purchase Return already exists. Click Edit before saving changes, or click New for another return.",
                            "مرتجع الشراء موجود بالفعل. اضغط تعديل قبل حفظ التغييرات أو اضغط جديد لإنشاء مرتجع آخر.")
                    });

                if (transType == "Edit" && !returnTransactionExists)
                    return Json(new
                    {
                        success = false,
                        message = LocalText(
                            language,
                            "Purchase Return transaction was not found for the selected Store.",
                            "لم يتم العثور على معاملة مرتجع الشراء للمخزن المحدد.")
                    });

                if (string.IsNullOrWhiteSpace(supplierCode))
                    return Json(new { success = false, message = LocalText(language, "Please select Supplier.", "الرجاء اختيار المورد.") });

                var supplier = db.POS_Suppliers
                    .Where(x => x.SUPP_CODE == supplierCode)
                    .Select(x => new { x.SUPP_CODE, x.SUPP_NAME, x.SUPP_NAME_ENG })
                    .FirstOrDefault();
                if (supplier == null)
                    return Json(new { success = false, message = LocalText(language, "Invalid Supplier Code.", "كود المورد غير صحيح.") });

                if (string.IsNullOrWhiteSpace(supplierName))
                {
                    supplierName = language == "arb"
                        ? Convert.ToString(supplier.SUPP_NAME)
                        : Convert.ToString(supplier.SUPP_NAME_ENG);
                    if (string.IsNullOrWhiteSpace(supplierName))
                        supplierName = Convert.ToString(supplier.SUPP_NAME ?? supplier.SUPP_NAME_ENG ?? supplierCode);
                }

                if (string.IsNullOrWhiteSpace(purchaseInvoiceNo))
                    return Json(new { success = false, message = LocalText(language, "Purchase Invoice/Transaction No. is required.", "رقم فاتورة أو معاملة الشراء مطلوب.") });

                if (sourcePurchaseTransNo <= 0)
                    return Json(new { success = false, message = LocalText(language, "Select a valid original Purchase transaction.", "اختر معاملة شراء أصلية صحيحة.") });

                if (transType == "Edit" && (!model.Ds_TransNo.HasValue || model.Ds_TransNo.Value <= 0))
                    return Json(new { success = false, message = LocalText(language, "Return Transaction No. is required for edit.", "رقم معاملة المرتجع مطلوب للتعديل.") });

                DateTime returnDate;
                if (!TryParsePurchaseDate(model.Ds_Date, out returnDate))
                    return Json(new { success = false, message = LocalText(language, "Invalid Return Date.", "تاريخ المرتجع غير صحيح.") });
                if (returnDate.Date > DateTime.Today)
                    return Json(new { success = false, message = LocalText(language, "Future date is not allowed.", "لا يسمح بتاريخ مستقبلي.") });

                var detailItems = (model.listDetailViewModel ?? Enumerable.Empty<POS_PurchaseItem>())
                    .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Ds_BarCode) && Convert.ToDecimal(x.RetQty ?? 0) > 0)
                    .ToList();

                if (!detailItems.Any())
                    return Json(new { success = false, message = LocalText(language, "Enter Return Qty for at least one item.", "أدخل كمية الإرجاع لصنف واحد على الأقل.") });

                var duplicateKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int rowNo = 0;
                foreach (var item in detailItems)
                {
                    rowNo++;
                    string barcode = Convert.ToString(item.Ds_BarCode ?? string.Empty).Trim();
                    string productNo = Convert.ToString(item.Ds_ProdID ?? string.Empty).Trim();
                    decimal availablePurchaseQty = Convert.ToDecimal(item.Ds_Qty ?? 0);
                    decimal returnQty = Convert.ToDecimal(item.RetQty ?? 0);
                    decimal stockQty = Convert.ToDecimal(item.StockQty ?? 0);

                    if (string.IsNullOrWhiteSpace(barcode) || string.IsNullOrWhiteSpace(productNo))
                        return Json(new { success = false, message = LocalText(language, "Select a valid item in row " + rowNo + ".", "اختر صنفاً صحيحاً في الصف " + rowNo + ".") });
                    if (!item.UOM_ID.HasValue || item.UOM_ID.Value <= 0)
                        return Json(new { success = false, message = LocalText(language, "UOM is required in row " + rowNo + ".", "الوحدة مطلوبة في الصف " + rowNo + ".") });
                    if (availablePurchaseQty <= 0 || returnQty <= 0 || returnQty > availablePurchaseQty)
                        return Json(new { success = false, message = LocalText(language, "Return Qty cannot exceed available Purchase Qty in row " + rowNo + ".", "لا يمكن أن تتجاوز كمية الإرجاع كمية الشراء المتاحة في الصف " + rowNo + ".") });
                    if (returnQty > stockQty)
                        return Json(new { success = false, message = LocalText(language, "Return Qty cannot exceed Store Stock in row " + rowNo + ".", "لا يمكن أن تتجاوز كمية الإرجاع مخزون المتجر في الصف " + rowNo + ".") });

                    string duplicateKey = barcode + "|" + item.UOM_ID.Value;
                    if (!duplicateKeys.Add(duplicateKey))
                        return Json(new { success = false, message = LocalText(language, "Duplicate Item/UOM is not allowed: " + barcode + ".", "لا يسمح بتكرار الصنف والوحدة: " + barcode + ".") });
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand("dbo.SP_SavePurchaseReturn", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 180;

                    cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode;
                    cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar, 150).Value = storeName;
                    cmd.Parameters.Add("@TransType", SqlDbType.NVarChar, 10).Value = transType;
                    cmd.Parameters.Add("@Ds_TransNo", SqlDbType.Int).Value = model.Ds_TransNo.HasValue ? (object)model.Ds_TransNo.Value : DBNull.Value;
                    cmd.Parameters.Add("@Ds_InvoiceNo", SqlDbType.NVarChar, 20).Value = purchaseInvoiceNo;
                    cmd.Parameters.Add("@SourcePurchaseTransNo", SqlDbType.Int).Value = sourcePurchaseTransNo;
                    cmd.Parameters.Add("@SUPP_CODE", SqlDbType.NVarChar, 50).Value = supplierCode;
                    cmd.Parameters.Add("@SUPP_NAME", SqlDbType.NVarChar, 200).Value = supplierName;
                    cmd.Parameters.Add("@InvType", SqlDbType.NVarChar, 20).Value = Convert.ToString(model.InvType ?? string.Empty).Trim();
                    AddDecimalParameter(cmd, "@NetTotal", model.NetTotal ?? 0m);
                    cmd.Parameters.Add("@Ds_Date", SqlDbType.Date).Value = returnDate.Date;
                    cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 100).Value = Convert.ToString(Session["UserName"] ?? string.Empty);
                    AddDecimalParameter(cmd, "@DiscAmt", model.DiscAmt ?? 0m);
                    AddDecimalParameter(cmd, "@DiscPer", model.DiscPer ?? 0m);
                    AddDecimalParameter(cmd, "@FreeAmt", model.FreeAmt ?? 0m);
                    AddDecimalParameter(cmd, "@FreePer", model.FreePer ?? 0m);
                    AddDecimalParameter(cmd, "@NetTotalSale", model.NetTotalSale ?? 0m);

                    DataTable dt = BuildPurchaseReturnDataTable(detailItems);
                    SqlParameter detailParameter = cmd.Parameters.Add("@Detail", SqlDbType.Structured);
                    detailParameter.TypeName = "dbo.POS_PurchaseReturnItemType";
                    detailParameter.Value = dt;

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            bool success = Convert.ToInt32(reader["Success"]) == 1;
                            string message = Convert.ToString(reader["Message"]);
                            string tranNo = reader["TranNo"] == DBNull.Value ? string.Empty : Convert.ToString(reader["TranNo"]);
                            if (success)
                            {
                                message = transType == "Edit"
                                    ? LocalText(language, "Purchase Return updated successfully.", "تم تحديث مرتجع الشراء بنجاح.")
                                    : LocalText(language, "Purchase Return saved successfully.", "تم حفظ مرتجع الشراء بنجاح.");
                            }
                            return Json(new { success = success, message = message, tranNo = tranNo });
                        }
                    }
                }

                return Json(new { success = false, message = LocalText(language, "No response received from save procedure.", "لم يتم استلام نتيجة من إجراء الحفظ.") });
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
        public JsonResult GetSuppCode(string SuppCode)
        {
            if (Session["UserName"] == null)
                return Json("NoRecord", JsonRequestBehavior.AllowGet);

            string supplierCode = Convert.ToString(SuppCode ?? "").Trim();
            if (supplierCode == "")
                return Json("NoRecord", JsonRequestBehavior.AllowGet);

            var result = db.POS_Suppliers.FirstOrDefault(x => x.SUPP_CODE == supplierCode);
            return result == null
                ? Json("NoRecord", JsonRequestBehavior.AllowGet)
                : Json(result, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetPurchaseInvoice(string SuppCode, string Invoiceno, string storeCode)
        {
            string language = GetSessionValue();
            string effectiveStoreCode;
            string storeName;
            string error;

            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
            {
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);
            }

            const string sql = @"
SELECT
    HD.InvType,
    HD.Ds_InvoiceNo,
    HD.Ds_TransNo,
    P.Ds_PreInvoiceNo AS SourcePurchaseTransNo,
    HD.Ds_Date,
    HD.Ds_Time,
    HD.Ds_DateNo,
    HD.Ds_Cashier,
    HD.Transfer_State,
    HD.SUPP_CODE,
    HD.SUPP_NAME,
    S.Phone,
    HD.Doc_Type,
    CAST(ISNULL(HD.DiscAmt,0) AS decimal(18,3)) AS DiscAmt,
    CAST(ISNULL(HD.DiscPer,0) AS decimal(18,3)) AS DiscPer,
    CAST(ISNULL(HD.FreeAmt,0) AS decimal(18,3)) AS FreeAmt,
    CAST(ISNULL(HD.FreePer,0) AS decimal(18,3)) AS FreePer,
    CAST(ISNULL(HD.NetTotal,0) AS decimal(18,3)) AS NetTotal,
    CAST(ISNULL(HD.NetTotalSale,0) AS decimal(18,3)) AS NetTotalSale,
    P.Sno,
    CAST(ISNULL(P.Product_CostPrice,0) AS decimal(18,3)) AS Product_CostPrice,
    CAST(ISNULL(P.Ds_Rate,0) AS decimal(18,3)) AS Product_SalePrice,
    CAST(ISNULL(P.Ds_Total,0) AS decimal(18,3)) AS Ds_Total,
    CAST(ISNULL(P.TotalSale,0) AS decimal(18,3)) AS TotalSale,
    P.Ds_BarCode AS BarCode,
    P.Ds_ProdID AS Product_No,
    P.group_code AS GROUP_CODE,
    CASE WHEN @Language = 'arb' THEN I.Product_NameArb ELSE I.Product_NameEng END AS Product_NameArb,
    I.Product_NameEng,
    CAST(ISNULL(P.Ds_RetQty,0) AS decimal(18,3)) AS Ds_RetQty,
    CAST(ISNULL(P.Ds_RetQty,0) AS decimal(18,3)) AS Freeqty,
    CAST(ISNULL(SRC.PurchasedQty,0) - ISNULL(OTH.OtherReturnQty,0) AS decimal(18,3)) AS Ds_Qty,
    P.UOM_ID,
    CASE WHEN @Language = 'arb' THEN U.UOM_AR ELSE U.UOM END AS UOM,
    P.costforCal,
    CAST(ISNULL(STK.StockQty,0) + ISNULL(P.Ds_RetQty,0) AS decimal(18,3)) AS StockQty
FROM dbo.POS_PurchaseHD HD
INNER JOIN dbo.POS_Purchase P
    ON HD.Ds_TransNo = P.Ds_TransNo
   AND HD.Doc_Type = P.Doc_Type
   AND HD.Store_Code = P.Store_Code
LEFT JOIN dbo.POS_ITEM I ON I.Product_No = P.Ds_ProdID
LEFT JOIN dbo.POS_UOM U ON U.UOM_ID = P.UOM_ID
INNER JOIN dbo.POS_Suppliers S ON S.SUPP_CODE = HD.SUPP_CODE
OUTER APPLY
(
    SELECT SUM(ISNULL(OP.Ds_Qty,0)) AS PurchasedQty
    FROM dbo.POS_Purchase OP
    WHERE OP.Doc_Type = N'Purchase'
      AND OP.Store_Code = P.Store_Code
      AND OP.SUPP_CODE = P.SUPP_CODE
      AND OP.Ds_TransNo = P.Ds_PreInvoiceNo
      AND LTRIM(RTRIM(OP.Ds_BarCode)) = LTRIM(RTRIM(P.Ds_BarCode))
      AND ISNULL(OP.UOM_ID,0) = ISNULL(P.UOM_ID,0)
) SRC
OUTER APPLY
(
    SELECT SUM(ISNULL(R.Ds_RetQty,0)) AS OtherReturnQty
    FROM dbo.POS_Purchase R
    WHERE R.Doc_Type = N'Purchase Return'
      AND R.Store_Code = P.Store_Code
      AND R.SUPP_CODE = P.SUPP_CODE
      AND R.Ds_PreInvoiceNo = P.Ds_PreInvoiceNo
      AND ISNULL(R.Ds_TransNo,0) <> ISNULL(P.Ds_TransNo,0)
      AND LTRIM(RTRIM(R.Ds_BarCode)) = LTRIM(RTRIM(P.Ds_BarCode))
      AND ISNULL(R.UOM_ID,0) = ISNULL(P.UOM_ID,0)
) OTH
OUTER APPLY
(
    SELECT SUM(ISNULL(ST.StockQty,0)) AS StockQty
    FROM dbo.vw_InventoryAvailableByUom ST
    WHERE ST.Store_Code = P.Store_Code
      AND LTRIM(RTRIM(ST.ItemCode)) = LTRIM(RTRIM(P.Ds_BarCode))
      AND ISNULL(ST.uomid,0) = ISNULL(P.UOM_ID,0)
) STK
WHERE P.SUPP_CODE = @SuppCode
  AND P.Doc_Type = N'Purchase Return'
  AND P.Ds_TransNo = TRY_CONVERT(int,@InvNo)
  AND P.Store_Code = @StoreCode
  AND HD.Store_Code = @StoreCode
ORDER BY P.Sno";
            //FROM dbo.POS_Stock ST

            var list = db.Database.SqlQuery<PurchaseReturnItemViewModel>(
                sql,
                new SqlParameter("@SuppCode", SuppCode ?? ""),
                new SqlParameter("@InvNo", Invoiceno ?? ""),
                new SqlParameter("@StoreCode", effectiveStoreCode),
                new SqlParameter("@Language", language)
            ).ToList();

            return Json(list, JsonRequestBehavior.AllowGet);
        }
        // GET: Purchase/MaxInvoiceNo
        // Preview only. The stored procedure allocates the final number inside a transaction.
        [HttpGet]
        public JsonResult MaxInvoiceNo(int id, string storeCode)
        {
            string effectiveStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            const string sql = @"
SELECT ISNULL(MAX(Ds_TransNo), 0) + 1
FROM dbo.POS_PurchaseHD
WHERE Doc_Type = N'Purchase Return'
  AND Store_Code = @StoreCode;";

            int nextNo = db.Database.SqlQuery<int>(sql,
                new SqlParameter("@StoreCode", effectiveStoreCode)).FirstOrDefault();

            return Json(new { success = true, nextNo = nextNo }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetSupplierList()
        {
            var list = db.POS_Suppliers
                         .Select(x => new
                         {
                             x.SUPP_CODE,
                             x.SUPP_NAME_ENG,
                             x.SUPP_NAME,
                             x.Phone
                         })
                         .OrderByDescending(x => x.SUPP_CODE)
                         .ToList();

            return Json(list, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult SupplierSearch(string search)

        {
            string lang = GetSessionValue();
            // Empty / null safe

            string srch = string.IsNullOrWhiteSpace(search) ? "" : search.Trim();

            var result = db.Database.SqlQuery<SupplierViewModel>(
        @"SELECT  SUPP_CODE, SUPP_NAME, SUPP_NAME_ENG, Phone FROM POS_Suppliers
          WHERE (
                   SUPP_CODE LIKE '%' + @Search + '%'                
                 OR SUPP_NAME_ENG LIKE '%' + @Search + '%'
                 OR SUPP_NAME LIKE N'%' + @Search + '%'
                 OR Phone LIKE '%' + @Search + '%'
                )",

        new SqlParameter("@Search", srch)
    ).ToList();

            return Json(result, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public ActionResult GetItem(string code, string suppcode, string invoiceNo, int? sourceTransNo, string storeCode)
        {
            string language = GetSessionValue();
            string effectiveStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            const string sql = @"
WITH SourceHeader AS
(
    SELECT TOP (1)
        HD.Ds_InvoiceNo, HD.Ds_TransNo, HD.Ds_Date, HD.SUPP_CODE, HD.SUPP_NAME,
        HD.Doc_Type, HD.NetTotal, HD.NetTotalSale
    FROM dbo.POS_PurchaseHD HD
    WHERE HD.Doc_Type = N'Purchase'
      AND HD.Store_Code = @StoreCode
      AND HD.SUPP_CODE = @SuppCode
      AND
      (
          (ISNULL(@SourceTransNo,0) > 0 AND HD.Ds_TransNo = @SourceTransNo)
          OR
          (ISNULL(@SourceTransNo,0) <= 0 AND
              (HD.Ds_TransNo = TRY_CONVERT(int,@InvNo)
               OR CAST(HD.Ds_InvoiceNo AS nvarchar(20)) = @InvNo))
      )
    ORDER BY CASE WHEN HD.Ds_TransNo = ISNULL(NULLIF(@SourceTransNo,0), TRY_CONVERT(int,@InvNo)) THEN 0 ELSE 1 END,
             HD.ID DESC
),
SourceLines AS
(
    SELECT
        MIN(ISNULL(P.Sno,0)) AS Sno,
        MAX(ISNULL(P.Product_CostPrice,0)) AS Product_CostPrice,
        MAX(ISNULL(P.Ds_Rate,0)) AS Product_SalePrice,
        SUM(ISNULL(P.Ds_Qty,0)) AS Ds_Qty,
        MAX(ISNULL(P.Ds_Total,0)) AS Ds_Total,
        MAX(ISNULL(P.TotalSale,0)) AS TotalSale,
        P.Ds_BarCode AS BarCode,
        MAX(P.Ds_ProdID) AS Product_No,
        MAX(P.group_code) AS GROUP_CODE,
        P.UOM_ID
    FROM dbo.POS_Purchase P
    INNER JOIN SourceHeader H ON H.Ds_TransNo = P.Ds_TransNo
    WHERE P.Doc_Type = N'Purchase'
      AND P.Store_Code = @StoreCode
      AND P.SUPP_CODE = @SuppCode
    GROUP BY P.Ds_BarCode, P.UOM_ID
),
PreviousReturns AS
(
    SELECT
        R.Ds_BarCode AS BarCode,
        R.UOM_ID,
        SUM(ISNULL(R.Ds_RetQty,0)) AS preRetQty
    FROM dbo.POS_Purchase R
    CROSS JOIN SourceHeader H
    WHERE R.Doc_Type = N'Purchase Return'
      AND R.Store_Code = @StoreCode
      AND R.SUPP_CODE = @SuppCode
      AND
      (
          R.Ds_PreInvoiceNo = H.Ds_TransNo
          OR
          (
              ISNULL(R.Ds_PreInvoiceNo,0) = 0
              AND CAST(R.Ds_InvoiceNo AS nvarchar(20)) = CAST(H.Ds_InvoiceNo AS nvarchar(20))
          )
      )
    GROUP BY R.Ds_BarCode, R.UOM_ID
),
StoreStock AS
(
    SELECT ItemCode AS BarCode, uomid AS UOM_ID, SUM(ISNULL(StockQty,0)) AS StockQty
    FROM dbo.vw_InventoryAvailableByUom
    WHERE Store_Code = @StoreCode
    GROUP BY ItemCode, uomid
)

SELECT
    L.Product_No,
    I.Product_NameEng,
    I.Product_NameArb,
    CAST(L.Product_CostPrice AS decimal(18,3)) AS Product_CostPrice,
    CAST(L.Product_SalePrice AS decimal(18,3)) AS Product_SalePrice,
    L.BarCode,
    L.UOM_ID,
    CASE WHEN @Language = 'arb' THEN U.UOM_AR ELSE U.UOM END AS UOM,
    L.GROUP_CODE,
    CASE WHEN @Language = 'arb' THEN G.GROUP_NAME_Arb ELSE G.GROUP_NAME_ENG END AS GROUP_NAME,
    CAST(L.Ds_Qty AS decimal(18,3)) AS Ds_Qty,
    CAST(ISNULL(S.StockQty,0) AS decimal(18,3)) AS StockQty,
    CAST(ISNULL(R.preRetQty,0) AS decimal(18,3)) AS preRetQty
FROM SourceLines L
LEFT JOIN dbo.POS_ITEM I ON I.Product_No = L.Product_No
LEFT JOIN dbo.POS_GROUP G ON G.GROUP_CODE = L.GROUP_CODE
LEFT JOIN dbo.POS_UOM U ON U.UOM_ID = L.UOM_ID
LEFT JOIN PreviousReturns R ON R.BarCode = L.BarCode AND ISNULL(R.UOM_ID,0)=ISNULL(L.UOM_ID,0)
LEFT JOIN StoreStock S ON S.BarCode = L.BarCode AND ISNULL(S.UOM_ID,0)=ISNULL(L.UOM_ID,0)
WHERE (L.BarCode = @Code OR L.Product_No = @Code)
  AND L.Ds_Qty - ISNULL(R.preRetQty,0) > 0;";
            //FROM dbo.POS_Stock

                    var list = db.Database.SqlQuery<PurchaseItemGroupVM>(sql,
                new SqlParameter("@Code", code ?? string.Empty),
                new SqlParameter("@SuppCode", suppcode ?? string.Empty),
                new SqlParameter("@InvNo", invoiceNo ?? string.Empty),
                new SqlParameter("@SourceTransNo", (object)sourceTransNo ?? DBNull.Value),
                new SqlParameter("@StoreCode", effectiveStoreCode),
                new SqlParameter("@Language", language)).ToList();

            return Json(list, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult ItemSearch(string suppcode, string invoiceNo, int? sourceTransNo, string storeCode)
        {
            string language = GetSessionValue();
            string effectiveStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            const string query = @"
WITH SourceHeader AS
(
    SELECT TOP (1)
        HD.Ds_InvoiceNo, HD.Ds_TransNo, HD.Ds_Date, HD.SUPP_CODE, HD.SUPP_NAME,
        HD.Doc_Type, HD.NetTotal, HD.NetTotalSale
    FROM dbo.POS_PurchaseHD HD
    WHERE HD.Doc_Type = N'Purchase'
      AND HD.Store_Code = @StoreCode
      AND HD.SUPP_CODE = @SuppCode
      AND
      (
          (ISNULL(@SourceTransNo,0) > 0 AND HD.Ds_TransNo = @SourceTransNo)
          OR
          (ISNULL(@SourceTransNo,0) <= 0 AND
              (HD.Ds_TransNo = TRY_CONVERT(int,@InvNo)
               OR CAST(HD.Ds_InvoiceNo AS nvarchar(20)) = @InvNo))
      )
    ORDER BY CASE WHEN HD.Ds_TransNo = ISNULL(NULLIF(@SourceTransNo,0), TRY_CONVERT(int,@InvNo)) THEN 0 ELSE 1 END,
             HD.ID DESC
),
SourceLines AS
(
    SELECT
        MIN(ISNULL(P.Sno,0)) AS Sno,
        MAX(ISNULL(P.Product_CostPrice,0)) AS Product_CostPrice,
        MAX(ISNULL(P.Ds_Rate,0)) AS Product_SalePrice,
        SUM(ISNULL(P.Ds_Qty,0)) AS Ds_Qty,
        MAX(ISNULL(P.Ds_Total,0)) AS Ds_Total,
        MAX(ISNULL(P.TotalSale,0)) AS TotalSale,
        P.Ds_BarCode AS BarCode,
        MAX(P.Ds_ProdID) AS Product_No,
        MAX(P.group_code) AS GROUP_CODE,
        P.UOM_ID
    FROM dbo.POS_Purchase P
    INNER JOIN SourceHeader H ON H.Ds_TransNo = P.Ds_TransNo
    WHERE P.Doc_Type = N'Purchase'
      AND P.Store_Code = @StoreCode
      AND P.SUPP_CODE = @SuppCode
    GROUP BY P.Ds_BarCode, P.UOM_ID
),
PreviousReturns AS
(
    SELECT
        R.Ds_BarCode AS BarCode,
        R.UOM_ID,
        SUM(ISNULL(R.Ds_RetQty,0)) AS preRetQty
    FROM dbo.POS_Purchase R
    CROSS JOIN SourceHeader H
    WHERE R.Doc_Type = N'Purchase Return'
      AND R.Store_Code = @StoreCode
      AND R.SUPP_CODE = @SuppCode
      AND
      (
          R.Ds_PreInvoiceNo = H.Ds_TransNo
          OR
          (
              ISNULL(R.Ds_PreInvoiceNo,0) = 0
              AND CAST(R.Ds_InvoiceNo AS nvarchar(20)) = CAST(H.Ds_InvoiceNo AS nvarchar(20))
          )
      )
    GROUP BY R.Ds_BarCode, R.UOM_ID
),
StoreStock AS
(
    SELECT ItemCode AS BarCode, uomid AS UOM_ID, SUM(ISNULL(StockQty,0)) AS StockQty
    FROM dbo.vw_InventoryAvailableByUom
    WHERE Store_Code = @StoreCode
    GROUP BY ItemCode, uomid
)

SELECT
    CAST(L.Product_CostPrice AS decimal(18,3)) AS Product_CostPrice,
    CAST(L.Product_SalePrice AS decimal(18,3)) AS Product_SalePrice,
    L.BarCode, L.Product_No, I.Product_NameEng, I.Product_NameArb,
    @StoreCode AS Store_No, H.SUPP_NAME, L.UOM_ID,
    CASE WHEN @Language='arb' THEN U.UOM_AR ELSE U.UOM END AS UOM
FROM SourceHeader H
INNER JOIN SourceLines L ON 1=1
LEFT JOIN dbo.POS_ITEM I ON I.Product_No=L.Product_No
LEFT JOIN dbo.POS_UOM U ON U.UOM_ID=L.UOM_ID
LEFT JOIN PreviousReturns R ON R.BarCode=L.BarCode AND ISNULL(R.UOM_ID,0)=ISNULL(L.UOM_ID,0)
WHERE L.Ds_Qty - ISNULL(R.preRetQty,0) > 0
ORDER BY L.Product_No, L.Sno;";
            //FROM dbo.POS_Stock

                    var result = db.Database.SqlQuery<ItemSearchViewModel>(query,
                new SqlParameter("@Language", language),
                new SqlParameter("@SuppCode", suppcode ?? string.Empty),
                new SqlParameter("@InvNo", invoiceNo ?? string.Empty),
                new SqlParameter("@SourceTransNo", (object)sourceTransNo ?? DBNull.Value),
                new SqlParameter("@StoreCode", effectiveStoreCode)).ToList();
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult ItemBarcodeSearch(string suppcode, string search, string invoiceNo, int? sourceTransNo, string storeCode)
        {
            string language = GetSessionValue();
            string effectiveStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            string srch = string.IsNullOrWhiteSpace(search) ? string.Empty : search.Trim();
            const string query = @"
WITH SourceHeader AS
(
    SELECT TOP (1)
        HD.Ds_InvoiceNo, HD.Ds_TransNo, HD.Ds_Date, HD.SUPP_CODE, HD.SUPP_NAME,
        HD.Doc_Type, HD.NetTotal, HD.NetTotalSale
    FROM dbo.POS_PurchaseHD HD
    WHERE HD.Doc_Type = N'Purchase'
      AND HD.Store_Code = @StoreCode
      AND HD.SUPP_CODE = @SuppCode
      AND
      (
          (ISNULL(@SourceTransNo,0) > 0 AND HD.Ds_TransNo = @SourceTransNo)
          OR
          (ISNULL(@SourceTransNo,0) <= 0 AND
              (HD.Ds_TransNo = TRY_CONVERT(int,@InvNo)
               OR CAST(HD.Ds_InvoiceNo AS nvarchar(20)) = @InvNo))
      )
    ORDER BY CASE WHEN HD.Ds_TransNo = ISNULL(NULLIF(@SourceTransNo,0), TRY_CONVERT(int,@InvNo)) THEN 0 ELSE 1 END,
             HD.ID DESC
),
SourceLines AS
(
    SELECT
        MIN(ISNULL(P.Sno,0)) AS Sno,
        MAX(ISNULL(P.Product_CostPrice,0)) AS Product_CostPrice,
        MAX(ISNULL(P.Ds_Rate,0)) AS Product_SalePrice,
        SUM(ISNULL(P.Ds_Qty,0)) AS Ds_Qty,
        MAX(ISNULL(P.Ds_Total,0)) AS Ds_Total,
        MAX(ISNULL(P.TotalSale,0)) AS TotalSale,
        P.Ds_BarCode AS BarCode,
        MAX(P.Ds_ProdID) AS Product_No,
        MAX(P.group_code) AS GROUP_CODE,
        P.UOM_ID
    FROM dbo.POS_Purchase P
    INNER JOIN SourceHeader H ON H.Ds_TransNo = P.Ds_TransNo
    WHERE P.Doc_Type = N'Purchase'
      AND P.Store_Code = @StoreCode
      AND P.SUPP_CODE = @SuppCode
    GROUP BY P.Ds_BarCode, P.UOM_ID
),
PreviousReturns AS
(
    SELECT
        R.Ds_BarCode AS BarCode,
        R.UOM_ID,
        SUM(ISNULL(R.Ds_RetQty,0)) AS preRetQty
    FROM dbo.POS_Purchase R
    CROSS JOIN SourceHeader H
    WHERE R.Doc_Type = N'Purchase Return'
      AND R.Store_Code = @StoreCode
      AND R.SUPP_CODE = @SuppCode
      AND
      (
          R.Ds_PreInvoiceNo = H.Ds_TransNo
          OR
          (
              ISNULL(R.Ds_PreInvoiceNo,0) = 0
              AND CAST(R.Ds_InvoiceNo AS nvarchar(20)) = CAST(H.Ds_InvoiceNo AS nvarchar(20))
          )
      )
    GROUP BY R.Ds_BarCode, R.UOM_ID
),
StoreStock AS
(
    SELECT ItemCode AS BarCode, uomid AS UOM_ID, SUM(ISNULL(StockQty,0)) AS StockQty
    FROM dbo.vw_InventoryAvailableByUom
    WHERE Store_Code = @StoreCode
    GROUP BY ItemCode, uomid
)

SELECT
    CAST(L.Product_CostPrice AS decimal(18,3)) AS Product_CostPrice,
    CAST(L.Product_SalePrice AS decimal(18,3)) AS Product_SalePrice,
    L.BarCode, L.Product_No, I.Product_NameEng, I.Product_NameArb,
    @StoreCode AS Store_No, H.SUPP_NAME, L.UOM_ID,
    CASE WHEN @Language='arb' THEN U.UOM_AR ELSE U.UOM END AS UOM
FROM SourceHeader H
INNER JOIN SourceLines L ON 1=1
LEFT JOIN dbo.POS_ITEM I ON I.Product_No=L.Product_No
LEFT JOIN dbo.POS_UOM U ON U.UOM_ID=L.UOM_ID
LEFT JOIN PreviousReturns R ON R.BarCode=L.BarCode AND ISNULL(R.UOM_ID,0)=ISNULL(L.UOM_ID,0)
WHERE L.Ds_Qty - ISNULL(R.preRetQty,0) > 0
  AND (L.Product_No LIKE '%' + @Search + '%' OR L.BarCode LIKE '%' + @Search + '%'
       OR I.Product_NameEng LIKE '%' + @Search + '%' OR I.Product_NameArb LIKE N'%' + @Search + N'%')
ORDER BY L.Product_No, L.Sno;";
            //FROM dbo.POS_Stock

                    var result = db.Database.SqlQuery<ItemSearchViewModel>(query,
                new SqlParameter("@SuppCode", suppcode ?? string.Empty),
                new SqlParameter("@Search", srch),
                new SqlParameter("@InvNo", invoiceNo ?? string.Empty),
                new SqlParameter("@SourceTransNo", (object)sourceTransNo ?? DBNull.Value),
                new SqlParameter("@StoreCode", effectiveStoreCode),
                new SqlParameter("@Language", language)).ToList();
            return Json(result, JsonRequestBehavior.AllowGet);
        }


        [HttpPost]
        public ActionResult Print(string invno, string suppcode, string suppname, string trandate, string storeCode)
        {
            string language = GetSessionValue();
            string effectiveStoreCode;
            string storeName;
            string error;

            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
                return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>" + Server.HtmlEncode(error) + "</h2>", "text/html");

            int transNo;
            if (!int.TryParse(Convert.ToString(invno), out transNo) || transNo <= 0)
                return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Invalid Return Transaction No.</h2>", "text/html");

            A5VoucherPrintViewModel model = BuildPurchaseReturnA5PrintModel(transNo, effectiveStoreCode, suppcode);
            if (model == null || model.Lines == null || model.Lines.Count == 0)
                return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>", "text/html");

            ViewBag.lang = language;
            return View("PurchaseReturnA5", model);
        }

        private DataTable BuildPurchaseReturnDataTable(IEnumerable<POS_PurchaseItem> detailItems)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("Sno", typeof(int));
            dt.Columns.Add("Product_CostPrice", typeof(decimal));
            dt.Columns.Add("Ds_Rate", typeof(decimal));
            dt.Columns.Add("Ds_Qty", typeof(decimal));
            dt.Columns.Add("RetQty", typeof(decimal));
            dt.Columns.Add("Ds_Total", typeof(decimal));
            dt.Columns.Add("TotalSale", typeof(decimal));
            dt.Columns.Add("Ds_BarCode", typeof(string));
            dt.Columns.Add("Ds_ProdID", typeof(string));
            dt.Columns.Add("group_code", typeof(string));
            dt.Columns.Add("Ds_PName", typeof(string));
            dt.Columns.Add("UOM_ID", typeof(int)).AllowDBNull = true;
            dt.Columns.Add("NetTotal", typeof(decimal));

            int sno = 1;
            foreach (POS_PurchaseItem item in detailItems)
            {
                decimal returnQty = Convert.ToDecimal(item.RetQty ?? 0);
                decimal cost = item.Product_CostPrice ?? 0m;
                decimal sale = item.Ds_Rate ?? 0m;
                dt.Rows.Add(
                    sno++, cost, sale, Convert.ToDecimal(item.Ds_Qty ?? 0), returnQty,
                    returnQty * cost, returnQty * sale,
                    Convert.ToString(item.Ds_BarCode ?? string.Empty).Trim(),
                    Convert.ToString(item.Ds_ProdID ?? string.Empty).Trim(),
                    Convert.ToString(item.group_code ?? string.Empty).Trim(),
                    Convert.ToString(item.Ds_PName ?? string.Empty).Trim(),
                    item.UOM_ID.HasValue ? (object)item.UOM_ID.Value : DBNull.Value,
                    returnQty * cost);
            }
            return dt;
        }

        private void AddDecimalParameter(SqlCommand cmd, string name, decimal value)
        {
            SqlParameter parameter = cmd.Parameters.Add(name, SqlDbType.Decimal);
            parameter.Precision = 18;
            parameter.Scale = 3;
            parameter.Value = value;
        }

        private bool TryParsePurchaseDate(string value, out DateTime date)
        {
            return DateTime.TryParseExact(
                Convert.ToString(value ?? string.Empty).Trim(),
                new[] { "dd-MM-yyyy", "yyyy-MM-dd", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }

        private bool PurchaseReturnTransactionExists(int transactionNo, string storeCode)
        {
            const string sql = @"
SELECT CASE WHEN EXISTS
(
    SELECT 1
    FROM dbo.POS_PurchaseHD
    WHERE Doc_Type = N'Purchase Return'
      AND Ds_TransNo = @TransNo
      AND LTRIM(RTRIM(ISNULL(Store_Code, N''))) = @StoreCode
)
THEN 1 ELSE 0 END;";

            using (SqlConnection con = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@TransNo", SqlDbType.Int).Value = transactionNo;
                cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value =
                    Convert.ToString(storeCode ?? string.Empty).Trim();

                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        private string LocalText(string language, string english, string arabic)
        {
            return string.Equals(language, "arb", StringComparison.OrdinalIgnoreCase) ||
                   Convert.ToString(language).StartsWith("ar", StringComparison.OrdinalIgnoreCase)
                ? arabic
                : english;
        }

        private A5VoucherPrintViewModel BuildPurchaseReturnA5PrintModel(int transNo, string storeCode, string supplierCode)
        {
            const string sql = @"
SELECT
    HD.Ds_InvoiceNo,
    ISNULL(HD.Ds_TransNo,0) AS Ds_TransNo,
    COALESCE(TRY_CONVERT(date, HD.Ds_Date, 105), TRY_CONVERT(date, HD.Ds_Date, 23), CONVERT(date, HD.CreatedAt)) AS ReturnDate,
    ISNULL(HD.SUPP_CODE,'') AS SUPP_CODE,
    ISNULL(HD.SUPP_NAME,'') AS SUPP_NAME,
    ISNULL(HD.Store_Code,'') AS Store_Code,
    ISNULL(SD.Store_Name,'') AS Store_Name,
    CAST(ISNULL(HD.NetTotal,0) AS decimal(18,3)) AS NetTotal,
    ISNULL(P.Sno,0) AS Sno,
    ISNULL(P.Ds_ProdID,'') AS Ds_ProdID,
    ISNULL(P.Ds_BarCode,'') AS Ds_BarCode,
    COALESCE(NULLIF(P.Ds_PName,''), I.Product_NameEng, I.Product_NameArb, P.Ds_ProdID) AS Ds_PName,
    COALESCE(NULLIF(U.UOM,''), NULLIF(U.UOM_AR,''), '') AS UOM,
    CAST(ISNULL(P.Ds_RetQty,0) AS decimal(18,3)) AS Ds_RetQty,
    CAST(ISNULL(P.Product_CostPrice,0) AS decimal(18,3)) AS Product_CostPrice,
    CAST(ISNULL(P.Ds_Total, ISNULL(P.Ds_RetQty,0) * ISNULL(P.Product_CostPrice,0)) AS decimal(18,3)) AS Ds_Total
FROM dbo.POS_PurchaseHD HD
INNER JOIN dbo.POS_Purchase P
    ON P.Ds_TransNo = HD.Ds_TransNo
   AND P.Doc_Type = HD.Doc_Type
   AND P.Store_Code = HD.Store_Code
LEFT JOIN dbo.POS_ITEM I ON I.Product_No = P.Ds_ProdID
LEFT JOIN dbo.POS_UOM U ON U.UOM_ID = P.UOM_ID
LEFT JOIN dbo.POS_Stores_definition SD ON SD.Store_Code = HD.Store_Code
WHERE HD.Doc_Type = N'Purchase Return'
  AND HD.Ds_TransNo = @TransNo
  AND HD.Store_Code = @StoreCode
  AND (@SupplierCode = N'' OR HD.SUPP_CODE = @SupplierCode)
ORDER BY P.Sno;";

            List<PurchaseReturnA5DbRow> rows = db.Database.SqlQuery<PurchaseReturnA5DbRow>(sql,
                new SqlParameter("@TransNo", transNo),
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@SupplierCode", Convert.ToString(supplierCode ?? string.Empty).Trim()))
                .ToList();

            PurchaseReturnA5DbRow first = rows.FirstOrDefault();
            if (first == null)
                return null;

            POS_AppCompany company = db.POS_AppCompany
                .Where(x => x.Store_Code == storeCode)
                .OrderBy(x => x.PosNo)
                .FirstOrDefault();

            var model = new A5VoucherPrintViewModel
            {
                DocumentTitleEn = "Purchase Return Voucher",
                DocumentTitleAr = "سند مرتجع مشتريات",
                DocumentNoLabelEn = "Return No.",
                DocumentNoLabelAr = "رقم المرتجع",
                DocumentNo = first.Ds_TransNo.ToString(),
                ReferenceNo = first.Ds_InvoiceNo,
                DocumentDate = first.ReturnDate ?? DateTime.Today,
                PartyLabelEn = "Supplier",
                PartyLabelAr = "المورد",
                PartyCode = first.SUPP_CODE,
                PartyName = first.SUPP_NAME,
                StoreCode = first.Store_Code,
                StoreName = first.Store_Name,
                Remarks = string.IsNullOrWhiteSpace(first.Ds_InvoiceNo) ? string.Empty : "Purchase Invoice/Transaction: " + first.Ds_InvoiceNo,
                Status = "POSTED",
                NetTotal = first.NetTotal,
                Currency = "K.D.",
                CompanyName = company == null ? string.Empty : (company.CompanyName ?? string.Empty),
                CompanyNameAr = company == null ? string.Empty : (company.CompanyNameArb ?? string.Empty),
                CompanySubTitle = company == null ? string.Empty : (company.BranchName ?? string.Empty),
                CompanySubTitleAr = company == null ? string.Empty : (company.BranchNameArb ?? string.Empty),
                Phone = company == null
                    ? string.Empty
                    : (!string.IsNullOrWhiteSpace(company.Phone) ? company.Phone : (company.Whatsapp_no ?? string.Empty)),
                SocialName = company == null
                    ? string.Empty
                    : (!string.IsNullOrWhiteSpace(company.Email) ? company.Email : (company.Whatsapp_no ?? string.Empty)),
                Address = company == null ? string.Empty : JoinCompanyAddress(company.Address1, company.Address2, company.Address3),
                AddressAr = company == null ? string.Empty : (company.AddressArb1 ?? string.Empty),
                LogoDataUri = company == null ? string.Empty : ToCompanyImageDataUri(company.Image1),
                QrDataUri = company == null ? string.Empty : ToCompanyImageDataUri(company.Image2)
            };

            model.Lines = rows.Select((x, index) => new A5VoucherPrintLineViewModel
            {
                SNo = index + 1,
                ItemCode = x.Ds_ProdID,
                Barcode = x.Ds_BarCode,
                Description = x.Ds_PName,
                Unit = x.UOM,
                Qty = x.Ds_RetQty,
                UnitPrice = x.Product_CostPrice,
                TotalAmount = x.Ds_Total,

            }).ToList();

            if (model.NetTotal == 0)
                model.NetTotal = model.Lines.Sum(x => x.TotalAmount);

            return model;
        }

        private string JoinCompanyAddress(params string[] values)
        {
            return string.Join(", ", (values ?? new string[0])
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()));
        }

        private string ToCompanyImageDataUri(byte[] image)
        {
            if (image == null || image.Length == 0)
                return string.Empty;
            string mime = "image/png";
            if (image.Length >= 3 && image[0] == 0xFF && image[1] == 0xD8 && image[2] == 0xFF)
                mime = "image/jpeg";
            else if (image.Length >= 4 && image[0] == 0x47 && image[1] == 0x49 && image[2] == 0x46)
                mime = "image/gif";
            return "data:" + mime + ";base64," + Convert.ToBase64String(image);
        }

        [HttpGet]
        public async Task<ActionResult> SearchTransactions(string tranNo, string suppCode, string SuppName, string invoiceNo, string storeCode, int page = 1, int pageSize = 10)
        {
            string language = GetSessionValue();
            var result = new PagedResult<TransactionModalViewModel>();
            var list = new List<TransactionModalViewModel>();
            string effectiveStoreCode;
            string storeName;
            string error;

            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
            {
                result.Data = list;
                result.PageNumber = page;
                result.PageSize = pageSize;
                result.TotalRecords = 0;
                return PartialView("_TransactionTable", result);
            }

            using (SqlConnection con = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_SearchTransactionModal", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 600;
                cmd.Parameters.Add("@DocType", SqlDbType.NVarChar).Value = "Purchase Return";
                cmd.Parameters.Add("@TranNo", SqlDbType.NVarChar).Value = string.IsNullOrWhiteSpace(tranNo) ? (object)DBNull.Value : tranNo.Trim();
                cmd.Parameters.Add("@InvoiceNo", SqlDbType.NVarChar).Value = string.IsNullOrWhiteSpace(invoiceNo) ? (object)DBNull.Value : invoiceNo.Trim();
                cmd.Parameters.Add("@SuppCode", SqlDbType.NVarChar).Value = string.IsNullOrWhiteSpace(suppCode) ? (object)DBNull.Value : suppCode.Trim();
                cmd.Parameters.Add("@SuppName", SqlDbType.NVarChar).Value = string.IsNullOrWhiteSpace(SuppName) ? (object)DBNull.Value : SuppName.Trim();
                cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = effectiveStoreCode;
                cmd.Parameters.Add("@Language", SqlDbType.NVarChar).Value = language;
                cmd.Parameters.Add("@PageNumber", SqlDbType.Int).Value = page;
                cmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

                await con.OpenAsync();
                using (SqlDataReader dr = await cmd.ExecuteReaderAsync())
                {
                    while (await dr.ReadAsync())
                    {
                        list.Add(new TransactionModalViewModel
                        {
                            Tran_No = Convert.ToString(dr["Ds_TransNo"]),
                            Invoice_No = Convert.ToString(dr["Ds_InvoiceNo"]),
                            Tran_date = dr["Ds_Date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["Ds_Date"]),
                            Supp_Code = Convert.ToString(dr["SUPP_CODE"]),
                            Supp_Name = Convert.ToString(dr["Supp_Name"]),
                            TotalRecords = Convert.ToInt32(dr["TotalRecords"]),
                            NetCost = dr["NetTotal"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(dr["NetTotal"]),
                            NetSale = dr["NetTotalSale"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(dr["NetTotalSale"])
                        });
                    }
                }
            }

            result.Data = list.OrderByDescending(x => int.TryParse(x.Tran_No, out var n) ? n : 0).ToList();
            result.TotalRecords = list.FirstOrDefault()?.TotalRecords ?? 0;
            result.PageNumber = page;
            result.PageSize = pageSize;
            return PartialView("_TransactionTable", result);
        }

        [HttpGet]
        public async Task<ActionResult> SearchPurTransactions(string tranNo, string suppCode, string SuppName, string invoiceNo, string storeCode, int page = 1, int pageSize = 10)
        {
            string language = GetSessionValue();
            var result = new PagedResult<TransactionModalViewModel>();
            var list = new List<TransactionModalViewModel>();
            string effectiveStoreCode;
            string storeName;
            string error;

            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
            {
                result.Data = list;
                result.PageNumber = page;
                result.PageSize = pageSize;
                result.TotalRecords = 0;
                return PartialView("_PurTransactionTable", result);
            }

            using (SqlConnection con = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_SearchTransactionModal", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 600;
                cmd.Parameters.Add("@DocType", SqlDbType.NVarChar).Value = "Purchase";
                cmd.Parameters.Add("@TranNo", SqlDbType.NVarChar).Value = string.IsNullOrWhiteSpace(tranNo) ? (object)DBNull.Value : tranNo.Trim();
                cmd.Parameters.Add("@InvoiceNo", SqlDbType.NVarChar).Value = string.IsNullOrWhiteSpace(invoiceNo) ? (object)DBNull.Value : invoiceNo.Trim();
                cmd.Parameters.Add("@SuppCode", SqlDbType.NVarChar).Value = string.IsNullOrWhiteSpace(suppCode) ? (object)DBNull.Value : suppCode.Trim();
                cmd.Parameters.Add("@SuppName", SqlDbType.NVarChar).Value = string.IsNullOrWhiteSpace(SuppName) ? (object)DBNull.Value : SuppName.Trim();
                cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = effectiveStoreCode;
                cmd.Parameters.Add("@Language", SqlDbType.NVarChar).Value = language;
                cmd.Parameters.Add("@PageNumber", SqlDbType.Int).Value = page;
                cmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

                await con.OpenAsync();
                using (SqlDataReader dr = await cmd.ExecuteReaderAsync())
                {
                    while (await dr.ReadAsync())
                    {
                        list.Add(new TransactionModalViewModel
                        {
                            Tran_No = Convert.ToString(dr["Ds_TransNo"]),
                            Invoice_No = Convert.ToString(dr["Ds_InvoiceNo"]),
                            Tran_date = dr["Ds_Date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["Ds_Date"]),
                            Supp_Code = Convert.ToString(dr["SUPP_CODE"]),
                            Supp_Name = Convert.ToString(dr["Supp_Name"]),
                            TotalRecords = Convert.ToInt32(dr["TotalRecords"]),
                            NetCost = dr["NetTotal"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(dr["NetTotal"]),
                            NetSale = dr["NetTotalSale"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(dr["NetTotalSale"])
                        });
                    }
                }
            }

            result.Data = list.OrderByDescending(x => int.TryParse(x.Tran_No, out var n) ? n : 0).ToList();
            result.TotalRecords = list.FirstOrDefault()?.TotalRecords ?? 0;
            result.PageNumber = page;
            result.PageSize = pageSize;
            return PartialView("_PurTransactionTable", result);
        }
        [HttpGet]
        public async Task<ActionResult> CheckInvoiceDuplicate(string supplierCode, string invoiceNo, int? sourceTransNo, string storeCode)
        {
            string language = GetSessionValue();
            string effectiveStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out effectiveStoreCode, out storeName, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            const string sql = @"
WITH SourceHeader AS
(
    SELECT TOP (1)
        HD.Ds_InvoiceNo, HD.Ds_TransNo, HD.Ds_Date, HD.SUPP_CODE, HD.SUPP_NAME,
        HD.Doc_Type, HD.NetTotal, HD.NetTotalSale
    FROM dbo.POS_PurchaseHD HD
    WHERE HD.Doc_Type = N'Purchase'
      AND HD.Store_Code = @StoreCode
      AND HD.SUPP_CODE = @SuppCode
      AND
      (
          (ISNULL(@SourceTransNo,0) > 0 AND HD.Ds_TransNo = @SourceTransNo)
          OR
          (ISNULL(@SourceTransNo,0) <= 0 AND
              (HD.Ds_TransNo = TRY_CONVERT(int,@InvNo)
               OR CAST(HD.Ds_InvoiceNo AS nvarchar(20)) = @InvNo))
      )
    ORDER BY CASE WHEN HD.Ds_TransNo = ISNULL(NULLIF(@SourceTransNo,0), TRY_CONVERT(int,@InvNo)) THEN 0 ELSE 1 END,
             HD.ID DESC
),
SourceLines AS
(
    SELECT
        MIN(ISNULL(P.Sno,0)) AS Sno,
        MAX(ISNULL(P.Product_CostPrice,0)) AS Product_CostPrice,
        MAX(ISNULL(P.Ds_Rate,0)) AS Product_SalePrice,
        SUM(ISNULL(P.Ds_Qty,0)) AS Ds_Qty,
        MAX(ISNULL(P.Ds_Total,0)) AS Ds_Total,
        MAX(ISNULL(P.TotalSale,0)) AS TotalSale,
        P.Ds_BarCode AS BarCode,
        MAX(P.Ds_ProdID) AS Product_No,
        MAX(P.group_code) AS GROUP_CODE,
        P.UOM_ID
    FROM dbo.POS_Purchase P
    INNER JOIN SourceHeader H ON H.Ds_TransNo = P.Ds_TransNo
    WHERE P.Doc_Type = N'Purchase'
      AND P.Store_Code = @StoreCode
      AND P.SUPP_CODE = @SuppCode
    GROUP BY P.Ds_BarCode, P.UOM_ID
),
PreviousReturns AS
(
    SELECT
        R.Ds_BarCode AS BarCode,
        R.UOM_ID,
        SUM(ISNULL(R.Ds_RetQty,0)) AS preRetQty
    FROM dbo.POS_Purchase R
    CROSS JOIN SourceHeader H
    WHERE R.Doc_Type = N'Purchase Return'
      AND R.Store_Code = @StoreCode
      AND R.SUPP_CODE = @SuppCode
      AND
      (
          R.Ds_PreInvoiceNo = H.Ds_TransNo
          OR
          (
              ISNULL(R.Ds_PreInvoiceNo,0) = 0
              AND CAST(R.Ds_InvoiceNo AS nvarchar(20)) = CAST(H.Ds_InvoiceNo AS nvarchar(20))
          )
      )
    GROUP BY R.Ds_BarCode, R.UOM_ID
),
StoreStock AS
(
    SELECT ItemCode AS BarCode, uomid AS UOM_ID, SUM(ISNULL(StockQty,0)) AS StockQty
    FROM dbo.vw_InventoryAvailableByUom
    WHERE Store_Code = @StoreCode
    GROUP BY ItemCode, uomid
)

SELECT
    H.Ds_InvoiceNo, H.Ds_TransNo, H.Ds_Date, H.SUPP_CODE, H.SUPP_NAME,
    SUp.Phone, H.Doc_Type,
    CAST(ISNULL(H.NetTotal,0) AS decimal(18,3)) AS NetTotal,
    CAST(ISNULL(H.NetTotalSale,0) AS decimal(18,3)) AS NetTotalSale,
    L.Sno,
    CAST(L.Product_CostPrice AS decimal(18,3)) AS Product_CostPrice,
    CAST(L.Product_SalePrice AS decimal(18,3)) AS Product_SalePrice,
    CAST(L.Ds_Total AS decimal(18,3)) AS Ds_Total,
    CAST(L.TotalSale AS decimal(18,3)) AS TotalSale,
    L.BarCode, L.Product_No,
    CASE WHEN @Language = 'arb' THEN I.Product_NameArb ELSE I.Product_NameEng END AS Product_NameArb,
    I.Product_NameEng,
    CAST(0 AS decimal(18,3)) AS Ds_RetQty,
    CAST(0 AS decimal(18,3)) AS Freeqty,
    CAST(L.Ds_Qty AS decimal(18,3)) AS Ds_Qty,
    L.UOM_ID,
    CASE WHEN @Language = 'arb' THEN U.UOM_AR ELSE U.UOM END AS UOM,
    CAST(ISNULL(S.StockQty,0) AS decimal(18,3)) AS StockQty,
    CAST(ISNULL(R.preRetQty,0) AS decimal(18,3)) AS preRetQty
FROM SourceHeader H
INNER JOIN SourceLines L ON 1=1
LEFT JOIN dbo.POS_ITEM I ON I.Product_No = L.Product_No
LEFT JOIN dbo.POS_UOM U ON U.UOM_ID = L.UOM_ID
LEFT JOIN dbo.POS_Suppliers SUp ON SUp.SUPP_CODE = H.SUPP_CODE
LEFT JOIN PreviousReturns R ON R.BarCode=L.BarCode AND ISNULL(R.UOM_ID,0)=ISNULL(L.UOM_ID,0)
LEFT JOIN StoreStock S ON S.BarCode=L.BarCode AND ISNULL(S.UOM_ID,0)=ISNULL(L.UOM_ID,0)
WHERE L.Ds_Qty - ISNULL(R.preRetQty,0) > 0
ORDER BY L.Sno;";
            //FROM dbo.POS_Stock

                    var list = await db.Database.SqlQuery<PurchaseReturnItemViewModel>(sql,
                new SqlParameter("@SuppCode", supplierCode ?? string.Empty),
                new SqlParameter("@InvNo", invoiceNo ?? string.Empty),
                new SqlParameter("@SourceTransNo", (object)sourceTransNo ?? DBNull.Value),
                new SqlParameter("@StoreCode", effectiveStoreCode),
                new SqlParameter("@Language", language)).ToListAsync();

            return Json(list, JsonRequestBehavior.AllowGet);
        }

    }

}
