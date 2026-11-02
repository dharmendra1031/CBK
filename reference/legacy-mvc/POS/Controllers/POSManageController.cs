using POS.Models;
using POS.Repository;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web;
using System.Web.Mvc;

namespace POS.Controllers
{

    public class POSManageController : Controller
    {
        private readonly GenericUnitOfWork _unitOfWork = new GenericUnitOfWork();

        public ActionResult Index()
        {
            if (Session["UserName"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            string lang = Convert.ToString(Session["lang"] ?? "en");
            ViewBag.lang = lang;
            SetLanguage(lang);

            string storeCode = Convert.ToString(Session["Storeno"] ?? Session["StoreCode"] ?? string.Empty).Trim();
            int posNo;
            if (!int.TryParse(Convert.ToString(Session["Posno"]), out posNo))
            {
                posNo = 0;
            }

            var orderList = _unitOfWork
                .GetRepositoryInstance<POS_TempDayTran>()
                .GetListParameter(x => x.Ds_PosNo == posNo && x.Store_No == storeCode)
                .OrderBy(x => x.Sno)
                .ToList();

            ViewData["OrderList"] = orderList;
            ViewBag.holdinv = GetHeldInvoiceNumbers(storeCode, posNo);

            var setup = _unitOfWork
                .GetRepositoryInstance<POS_AppSetup>()
                .GetListParameter(x => x.PosNo == posNo && x.store_code == storeCode)
                .FirstOrDefault();

            ViewBag.Qtylimit = setup == null ? 0 : setup.QtyLimit;
            ViewBag.shareholderlimt = setup == null ? 0 : setup.SHolderLimit;

            return View();
        }


        [HttpGet]
        [OutputCache(
    NoStore = true,
    Duration = 0,
    VaryByParam = "*"
)]
        public JsonResult CurrentState()
        {
            if (Session["UserName"] == null)
            {
                Response.StatusCode = 401;
                Response.TrySkipIisCustomErrors = true;

                return Json(
                    new
                    {
                        success = false,
                        message = "Session expired."
                    },
                    JsonRequestBehavior.AllowGet
                );
            }

            string lang =
                Convert.ToString(Session["lang"] ?? "en");

            ViewBag.lang = lang;
            ViewBag.Message = string.Empty;

            SetLanguage(lang);

            string storeCode = Convert.ToString(
                Session["Storeno"] ??
                Session["StoreCode"] ??
                string.Empty
            ).Trim();

            int posNo;

            if (!int.TryParse(
                Convert.ToString(Session["Posno"]),
                out posNo))
            {
                posNo = 0;
            }

            // Same existing repository query.
            // Save/update operation nahi hai.
            var orderList = _unitOfWork
                .GetRepositoryInstance<POS_TempDayTran>()
                .GetListParameter(
                    x => x.Ds_PosNo == posNo &&
                         x.Store_No == storeCode)
                .OrderBy(x => x.Sno)
                .ToList();

            // Same existing setup query.
            var setup = _unitOfWork
                .GetRepositoryInstance<POS_AppSetup>()
                .GetListParameter(
                    x => x.PosNo == posNo &&
                         x.store_code == storeCode)
                .FirstOrDefault();

            string orderHtml = RenderPartialViewToString(
                "~/Views/Dashboard/_OrderListPartial.cshtml",
                orderList
            );

            return Json(
                new
                {
                    success = true,
                    orderHtml = orderHtml,

                    qtyLimit =
                        setup == null
                            ? 0
                            : setup.QtyLimit,

                    shareholderLimit =
                        setup == null
                            ? 0
                            : setup.SHolderLimit
                },
                JsonRequestBehavior.AllowGet
            );
        }


        private string RenderPartialViewToString(
    string partialViewName,
    object model)
        {
            var viewResult =
                ViewEngines.Engines.FindPartialView(
                    ControllerContext,
                    partialViewName
                );

            if (viewResult.View == null)
            {
                throw new InvalidOperationException(
                    "Partial view not found: " +
                    partialViewName
                );
            }

            using (var writer = new StringWriter())
            {
                var childViewData =
                    new ViewDataDictionary(ViewData);

                childViewData.Model = model;

                try
                {
                    var viewContext = new ViewContext(
                        ControllerContext,
                        viewResult.View,
                        childViewData,
                        TempData,
                        writer
                    );

                    viewResult.View.Render(
                        viewContext,
                        writer
                    );

                    return writer.ToString();
                }
                finally
                {
                    viewResult.ViewEngine.ReleaseView(
                        ControllerContext,
                        viewResult.View
                    );
                }
            }
        }

        private List<string> GetHeldInvoiceNumbers(string storeCode, int posNo)
        {
            return _unitOfWork
                .GetRepositoryInstance<POS_HoldInvoice>()
                .GetListParameter(x => x.Store_No == storeCode && x.Ds_PosNo == posNo)
                .Select(x => x.Ds_HoldNo)
                .Distinct()
                .ToList()
                .Select(x => Convert.ToString(x))
                .ToList();
        }

        private void SetLanguage(string lang)
        {
            Session["lang"] = lang;

            CultureInfo culture;
            try
            {
                culture = new CultureInfo(lang);
            }
            catch (CultureNotFoundException)
            {
                culture = new CultureInfo(lang.StartsWith("arb", StringComparison.OrdinalIgnoreCase) ? "ar" : "en");
            }

            Thread.CurrentThread.CurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
        }
    }

}