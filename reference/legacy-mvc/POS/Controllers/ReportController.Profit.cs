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
    public ActionResult ProfitReport()
    {
        if (Session["UserName"] == null) return RedirectToAction("Index", "Home");
        var model = new ProfitReportViewModel();
        try { PrepareItemWisePurchase(model); }
        catch (Exception ex) { System.Diagnostics.Trace.TraceError("Profit report filters: {0}", ex); ModelState.AddModelError("", InventoryReportText("Branch could not be loaded. Please retry.", "تعذر تحميل الفرع. يرجى المحاولة مجدداً.")); }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult ProfitReport([Bind(Include = "StoreCode,Barcode")] ProfitReportViewModel model,
        [Bind(Prefix = "DateFrom")] string dateFrom, [Bind(Prefix = "DateTo")] string dateTo)
    {
        if (Session["UserName"] == null) return RedirectToAction("Index", "Home");
        DateTime start, end;
        if (!TryParseInventoryReportDate(dateFrom, out start) || start.Year < 1753 || start.Year > 9998)
            ModelState.AddModelError("DateFrom", InventoryReportText("Enter a valid Gregorian start date.", "أدخل تاريخ بداية ميلادياً صحيحاً."));
        else model.DateFrom = start.Date;
        if (!TryParseInventoryReportDate(dateTo, out end) || end.Year < 1753 || end.Year > 9998)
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
            using (var command = new SqlCommand(ProfitReportSql, connection))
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
                report.ReportPath = Server.MapPath("~/Reports/ProfitReport.rdlc");
                report.DataSources.Add(new ReportDataSource("ProfitData", data));
                report.SetParameters(new[] {
                    new ReportParameter("CompanyName", company[0]),
                    new ReportParameter("CompanyAddress", company[1]),
                    new ReportParameter("Heading", InventoryReportText("Profit Report", "تقرير الأرباح")),
                    new ReportParameter("Branch", model.StoreCode + " — " + model.StoreName),
                    new ReportParameter("Period", model.DateFrom.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture) + " — " + model.DateTo.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
                    new ReportParameter("Selection", model.Barcode == "" ? InventoryReportText("All items · gross profit", "جميع الأصناف · إجمالي الربح") : model.Barcode + " — " + model.ItemName),
                    new ReportParameter("Arabic", IsInventoryReportArabic() ? "true" : "false"),
                    new ReportParameter("GeneratedBy", Convert.ToString(Session["UserName"])) });
                var pdf = report.Render("PDF");
                Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
                Response.AddHeader("Content-Disposition", "inline; filename=ProfitReport.pdf");
                return File(pdf, "application/pdf");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Profit report: {0}", ex);
            ModelState.AddModelError("", InventoryReportText("The report could not be generated. Please retry or contact your administrator.", "تعذر إنشاء التقرير. يرجى المحاولة مجدداً أو الاتصال بالمسؤول."));
            return View(model);
        }
    }

    // Ds_Cost is the recorded LINE TOTAL. Returns reverse both sales and cost.
    internal const string ProfitReportSql = @"
;WITH Lines AS (
 SELECT T.Ds_ProdID ProductCode,LTRIM(RTRIM(T.Ds_BarCode)) Barcode,
 COALESCE(NULLIF(CASE WHEN @Arabic=1 THEN T.Ds_PName ELSE T.Ds_PnameEng END,''),NULLIF(T.Ds_PnameEng,''),NULLIF(T.Ds_PName,''),T.Ds_ProdID) ItemName,
 ISNULL(CASE WHEN @Arabic=1 THEN U.UOM_AR ELSE U.UOM END,'') UOM,T.UOM_ID,ISNULL(T.Packing,'') Packing,
 CAST(ABS(ISNULL(T.Ds_Qty,0)) AS decimal(18,3)) Qty,
 CAST(ABS(COALESCE(T.Ds_Total,T.Ds_Rate*T.Ds_Qty,0)) AS decimal(18,3)) Amount,
 CAST(ABS(COALESCE(T.Ds_Cost,T.Product_CostPrice,0)) AS decimal(18,3)) Cost,
 CASE WHEN ISNULL(T.Ds_Rate,0)<0 OR ISNULL(T.Ds_Total,0)<0 OR ISNULL(T.Ds_Qty,0)<0 OR H.Ds_Amount<0 THEN 1 ELSE 0 END IsReturn
 FROM dbo.POS_DayTran T
 CROSS APPLY (SELECT COALESCE(TRY_CONVERT(date,T.Ds_Date,23),TRY_CONVERT(date,T.Ds_Date,105),TRY_CONVERT(date,T.Ds_Date,103),TRY_CONVERT(date,CONVERT(varchar(8),T.Ds_DateNo),112)) BusinessDate) D
 CROSS APPLY (SELECT TOP(1) M.Ds_Amount FROM dbo.POS_DayMast M
 WHERE M.Store_No=T.Store_No AND M.Ds_PosNo=T.Ds_PosNo AND M.Ds_InvoiceNo=T.Ds_InvoiceNo
 AND ISNULL(M.Ds_Cancel,0)=0 AND COALESCE(TRY_CONVERT(date,M.Ds_Date,23),TRY_CONVERT(date,M.Ds_Date,105),TRY_CONVERT(date,M.Ds_Date,103),TRY_CONVERT(date,CONVERT(varchar(8),M.Ds_DateNo),112))=D.BusinessDate ORDER BY M.id DESC) H
 OUTER APPLY (SELECT TOP(1) UOM,UOM_AR FROM dbo.POS_UOM WHERE UOM_ID=T.UOM_ID ORDER BY id) U
 WHERE LTRIM(RTRIM(T.Store_No))=@Store AND D.BusinessDate>=@From AND D.BusinessDate<@Until
 AND NULLIF(LTRIM(RTRIM(T.Ds_ProdID)),'') IS NOT NULL AND LTRIM(RTRIM(T.Ds_ProdID))<>'0'
 AND (@Barcode='' OR LTRIM(RTRIM(T.Ds_BarCode))=@Barcode)
), Items AS (
 SELECT ProductCode,Barcode,MAX(ItemName) ItemName,MAX(UOM) UOM,Packing,
 SUM(CASE WHEN IsReturn=1 THEN -Qty ELSE Qty END) NetQty,
 SUM(CASE WHEN IsReturn=1 THEN -Amount ELSE Amount END) NetSales,
 SUM(CASE WHEN IsReturn=1 THEN -Cost ELSE Cost END) NetCost
 FROM Lines GROUP BY ProductCode,Barcode,UOM_ID,Packing
)
SELECT CAST(ROW_NUMBER() OVER(ORDER BY ProductCode,Barcode,UOM,Packing) AS int) Rank,*,
 CAST(NetCost/NULLIF(NetQty,0) AS decimal(18,3)) CostPrice,
 CAST(NetSales/NULLIF(NetQty,0) AS decimal(18,3)) SalePrice,
 NetSales-NetCost GrossProfit,
 CAST((NetSales-NetCost)*100.0/NULLIF(NetSales,0) AS decimal(18,3)) Margin
FROM Items ORDER BY Rank;";
}
