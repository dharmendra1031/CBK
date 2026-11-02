using POS.Models;
using POS.Repository;
using System;
using System.Collections.Generic;
using System.Data.Entity.Core.Objects;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;
using System.Web.Mvc;

namespace POS.Controllers
{
    public class SupplierController : Controller
    {
        public GenericUnitOfWork _unitOfWork = new GenericUnitOfWork();
        private object db;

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
        public ActionResult Index()
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            using (var db = new POSDBMEntities())
            {
                var data = db.POS_Suppliers.OrderByDescending(x => x.SUPP_CODE).ToList();
                ViewData["result"] = data;
                return View();
            }
        }

        [HttpPost]
        public ActionResult Index(POS_Suppliers obj)
        {
            using (var db = new POSDBMEntities())
            {
                // Normalize input
                var suppName = (obj.SUPP_NAME ?? "").Trim().ToLower();
                var suppNameEng = (obj.SUPP_NAME_ENG ?? "").Trim().ToLower();

                // ✅ SUPP_NAME duplicate (including cross check)
                var suppNameExists = db.POS_Suppliers.Any(x =>
                    x.SUPP_CODE != obj.SUPP_CODE &&
                    (
                        (x.SUPP_NAME ?? "").ToLower() == suppName ||
                        (x.SUPP_NAME_ENG ?? "").ToLower() == suppName
                    )
                );

                // ✅ SUPP_NAME_ENG duplicate (including cross check)
                var suppNameEngExists = db.POS_Suppliers.Any(x =>
                    x.SUPP_CODE != obj.SUPP_CODE &&
                    (
                        (x.SUPP_NAME_ENG ?? "").ToLower() == suppNameEng ||
                        (x.SUPP_NAME ?? "").ToLower() == suppNameEng
                    )
                );

                // ✅ Phone duplicate check
                var phoneExists = db.POS_Suppliers.Any(x =>
                    x.Phone == obj.Phone &&
                    x.SUPP_CODE != obj.SUPP_CODE
                );

                // ================= EDIT MODE =================
                if (obj.IsEditMode == "true")
                {
                    if (suppNameExists || suppNameEngExists || phoneExists)
                    {
                        List<string> errors = new List<string>();

                        if (suppNameExists)
                            errors.Add("Supplier Name already exists");

                        if (suppNameEngExists)
                            errors.Add("Supplier Name Eng already exists");

                        if (phoneExists)
                            errors.Add("PhoneNoAlready");

                        ViewBag.Error = string.Join(", ", errors);

                        var list1 = db.POS_Suppliers
                                      .OrderByDescending(x => x.SUPP_CODE)
                                      .ToList();

                        return PartialView("_SupplierPartial", list1);
                    }

                    var exist = db.POS_Suppliers
                                  .FirstOrDefault(x => x.SUPP_CODE == obj.SUPP_CODE);

                    if (exist != null)
                    {
                        exist.SUPP_NAME = obj.SUPP_NAME;
                        exist.SUPP_NAME_ENG = obj.SUPP_NAME_ENG;
                        exist.Phone = obj.Phone;

                        db.SaveChanges();
                        ViewBag.Message = "Updated Successfully";
                    }

                    var list = db.POS_Suppliers
                                 .OrderByDescending(x => x.SUPP_CODE)
                                 .ToList();

                    return PartialView("_SupplierPartial", list);
                }

                // ================= CREATE MODE =================
                else
                {
                    if (suppNameExists || suppNameEngExists || phoneExists)
                    {
                        List<string> errors = new List<string>();

                        if (suppNameExists)
                            errors.Add("Supplier Name already exists");

                        if (suppNameEngExists)
                            errors.Add("Supplier Name Eng already exists");

                        if (phoneExists)
                            errors.Add("PhoneNoAlready");

                        ViewBag.Error = string.Join(", ", errors);

                        var list1 = db.POS_Suppliers
                                      .OrderByDescending(x => x.SUPP_CODE)
                                      .ToList();

                        return PartialView("_SupplierPartial", list1);
                    }

                    db.POS_Suppliers.Add(obj);
                    db.SaveChanges();

                    ViewBag.Message = "Saved Successfully";

                    var list = db.POS_Suppliers
                                 .OrderByDescending(x => x.SUPP_CODE)
                                 .ToList();

                    return PartialView("_SupplierPartial", list);
                }
            }
        }

        //public ActionResult BindSuppCode(string id)
        //{
        //    using (var db = new POSDBMEntities())
        //    {
        //        int max = 1;

        //        var codes = db.POS_Suppliers
        //                      .Where(x => x.SUPP_CODE != null)
        //                      .Select(x => x.SUPP_CODE)
        //                      .ToList();

        //        if (codes.Count > 0)
        //        {
        //            max = codes
        //                .Select(x => int.TryParse(x, out int val) ? val : 0)
        //                .Max() + 1;
        //        }

        //        return Json(max.ToString(), JsonRequestBehavior.AllowGet);
        //    }
        //}

        [HttpGet]
        public ActionResult BindSuppCode(string id)
        {
            using (var db = new POSDBMEntities())
            {
                int max = 0;

                var codes = db.POS_Suppliers
                              .Where(x => x.SUPP_CODE != null)
                              .Select(x => x.SUPP_CODE)
                              .ToList();

                if (codes.Count > 0)
                {
                    max = codes
                        .Select(x => int.TryParse(x, out int val) ? val : 0)
                        .Max();
                }

                int nextNumber = max + 1;

                string newCode = nextNumber.ToString("D4");

                return Json(newCode, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpPost]
        public ActionResult Delete(string[] deleteSupp)
        {
            using (var db = new POSDBMEntities())
            {
                ViewBag.Message = string.Empty;
                foreach (var id in deleteSupp)
                {
                    var data = db.POS_Purchase.FirstOrDefault(x => x.SUPP_CODE == id);
                    if (data == null)
                    {
                        var supp = db.POS_Suppliers.FirstOrDefault(x => x.SUPP_CODE == id);
                        db.POS_Suppliers.Remove(supp);
                        ViewBag.Message = "Deleted Successfully";
                    }
                }

                db.SaveChanges();


                var list = db.POS_Suppliers.OrderByDescending(x => x.SUPP_CODE).ToList();
                return PartialView("_SupplierPartial", list);
            }
        }

        public ActionResult GetSupplier(string SuppCode)
        {
            var data = _unitOfWork.GetRepositoryInstance<POS_Suppliers>()
                .GetListParameter(x => x.SUPP_CODE == SuppCode.ToString())
                .FirstOrDefault();

            return Json(data, JsonRequestBehavior.AllowGet);
        }

        public ActionResult SuppSearch(string SuppSearch)
        {
            var list = _unitOfWork.GetRepositoryInstance<POS_Suppliers>()
                .GetListParameter(x =>
                    x.SUPP_NAME.Contains(EntityFunctions.AsUnicode(SuppSearch)) ||
                    x.SUPP_NAME_ENG.Contains(SuppSearch) ||
                    x.SUPP_CODE.Contains(SuppSearch) ||
                    x.Phone.Contains(SuppSearch))
                .ToList();

            return PartialView("_SupplierPartial", list);
        }
    }
}