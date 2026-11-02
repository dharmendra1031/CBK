using Microsoft.Reporting.WebForms;
using POS.Models;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;

public partial class ReportController
{
    [HttpGet]
    public ActionResult ItemWisePurchaseReport()
    {
        if (Session["UserName"] == null) return RedirectToAction("Index", "Home");
        var model = new ItemWisePurchaseReportViewModel();
        try { PrepareItemWisePurchase(model); }
        catch (Exception ex) { System.Diagnostics.Trace.TraceError("Purchase report filters: {0}", ex); ModelState.AddModelError("", InventoryReportText("Branch could not be loaded. Please retry.", "تعذر تحميل الفرع. يرجى المحاولة مجدداً.")); }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult ItemWisePurchaseReport([Bind(Include = "StoreCode,Barcode")] ItemWisePurchaseReportViewModel model,
        [Bind(Prefix = "DateFrom")] string dateFrom, [Bind(Prefix = "DateTo")] string dateTo)
    {
        if (Session["UserName"] == null) return RedirectToAction("Index", "Home");
        DateTime start, end;
        if (!TryParseInventoryReportDate(dateFrom, out start) || start.Year < 1753)
            ModelState.AddModelError("DateFrom", InventoryReportText("Enter a valid Gregorian start date.", "أدخل تاريخ بداية ميلادياً صحيحاً."));
        else model.DateFrom = start.Date;
        if (!TryParseInventoryReportDate(dateTo, out end) || end.Year > 9998)
            ModelState.AddModelError("DateTo", InventoryReportText("Enter a valid Gregorian end date.", "أدخل تاريخ نهاية ميلادياً صحيحاً."));
        else model.DateTo = end.Date;
        if (model.DateFrom > model.DateTo) ModelState.AddModelError("DateTo", InventoryReportText("End date must be on or after start date.", "يجب أن يكون تاريخ النهاية بعد تاريخ البداية أو مساوياً له."));
        model.Barcode = (model.Barcode ?? "").Trim();
        if (model.Barcode.Length > 100) ModelState.AddModelError("Barcode", InventoryReportText("Invalid barcode.", "الباركود غير صحيح."));
        try
        {
            PrepareItemWisePurchase(model);
            string code, name, error;
            if (!TryResolveInventoryReportStore(model.StoreCode, out code, out name, out error)) ModelState.AddModelError("StoreCode", error);
            else
            {
                model.StoreCode = code; model.StoreName = name;
                if (model.Barcode != "" && model.Barcode.Length <= 100)
                {
                    var item = LookupPurchaseReportItems(code, model.Barcode, "", true);
                    if (item.Rows.Count == 0) ModelState.AddModelError("Barcode", InventoryReportText("Select a valid item for this store, or leave Barcode blank for all items.", "اختر صنفاً صحيحاً لهذا المتجر أو اترك الباركود فارغاً لجميع الأصناف."));
                    else model.ItemName = Convert.ToString(item.Rows[0]["itemName"]);
                }
            }
            if (!ModelState.IsValid) return View(model);
            var data = new DataTable();
            using (var connection = new SqlConnection(strcon))
            using (var command = new SqlCommand(ItemWisePurchaseSql, connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.CommandTimeout = 120;
                command.Parameters.Add("@Store", SqlDbType.NVarChar, 20).Value = model.StoreCode;
                command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 100).Value = model.Barcode;
                command.Parameters.Add("@From", SqlDbType.Date).Value = model.DateFrom;
                command.Parameters.Add("@Until", SqlDbType.Date).Value = model.DateTo.AddDays(1);
                command.Parameters.Add("@Arabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
                adapter.Fill(data);
            }
            var company = GetItemPurchaseCompany(model.StoreCode);
            using (var report = new LocalReport())
            {
                report.ReportPath = Server.MapPath("~/Reports/ItemWisePurchaseReport.rdlc");
                report.DataSources.Add(new ReportDataSource("ItemPurchaseData", data));
                report.SetParameters(new[] {
                    new ReportParameter("CompanyName", company[0]),
                    new ReportParameter("CompanyAddress", company[1]),
                    new ReportParameter("Heading", InventoryReportText("Item wise Purchase Report", "تقرير المشتريات حسب الصنف")),
                    new ReportParameter("Branch", model.StoreCode + " — " + model.StoreName),
                    new ReportParameter("Period", model.DateFrom.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture) + " — " + model.DateTo.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
                    new ReportParameter("Selection", model.Barcode == "" ? InventoryReportText("All items · purchases only", "جميع الأصناف · المشتريات فقط") : model.Barcode + " — " + model.ItemName),
                    new ReportParameter("Arabic", IsInventoryReportArabic() ? "true" : "false"),
                    new ReportParameter("GeneratedBy", Convert.ToString(Session["UserName"])) });
                var pdf = report.Render("PDF");
                Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
                Response.AddHeader("Content-Disposition", "inline; filename=ItemWisePurchaseReport.pdf");
                return File(pdf, "application/pdf");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Item wise purchase report: {0}", ex);
            ModelState.AddModelError("", InventoryReportText("The report could not be generated. Please retry or contact your administrator.", "تعذر إنشاء التقرير. يرجى المحاولة مجدداً أو الاتصال بالمسؤول."));
            return View(model);
        }
    }

    private string[] GetItemPurchaseCompany(string storeCode)
    {
        using (var connection = new SqlConnection(strcon))
        using (var command = new SqlCommand(@"SELECT TOP(1)
            COALESCE(NULLIF(CASE WHEN @Arabic=1 THEN CompanyNameArb ELSE CompanyName END,''),NULLIF(CompanyNameArb,''),NULLIF(CompanyName,''),'DAR AL EZWAH') CompanyName,
            COALESCE(NULLIF(CASE WHEN @Arabic=1 THEN AddressArb1 ELSE Address1 END,''),NULLIF(AddressArb1,''),Address1,'') CompanyAddress
            FROM dbo.POS_AppCompany WHERE LTRIM(RTRIM(Store_Code))=@Store ORDER BY PosNo,id;", connection))
        {
            command.Parameters.Add("@Store", SqlDbType.NVarChar, 20).Value = storeCode;
            command.Parameters.Add("@Arabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
            connection.Open();
            using (var reader = command.ExecuteReader())
            {
                if (reader.Read()) return new[] { Convert.ToString(reader["CompanyName"]), Convert.ToString(reader["CompanyAddress"]) };
            }
            return new[] { "DAR AL EZWAH", "" };
        }
    }
    private void PrepareItemWisePurchase(ItemWisePurchaseReportViewModel model)
    {
        ViewBag.lang = GetSessionValue(); model.IsAdmin = IsInventoryReportAdmin();
        if (!model.IsAdmin)
        {
            model.StoreCode = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
            ModelState.Remove("StoreCode");
            string code, name, error;
            if (TryResolveInventoryReportStore("", out code, out name, out error)) { model.StoreCode = code; model.StoreName = name; }
            else ModelState.AddModelError("StoreCode", error);
        }
    }

    [HttpGet]
    public JsonResult SearchPurchaseReportItems(string storeCode, string code, string name, bool exact = false)
    {
        if (Session["UserName"] == null) return Json(new { success = false, message = InventoryReportText("Session expired. Please login again.", "انتهت الجلسة. يرجى تسجيل الدخول مجدداً.") }, JsonRequestBehavior.AllowGet);
        try
        {
            string branch, branchName, error;
            if (!TryResolveInventoryReportStore(storeCode, out branch, out branchName, out error)) return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);
            var table = LookupPurchaseReportItems(branch, (code ?? "").Trim(), (name ?? "").Trim(), exact);
            var rows = table.AsEnumerable().Select(row => new { barcode = Convert.ToString(row["barcode"]), productCode = Convert.ToString(row["productCode"]), itemName = Convert.ToString(row["itemName"]), unit = Convert.ToString(row["unit"]), packing = Convert.ToString(row["packing"]) }).ToList();
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }
        catch (Exception ex) { System.Diagnostics.Trace.TraceError("Purchase item search: {0}", ex); return Json(new { success = false, message = InventoryReportText("Item search failed. Please retry.", "تعذر البحث عن الصنف. يرجى المحاولة مجدداً.") }, JsonRequestBehavior.AllowGet); }
    }

    private DataTable LookupPurchaseReportItems(string store, string code, string name, bool exact)
    {
        using (var connection = new SqlConnection(strcon))
        using (var command = new SqlCommand(PurchaseItemSearchSql, connection))
        using (var adapter = new SqlDataAdapter(command))
        {
            command.Parameters.Add("@Store", SqlDbType.NVarChar, 20).Value = store;
            command.Parameters.Add("@Code", SqlDbType.NVarChar, 100).Value = code;
            command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = name;
            command.Parameters.Add("@Exact", SqlDbType.Bit).Value = exact;
            command.Parameters.Add("@Arabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
            var data = new DataTable(); adapter.Fill(data); return data;
        }
    }

    internal const string PurchaseItemSearchSql = @"
SELECT DISTINCT TOP(100) LTRIM(RTRIM(P.BarCode)) barcode, P.Product_No productCode,
    COALESCE(NULLIF(CASE WHEN @Arabic=1 THEN I.Product_NameArb ELSE I.Product_NameEng END,''),I.Product_NameEng,I.Product_NameArb,P.Product_No) itemName,
    ISNULL(CASE WHEN @Arabic=1 THEN U.UOM_AR ELSE U.UOM END,'') unit, ISNULL(P.Packing,1) packing
FROM dbo.POS_ItemPacking P
CROSS APPLY (SELECT TOP(1) Product_NameEng,Product_NameArb FROM dbo.POS_ITEM I
    WHERE I.Product_No=P.Product_No AND (NULLIF(LTRIM(RTRIM(I.Store_No)),'') IS NULL OR LTRIM(RTRIM(I.Store_No))=@Store)
    ORDER BY CASE WHEN LTRIM(RTRIM(I.Store_No))=@Store THEN 0 ELSE 1 END,I.id DESC) I
OUTER APPLY (SELECT TOP(1) UOM,UOM_AR FROM dbo.POS_UOM WHERE UOM_ID=P.UnitID ORDER BY id) U
WHERE NULLIF(LTRIM(RTRIM(P.BarCode)),'') IS NOT NULL AND
    ((@Exact=1 AND LTRIM(RTRIM(P.BarCode))=@Code) OR (@Exact=0 AND
        (@Code='' OR P.BarCode LIKE '%'+@Code+'%' OR P.Product_No LIKE '%'+@Code+'%') AND
        (@Name='' OR I.Product_NameEng LIKE '%'+@Name+'%' OR I.Product_NameArb LIKE '%'+@Name+'%')))
ORDER BY productCode,barcode;";

    internal const string ItemWisePurchaseSql = @"
;WITH Lines AS (
    SELECT P.Ds_ProdID ProductCode, LTRIM(RTRIM(P.Ds_BarCode)) Barcode,
        COALESCE(NULLIF(CASE WHEN @Arabic=1 THEN I.Product_NameArb ELSE I.Product_NameEng END,''),NULLIF(P.Ds_PName,''),I.Product_NameEng,I.Product_NameArb,P.Ds_ProdID) ItemName,
        ISNULL(CASE WHEN @Arabic=1 THEN U.UOM_AR ELSE U.UOM END,'') UOM,
        P.UOM_ID, ISNULL(P.Packing,'') Packing,
        CAST(ISNULL(P.Ds_Qty,0) AS decimal(18,3)) Qty, CAST(ISNULL(P.freeqty,0) AS decimal(18,3)) FreeQty,
        CAST(COALESCE(P.Ds_Total,ISNULL(P.Ds_Qty,0)*ISNULL(P.Product_CostPrice,0)) AS decimal(18,3)) Amount,
        D.BusinessDate
    FROM dbo.POS_Purchase P
    CROSS APPLY (SELECT TOP(1) H.Ds_Date,H.Ds_DateNo,H.CreatedAt FROM dbo.POS_PurchaseHD H
        WHERE H.Doc_Type=P.Doc_Type AND H.Ds_TransNo=P.Ds_TransNo AND H.Store_Code=P.Store_Code
            AND ISNULL(H.SUPP_CODE,'')=ISNULL(P.SUPP_CODE,'') ORDER BY H.ID DESC) H
    CROSS APPLY (SELECT COALESCE(TRY_CONVERT(date,H.Ds_Date,23),TRY_CONVERT(date,H.Ds_Date,105),TRY_CONVERT(date,H.Ds_Date,103),
        TRY_CONVERT(date,CONVERT(varchar(8),H.Ds_DateNo),112),CONVERT(date,H.CreatedAt)) BusinessDate) D
    OUTER APPLY (SELECT TOP(1) Product_NameEng,Product_NameArb FROM dbo.POS_ITEM I WHERE I.Product_No=P.Ds_ProdID
        AND (NULLIF(LTRIM(RTRIM(I.Store_No)),'') IS NULL OR LTRIM(RTRIM(I.Store_No))=@Store)
        ORDER BY CASE WHEN LTRIM(RTRIM(I.Store_No))=@Store THEN 0 ELSE 1 END,I.id DESC) I
    OUTER APPLY (SELECT TOP(1) UOM,UOM_AR FROM dbo.POS_UOM WHERE UOM_ID=P.UOM_ID ORDER BY id) U
    WHERE P.Doc_Type=N'Purchase' AND LTRIM(RTRIM(P.Store_Code))=@Store
        AND D.BusinessDate>=@From AND D.BusinessDate<@Until
        AND (@Barcode='' OR LTRIM(RTRIM(P.Ds_BarCode))=@Barcode)
), Items AS (
    SELECT ProductCode,Barcode,MAX(ItemName) ItemName,MAX(UOM) UOM,Packing,
        SUM(Qty) PurchaseQty,SUM(FreeQty) FreeQty,SUM(Amount) PurchaseAmount,
        CAST(CASE WHEN SUM(Qty)=0 THEN 0 ELSE SUM(Amount)/SUM(Qty) END AS decimal(18,3)) AverageCost,
        MAX(BusinessDate) LastPurchase
    FROM Lines GROUP BY ProductCode,Barcode,UOM_ID,Packing
)
SELECT CAST(ROW_NUMBER() OVER(ORDER BY ProductCode,Barcode,Packing) AS int) Rank,
    ProductCode,Barcode,ItemName,UOM,Packing,PurchaseQty,FreeQty,AverageCost,PurchaseAmount,LastPurchase
FROM Items ORDER BY Rank;";
}
