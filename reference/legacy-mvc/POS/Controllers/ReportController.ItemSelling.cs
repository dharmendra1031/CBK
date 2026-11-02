using Microsoft.Reporting.WebForms;
using POS.Models;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.Mvc;

public partial class ReportController
{
    [HttpGet]
    public ActionResult ItemSellingReport()
    {
        if (Session["UserName"] == null) return RedirectToAction("Index", "Home");
        var model = new ItemSellingReportViewModel();
        try { PrepareItemSellingFilters(model); }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Item selling filters failed: {0}", ex);
            ModelState.AddModelError("", InventoryReportText("Branches could not be loaded. Please retry.", "تعذر تحميل الفروع. يرجى المحاولة مجدداً."));
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult ItemSellingReport([Bind(Exclude = "DateFrom,DateTo")] ItemSellingReportViewModel model,
        [Bind(Prefix = "DateFrom")] string dateFromText = null,
        [Bind(Prefix = "DateTo")] string dateToText = null)
    {
        if (Session["UserName"] == null) return RedirectToAction("Index", "Home");
        // Parse with the invariant Gregorian calendar, including when the UI culture is Arabic.
        DateTime dateFrom, dateTo;
        if (!TryParseInventoryReportDate(dateFromText, out dateFrom))
            ModelState.AddModelError("DateFrom", InventoryReportText("Enter a valid Gregorian start date.", "أدخل تاريخ بداية ميلادياً صحيحاً."));
        else model.DateFrom = dateFrom.Date;
        if (!TryParseInventoryReportDate(dateToText, out dateTo))
            ModelState.AddModelError("DateTo", InventoryReportText("Enter a valid Gregorian end date.", "أدخل تاريخ نهاية ميلادياً صحيحاً."));
        else model.DateTo = dateTo.Date;
        if (model.ReportType != "top" && model.ReportType != "slow")
            ModelState.AddModelError("ReportType", "Select a valid report type.");
        if (model.DateFrom.Year < 1753 || model.DateTo.Year > 9998 || model.DateFrom.Date > model.DateTo.Date)
            ModelState.AddModelError("DateFrom", "Select a valid date range.");
        if (model.ItemLimit < 1 || model.ItemLimit > 500)
            ModelState.AddModelError("ItemLimit", "Number of items must be between 1 and 500.");
        try
        {
            PrepareItemSellingFilters(model);
            string storeCode, storeName, storeError;
            if (!TryResolveInventoryReportStore(model.StoreCode, out storeCode, out storeName, out storeError))
                ModelState.AddModelError("StoreCode", storeError);
            if (!ModelState.IsValid) return View(model);

            var data = new DataTable();
            using (var connection = new SqlConnection(strcon))
            using (var command = new SqlCommand(ItemSellingSql, connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.CommandTimeout = 120;
                command.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode;
                command.Parameters.Add("@From", SqlDbType.Date).Value = model.DateFrom.Date;
                command.Parameters.Add("@Until", SqlDbType.Date).Value = model.DateTo.Date.AddDays(1);
                command.Parameters.Add("@Slow", SqlDbType.Bit).Value = model.ReportType == "slow";
                command.Parameters.Add("@IncludeUnsold", SqlDbType.Bit).Value = model.IncludeUnsold;
                command.Parameters.Add("@Limit", SqlDbType.Int).Value = model.ItemLimit;
                command.Parameters.Add("@Arabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
                adapter.Fill(data);
            }
            using (var report = new LocalReport())
            {
                var slow = model.ReportType == "slow";
                report.ReportPath = Server.MapPath(slow ? "~/Reports/SlowSellingItems.rdlc" : "~/Reports/TopSellingItems.rdlc");
                report.DataSources.Add(new ReportDataSource("ItemSellingData", data));
                report.SetParameters(new[]
                {
                    new ReportParameter("Heading", InventoryReportText(slow ? "Slow Selling Items" : "Top Selling Items", slow ? "الأصناف بطيئة البيع" : "الأصناف الأكثر مبيعاً")),
                    new ReportParameter("Branch", storeCode + " — " + storeName),
                    new ReportParameter("Period", model.DateFrom.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture) + " — " + model.DateTo.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
                    new ReportParameter("Selection", InventoryReportText("First " + model.ItemLimit + " items · " + (slow ? "lowest" : "highest") + " net quantity" + (slow && model.IncludeUnsold ? " · includes unsold products" : ""), "أول " + model.ItemLimit + " صنف · حسب صافي الكمية")),
                    new ReportParameter("Arabic", IsInventoryReportArabic() ? "true" : "false"),
                    new ReportParameter("GeneratedBy", Convert.ToString(Session["UserName"]))
                });
                var bytes = report.Render("PDF");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                Response.AddHeader("Content-Disposition", "inline; filename=" + (slow ? "SlowSellingItems" : "TopSellingItems") + "_" + model.DateFrom.ToString("yyyyMMdd") + ".pdf");
                return File(bytes, "application/pdf");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Item selling report failed: {0}", ex);
            ModelState.AddModelError("", InventoryReportText("The report could not be generated. Please retry or contact your administrator.", "تعذر إنشاء التقرير. يرجى المحاولة مجدداً أو الاتصال بالمسؤول."));
            return View(model);
        }
    }

    private void PrepareItemSellingFilters(ItemSellingReportViewModel model)
    {
        ViewBag.lang = GetSessionValue();
        model.IsAdmin = IsInventoryReportAdmin();
        if (!model.IsAdmin)
        {
            model.StoreCode = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
            // Remove the submitted value so MVC cannot redisplay a forged branch selection.
            ModelState.Remove("StoreCode");
        }
        using (var connection = new SqlConnection(strcon))
        using (var command = new SqlCommand(@"SELECT Store_Code, Store_Name FROM dbo.POS_Stores_definition
            WHERE @Admin = 1 OR LTRIM(RTRIM(Store_Code)) = @Store ORDER BY Store_Name", connection))
        {
            command.Parameters.Add("@Admin", SqlDbType.Bit).Value = model.IsAdmin;
            command.Parameters.Add("@Store", SqlDbType.NVarChar, 20).Value = model.StoreCode ?? "";
            connection.Open();
            using (var reader = command.ExecuteReader())
            {
                model.Stores.Clear();
                while (reader.Read()) model.Stores.Add(new SelectListItem
                {
                    Value = Convert.ToString(reader[0]).Trim(),
                    Text = Convert.ToString(reader[0]).Trim() + " — " + Convert.ToString(reader[1])
                });
            }
        }
    }

    // Packing is the historical base-unit multiplier (UnitPer is a price percentage).
    // EXISTS avoids multiplying detail totals when legacy invoice headers are duplicated.
    internal const string ItemSellingSql = @"
;WITH Lines AS (
    SELECT LTRIM(RTRIM(NULLIF(T.Ds_ProdID,''))) AS ProductCode,
        COALESCE(NULLIF(T.Ds_PnameEng,''), T.Ds_PName, T.Ds_ProdID) AS ItemName,
        COALESCE(NULLIF(T.Ds_PName,''), T.Ds_PnameEng, T.Ds_ProdID) AS ArabicName,
        D.BusinessDate,
        CAST(ABS(ISNULL(T.Ds_Qty,0)) * CASE WHEN TRY_CONVERT(decimal(18,3),T.Packing)>0
            THEN TRY_CONVERT(decimal(18,3),T.Packing) ELSE 1 END AS decimal(18,3)) AS Qty,
        CAST(ABS(COALESCE(T.Ds_Total, T.Ds_Rate*T.Ds_Qty,0)) AS decimal(18,3)) AS Amount,
        CASE WHEN ISNULL(T.Ds_Rate,0)<0 OR ISNULL(T.Ds_Total,0)<0 OR ISNULL(T.Ds_Qty,0)<0 THEN 1 ELSE 0 END AS IsReturn
    FROM dbo.POS_DayTran T
    CROSS APPLY (SELECT COALESCE(TRY_CONVERT(date,T.Ds_Date,23), TRY_CONVERT(date,T.Ds_Date,105),
        TRY_CONVERT(date,T.Ds_Date,103), TRY_CONVERT(date,CONVERT(varchar(8),T.Ds_DateNo),112)) BusinessDate) D
    WHERE LTRIM(RTRIM(T.Store_No))=@StoreCode AND D.BusinessDate>=@From AND D.BusinessDate<@Until
        AND NULLIF(LTRIM(RTRIM(T.Ds_ProdID)),'') IS NOT NULL AND LTRIM(RTRIM(T.Ds_ProdID))<>'0'
        AND EXISTS (SELECT 1 FROM dbo.POS_DayMast H WHERE H.Store_No=T.Store_No
            AND H.Ds_PosNo=T.Ds_PosNo AND H.Ds_InvoiceNo=T.Ds_InvoiceNo AND ISNULL(H.Ds_Cancel,0)=0
            AND COALESCE(TRY_CONVERT(date,H.Ds_Date,23),TRY_CONVERT(date,H.Ds_Date,105),TRY_CONVERT(date,H.Ds_Date,103),
                TRY_CONVERT(date,CONVERT(varchar(8),H.Ds_DateNo),112))=D.BusinessDate)
), Sales AS (
    SELECT ProductCode, MAX(ItemName) ItemName, MAX(ArabicName) ArabicName,
        SUM(CASE WHEN IsReturn=0 THEN Qty ELSE 0 END) SoldQty,
        SUM(CASE WHEN IsReturn=1 THEN Qty ELSE 0 END) ReturnQty,
        SUM(CASE WHEN IsReturn=1 THEN -Qty ELSE Qty END) NetQty,
        SUM(CASE WHEN IsReturn=1 THEN -Amount ELSE Amount END) NetSales,
        MAX(CASE WHEN IsReturn=0 THEN BusinessDate END) LastSale
    FROM Lines GROUP BY ProductCode
), Catalog AS (
    SELECT LTRIM(RTRIM(Product_No)) ProductCode, Product_NameEng ItemName, Product_NameArb ArabicName,
        ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(Product_No))
            ORDER BY CASE WHEN LTRIM(RTRIM(Store_No))=@StoreCode THEN 0 ELSE 1 END,id DESC) Choice
    FROM dbo.POS_ITEM WHERE (NULLIF(LTRIM(RTRIM(Store_No)),'') IS NULL OR LTRIM(RTRIM(Store_No))=@StoreCode)
        AND NULLIF(LTRIM(RTRIM(Product_No)),'') IS NOT NULL AND LTRIM(RTRIM(Product_No))<>'0'
), Codes AS (
    SELECT ProductCode FROM Sales UNION SELECT ProductCode FROM Catalog WHERE Choice=1
), Items AS (
    SELECT K.ProductCode, COALESCE(NULLIF(CASE WHEN @Arabic=1 THEN C.ArabicName ELSE C.ItemName END,''),
            NULLIF(CASE WHEN @Arabic=1 THEN S.ArabicName ELSE S.ItemName END,''),C.ItemName,C.ArabicName,K.ProductCode) ItemName,
        ISNULL(S.SoldQty,0) SoldQty, ISNULL(S.ReturnQty,0) ReturnQty,
        ISNULL(S.NetQty,0) NetQty, ISNULL(S.NetSales,0) NetSales, S.LastSale
    FROM Codes K LEFT JOIN Catalog C ON C.ProductCode=K.ProductCode AND C.Choice=1
        LEFT JOIN Sales S ON S.ProductCode=K.ProductCode
    WHERE (@Slow=0 AND ISNULL(S.NetQty,0)>0)
        OR (@Slow=1 AND (@IncludeUnsold=1 OR ISNULL(S.SoldQty,0)>0))
)
SELECT TOP (@Limit) CAST(ROW_NUMBER() OVER (ORDER BY
    CASE WHEN @Slow=1 THEN NetQty END ASC, CASE WHEN @Slow=0 THEN NetQty END DESC,
    CASE WHEN @Slow=1 THEN NetSales END ASC, CASE WHEN @Slow=0 THEN NetSales END DESC, ProductCode) AS int) Rank,
    ProductCode, ItemName, SoldQty, ReturnQty, NetQty, NetSales, LastSale
FROM Items ORDER BY Rank;";
}
