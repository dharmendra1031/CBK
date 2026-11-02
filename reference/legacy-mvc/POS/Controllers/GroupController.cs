using POS.Models;
using POS.Repository;
using System;
using System.Data.Entity.Core.Objects;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Web.Mvc;

namespace POS.Controllers
{
    public class GroupController : Controller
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


        private bool IsSubGroupAuto(POSDBMEntities context)
        {
            string storeCode = Convert.ToString(
                Session["Storeno"] ?? Session["StoreCode"] ?? ""
            ).Trim();

            int posNo;

            if (string.IsNullOrEmpty(storeCode) ||
                !int.TryParse(Convert.ToString(Session["Posno"]), out posNo))
                return true;

            try
            {
                var setting = context.Database.SqlQuery<string>(
                    "SELECT TOP (1) SubGroupAuto FROM dbo.POS_AppSetup " +
                    "WHERE store_code = @p0 AND PosNo = @p1 ORDER BY id",
                    storeCode, posNo
                ).FirstOrDefault();

                return !string.Equals(
                    (setting ?? "Y").Trim(),
                    "N",
                    StringComparison.OrdinalIgnoreCase
                );
            }
            catch (System.Data.SqlClient.SqlException ex)
                when (ex.Number == 207)
            {
                return true;
            }
        }

        // GET: Group
        public ActionResult Index()
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            using (var contaxt = new POSDBMEntities())
            {
                var data = contaxt.POS_GROUP.OrderByDescending(x => x.GROUP_CODE).ToList();
                ViewData["result"] = data;
                return View();
            }
        }



        [HttpPost]
        public ActionResult Index(POS_GROUP TGroup)
        {
            if (Session["UserName"] == null)
                return RedirectToAction("Index", "Home");

            string lang = GetSessionValue();

            using (var context = new POSDBMEntities())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string englishName = (TGroup.GROUP_NAME_ENG ?? "").Trim();
                    string arabicName = (TGroup.GROUP_NAME_Arb ?? "").Trim();
                    string englishLower = englishName.ToLower();
                    string arabicLower = arabicName.ToLower();

                    var duplicate = context.POS_GROUP.FirstOrDefault(x =>
                        x.GROUP_CODE != TGroup.GROUP_CODE &&
                        (
                            (x.GROUP_NAME_ENG ?? "").Trim().ToLower() == englishLower ||
                            (x.GROUP_NAME_ENG ?? "").Trim().ToLower() == arabicLower ||
                            (x.GROUP_NAME_Arb ?? "").Trim().ToLower() == englishLower ||
                            (x.GROUP_NAME_Arb ?? "").Trim().ToLower() == arabicLower
                        ));

                    if (duplicate != null)
                    {
                        transaction.Rollback();
                        ViewBag.Error = (lang == "arb")
                            ? "اسم المجموعة موجود بالفعل!"
                            : "Group Name Already Exists!";
                    }
                    else
                    {
                        var existingGroup = context.POS_GROUP
                            .FirstOrDefault(x => x.GROUP_CODE == TGroup.GROUP_CODE);

                        if (existingGroup != null)
                        {
                            string oldEnglishName = existingGroup.GROUP_NAME_ENG;
                            string oldArabicName = existingGroup.GROUP_NAME_Arb;

                            existingGroup.GROUP_NAME_ENG = englishName;
                            existingGroup.GROUP_NAME_Arb = arabicName;

                            //EnsureDefaultSubGroup(
                            //    context,
                            //    existingGroup.GROUP_CODE.Value,
                            //    englishName,
                            //    arabicName,
                            //    oldEnglishName,
                            //    oldArabicName);

                            if (IsSubGroupAuto(context))
                            {
                                EnsureDefaultSubGroup(
                                    context,
                                    existingGroup.GROUP_CODE.Value,
                                    englishName,
                                    arabicName,
                                    oldEnglishName,
                                    oldArabicName);
                            }
                            else
                            {
                                string groupCodeText =
                                    existingGroup.GROUP_CODE.Value.ToString();

                                var subGroups = context.POS_SubGroup
                                    .Where(x => x.GroupCode == groupCodeText)
                                    .ToList();

                                foreach (var subGroup in subGroups)
                                {
                                    subGroup.Groupname = englishName;
                                    subGroup.GroupnameArb = arabicName;
                                }
                            }

                            context.SaveChanges();
                            transaction.Commit();

                            ViewBag.Message = (lang == "arb")
                                ? "تم تحديث المجموعة بنجاح!"
                                : "Group Updated Successfully!";
                        }
                        else
                        {
                            int newGroupCode = context.Database.SqlQuery<int>(
                                "SELECT ISNULL(MAX(GROUP_CODE), 0) + 1 " +
                                "FROM dbo.POS_GROUP WITH (UPDLOCK, HOLDLOCK)")
                                .Single();

                            var newGroup = new POS_GROUP
                            {
                                GROUP_CODE = newGroupCode,
                                GROUP_NAME_ENG = englishName,
                                GROUP_NAME_Arb = arabicName
                            };

                            context.POS_GROUP.Add(newGroup);

                            //EnsureDefaultSubGroup(
                            //    context,
                            //    newGroupCode,
                            //    englishName,
                            //    arabicName,
                            //    null,
                            //    null);

                            if (IsSubGroupAuto(context))
                            {
                                EnsureDefaultSubGroup(
                                    context,
                                    newGroupCode,
                                    englishName,
                                    arabicName,
                                    null,
                                    null);
                            }

                            context.SaveChanges();
                            transaction.Commit();

                            ViewBag.Message = (lang == "arb")
                                ? "تم حفظ المجموعة بنجاح!"
                                : "Group Saved Successfully!";
                        }
                    }
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ViewBag.Error = (lang == "arb")
                        ? "تعذر حفظ المجموعة."
                        : "Unable to save Group. " + ex.Message;
                }

                var list = context.POS_GROUP
                    .OrderByDescending(x => x.GROUP_CODE)
                    .ToList();

                ViewData["result"] = list;
                return PartialView("_GroupPartial", list);
            }
        }




        private POS_SubGroup EnsureDefaultSubGroup(
           POSDBMEntities context,
           int groupCode,
           string englishName,
           string arabicName,
           string oldEnglishName,
           string oldArabicName)
        {
            string groupCodeText = groupCode.ToString();
            POS_SubGroup defaultSubGroup = null;

            // During Group edit, first locate the old auto-created SubGroup.
            if (!string.IsNullOrWhiteSpace(oldEnglishName) ||
                !string.IsNullOrWhiteSpace(oldArabicName))
            {
                defaultSubGroup = context.POS_SubGroup.FirstOrDefault(x =>
                    x.GroupCode == groupCodeText &&
                    (x.SubGroupName ?? "") == (oldEnglishName ?? "") &&
                    (x.SubGroupNamearb ?? "") == (oldArabicName ?? ""));
            }

            // New Group or already-synchronised Group.
            if (defaultSubGroup == null)
            {
                defaultSubGroup = context.POS_SubGroup.FirstOrDefault(x =>
                    x.GroupCode == groupCodeText &&
                    (x.SubGroupName ?? "") == (englishName ?? "") &&
                    (x.SubGroupNamearb ?? "") == (arabicName ?? ""));
            }

            if (defaultSubGroup == null)
            {
                int nextSubGroupCode = context.Database.SqlQuery<int>(
                    "SELECT ISNULL(MAX(SubGroupCode), 0) + 1 " +
                    "FROM dbo.POS_SubGroup WITH (UPDLOCK, HOLDLOCK)")
                    .Single();

                defaultSubGroup = new POS_SubGroup
                {
                    SubGroupCode = nextSubGroupCode,
                    GroupCode = groupCodeText,
                    CreatedBy = Convert.ToString(Session["UserName"]),
                    CreatedDate = DateTime.Now.ToString("yyyy-MM-dd"),
                    CreatedDateNo = DateTime.Now.ToString("yyyyMMdd")
                };

                context.POS_SubGroup.Add(defaultSubGroup);
            }

            defaultSubGroup.SubGroupName = englishName;
            defaultSubGroup.SubGroupNamearb = arabicName;
            defaultSubGroup.GroupCode = groupCodeText;
            defaultSubGroup.Groupname = englishName;
            defaultSubGroup.GroupnameArb = arabicName;

            return defaultSubGroup;
        }
        // POST: Group/Index
        //[HttpPost]
        //public ActionResult Index(POS_GROUP TGroup)
        //{

        //    if (Session["UserName"] == null)
        //        return RedirectToAction("Index", "Home");

        //    string lang = GetSessionValue();


        //    using (var contaxt = new POSDBMEntities())
        //    {
        //        //var data1 = contaxt.POS_GROUP.Where(x => x.GROUP_NAME_ENG == TGroup.GROUP_NAME_ENG || x.GROUP_NAME_Arb == TGroup.GROUP_NAME_Arb).FirstOrDefault();
        //        //if (data1 != null)
        //        //{
        //        //    var listgroup = contaxt.POS_GROUP.Where(y => y.GROUP_CODE == TGroup.GROUP_CODE).FirstOrDefault();
        //        //    {
        //        //        listgroup.GROUP_NAME_ENG = TGroup.GROUP_NAME_ENG;
        //        //        listgroup.GROUP_NAME_Arb = TGroup.GROUP_NAME_Arb;
        //        //    }
        //        //     contaxt.SaveChanges();
        //        //    ViewBag.Message = "Group Update Successfully!!!";
        //        //}
        //        var eng = (TGroup.GROUP_NAME_ENG ?? "").Trim().ToLower();
        //        var arb = (TGroup.GROUP_NAME_Arb ?? "").Trim().ToLower();

        //        var duplicate = contaxt.POS_GROUP
        //        .Where(x =>
        //            new[] { (x.GROUP_NAME_ENG ?? "").Trim().ToLower(), (x.GROUP_NAME_Arb ?? "").Trim().ToLower() }
        //            .Any(name => name == eng || name == arb)
        //            && x.GROUP_CODE != TGroup.GROUP_CODE
        //        )
        //        .FirstOrDefault();

        //        if (duplicate != null)
        //        {
        //            string lang = GetSessionValue();

        //            ViewBag.Error = (lang == "arb")
        //                ? "اسم المجموعة موجود بالفعل!"
        //                : "Group Name Already Exists!";
        //        }
        //        else
        //        {
        //            var existing = contaxt.POS_GROUP
        //     .FirstOrDefault(x => x.GROUP_CODE == TGroup.GROUP_CODE);

        //            if (existing != null)
        //            {
        //                //  UPDATE
        //                existing.GROUP_NAME_ENG = TGroup.GROUP_NAME_ENG;
        //                existing.GROUP_NAME_Arb = TGroup.GROUP_NAME_Arb;

        //                contaxt.SaveChanges();

        //                string lang = GetSessionValue();

        //                ViewBag.Message = (lang == "arb")
        //                    ? "تم تحديث المجموعة بنجاح!"
        //                    : "Group Updated Successfully!";
        //            }
        //            else
        //            {
        //                // INSERT
        //                int? max = contaxt.POS_GROUP.Max(u => (int?)u.GROUP_CODE);
        //                int newCode = (max ?? 0) + 1;

        //                var data = new POS_GROUP
        //                {
        //                    GROUP_CODE = newCode,
        //                    GROUP_NAME_ENG = TGroup.GROUP_NAME_ENG,
        //                    GROUP_NAME_Arb = TGroup.GROUP_NAME_Arb
        //                };

        //                contaxt.POS_GROUP.Add(data);
        //                contaxt.SaveChanges();

        //                string lang = GetSessionValue();

        //                ViewBag.Message = (lang == "arb")
        //                    ? "تم حفظ المجموعة بنجاح!"
        //                    : "Group Saved Successfully!";
        //            }
        //        }
        //        var list = contaxt.POS_GROUP.OrderByDescending(x => x.GROUP_CODE).ToList();
        //        ViewData["result"] = list;
        //        //return Json(TGroup, JsonRequestBehavior.AllowGet);
        //        return PartialView("_GroupPartial", list);
        //    };
        //}

        // GET: Group/BindGroupCode
        [HttpGet]
        public ActionResult BindGroupCode(string id)
        {
            using (var context = new POSDBMEntities())
            {
                int? max = context.POS_GROUP.Max(u => (int?)u.GROUP_CODE);
                if (max != null) { max = (int.Parse(max.ToString()) + 1); } else { max = 1; }
                return Json(max, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: Group/Delete/5
        //[HttpPost]
        //public ActionResult Delete(int[] deletegrup)
        //{
        //    try
        //    {
        //        bool del = false;
        //        foreach (int id in deletegrup)
        //        {
        //            var resultSubgruop = _unitOfWork.GetRepositoryInstance<POS_SubGroup>().GetListParameter(x => x.GroupCode == id.ToString()).FirstOrDefault();
        //            if (resultSubgruop == null)
        //            {
        //                var result = _unitOfWork.GetRepositoryInstance<POS_ITEM>().GetListParameter(x => x.Product_Group == id.ToString()).FirstOrDefault();
        //                if (result == null)
        //                {
        //                    _unitOfWork.GetRepositoryInstance<POS_GROUP>().Truncate(x => x.GROUP_CODE == id);
        //                    del = true;
        //                }
        //            }
        //        }
        //        using (var context = new POSDBMEntities())
        //        {
        //            if (del == true) 
        //            ViewBag.Message = "Group Delete Successfully!!!!";
        //            else
        //                ViewBag.Message = "Group  Not Deleted!!!!";
        //            var list = context.POS_GROUP.OrderByDescending(x => x.GROUP_CODE).ToList();
        //            ViewData["result"] = list;
        //            //return Json(TGroup, JsonRequestBehavior.AllowGet);
        //            return PartialView("_GroupPartial", list);
        //        }
        //    }
        //    catch
        //    {
        //        return View();
        //    }
        //}
        // GET: Group/GetGroup

        [HttpPost]
        public ActionResult Delete(int[] deletegrup)
        {
            string lang = GetSessionValue();
            bool deletedAny = false;
            bool blockedAny = false;

            using (var context = new POSDBMEntities())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    if (deletegrup != null)
                    {
                        foreach (int id in deletegrup.Distinct())
                        {
                            string groupCodeText = id.ToString();
                            var group = context.POS_GROUP
                                .FirstOrDefault(x => x.GROUP_CODE == id);

                            if (group == null)
                                continue;

                            var subGroups = context.POS_SubGroup
                                .Where(x => x.GroupCode == groupCodeText)
                                .ToList();

                            var subGroupCodes = subGroups
                                .Where(x => x.SubGroupCode.HasValue)
                                .Select(x => x.SubGroupCode.Value)
                                .ToList();

                            bool usedByGroup = context.POS_ITEM.Any(x =>
                                x.Product_Group == groupCodeText ||
                                x.GroupCode == id);

                            bool usedBySubGroup = subGroupCodes.Count > 0 &&
                                context.POS_ITEM.Any(x =>
                                    x.SubGroupCode.HasValue &&
                                    subGroupCodes.Contains(x.SubGroupCode.Value));

                            if (usedByGroup || usedBySubGroup)
                            {
                                blockedAny = true;
                                continue;
                            }

                            // Preserve the old behaviour for manually-created SubGroups.
                            // Only the automatic same-name SubGroup may be removed with Group.
                            var defaultSubGroups = subGroups.Where(x =>
                                (x.SubGroupName ?? "") == (group.GROUP_NAME_ENG ?? "") &&
                                (x.SubGroupNamearb ?? "") == (group.GROUP_NAME_Arb ?? ""))
                                .ToList();

                            bool hasManualSubGroup = subGroups.Any(x =>
                                !defaultSubGroups.Contains(x));

                            if (hasManualSubGroup)
                            {
                                blockedAny = true;
                                continue;
                            }

                            if (defaultSubGroups.Count > 0)
                                context.POS_SubGroup.RemoveRange(defaultSubGroups);

                            context.POS_GROUP.Remove(group);
                            deletedAny = true;
                        }
                    }

                    context.SaveChanges();
                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ViewBag.Error = (lang == "arb")
                        ? "تعذر حذف المجموعة."
                        : "Unable to delete Group. " + ex.Message;
                }

                if (ViewBag.Error == null)
                {
                    if (deletedAny && blockedAny)
                    {
                        ViewBag.Error = (lang == "arb")
                            ? "تم حذف المجموعات غير المستخدمة، ولم يتم حذف المجموعات المستخدمة أو التي تحتوي على مجموعات فرعية يدوية."
                            : "Unused Groups were deleted; used Groups or Groups with manual Sub-Groups were not deleted.";
                    }
                    else if (deletedAny)
                    {
                        ViewBag.Message = (lang == "arb")
                            ? "تم حذف المجموعة بنجاح!"
                            : "Group Deleted Successfully!";
                    }
                    else
                    {
                        ViewBag.Error = (lang == "arb")
                            ? "لا يمكن حذف المجموعة لأنها مستخدمة أو تحتوي على مجموعة فرعية يدوية."
                            : "Group cannot be deleted because it is used or has a manual Sub-Group.";
                    }
                }

                var list = context.POS_GROUP
                    .OrderByDescending(x => x.GROUP_CODE)
                    .ToList();

                ViewData["result"] = list;
                return PartialView("_GroupPartial", list);
            }
        }

        [HttpGet]
        public ActionResult GetGroup(int Groupcode)
        {

            var result = _unitOfWork.GetRepositoryInstance<POS_GROUP>().GetListParameter(x => x.GROUP_CODE == Groupcode).FirstOrDefault();
            if (result != null)
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }
        // GET: Group/GetGroup
        [HttpGet]
        public ActionResult GcodeSearch(string GcodeSearch)
        {

            var list = _unitOfWork.GetRepositoryInstance<POS_GROUP>().GetListParameter(x => x.GROUP_NAME_Arb.Contains(EntityFunctions.AsUnicode(GcodeSearch)) || x.GROUP_NAME_ENG.Contains(GcodeSearch) || x.GROUP_CODE.ToString().Contains(GcodeSearch)).OrderByDescending(x => x.GROUP_CODE).ToList();

            ViewData["result"] = list;
            return PartialView("_GroupPartial", list);

        }
    }
}
