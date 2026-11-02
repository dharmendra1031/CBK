using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using POS.Models;

namespace POS.Controllers
{
    public class BusinessDashboardController : Controller
    {
        private readonly POSDBMEntities db = new POSDBMEntities();

        // Session roles are the same roles used by the inventory and shared navigation.
        public ActionResult Index(string branch, string period = "month", string month = null,
            string from = null, string to = null)
        {
            if (Session["UserName"] == null) return RedirectToAction("Index", "Home");
            var role = Convert.ToString(Session["usertype"]).Trim();
            var model = new BusinessDashboardViewModel
            {
                IsAdmin = role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                          role.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase),
                Period = period == "range" ? "range" : period == "today" ? "today" : "month",
                From = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
                To = DateTime.Today
            };
            ViewBag.lang = Convert.ToString(Session["lang"] ?? "en");
            if (model.Period == "today") model.From = model.To;
            else if (model.Period == "month")
            {
                DateTime selected;
                if (!string.IsNullOrEmpty(month))
                {
                    if (!DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out selected) || selected.Year < 1753 || selected.Year > 9998)
                        model.Error = "Please select a valid month.";
                    else { model.From = selected; model.To = selected.AddMonths(1).AddDays(-1); }
                }
            }
            else
            {
                DateTime start, end;
                if (!DateTime.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out start) ||
                    !DateTime.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out end) ||
                    start.Year < 1753 || end.Year > 9998 || end < start || (end - start).TotalDays > 366)
                    model.Error = "Select a valid date range of up to 367 days.";
                else { model.From = start; model.To = end; }
            }
            model.Month = model.From.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            // Never accept a user's requested branch; resolve it from the authenticated session.
            var loginBranch = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
            model.Branch = model.IsAdmin && !string.IsNullOrWhiteSpace(branch) ? branch.Trim() : loginBranch;
            try
            {
                // Header uses company setup for the selected branch, preferring the signed-in POS.
                short currentPos;
                short.TryParse(Convert.ToString(Session["Posno"]), out currentPos);
                var company = db.POS_AppCompany.AsNoTracking()
                    .Where(x => x.Store_Code.Trim() == model.Branch)
                    .OrderByDescending(x => x.PosNo == currentPos).ThenBy(x => x.PosNo)
                    .Select(x => new { x.CompanyName, x.CompanyNameArb }).FirstOrDefault();
                bool arabicCompany = Convert.ToString(Session["lang"] ?? "en").StartsWith("ar", StringComparison.OrdinalIgnoreCase);
                ViewBag.DashboardCompanyName = company == null ? "" :
                    (arabicCompany
                        ? (string.IsNullOrWhiteSpace(company.CompanyNameArb) ? company.CompanyName : company.CompanyNameArb)
                        : (string.IsNullOrWhiteSpace(company.CompanyName) ? company.CompanyNameArb : company.CompanyName));
                var stores = db.POS_Stores_definition.AsNoTracking()
                    .Where(x => model.IsAdmin || x.Store_Code.Trim() == model.Branch)
                    .OrderBy(x => x.Store_Name).ToList();
                model.Branches = stores.Select(x => new SelectListItem
                {
                    Value = (x.Store_Code ?? "").Trim(),
                    Text = (x.Store_Code ?? "").Trim() + " — " + x.Store_Name
                }).ToList();
                var store = stores.FirstOrDefault(x => (x.Store_Code ?? "").Trim() == model.Branch);
                if (store == null) model.Error = "Your branch is unavailable. Please select a valid branch or sign in again.";
                else model.BranchName = store.Store_Name;
                if (model.Error == null)
                {
                    // Item creation currently maintains a shared catalog (blank Store_No).
                    // Include shared items plus branch-specific items without double-counting codes.
                    model.Products = db.POS_ITEM.AsNoTracking()
                        .Where(x => (x.Store_No == null || x.Store_No.Trim() == "" || x.Store_No.Trim() == model.Branch)
                            && x.Product_No != null && x.Product_No.Trim() != "")
                        .Select(x => x.Product_No.Trim()).Distinct().Count();
                    var sales = db.Database.SqlQuery<DashboardDay>(SalesSql, Parameters(model)).ToList();
                    var purchases = db.Database.SqlQuery<DashboardDay>(PurchaseSql, Parameters(model)).ToList();
                    for (var day = model.From; day <= model.To; day = day.AddDays(1))
                    {
                        var row = sales.FirstOrDefault(x => x.Date == day) ?? new DashboardDay { Date = day };
                        var purchase = purchases.FirstOrDefault(x => x.Date == day);
                        if (purchase != null) { row.Purchases = purchase.Purchases; row.PurchaseReturns = purchase.PurchaseReturns; }
                        model.Days.Add(row);
                    }
                    model.Invoices = db.Database.SqlQuery<DashboardInvoice>(RecentSql, Parameters(model)).ToList();
                    model.TodaySales = db.Database.SqlQuery<decimal>(TodaySql,
                        new SqlParameter("@branch", model.Branch),
                        new SqlParameter("@today", SqlDbType.Date) { Value = DateTime.Today }).Single();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Business dashboard: {0}", ex);
                model.Error = "Dashboard data could not be loaded. Please retry or contact your administrator.";
                // A failed query must never look like a legitimate zero-sales dashboard.
                model.Days.Clear(); model.Invoices.Clear();
            }
            return View(model);
        }

        private static object[] Parameters(BusinessDashboardViewModel model)
        {
            return new object[] { new SqlParameter("@branch", model.Branch),
                new SqlParameter("@from", SqlDbType.Date) { Value = model.From },
                new SqlParameter("@until", SqlDbType.Date) { Value = model.To.AddDays(1) } };
        }

        // Legacy records use text dates. Explicit formats avoid server-language dependent dates.
        private const string SalesDate = @"COALESCE(TRY_CONVERT(date, Ds_Date, 23),
            TRY_CONVERT(date, Ds_Date, 105), TRY_CONVERT(date, Ds_Date, 103),
            TRY_CONVERT(date, CONVERT(varchar(8), Ds_DateNo), 112))";
        private const string SalesSource = @" FROM dbo.POS_DayMast
            CROSS APPLY (SELECT " + SalesDate + @" AS BusinessDate) dates
            WHERE LTRIM(RTRIM(Store_No)) = @branch AND ISNULL(Ds_Cancel,0) = 0 ";
        private const string SalesSql = @"SELECT BusinessDate AS Date,
            CAST(0 AS decimal(18,3)) AS Purchases, CAST(0 AS decimal(18,3)) AS PurchaseReturns,
            SUM(CASE WHEN Ds_Amount > 0 THEN Ds_Amount ELSE 0 END) AS GrossSales,
            SUM(CASE WHEN Ds_Amount < 0 THEN -Ds_Amount ELSE 0 END) AS Returns,
            SUM(ISNULL(Ds_Cash,0)) AS Cash,
            SUM(ISNULL(Ds_Knet,0) + ISNULL(Ds_Visa,0) + ISNULL(Ds_Master,0) + ISNULL(Ds_AmEx,0)) AS Card,
            SUM(CASE WHEN Ds_Amount > 0 THEN 1 ELSE 0 END) AS InvoiceCount " + SalesSource + @"
            AND BusinessDate >= @from AND BusinessDate < @until GROUP BY BusinessDate";
        private const string TodaySql = "SELECT COALESCE(SUM(Ds_Amount),0) " + SalesSource + " AND BusinessDate = @today";
        private const string RecentSql = @"SELECT TOP (10) BusinessDate AS Date, Ds_Time AS Time,
            Ds_InvoiceNo AS Number, Ds_PosNo AS Pos, Ds_Cashier AS Cashier,
            Ds_PayMode AS Payment, ISNULL(Ds_Amount,0) AS Amount " + SalesSource + @"
            AND BusinessDate >= @from AND BusinessDate < @until
            ORDER BY BusinessDate DESC, Ds_Time DESC, id DESC";
        private const string PurchaseSql = @"SELECT BusinessDate AS Date,
            CAST(0 AS decimal(18,3)) AS GrossSales, CAST(0 AS decimal(18,3)) AS Returns,
            CAST(0 AS decimal(18,3)) AS Cash, CAST(0 AS decimal(18,3)) AS Card, 0 AS InvoiceCount,
            SUM(CASE WHEN Doc_Type = N'Purchase' THEN ISNULL(NetTotal,0) ELSE 0 END) AS Purchases,
            SUM(CASE WHEN Doc_Type = N'Purchase Return' THEN ABS(ISNULL(NetTotal,0)) ELSE 0 END) AS PurchaseReturns
            FROM dbo.POS_PurchaseHD CROSS APPLY (SELECT COALESCE(TRY_CONVERT(date, Ds_Date, 23),
                TRY_CONVERT(date, Ds_Date, 105), TRY_CONVERT(date, Ds_Date, 103),
                TRY_CONVERT(date, CONVERT(varchar(8), Ds_DateNo), 112), CONVERT(date, CreatedAt)) AS BusinessDate) dates
            WHERE LTRIM(RTRIM(Store_Code)) = @branch AND Doc_Type IN (N'Purchase', N'Purchase Return')
            AND BusinessDate >= @from AND BusinessDate < @until GROUP BY BusinessDate";

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
