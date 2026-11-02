
using POS.Models;
using POS.Repository;
using System;
using System.Collections.Generic;
using System.Data.Entity.Core.Objects;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Web;
using System.Web.Mvc;

namespace POS.Controllers
{
    public class SubgruopController : Controller
    {

        public GenericUnitOfWork _unitOfWork = new GenericUnitOfWork();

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
        // GET: Subgruop
        public ActionResult Index()
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            using (var contaxt = new POSDBMEntities())
            {
                ViewData["Group"] = GetSelectListGroup();
                var data = contaxt.POS_SubGroup.OrderByDescending(x => x.SubGroupID).ToList();
                ViewData["result"] = data;
                return View();
            }
        }


        //[HttpPost]
        //public ActionResult Index(POS_SubGroup TGroup)
        //{
        //    string lang = GetSessionValue();
        //    ViewBag.lang = lang;
        //    setlang(lang);

        //    using (var contaxt = new POSDBMEntities())
        //    {
        //        var eng = (TGroup.SubGroupName ?? "").Trim().ToLower();
        //        var arb = (TGroup.SubGroupNamearb ?? "").Trim().ToLower();

        //        var duplicate = contaxt.POS_SubGroup
        //        .Where(x =>
        //            x.GroupCode == TGroup.GroupCode &&   // 👉 same group me check
        //            new[] {
        //(x.SubGroupName ?? "").Trim().ToLower(),
        //(x.SubGroupNamearb ?? "").Trim().ToLower()
        //            }
        //            .Any(name => name == eng || name == arb)
        //            && x.SubGroupCode != TGroup.SubGroupCode   // 👉 current record exclude
        //        )
        //        .FirstOrDefault();

        //        //var gruopcoderesult = _unitOfWork.GetRepositoryInstance<T_GROUP>().GetListParameter(x => x.GROUP_CODE == obj.GroupCode).FirstOrDefault();
        //        var groupcode=int.Parse(TGroup.GroupCode);
        //        var groupresult= contaxt.POS_GROUP.Where(x => x.GROUP_CODE == groupcode).FirstOrDefault();
        //        var data1 = contaxt.POS_SubGroup.Where(x =>x.SubGroupCode==TGroup.SubGroupCode &&   x.GroupCode==TGroup.GroupCode && ( x.SubGroupName == TGroup.SubGroupName ||x.SubGroupNamearb== EntityFunctions.AsUnicode(TGroup.SubGroupNamearb))).FirstOrDefault();
        //        if (data1 != null)
        //        {
        //            var listitem = contaxt.POS_SubGroup.Where(y =>y.SubGroupCode==TGroup.SubGroupCode &&  y.GroupCode==TGroup.GroupCode && (y.SubGroupName == TGroup.SubGroupName || y.SubGroupNamearb == EntityFunctions.AsUnicode(TGroup.SubGroupNamearb))).FirstOrDefault();
        //            {
        //                listitem.SubGroupName = TGroup.SubGroupName;
        //                listitem.SubGroupNamearb = TGroup.SubGroupNamearb;
        //                listitem.Groupname = groupresult.GROUP_NAME_ENG;
        //                listitem.GroupnameArb = groupresult.GROUP_NAME_Arb;
        //                listitem.CreatedBy = Session["UserName"].ToString();
        //                listitem.CreatedDate = DateTime.Now.ToString("yyyy-MM-dd");
        //                listitem.CreatedDateNo = DateTime.Now.ToString("yyyyMMdd");
        //            }
        //            contaxt.SaveChanges();
        //            ViewBag.Message = "SubGroup Update Successfully!!!";               
        //            var alllist = contaxt.POS_SubGroup.OrderByDescending(x => x.SubGroupID).ToList();
        //            ViewData["result"] = alllist;
        //            //return Json(TGroup, JsonRequestBehavior.AllowGet);
        //            return PartialView("_SubgroupPartial", alllist);
        //        }

        //        var data = new POS_SubGroup();
        //        {
        //            data.SubGroupCode = TGroup.SubGroupCode;
        //            data.SubGroupName = TGroup.SubGroupName;
        //            data.SubGroupNamearb = TGroup.SubGroupNamearb;
        //            data.GroupCode = TGroup.GroupCode;
        //            data.Groupname = groupresult.GROUP_NAME_ENG;
        //            data.GroupnameArb= groupresult.GROUP_NAME_Arb;
        //            data.CreatedBy = Session["UserName"].ToString();
        //            data.CreatedDate = DateTime.Now.ToString("yyyy-MM-dd");
        //            data.CreatedDateNo = DateTime.Now.ToString("yyyyMMdd");
        //        }
        //        contaxt.POS_SubGroup.Add(data);
        //        contaxt.SaveChanges();
        //        ViewBag.Message = "SubGroup Saved Successfully!!!!";
        //        var list = contaxt.POS_SubGroup.OrderByDescending(x => x.SubGroupID).ToList();
        //        ViewData["result"] = list;
        //        //return Json(TGroup, JsonRequestBehavior.AllowGet);
        //        return PartialView("_SubgroupPartial", list);
        //    };

        //}
        [HttpPost]
        public ActionResult Index(POS_SubGroup TGroup)
        {
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);

            using (var contaxt = new POSDBMEntities())
            {
         
                var eng = (TGroup.SubGroupName ?? "").Trim().ToLower();
                var arb = (TGroup.SubGroupNamearb ?? "").Trim().ToLower();

                var duplicate = contaxt.POS_SubGroup
                .Where(x =>
                    x.GroupCode == TGroup.GroupCode &&
                    new[] {
                (x.SubGroupName ?? "").Trim().ToLower(),
                (x.SubGroupNamearb ?? "").Trim().ToLower()
                    }
                    .Any(name => name == eng || name == arb)
                    && x.SubGroupCode != TGroup.SubGroupCode
                )
                .FirstOrDefault();

           
                if (duplicate != null)
                {
                    ViewBag.Error = "SubGroup Name Already Exists!";

                    var listdup = contaxt.POS_SubGroup.OrderByDescending(x => x.SubGroupID).ToList();
                    ViewData["result"] = listdup;
                    return PartialView("_SubgroupPartial", listdup);
                }

                var groupcode = int.Parse(TGroup.GroupCode);
                var groupresult = contaxt.POS_GROUP.Where(x => x.GROUP_CODE == groupcode).FirstOrDefault();

                //var data1 = contaxt.POS_SubGroup.Where(x => x.SubGroupCode == TGroup.SubGroupCode && x.GroupCode == TGroup.GroupCode && (x.SubGroupName == TGroup.SubGroupName || x.SubGroupNamearb == EntityFunctions.AsUnicode(TGroup.SubGroupNamearb))).FirstOrDefault();
                //if (data1 != null)
                //{
                //    var listitem = contaxt.POS_SubGroup.Where(y => y.SubGroupCode == TGroup.SubGroupCode && y.GroupCode == TGroup.GroupCode && (y.SubGroupName == TGroup.SubGroupName || y.SubGroupNamearb == EntityFunctions.AsUnicode(TGroup.SubGroupNamearb))).FirstOrDefault();
                //    {
                //        listitem.SubGroupName = TGroup.SubGroupName;
                //        listitem.SubGroupNamearb = TGroup.SubGroupNamearb;
                //        listitem.Groupname = groupresult.GROUP_NAME_ENG;
                //        listitem.GroupnameArb = groupresult.GROUP_NAME_Arb;
                //        listitem.CreatedBy = Session["UserName"].ToString();
                //        listitem.CreatedDate = DateTime.Now.ToString("yyyy-MM-dd");
                //        listitem.CreatedDateNo = DateTime.Now.ToString("yyyyMMdd");
                //    }
                //    contaxt.SaveChanges();
                //    ViewBag.Message = "SubGroup Update Successfully!!!";
                //    var alllist = contaxt.POS_SubGroup.OrderByDescending(x => x.SubGroupID).ToList();
                //    ViewData["result"] = alllist;
                //    return PartialView("_SubgroupPartial", alllist);
                //}
                // ✅ EDIT MODE CHECK
                if (TGroup.IsEditMode == "true")
                {
                    var existing = contaxt.POS_SubGroup
                        .FirstOrDefault(x => x.SubGroupCode == TGroup.SubGroupCode);

                    if (existing != null)
                    {
                        existing.SubGroupName = TGroup.SubGroupName;
                        existing.SubGroupNamearb = TGroup.SubGroupNamearb;
                        existing.GroupCode = TGroup.GroupCode;
                        existing.Groupname = groupresult.GROUP_NAME_ENG;
                        existing.GroupnameArb = groupresult.GROUP_NAME_Arb;
                        existing.CreatedBy = Session["UserName"].ToString();
                        existing.CreatedDate = DateTime.Now.ToString("yyyy-MM-dd");
                        existing.CreatedDateNo = DateTime.Now.ToString("yyyyMMdd");
                        contaxt.SaveChanges();

                        lang = GetSessionValue();

                        ViewBag.Message = (lang == "arb")
                            ? "تم المجموعة الفرعية المجموعة بنجاح!"
                            : "Sub-Group Updated Successfully!";

                        var alllist = contaxt.POS_SubGroup.OrderByDescending(x => x.SubGroupID).ToList();
                        return PartialView("_SubgroupPartial", alllist);
                    }
                }

                var data = new POS_SubGroup();
                {
                    data.SubGroupCode = TGroup.SubGroupCode;
                    data.SubGroupName = TGroup.SubGroupName;
                    data.SubGroupNamearb = TGroup.SubGroupNamearb;
                    data.GroupCode = TGroup.GroupCode;
                    data.Groupname = groupresult.GROUP_NAME_ENG;
                    data.GroupnameArb = groupresult.GROUP_NAME_Arb;
                    data.CreatedBy = Session["UserName"].ToString();
                    data.CreatedDate = DateTime.Now.ToString("yyyy-MM-dd");
                    data.CreatedDateNo = DateTime.Now.ToString("yyyyMMdd");
                }
                contaxt.POS_SubGroup.Add(data);
                contaxt.SaveChanges();

                lang = GetSessionValue();

                ViewBag.Message = (lang == "arb")
                    ? "تم المجموعة الفرعية المجموعة بنجاح!"
                    : "Sub-Group Saved Successfully!";

                var list = contaxt.POS_SubGroup.OrderByDescending(x => x.SubGroupID).ToList();
                ViewData["result"] = list;
                return PartialView("_SubgroupPartial", list);
            }
        }
        private List<SelectListItem> GetSelectListGroup()
        {
            var lag = ViewBag.lang;
            var result = _unitOfWork.GetRepositoryInstance<POS_GROUP>().SelectAll().ToList().OrderByDescending(x => x.GROUP_CODE);
            var Group = new List<SelectListItem>();
            //var selected = result.Where(x => x.CurrentYear == "Yes").First();
            foreach (var element in result)
            {
                if (lag == "arb")
                {
                    Group.Add(new SelectListItem
                    {

                        Value = element.GROUP_CODE.ToString(),
                        Text = element.GROUP_NAME_Arb
                    });
                }
                else
                {
                    Group.Add(new SelectListItem
                    {

                        Value = element.GROUP_CODE.ToString(),
                        Text = element.GROUP_NAME_ENG
                    });
                }
            }
            Group.Insert(0, new SelectListItem { Value = "", Text = "" });
            return Group;
        }
        // GET: SubGroup/BindSubGroupCode
        [HttpGet]
        public ActionResult AutoGenerateSubGroupCode(int id)
        {
            using (var context = new POSDBMEntities())
            {
                //int? max = _unitOfWork.GetRepositoryInstance<T_SubGroup>().GetListParameter(x => x.GroupCode == id.ToString()).Max(u => (int?)u.SubGroupCode);
                //int? max = context.T_SubGroup.Where(x => x.GroupCode == id.ToString()).Max(u => (int?)u.SubGroupCode);
                int? max = context.POS_SubGroup.Max(u => (int?)u.SubGroupCode);
                if (max != null) { max = (int.Parse(max.ToString()) + 1); } else { max = 1; }
                return Json(max, JsonRequestBehavior.AllowGet);
            }
        }
        // GET: SubGroup/GetSubGroup
        [HttpGet]
        public ActionResult GcodeSearch(string GcodeSearch)
        {
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            var list = _unitOfWork.GetRepositoryInstance<POS_SubGroup>().GetListParameter(x => x.SubGroupName.Contains(EntityFunctions.AsUnicode(GcodeSearch)) || x.SubGroupNamearb.Contains(GcodeSearch) || x.SubGroupCode.ToString().Contains(GcodeSearch) || x.Groupname.ToString().Contains(GcodeSearch) || x.GroupCode.ToString().Contains(GcodeSearch)).OrderByDescending(x => x.SubGroupID).ToList();

            ViewData["result"] = list;
            return PartialView("_SubgroupPartial", list);

        }
        // POST: Group/Delete/5
        [HttpPost]
        public ActionResult Delete(int[] deletegrup)
        {
            try
            {
                string lang = GetSessionValue();
                ViewBag.lang = lang;
                setlang(lang);
                foreach (int id in deletegrup)
                {
                    var result = _unitOfWork.GetRepositoryInstance<POS_ITEM>().GetListParameter(x => x.SubGroupCode == id).FirstOrDefault();
                    if (result == null)
                    {
                        _unitOfWork.GetRepositoryInstance<POS_SubGroup>().Truncate(x => x.SubGroupCode == id);
                    }
                }
                using (var context = new POSDBMEntities())
                {
                    lang = GetSessionValue();

                    ViewBag.Message = (lang == "arb")
                        ? "تم حذف المجموعة الفرعية بنجاح!"
                        : "Sub-Group Deleted Successfully!";

                    var list = context.POS_SubGroup.OrderByDescending(x => x.SubGroupID).ToList();
                    ViewData["result"] = list;
                    //return Json(TGroup, JsonRequestBehavior.AllowGet);
                    return PartialView("_SubgroupPartial", list);
                }
            }
            catch
            {
                return View();
            }
        }
        //[HttpGet]
        //public JsonResult SearchGroup(string term)
        //{
        //    string lang = GetSessionValue();
        //    ViewBag.lang = lang;

        //    var data = _unitOfWork.GetRepositoryInstance<POS_GROUP>()
        //        .SelectAll()
        //        .OrderByDescending(x => x.GROUP_CODE)
        //        .Where(g => string.IsNullOrEmpty(term)
        //                 || g.GROUP_NAME_ENG.Contains(term)
        //                 || g.GROUP_NAME_Arb.Contains(term))
        //        .Select(g => new
        //        {
        //            id = g.GROUP_CODE,
        //            text = (lang == "arb") ? g.GROUP_NAME_Arb : g.GROUP_NAME_ENG
        //        })
        //        .ToList();

        //    return Json(data);
        //}
        [HttpGet]
        public JsonResult SearchGroup(string term)
        {
            string lang = GetSessionValue();

            var data = _unitOfWork.GetRepositoryInstance<POS_GROUP>()
                .SelectAll()
                .OrderByDescending(x => x.GROUP_CODE)
                .Where(g => string.IsNullOrEmpty(term)
                          || g.GROUP_NAME_ENG.Contains(term)
                          || g.GROUP_NAME_Arb.Contains(term))
                .Select(g => new
                {
                    id = g.GROUP_CODE,
                    text = (lang == "arb") ? g.GROUP_NAME_Arb : g.GROUP_NAME_ENG
                })
                .ToList();

            // Yahan change karein: AllowGet add karein
            return Json(data, JsonRequestBehavior.AllowGet);
        }

    }
}
