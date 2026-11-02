using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using POS.Models;

namespace POS.Controllers
{
    public class StockReportController : Controller
    {
        // GET
        public ActionResult Index()
        {
            StockReportViewModel model = new StockReportViewModel();

            model.FinancialYears.Add(new SelectListItem()
            {
                Text = "2025-2026",
                Value = "2025-2026",
                Selected = true
            });

            model.FinancialYears.Add(new SelectListItem()
            {
                Text = "2024-2025",
                Value = "2024-2025"
            });

            model.ReportTypes.Add(new SelectListItem()
            {
                Text = "Item Code Wise",
                Value = "Item Code Wise",
                Selected = true
            });

            model.ReportTypes.Add(new SelectListItem()
            {
                Text = "Store Wise",
                Value = "Store Wise"
            });

            model.ReportTypes.Add(new SelectListItem()
            {
                Text = "Category Wise",
                Value = "Category Wise"
            });

            model.ReportTypes.Add(new SelectListItem()
            {
                Text = "Brand Wise",
                Value = "Brand Wise"
            });

            model.ReportMode = "Details";

            return View(model);
        }

        [HttpPost]
        public ActionResult Index(StockReportViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Generate Report
                // Pass values to RDLC or Crystal Report

                ViewBag.Message = "Report Generated Successfully.";
            }

            return View(model);
        }

        public ActionResult New()
        {
            return RedirectToAction("Index");
        }
    }
}