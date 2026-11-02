
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Mvc;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.qrcode;
using Microsoft.AspNet.Identity;
using Microsoft.Reporting.WebForms;
using Newtonsoft.Json.Linq;
using POS.Models;
using POS.Repository;

namespace RestroWeb.Controllers
{
    public class ItemCreationController : Controller
    {
        public GenericUnitOfWork _unitOfWork = new GenericUnitOfWork();
        private POSDBMEntities db = new POSDBMEntities();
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

        private List<SelectListItem> GetCountryOptions()
        {
            bool arabic = Convert.ToString(Session["lang"] ?? "en").StartsWith("ar", StringComparison.OrdinalIgnoreCase);
            return db.Database.SqlQuery<CountryMasterRecord>(
                "SELECT CountryId,CountryNameEng,CountryNameArb FROM dbo.POS_Country")
                .ToList().OrderBy(x => arabic ? x.CountryNameArb : x.CountryNameEng)
                .Select(x => new SelectListItem { Value = x.CountryId.ToString(), Text = arabic ? x.CountryNameArb : x.CountryNameEng }).ToList();
        }

        public ActionResult Index(int page = 1)
        {
            if (Session["UserName"] == null)
                return RedirectToAction("Index", "Home");

            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.SubGroupAuto = IsSubGroupAuto(db) ? "Y" : "N";
            ViewData["Countries"] = GetCountryOptions();

            int pageSize = 10;
            var allItems = _unitOfWork.GetRepositoryInstance<POS_ITEM>()
                            .GetAllRecordsIQueryable()
                            .OrderByDescending(x => x.id);

            int totalItems = allItems.Count();

            var items = allItems
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            ViewData["ItemList"] = items;

            // baki same
            ViewData["MainUnits"] = GetSelectListMainUnits();
            ViewData["Group"] = GetSelectListGroup();

            var firstGroup = ((List<SelectListItem>)ViewData["Group"]).FirstOrDefault();
            var groupCode = firstGroup?.Value;
            ViewData["SubGroup"] = GetSelectListSubGroup(groupCode);

            var model = new ItemCreateViewModel
            {
                Item = new POS_ITEM(),
                PackingList = new List<POS_ItemPacking>
                {
                    new POS_ItemPacking { UnitID = 0 },
                    new POS_ItemPacking { UnitID = 0 },
                    new POS_ItemPacking { UnitID = 0 },
                    new POS_ItemPacking { UnitID = 0 }
                }
            };

            return View(model);
        }

        // POST: ItemCreation
        [HttpPost]
        public JsonResult Index(ItemCreateViewModel model)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired" });

            if (model == null || model.Item == null)
                return Json(new { success = false, message = "Invalid Item data." });
            if (model.PackingList == null ||!model.PackingList.Any(p =>p != null &&  p.UnitID > 0 && !string.IsNullOrWhiteSpace(p.BarCode)))
            {
                return Json(new
                {
                    success = false,
                    message = "Please enter a barcode in at least one packing row."
                });
            }
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {

                    db.Database.ExecuteSqlCommand(@"
DECLARE @LockResult int;
EXEC @LockResult=sys.sp_getapplock
    @Resource=N'DAR-EZWAH-INVENTORY-V1',
    @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=15000;
IF @LockResult<0 THROW 56402, 'Inventory is busy. Retry item save.', 1;");

                    ModelState countryState;
                    if ((ModelState.TryGetValue("Item.CountryId", out countryState) && countryState.Errors.Count > 0) ||
                        (model.Item.CountryId.HasValue && (model.Item.CountryId.Value <= 0 ||
                         db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.POS_Country WHERE CountryId=@CountryId",
                             new SqlParameter("@CountryId", model.Item.CountryId.Value)).Single() != 1)))
                    {
                        transaction.Rollback();
                        return Json(new { success = false, message = GetSessionValue().StartsWith("ar", StringComparison.OrdinalIgnoreCase)
                            ? "اختر دولة صالحة أو اترك حقل الدولة فارغاً." : "Select a valid country or leave Country blank." });
                    }

                    var eng = (model.Item.Product_NameEng ?? "").Trim().ToLower();
                    var arb = (model.Item.Product_NameArb ?? "").Trim().ToLower();

                    var duplicate = db.POS_ITEM
                        .Where(x =>
                            new[]
                            {
                                (x.Product_NameEng ?? "").Trim().ToLower(),
                                (x.Product_NameArb ?? "").Trim().ToLower()
                            }
                            .Any(name => name == eng || name == arb)
                            && x.BarCode != model.Item.BarCode)
                        .FirstOrDefault();

                    if (duplicate != null)
                    {
                        transaction.Rollback();
                        return Json(new
                        {
                            success = false,
                            message = "Item name already exists!"
                        });
                    }

                    int selectedGroupCode;
                    if (!int.TryParse(model.Item.Product_Group, out selectedGroupCode))
                    {
                        transaction.Rollback();
                        return Json(new
                        {
                            success = false,
                            message = "Please select a valid Group."
                        });
                    }

                    //var defaultSubGroup = EnsureDefaultSubGroup(db, selectedGroupCode);
                    //if (defaultSubGroup == null || !defaultSubGroup.SubGroupCode.HasValue)
                    //{
                    //    transaction.Rollback();
                    //    return Json(new
                    //    {
                    //        success = false,
                    //        message = "Default SubGroup could not be resolved for the selected Group."
                    //    });
                    //}

                    bool autoSubGroup = IsSubGroupAuto(db);
                    POS_SubGroup selectedSubGroup;

                    if (autoSubGroup)
                    {
                        selectedSubGroup = EnsureDefaultSubGroup(
                            db, selectedGroupCode);

                        if (selectedSubGroup == null ||
                            !selectedSubGroup.SubGroupCode.HasValue)
                        {
                            transaction.Rollback();
                            return Json(new
                            {
                                success = false,
                                message = "Default SubGroup could not be resolved for the selected Group."
                            });
                        }
                    }
                    else
                    {
                        if (!model.Item.SubGroupCode.HasValue)
                        {
                            transaction.Rollback();
                            return Json(new
                            {
                                success = false,
                                message = "Please select a SubGroup."
                            });
                        }

                        string groupCodeText = selectedGroupCode.ToString();

                        selectedSubGroup = db.POS_SubGroup.FirstOrDefault(x =>
                            x.SubGroupCode == model.Item.SubGroupCode &&
                            x.GroupCode == groupCodeText);

                        if (selectedSubGroup == null)
                        {
                            transaction.Rollback();
                            return Json(new
                            {
                                success = false,
                                message = "Selected SubGroup does not belong to the selected Group."
                            });
                        }
                    }

                    model.Item.Product_Group = selectedGroupCode.ToString();
                    model.Item.GroupCode = selectedGroupCode;
                    model.Item.Product_No = model.Item.BarCode;

                    if (model.ItemImageFile != null && model.ItemImageFile.ContentLength > 0)
                    {
                        using (var reader = new BinaryReader(model.ItemImageFile.InputStream))
                        {
                            model.Item.ItemImage = reader.ReadBytes(model.ItemImageFile.ContentLength);
                        }
                    }

                    var existingItem = db.POS_ITEM
                        .FirstOrDefault(x => x.Product_No == model.Item.BarCode);

                    if (model.IsEditMode == "true")
                    {
                        if (existingItem == null)
                        {
                            transaction.Rollback();
                            return Json(new
                            {
                                success = false,
                                message = "Item not found for update."
                            });
                        }

                        bool groupChanged = !string.Equals(
                            existingItem.Product_Group,
                            selectedGroupCode.ToString(),
                            StringComparison.OrdinalIgnoreCase);

                        existingItem.Product_NameEng = model.Item.Product_NameEng;
                        existingItem.Product_NameArb = model.Item.Product_NameArb;
                        existingItem.CountryId = model.Item.CountryId;
                        existingItem.Product_Group = selectedGroupCode.ToString();
                        existingItem.GroupCode = selectedGroupCode;

                        // Existing legacy Item keeps its current SubGroup when Group is
                        // unchanged. New/changed Group receives the automatic SubGroup.
                        //if (groupChanged || !existingItem.SubGroupCode.HasValue)
                        //{
                        //    existingItem.SubGroupCode = defaultSubGroup.SubGroupCode;
                        //    existingItem.SubGroupName = defaultSubGroup.SubGroupName;
                        //}

                        if (!autoSubGroup || groupChanged ||
                         !existingItem.SubGroupCode.HasValue)
                        {
                            existingItem.SubGroupCode = selectedSubGroup.SubGroupCode;
                            existingItem.SubGroupName = selectedSubGroup.SubGroupName;
                        }

                        if (model.Item.ItemImage != null)
                            existingItem.ItemImage = model.Item.ItemImage;

                        var existingPackingRows = db.POS_ItemPacking
                            .Where(x => x.Product_No == existingItem.Product_No)
                            .ToList();

                        if (existingPackingRows.Any())
                            db.POS_ItemPacking.RemoveRange(existingPackingRows);
                    }
                    else
                    {
                        //model.Item.SubGroupCode = defaultSubGroup.SubGroupCode;
                        //model.Item.SubGroupName = defaultSubGroup.SubGroupName;

                        model.Item.SubGroupCode = selectedSubGroup.SubGroupCode;
                        model.Item.SubGroupName = selectedSubGroup.SubGroupName;

                        db.POS_ITEM.Add(model.Item);
                        existingItem = model.Item;
                    }

                    if (model.PackingList != null)
                    {
                        foreach (var p in model.PackingList.Where(x => x.UnitID > 0))
                        {
                            p.Product_No = existingItem.BarCode;
                            p.CostAvg = p.CostLast = p.Cost;
                            p.SaleAvg = p.SaleLast = p.Price;

                            if (string.IsNullOrEmpty(p.BarCode))
                                p.BarCode = existingItem.BarCode;

                            db.POS_ItemPacking.Add(p);
                        }
                    }

                    db.SaveChanges();

                    db.Database.ExecuteSqlCommand(
"EXEC dbo.usp_InventorySyncItemMappings @Product_No;",
new SqlParameter("@Product_No", SqlDbType.NVarChar, 100)
{
    Value = existingItem.Product_No
});

                    transaction.Commit();

                    return Json(new
                    {
                        success = true,
                        message = model.IsEditMode == "true"
                            ? "Item updated successfully"
                            : "Item saved successfully"
                    });
                }
                //catch (Exception ex)
                //{
                //    transaction.Rollback();
                //    //return Json(new { success = false, message = ex.Message });
                //    return Json(new { success = false, message = ex.GetBaseException().Message });
                //}
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        "ITEM CREATION ERROR: " + ex.ToString());

                    transaction.Rollback();

                    return Json(new
                    {
                        success = false,
                        message = ex.GetBaseException().Message
                    });
                }
            }
        }

        private POS_SubGroup EnsureDefaultSubGroup(POSDBMEntities context, int groupCode)
        {
            var group = context.POS_GROUP
                .FirstOrDefault(x => x.GROUP_CODE == groupCode);

            if (group == null)
                return null;

            string groupCodeText = groupCode.ToString();

            var defaultSubGroup = context.POS_SubGroup.FirstOrDefault(x =>
                x.GroupCode == groupCodeText &&
                (x.SubGroupName ?? "") == (group.GROUP_NAME_ENG ?? "") &&
                (x.SubGroupNamearb ?? "") == (group.GROUP_NAME_Arb ?? ""));

            if (defaultSubGroup == null)
            {
                int nextSubGroupCode = context.Database.SqlQuery<int>(
                    "SELECT ISNULL(MAX(SubGroupCode), 0) + 1 " +
                    "FROM dbo.POS_SubGroup WITH (UPDLOCK, HOLDLOCK)")
                    .Single();

                defaultSubGroup = new POS_SubGroup
                {
                    SubGroupCode = nextSubGroupCode,
                    SubGroupName = group.GROUP_NAME_ENG,
                    SubGroupNamearb = group.GROUP_NAME_Arb,
                    GroupCode = groupCodeText,
                    Groupname = group.GROUP_NAME_ENG,
                    GroupnameArb = group.GROUP_NAME_Arb,
                    CreatedBy = Convert.ToString(Session["UserName"]),
                    CreatedDate = DateTime.Now.ToString("yyyy-MM-dd"),
                    CreatedDateNo = DateTime.Now.ToString("yyyyMMdd")
                };

                context.POS_SubGroup.Add(defaultSubGroup);
            }

            return defaultSubGroup;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult GetDefaultSubGroup(string groupCode)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired" });

            if (!IsSubGroupAuto(db))
            {
                return Json(new
                {
                    success = false,
                    message = "Select a SubGroup manually for this POS."
                });
            }


            int parsedGroupCode;
            if (!int.TryParse(groupCode, out parsedGroupCode))
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid Group Code."
                });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var subGroup = EnsureDefaultSubGroup(db, parsedGroupCode);
                    if (subGroup == null)
                    {
                        transaction.Rollback();
                        return Json(new
                        {
                            success = false,
                            message = "Group not found."
                        });
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    string lang = GetSessionValue();
                    return Json(new
                    {
                        success = true,
                        id = subGroup.SubGroupCode,
                        text = lang == "arb"
                            ? subGroup.SubGroupNamearb
                            : subGroup.SubGroupName
                    });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new
                    {
                        success = false,
                        message = ex.Message
                    });
                }
            }
        }

        private List<SelectListItem> GetSelectListMainUnits()
        {
            var lag = ViewBag.lang;
            var result = _unitOfWork.GetRepositoryInstance<POS_UOM>().SelectAll().ToList().OrderBy(x => x.id);
            var Group = new List<SelectListItem>();
            //var selected = result.Where(x => x.CurrentYear == "Yes").First();
            foreach (var element in result)
            {
                if (lag == "arb")
                {
                    Group.Add(new SelectListItem
                    {

                        Value = element.id.ToString(),
                        Text = element.UOM_AR
                    });
                }
                else
                {
                    Group.Add(new SelectListItem
                    {

                        Value = element.id.ToString(),
                        Text = element.UOM
                    });
                }
            }
            return Group;
        }
        private List<SelectListItem> GetSelectListGroup()
        {
            var lag = ViewBag.lang;
            var result = _unitOfWork.GetRepositoryInstance<POS_GROUP>().SelectAll().ToList().OrderBy(x => x.GROUP_CODE);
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
            return Group;
        }
        private List<SelectListItem> GetSelectListSubGroup(string GroupCode)
        {
            var lag = ViewBag.lang;
            var result = _unitOfWork.GetRepositoryInstance<POS_SubGroup>().GetListParameter(x => x.GroupCode == GroupCode).ToList().OrderBy(x => x.SubGroupCode);
            var SubGroup = new List<SelectListItem>();
            // Add a blank SelectListItem at the beginning
            SubGroup.Add(new SelectListItem { Value = "", Text = "" });
            //var selected = result.Where(x => x.CurrentYear == "Yes").First();
            foreach (var element in result)
            {
                if (lag == "arb")
                {
                    SubGroup.Add(new SelectListItem
                    {
                        Value = element.SubGroupCode.ToString(),
                        Text = element.SubGroupNamearb
                    });
                }
                else
                {
                    SubGroup.Add(new SelectListItem
                    {
                        Value = element.SubGroupCode.ToString(),
                        Text = element.SubGroupName
                    });
                }
            }
            return SubGroup;
        }


        [HttpGet]
        public JsonResult GetItemByBarcode(string barcode)
        {
            if (string.IsNullOrEmpty(barcode))
                return Json(new { success = false, message = "Barcode is empty" }, JsonRequestBehavior.AllowGet);

            var item = db.POS_ITEM.FirstOrDefault(x => x.BarCode == barcode);
            if (item == null)
                return Json(new { success = false, message = "Item not found" }, JsonRequestBehavior.AllowGet);

            // Get packing rows for this item, default Cost and Price to 0 if null
            var packing = db.POS_ItemPacking
                .Where(x => x.Product_No == barcode)
                .Select(x => new
                {
                    UnitID = x.UnitID,
                    Price = x.Price ?? 0,
                    Barcode = x.BarCode,
                    UnitPer = x.UnitPer ?? 0,
                    packing = x.Packing,
                    Cost = x.Cost ?? 0
                })
                .ToList();

            // Return a simplified ItemCreateViewModel
            var model = new
            {
                Item = new
                {
                    item.BarCode,
                    item.Product_NameEng,
                    item.Product_NameArb,
                    item.Product_Group,
                    item.SubGroupCode,
                    item.CountryId,
                    //item.SubGroupName,
                    item.ItemImage
                },
                PackingList = packing
            };

            return Json(new { success = true, data = model }, JsonRequestBehavior.AllowGet);
        }

        // POST: ItemCreation/GetItem
        [HttpGet]
        public ActionResult GetItem(string Barcode)
        {

            var result = _unitOfWork.GetRepositoryInstance<POS_ITEM>().GetListParameter(x => x.BarCode == Barcode).FirstOrDefault();
            if (result != null)
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }

        public ActionResult ItemSearch(string ItemSearch, int page = 1)
        {
            int pageSize = 10;

            var query = _unitOfWork.GetRepositoryInstance<POS_ITEM>()
                .GetAllRecordsIQueryable();

            // ✅ IMPORTANT FIX
            if (!string.IsNullOrEmpty(ItemSearch))
            {
                query = query.Where(x =>
                    x.Product_NameArb.Contains(ItemSearch) ||
                    x.Product_NameEng.Contains(ItemSearch) ||
                    x.Product_Group.Contains(ItemSearch) ||
                    x.BarCode.Contains(ItemSearch)
                );
            }

            query = query.OrderBy(x => x.BarCode);

            int totalItems = query.Count();

            var list = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            return PartialView("_ItemListPartial", list);
        }
        // GET: ItemCreation/BindSubGroupCode
        [HttpGet]
        public ActionResult BindSubGroupCode(int id)
        {
            var result = _unitOfWork.GetRepositoryInstance<POS_SubGroup>().GetListParameter(x => x.GroupCode == id.ToString()).ToList();
            if (result != null)
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }

        }
        // POST: ItemCreation/Delete
        [HttpPost]
        public ActionResult Delete(string[] deleteItemobj)
        {
            //try
            //{
            //    if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            //    string lang = GetSessionValue();
            //    ViewBag.lang = lang;
            //    setlang(lang);
            //    List<string> notDeletedItems = new List<string>();
            //    List<string> deletedItems = new List<string>();
            //    if (deleteItemobj != null && deleteItemobj.Length > 0)
            //    {
            //        foreach (var id in deleteItemobj)
            //        {
            //            // 🔴 Check in Purchase table
            //            var result = _unitOfWork
            //                .GetRepositoryInstance<POS_Purchase>()
            //                .GetListParameter(x => x.Ds_ProdID == id.ToString())
            //                .FirstOrDefault();

            //            if (result != null)
            //            {

            //                notDeletedItems.Add(id);
            //            }
            //            else
            //            {

            //                _unitOfWork.GetRepositoryInstance<POS_ITEM>()
            //                    .Truncate(x => x.BarCode == id.ToString());

            //                _unitOfWork.GetRepositoryInstance<POS_ItemPacking>()
            //                    .Truncate(x => x.BarCode == id.ToString());

            //                deletedItems.Add(id);
            //            }
            //        }


            //        if (deletedItems.Count > 0 && notDeletedItems.Count > 0)
            //        {
            //            ViewBag.Error = "Some items deleted, some cannot be deleted (already used in transactions)";
            //        }
            //        else if (deletedItems.Count > 0)
            //        {
            //            ViewBag.Message = "Deleted";
            //        }
            //        else if (notDeletedItems.Count > 0)
            //        {
            //            ViewBag.Error = "Transaction already exists, you cannot delete selected items!";
            //        }
            //    }
            //    else
            //    {
            //        ViewBag.Message = "Select Item";
            //    }
            //    var list = _unitOfWork.GetRepositoryInstance<POS_ITEM>().SelectAll().OrderByDescending(x => x.id).ToList();
            //    ViewData["result"] = list;
            //    // return Json("Deleted", JsonRequestBehavior.AllowGet);
            //    return PartialView("_ItemListPartial", list);
            //}
            //catch
            //{
            //    return View();
            //}
            if (Session["UserName"] == null) return new HttpStatusCodeResult(401, "Session expired.");
            ViewBag.lang = GetSessionValue();
            setlang(GetSessionValue());
            var deleted = new List<string>();
            var blocked = new List<string>();
            foreach (var code in (deleteItemobj ?? new string[0]).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct())
            {
                var matches = db.POS_ITEM.Where(x => x.BarCode == code || x.Product_No == code).Take(2).ToList();
                if (matches.Count != 1) { blocked.Add(code + ": item missing or ambiguous."); continue; }
                try
                {
                    var result = db.Database.SqlQuery<InventoryItemDeleteResult>(
                    "EXEC dbo.usp_InventoryDeleteUnusedItem @Product_No,@UserName;",
                    new SqlParameter("@Product_No", matches[0].Product_No),
                    new SqlParameter("@UserName", Convert.ToString(Session["UserName"])))
                                            .Single();
                    if (result.Success == 1) deleted.Add(code);
                    else blocked.Add(code + ": " + result.Message);
                }
                catch (Exception ex) { blocked.Add(code + ": " + ex.GetBaseException().Message); }
            }
            if (deleted.Count > 0 && blocked.Count == 0) ViewBag.Message = "Deleted";
            if (blocked.Count > 0) ViewBag.Error = (deleted.Count > 0 ? deleted.Count + " unused items deleted; remaining blocked: " : "") + string.Join("; ", blocked);
            if (deleted.Count == 0 && blocked.Count == 0) ViewBag.Message = "Select Item";
            var list = db.POS_ITEM.AsNoTracking().OrderByDescending(x => x.id).ToList();
            ViewData["result"] = list;
            return PartialView("_ItemListPartial", list);
        }
        private class InventoryItemDeleteResult
        {
            public int Success { get; set; }
            public string Message { get; set; }
        }
        public byte[] ImageToByteArray(System.Drawing.Image image)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                image.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                return ms.ToArray();
            }
        }
        public static Bitmap ResizeImage(
    System.Drawing.Image image, int width, int height)
        {
            var destRect = new System.Drawing.Rectangle(0, 0, width, height);
            var destImage = new Bitmap(width, height);

            destImage.SetResolution(image.HorizontalResolution, image.VerticalResolution);

            using (var graphics = Graphics.FromImage(destImage))
            {
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.CompositingQuality = CompositingQuality.HighQuality;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

                using (var wrapMode = new ImageAttributes())
                {
                    wrapMode.SetWrapMode(WrapMode.TileFlipXY);
                    graphics.DrawImage(image, destRect, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, wrapMode);
                }
            }

            return destImage;
        }
        [HttpGet]
        public JsonResult GenerateItemCode(string groupCode, string subGroupCode)
        {
            try
            {
                //string prefix = groupCode + subGroupCode;
                int g = int.Parse(groupCode);
                int sg = int.Parse(subGroupCode);
                string prefix = g.ToString("000") + sg.ToString("000");

                int nextNumber = 1;

                var result = db.Database.SqlQuery<int?>(
    "SELECT MAX(CAST(RIGHT(BarCode, 4) AS INT)) FROM POS_ITEM WHERE ISNUMERIC(RIGHT(BarCode,4)) = 1"
).FirstOrDefault();

                if (result.HasValue)
                {
                    nextNumber = result.Value + 1;
                }

                string newCode = prefix + nextNumber.ToString("D4");

                return Json(new { success = true, code = newCode }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public JsonResult CheckBarcodePacking(string barcode, string itemId)
        {
            if (string.IsNullOrEmpty(barcode))
                return Json(new { exists = false }, JsonRequestBehavior.AllowGet);

            var existing = db.POS_ItemPacking
                .Where(x => x.BarCode == barcode && x.Product_No != itemId)
                .Select(x => new { x.Product_No })
                .FirstOrDefault();

            return Json(new
            {
                exists = existing != null,
                ProductNo = existing?.Product_No
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult SearchSubGroup(string term, string groupCode)
        {
            string lang = GetSessionValue();

            term = term?.ToLower();

            var data = _unitOfWork.GetRepositoryInstance<POS_SubGroup>()
                .GetListParameter(x => x.GroupCode == groupCode)
                .Where(s => string.IsNullOrEmpty(term)
                    || (s.SubGroupName != null && s.SubGroupName.ToLower().Contains(term))
                    || (s.SubGroupNamearb != null && s.SubGroupNamearb.ToLower().Contains(term)))
                .Select(s => new
                {
                    id = s.SubGroupCode,
                    text = (lang == "arb") ? s.SubGroupNamearb : s.SubGroupName
                })
                .ToList();

            return Json(data, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult SearchGroup(string term)
        {
            string lang = GetSessionValue();

            term = term?.ToLower();

            var data = _unitOfWork.GetRepositoryInstance<POS_GROUP>()
                .SelectAll()
                .Where(g => string.IsNullOrEmpty(term)
                    || (g.GROUP_NAME_ENG != null && g.GROUP_NAME_ENG.ToLower().Contains(term))
                    || (g.GROUP_NAME_Arb != null && g.GROUP_NAME_Arb.ToLower().Contains(term)))
                .OrderByDescending(g => g.GROUP_CODE)
                .Select(g => new
                {
                    id = g.GROUP_CODE,
                    text = (lang == "arb") ? g.GROUP_NAME_Arb : g.GROUP_NAME_ENG
                })
                .ToList();

            return Json(data, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public JsonResult GetBarcodePrintOptions(string itemCode)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired." }, JsonRequestBehavior.AllowGet);

            itemCode = (itemCode ?? string.Empty).Trim();
            var item = db.POS_ITEM.FirstOrDefault(x => x.Product_No == itemCode || x.BarCode == itemCode);

            if (item == null)
                return Json(new { success = false, message = "Item not found." }, JsonRequestBehavior.AllowGet);

            string productNo = string.IsNullOrWhiteSpace(item.Product_No)
                ? (item.BarCode ?? string.Empty).Trim()
                : item.Product_No.Trim();

            var packings = db.POS_ItemPacking
                .Where(x => x.Product_No == productNo && x.BarCode != null && x.BarCode.Trim() != "")
                .OrderBy(x => x.Id)
                .Select(x => new
                {
                    id = x.Id,
                    barcode = x.BarCode,
                    price = x.Price ?? 0
                })
                .ToList();

            if (!packings.Any())
                return Json(new { success = false, message = "Barcode not found for this item." }, JsonRequestBehavior.AllowGet);

            bool isArabic = string.Equals(GetSessionValue(), "arb", StringComparison.OrdinalIgnoreCase) || string.Equals(GetSessionValue(), "ar", StringComparison.OrdinalIgnoreCase);
            string itemName = isArabic ? item.Product_NameArb : item.Product_NameEng;

            return Json(new
            {
                success = true,
                itemCode = productNo,
                itemName = itemName ?? "",
                packings = packings
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult PrintBarcode(string itemCode, int packingId, int qty = 1, bool showPrice = true, bool showCountry = false)
        {
            if (Session["UserName"] == null)
                return RedirectToAction("Index", "Home");

            if (qty < 1 || qty > 500)
                return Content("<h3 style='color:red;text-align:center;margin-top:40px;'>Print quantity must be between 1 and 500.</h3>", "text/html");

            itemCode = (itemCode ?? string.Empty).Trim();
            var item = db.POS_ITEM.FirstOrDefault(x => x.Product_No == itemCode || x.BarCode == itemCode);

            if (item == null)
                return Content("<h3 style='color:red;text-align:center;margin-top:40px;'>Item not found.</h3>", "text/html");

            string productNo = string.IsNullOrWhiteSpace(item.Product_No)
                ? (item.BarCode ?? string.Empty).Trim()
                : item.Product_No.Trim();

            var packing = db.POS_ItemPacking
                .FirstOrDefault(x => x.Id == packingId && x.Product_No == productNo);

            if (packing == null || string.IsNullOrWhiteSpace(packing.BarCode))
                return Content("<h3 style='color:red;text-align:center;margin-top:40px;'>Barcode not found.</h3>", "text/html");

            try
            {
                string barcode = packing.BarCode.Trim();
                bool isArabic = string.Equals(GetSessionValue(), "arb", StringComparison.OrdinalIgnoreCase) || string.Equals(GetSessionValue(), "ar", StringComparison.OrdinalIgnoreCase);
                string itemName = isArabic ? item.Product_NameArb : item.Product_NameEng;
                string storeCode = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();

                int posNo;
                int.TryParse(Convert.ToString(Session["Posno"]), out posNo);

                POS_AppCompany company = db.POS_AppCompany
                    .FirstOrDefault(x => x.Store_Code != null && x.Store_Code.Trim() == storeCode && x.PosNo == posNo);

                string companyName = company == null
                    ? ""
                    : (isArabic ? company.CompanyNameArb : company.CompanyName) ?? "";

                string priceText = showPrice
                    ? (packing.Price ?? 0).ToString("0.000", CultureInfo.InvariantCulture) + " KD"
                    : "";

                string countryName = string.Empty;
                if (showCountry && item.CountryId.HasValue)
                {
                    var country = db.Database.SqlQuery<CountryMasterRecord>(
                        "SELECT CountryId,CountryNameEng,CountryNameArb FROM dbo.POS_Country WHERE CountryId=@CountryId",
                        new SqlParameter("@CountryId", item.CountryId.Value)).FirstOrDefault();
                    if (country != null)
                        countryName = (isArabic ? country.CountryNameArb : country.CountryNameEng) ?? string.Empty;
                }

                byte[] barcodeImage = CreateBarcodeImage(barcode);
                DataTable data = CreateBarcodeLabelTable();

                for (int i = 0; i < qty; i++)
                {
                    DataRow row = data.NewRow();
                    row["CompanyName"] = companyName;
                    row["ItemName"] = itemName ?? "";
                    row["Barcode"] = barcode;
                    row["BarcodeImage"] = barcodeImage;
                    row["PriceText"] = priceText;
                    row["Country"] = countryName;
                    data.Rows.Add(row);
                }

                using (LocalReport report = new LocalReport
                {
                    ReportPath = Server.MapPath("~/Reports/BarcodeLabel.rdlc")
                })
                {

                    report.DataSources.Clear();
                    report.DataSources.Add(new ReportDataSource("BarcodeDataSet", data));

                    byte[] bytes = report.Render("PDF");

                    Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
                    Response.Cache.SetNoStore();
                    Response.AddHeader(
                        "Content-Disposition",
                        "inline; filename=Barcode_" + barcode + ".pdf"
                    );

                    return File(bytes, "application/pdf");
                }
            }
            catch (Exception ex)
            {
                return Content(
                    "<h3 style='color:red;text-align:center;margin-top:40px;'>" +
                    Server.HtmlEncode(ex.GetBaseException().Message) +
                    "</h3>",
                    "text/html"
                );
            }
        }

        private static DataTable CreateBarcodeLabelTable()
        {
            // Use the same typed schema selected in BarcodeLabel.rdlc, including Country.
            return new POS.Reports.DataSet1.BarcodeDataSetDataTable();
        }

        private static byte[] CreateBarcodeImage(string barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode) || barcode.Length > 64 || barcode.Any(ch => ch < 32 || ch > 126))
                throw new ArgumentException("Barcode must contain 1-64 printable ASCII characters.");

            Barcode128 code128 = new Barcode128
            {
                CodeType = Barcode.CODE128,
                Code = barcode,
                BarHeight = 42f,
                X = 1.1f,
                Font = null
            };

            using (System.Drawing.Image image = code128.CreateDrawingImage(Color.Black, Color.White))
            using (Bitmap padded = new Bitmap(image.Width + 20, image.Height))
            using (MemoryStream stream = new MemoryStream())
            {
                using (Graphics graphics = Graphics.FromImage(padded))
                {
                    graphics.Clear(Color.White);
                    graphics.DrawImageUnscaled(image, 10, 0);
                }
                padded.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
        }
    }
}
