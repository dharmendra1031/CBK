using iTextSharp.text.pdf;
using Microsoft.Reporting.WebForms;
using POS.Models;
using POS.Repository;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Web.Mvc;
using Warning = Microsoft.Reporting.WebForms.Warning;

namespace POS.Controllers
{
    public class SalesController : Controller
    {
        public GenericUnitOfWork _unitOfWork = new GenericUnitOfWork();
        private readonly POSDBMEntities db;

        public SalesController()
        {
            db = new POSDBMEntities();
        }


        public bool setSession(string sessionvalue)
        {
            Session["lang"] = sessionvalue.ToString();
            ViewBag.lang = Session["lang"];
            return true;
        }
       
        
        public ActionResult Index()
        {
            return RedirectToAction("TouchPOS");
        }

        private bool IsFullDiscountAllowed(string storeNo, short posNo)
        {
            string flag = db.Database.SqlQuery<string>(
                @"SELECT TOP (1) ISNULL(AllowFullDiscount,N'N') FROM dbo.POS_AppSetup
                  WHERE LTRIM(RTRIM(store_code))=@StoreNo AND PosNo=@PosNo",
                new SqlParameter("@StoreNo", (storeNo ?? "").Trim()),
                new SqlParameter("@PosNo", posNo)).FirstOrDefault();
            return string.Equals((flag ?? "N").Trim(), "Y", StringComparison.OrdinalIgnoreCase);
        }

        private bool IsItemDiscountAllowed(string storeNo, short posNo)
        {
            var flag = db.Database.SqlQuery<string>(@"SELECT TOP (1) PerItemDiscountInGrid
                FROM dbo.POS_AppSetup WHERE LTRIM(RTRIM(store_code))=@Store AND PosNo=@Pos",
                new SqlParameter("@Store", storeNo.Trim()), new SqlParameter("@Pos", posNo)).FirstOrDefault();
            return string.Equals((flag ?? "N").Trim(), "Y", StringComparison.OrdinalIgnoreCase);
        }

        // Amount is a discount on the entire row; percentage follows quantity changes.
        internal static decimal CalculateItemDiscount(decimal gross, string mode, decimal value)
        {
            gross = Math.Round(gross, 3);
            if (value < 0 || (mode != "A" && mode != "P"))
                throw new ArgumentException("Invalid item discount.");
            if (mode == "P" && value > 100)
                throw new ArgumentException("Item discount percentage cannot exceed 100%.");
            if (gross <= 0) return 0;
            return Math.Min(gross, Math.Round(mode == "P" ? gross * value / 100m : value, 3));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public JsonResult ChangeItemDiscount(int sno, string mode, decimal value)
        {
            if (Session["UserName"] == null) return Json(new { success=false, message="Session expired. Please login again." });
            string store = GetStoreNo(); short pos = GetPosNo();
            mode = (mode ?? "").ToUpperInvariant();
            value = Math.Round(value, 3);
            if (!ModelState.IsValid || value < 0 || (mode != "A" && mode != "P"))
                return CartJson(false, "Enter a valid item discount.");
            if (value > 0 && !IsItemDiscountAllowed(store, pos))
                return CartJson(false, "Per item discount is disabled in Company Info.");
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var item = db.POS_TempDayTran.FirstOrDefault(x => x.Store_No == store && x.Ds_PosNo == pos && x.Sno == sno);
                if (item == null) return CartJson(false, "Item not found. Reload the cart.");
                decimal gross = Math.Round(ToDecimal(item.Ds_Rate) * ToDecimal(item.Ds_Qty), 3);
                if (gross <= 0 || (mode == "P" && value > 100) || (mode == "A" && value > gross))
                    return CartJson(false, "Discount must be between zero and the row amount (100%).");
                item.ItemDiscountMode = mode;
                item.ItemDiscountValue = value;
                item.ItemDiscountAmount = CalculateItemDiscount(gross, mode, value);
                item.Ds_Total = gross - item.ItemDiscountAmount;
                db.SaveChanges(); transaction.Commit();
            }
            return CartJson(true, "");
        }

        public ActionResult TouchPOS()
        {
            if (Session["UserName"] == null)
                return RedirectToAction("Index", "Home");

            string lang = GetSessionValue();
            SetLanguage(lang);

            string storeNo = GetStoreNo();
            short posNo = GetPosNo();
            bool isArabic = IsArabicLanguage();

            ViewBag.lang = lang;
            ViewBag.PageName = "Sales";
            ViewBag.Currency = isArabic ? "د.ك" : "KD";
            ViewBag.VatPercent = 2;
            ViewBag.StoreNo = storeNo;
            ViewBag.AllowFullDiscount = IsFullDiscountAllowed(storeNo, posNo);
            ViewBag.PerItemDiscountInGrid = IsItemDiscountAllowed(storeNo, posNo);
            ViewBag.PosNo = posNo;
            ViewBag.UserName = GetUserName();
            ViewBag.InvoiceNo = GetInvoiceNo(storeNo, posNo);
            ViewBag.ShiftNo = GetShiftNo(storeNo, posNo);

            var items = GetItemList(null);

            return View(items);
        }

        [HttpGet]
        public JsonResult GetTouchInfo()
        {
            string storeNo = GetStoreNo();
            short posNo = GetPosNo();

            return Json(new
            {
                storeNo = storeNo,
                posNo = posNo,
                userName = GetUserName(),
                invoiceNo = GetInvoiceNo(storeNo, posNo),
                shiftNo = GetShiftNo(storeNo, posNo),
                allowFullDiscount = IsFullDiscountAllowed(storeNo, posNo),
                perItemDiscountInGrid = IsItemDiscountAllowed(storeNo, posNo),
                lang = GetSessionValue()
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetTempCart()
        {
            return CartJson(true, "");
        }

        //[HttpGet]
        //public JsonResult ItemSearch(string search)
        //{
        //    // return Json(GetItemList(search), JsonRequestBehavior.AllowGet);

        //}


        [HttpGet]
        public JsonResult ItemSearch(string search, int page = 1)
        {
            const int pageSize = 10;

            if (page < 1)
            {
                page = 1;
            }

            // Item Search ke liye images load nahi hongi.
            var allItems = GetItemList(search, false);

            int totalItems = allItems.Count;

            var items = allItems
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.Product_SalePrice,
                    x.BarCode,
                    x.Product_No,
                    x.Product_NameEng,
                    x.Product_NameArb,
                    x.UOM,
                    x.UOM_AR,
                    x.Packing
                })
                .ToList();

            return Json(new
            {
                items = items,
                currentPage = page,
                totalPages = totalItems == 0
                    ? 0
                    : (int)Math.Ceiling(
                        totalItems / (double)pageSize
                    )
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult BindCustomerNo(string custNo)
        {
            var result = new TouchCustomerViewModel();

            if (string.IsNullOrWhiteSpace(custNo))
                return Json(result, JsonRequestBehavior.AllowGet);

            string code = custNo.Trim();
            int customerId = 0;
            bool hasCustomerId = int.TryParse(code, out customerId) && customerId > 0;

            var customer = hasCustomerId
                ? _unitOfWork.GetRepositoryInstance<POS_ShareHolder>()
                    .GetListParameter(x => x.Custno == customerId || x.MobileNo == code)
                    .FirstOrDefault()
                : _unitOfWork.GetRepositoryInstance<POS_ShareHolder>()
                    .GetListParameter(x => x.MobileNo == code)
                    .FirstOrDefault();

            if (customer != null)
            {
                result.found = true;
                result.Customerno = Convert.ToString(customer.Custno);
                result.Customername = customer.CustomerName ?? "";
                result.MobileNo = customer.MobileNo ?? "";
                result.amt = ToDecimal(customer.Purchaseamt);
            }

            return Json(result, JsonRequestBehavior.AllowGet);
        }



        [HttpPost]
        public JsonResult AddItemToTemp(TouchAddItemRequest model)
        {
            if (Session["UserName"] == null)
                return CartJson(false, "Session expired. Please login again.");

            if (model == null || string.IsNullOrWhiteSpace(model.Barcode))
                return CartJson(false, "Enter barcode");

            string code = model.Barcode.Trim();
            decimal qty = model.Quantity <= 0 ? 1 : model.Quantity;
            string storeNo = GetStoreNo();
            short posNo = GetPosNo();
            string cashier = GetUserName();
            int invoiceNo = GetInvoiceNo(storeNo, posNo);
            int shiftNo = GetShiftNo(storeNo, posNo);
            int custCode = ParseCustomerCode(model.CustomerNo);

            var result = (from pack in _unitOfWork.GetRepositoryInstance<POS_ItemPacking>().SelectAll()
                          join item in _unitOfWork.GetRepositoryInstance<POS_ITEM>().SelectAll()
                              on pack.Product_No equals item.Product_No
                          where pack.BarCode == code || pack.Product_No == code
                          select new
                          {
                              pack.BarCode,
                              pack.Product_No,
                              pack.UnitID,
                              pack.Packing,
                              item.Product_NameEng,
                              item.Product_NameArb,
                              pack.SaleLast,
                              pack.CostAvg,
                              item.Product_Group,
                              item.SUPP_CODE,
                              item.SUPP_NAME,
                              item.SUPP_NAME_ENG
                          }).FirstOrDefault();

            if (result == null)
                return CartJson(false, "Item Not Found");

            try
            {
                var setup = _unitOfWork.GetRepositoryInstance<POS_AppSetup>()
                    .GetListParameter(x => x.PosNo == posNo && x.store_code == storeNo.Trim())
                    .FirstOrDefault();

                if (setup != null && !string.IsNullOrWhiteSpace(setup.Stock) && setup.Stock.ToUpper() == "Y")
                {
                    decimal stockQty = db.Database.SqlQuery<decimal>(@"
                        SELECT CAST(ISNULL(SUM(ISNULL(StockQty, 0)), 0) AS DECIMAL(18,3))
                        FROM dbo.vw_InventoryAvailableByUom
                        WHERE LTRIM(RTRIM(ISNULL(Store_Code, ''))) = @StoreNo
                          AND LTRIM(RTRIM(ISNULL(ItemCode, ''))) = @ItemCode
                          AND ISNULL(uomid, 0) = @UomId",
                        new SqlParameter("@StoreNo", storeNo.Trim()),
                        new SqlParameter("@ItemCode", result.BarCode ?? code),
                        new SqlParameter("@UomId", result.UnitID)
                    ).FirstOrDefault();

                    decimal gridQty = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>()
                        .GetListParameter(s => s.Store_No == storeNo.Trim() && s.Ds_PosNo == posNo && s.Ds_BarCode == result.BarCode)
                        .ToList()
                        .Sum(s => ToDecimal(s.Ds_Qty));

                    if (stockQty < qty + gridQty)
                        return CartJson(false, "Not Enough Stock");
                }
            }
            catch
            {
                return CartJson(
                        false,
                        "Stock could not be verified. Please try again."
                    );
            }

            decimal rate = ToDecimal(result.SaleLast);
            decimal cost = ToDecimal(result.CostAvg);
            decimal total = Math.Round(rate * qty, 3);
            decimal totalCost = Math.Round(cost * qty, 3);

            int? max = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>()
                .GetListParameter(x => x.Store_No == storeNo.Trim() && x.Ds_PosNo == posNo)
                .Max(u => (int?)u.Sno);



            // 1. Check karein ki kya yeh item pehle se cart/temp table mein hai
            var existingItem = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>()
                .GetListParameter(x => x.Store_No == storeNo.Trim() && x.Ds_PosNo == posNo && x.Ds_BarCode == (result.BarCode ?? code))
                .FirstOrDefault();

            if (existingItem != null)
            {
                _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().UpdateByWhereClause(
             x => x.Store_No == storeNo.Trim() && x.Ds_PosNo == posNo && x.Ds_BarCode == (result.BarCode ?? code),
             item =>
             {
                 decimal newQty = ToDecimal(item.Ds_Qty) + qty;
                 item.Ds_Qty = Convert.ToDouble(newQty);
                 // Keep the original cart rate for a discounted row when the barcode is scanned again.
                 decimal lineGross = Math.Round((item.ItemDiscountMode == null ? rate : ToDecimal(item.Ds_Rate)) * newQty, 3);
                 item.ItemDiscountAmount = CalculateItemDiscount(lineGross, item.ItemDiscountMode ?? "A", item.ItemDiscountValue ?? 0);
                 if (item.ItemDiscountMode == "A") item.ItemDiscountValue = item.ItemDiscountAmount;
                 item.Ds_Total = lineGross - item.ItemDiscountAmount;
                 item.Ds_Cost = Math.Round(cost * newQty, 3);
                 item.Product_CostPrice = Math.Round(cost * newQty, 3);
                 item.Ds_InvoiceNo = invoiceNo;
                 item.Ds_Cashier = cashier;
                 item.Ds_Zno = shiftNo;
             }
                 );
            }
            else
            {

                // 3. Agar naya item hai, toh Max Sno nikal kar Insert karein
                //int? max = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>()
                //    .GetListParameter(x => x.Store_No == storeNo.Trim() && x.Ds_PosNo == posNo)
                //    .Max(u => (int?)u.Sno);

                var listitem = new POS_TempDayTran();
                listitem.Sno = (max ?? 0) + 1;
                listitem.Ds_Qty = Convert.ToDouble(qty);
                listitem.Ds_PName = result.Product_NameArb ?? "";
                listitem.Ds_PnameEng = result.Product_NameEng ?? "";
                listitem.Ds_ProdID = result.Product_No ?? "";
                listitem.Ds_BarCode = result.BarCode ?? code;
                listitem.Ds_Rate = rate;
                listitem.Ds_Total = total;
                listitem.Ds_CustCode = custCode;
                listitem.Ds_Cost = totalCost;
                listitem.Product_CostPrice = totalCost;
                listitem.Ds_InvoiceNo = invoiceNo;
                listitem.Ds_PosNo = posNo;
                listitem.Ds_Cashier = cashier;
                listitem.Transfer_State = 0;
                listitem.group_code = result.Product_Group;
                listitem.Ds_Zno = shiftNo;
                listitem.Ds_Zflag = 0;
                listitem.tran_tr = 0;
                listitem.Store_No = storeNo.Trim();
                listitem.UOM_ID = result.UnitID;
                listitem.Packing = result.Packing == null ? "" : result.Packing.ToString();
                listitem.SUPP_CODE = result.SUPP_CODE ?? "";
                listitem.SUPP_NAME = !string.IsNullOrWhiteSpace(result.SUPP_NAME) ? result.SUPP_NAME : (result.SUPP_NAME_ENG ?? "");

                _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Insert(listitem);
            }


            return CartJson(true, "");

            //var listitem = new POS_TempDayTran();
            //listitem.Sno = (max ?? 0) + 1;
            //listitem.Ds_Qty = Convert.ToDouble(qty);
            //listitem.Ds_PName = result.Product_NameArb ?? "";
            //listitem.Ds_PnameEng = result.Product_NameEng ?? "";
            //listitem.Ds_ProdID = result.Product_No ?? "";
            //listitem.Ds_BarCode = result.BarCode ?? code;
            //listitem.Ds_Rate = rate;
            //listitem.Ds_Total = total;
            //listitem.Ds_CustCode = custCode;
            //listitem.Ds_Cost = totalCost;
            //listitem.Product_CostPrice = totalCost;
            //listitem.Ds_InvoiceNo = invoiceNo;
            //listitem.Ds_PosNo = posNo;
            //listitem.Ds_Cashier = cashier;
            //listitem.Transfer_State = 0;
            //listitem.group_code = result.Product_Group;
            //listitem.Ds_Zno = shiftNo;
            //listitem.Ds_Zflag = 0;
            //listitem.tran_tr = 0;
            //listitem.Store_No = storeNo.Trim();
            //listitem.UOM_ID = result.UnitID;
            //listitem.Packing = result.Packing == null ? "" : result.Packing.ToString();
            //listitem.SUPP_CODE = result.SUPP_CODE ?? "";
            //listitem.SUPP_NAME = !string.IsNullOrWhiteSpace(result.SUPP_NAME) ? result.SUPP_NAME : (result.SUPP_NAME_ENG ?? "");

            //_unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Insert(listitem);
            //return CartJson(true, "");
        }

        [HttpPost]
        public JsonResult ChangeTempQty(int sno, decimal step)
        {
            string storeNo = GetStoreNo();
            short posNo = GetPosNo();

            var item = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>()
                .GetListParameter(x => x.Store_No == storeNo && x.Ds_PosNo == posNo && x.Sno == sno)
                .FirstOrDefault();

            if (item == null)
                return CartJson(false, "Item Not Found");

            decimal oldQty = ToDecimal(item.Ds_Qty);
            decimal newQty = oldQty + step;

            if (newQty <= 0)
                return RemoveTempItem(sno);

            if (step > 0)
            {
                decimal availableStock =
                    db.Database.SqlQuery<decimal>(@"
            SELECT CAST(
                ISNULL(SUM(ISNULL(StockQty, 0)), 0)
                AS DECIMAL(18,3)
            )
            FROM dbo.vw_InventoryAvailableByUom
            WHERE LTRIM(RTRIM(ISNULL(Store_Code, ''))) = @StoreNo
              AND LTRIM(RTRIM(ISNULL(ItemCode, ''))) = @ItemCode
              AND ISNULL(uomid, 0) = @UomId",
                        new SqlParameter("@StoreNo", storeNo.Trim()),
                        new SqlParameter(
                            "@ItemCode",
                            (item.Ds_BarCode ?? "").Trim()
                        ),
                        new SqlParameter(
                            "@UomId",
                            item.UOM_ID ?? 0
                        )
                    ).FirstOrDefault();

                if (availableStock < newQty)
                {
                    return CartJson(
                        false,
                        "Not Enough Stock. Available: " +
                        availableStock.ToString(
                            "0.###",
                            CultureInfo.InvariantCulture
                        )
                    );
                }
            }

            decimal rate = ToDecimal(item.Ds_Rate);
            decimal oldCost = ToDecimal(item.Ds_Cost);
            decimal unitCost = oldQty > 0 ? oldCost / oldQty : 0;
            decimal gross = Math.Round(rate * newQty, 3);
            decimal lineDiscount = CalculateItemDiscount(gross, item.ItemDiscountMode ?? "A", item.ItemDiscountValue ?? 0);
            decimal discountValue = item.ItemDiscountMode == "P" ? (item.ItemDiscountValue ?? 0) : lineDiscount;

            db.Database.ExecuteSqlCommand(@"
                UPDATE POS_TempDayTran
                   SET Ds_Qty = @Qty,
                       Ds_Total = @Total,
                       ItemDiscountAmount = @ItemDiscount,
                       ItemDiscountValue = @DiscountValue,
                       Ds_Cost = @Cost,
                       Product_CostPrice = @Cost
                 WHERE Store_No = @StoreNo
                   AND Ds_PosNo = @PosNo
                   AND Sno = @Sno",
                new SqlParameter("@Qty", Convert.ToDouble(newQty)),
                new SqlParameter("@Total", gross - lineDiscount),
                new SqlParameter("@ItemDiscount", lineDiscount),
                new SqlParameter("@DiscountValue", discountValue),
                new SqlParameter("@Cost", Math.Round(unitCost * newQty, 3)),
                new SqlParameter("@StoreNo", storeNo),
                new SqlParameter("@PosNo", posNo),
                new SqlParameter("@Sno", sno));

            item.Ds_Qty = Convert.ToDouble(newQty);
            item.Ds_Total = gross - lineDiscount;
            return CartJson(true, "");
        }

        [HttpPost]
        public JsonResult RemoveTempItem(int sno)
        {
            string storeNo = GetStoreNo();
            short posNo = GetPosNo();

            db.Database.ExecuteSqlCommand(@"
                DELETE FROM POS_TempDayTran
                 WHERE Store_No = @StoreNo
                   AND Ds_PosNo = @PosNo
                   AND Sno = @Sno",
                new SqlParameter("@StoreNo", storeNo),
                new SqlParameter("@PosNo", posNo),
                new SqlParameter("@Sno", sno));

            ReorderTempSno(storeNo, posNo);
            return CartJson(true, "");
        }

        [HttpPost]
        public JsonResult SaveTouchPayment(TouchPaymentRequest formdata)
        {
            if (Session["UserName"] == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Session expired. Please login again."
                });
            }

            if (formdata == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid payment data."
                });
            }

            string storeNo = GetStoreNo();

            short posNo = GetPosNo();
            string cashier = GetUserName();

            if (string.IsNullOrWhiteSpace(storeNo))
            {
                return Json(new
                {
                    success = false,
                    message = "Store code was not found in session."
                });
            }

            string storeName = db.Database.SqlQuery<string>(@"
    SELECT TOP 1 ISNULL(Store_Name, '')
    FROM POS_Stores_definition
    WHERE LTRIM(RTRIM(Store_Code)) = @StoreNo",
                new SqlParameter("@StoreNo", storeNo)
            ).FirstOrDefault();

            storeName = (storeName ?? "").Trim();

            if (string.IsNullOrWhiteSpace(storeName))
            {
                return Json(new
                {
                    success = false,
                    message = "Store name was not found for Store " + storeNo + "."
                });
            }
            //short posNo = GetPosNo();
            //string cashier = GetUserName();

            int invoiceNo = formdata.Ds_InvoiceNo > 0
                ? formdata.Ds_InvoiceNo
                : GetInvoiceNo(storeNo, posNo);

            int shiftNo = formdata.Ds_Shift > 0
                ? formdata.Ds_Shift
                : GetShiftNo(storeNo, posNo);

            var tempRows = _unitOfWork
                .GetRepositoryInstance<POS_TempDayTran>()
                .GetListParameter(x =>
                    x.Store_No == storeNo.Trim() &&
                    x.Ds_PosNo == posNo)
                .ToList();

            if (tempRows.Count == 0)
            {
                return Json(new
                {
                    success = false,
                    message = "No item selected."
                });
            }

            decimal grossSubtotal = tempRows.Sum(x => Math.Round(ToDecimal(x.Ds_Rate) * ToDecimal(x.Ds_Qty), 3));
            bool itemDiscountAllowed = IsItemDiscountAllowed(storeNo, posNo);
            foreach (var row in tempRows)
            {
                decimal gross = Math.Round(ToDecimal(row.Ds_Rate) * ToDecimal(row.Ds_Qty), 3);
                decimal itemDiscount = row.ItemDiscountAmount ?? 0;
                // Legacy rows without item discounts retain their existing save behavior.
                if (row.ItemDiscountMode == null && (row.ItemDiscountValue ?? 0) == 0 && itemDiscount == 0)
                    continue;
                if (itemDiscount < 0 || (gross >= 0 && itemDiscount > gross) ||
                    (!itemDiscountAllowed && itemDiscount > 0))
                    return Json(new { success=false, message="Item discount is invalid or disabled. Reload the cart and remove the discounted item or enable the setting." });
                if (row.ItemDiscountMode != "A" && row.ItemDiscountMode != "P")
                    return Json(new { success=false, message="Invalid item discount mode. Reload the cart." });
                if (row.ItemDiscountValue < 0 || (row.ItemDiscountMode == "P" && row.ItemDiscountValue > 100) ||
                    itemDiscount != CalculateItemDiscount(gross, row.ItemDiscountMode ?? "A", row.ItemDiscountValue ?? 0) ||
                    ToDecimal(row.Ds_Total) != gross - itemDiscount)
                    return Json(new { success=false, message="Cart amounts changed. Reload the cart before payment." });
            }
            decimal subTotal = tempRows.Sum(x => ToDecimal(x.Ds_Total));

            decimal discount = Math.Round(formdata.Discount, 3);

            if (discount < 0 || discount > subTotal)
                return Json(new { success = false, message = "Discount amount must be between zero and the item subtotal (100%)." });

            decimal deliveryCharges =
        Math.Round(
        formdata.DeliveryCharges,
        3
         );

            if (deliveryCharges < 0)
            {
                deliveryCharges = 0;
            }

            //decimal grandTotal = Math.Round(subTotal - discount, 3);
            decimal grandTotal = Math.Round((subTotal - discount) + deliveryCharges, 3);

            //29/07/2026--fix again check data 
            if (Math.Round(formdata.Ds_Total, 3) != grandTotal)
                return Json(new { success = false, message = "Sale amount mismatch. Please refresh and try again." });


            //decimal grandTotal = Math.Round((formdata.Ds_Total, 3);

            // This is read from the current store/POS setup, never trusted from the browser.
            bool allowFullDiscount = IsFullDiscountAllowed(storeNo, posNo);
            if (grossSubtotal > 0 && discount == subTotal && !allowFullDiscount)
                return Json(new { success = false, message = "Full discount is not allowed for this POS. Set Allow Full Discount to Y in Company Info." });
            bool fullDiscountSale = allowFullDiscount && grossSubtotal > 0 && discount == subTotal && grandTotal == 0;
            if (grandTotal < 0 || (grandTotal == 0 && !fullDiscountSale))
            {
                return Json(new
                {
                    success = false,
                    message = "Zero payable is allowed only when the item subtotal is fully discounted."
                });
            }

            

            bool isCash = formdata.PaymentTypeId == 1;
            bool isCard = formdata.PaymentTypeId == 2;
            bool isSplit = formdata.PaymentTypeId == 3;
            bool isLink = formdata.PaymentTypeId == 4;

            if (!isCash && !isCard && !isSplit && !isLink)
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid payment type."
                });
            }

            decimal cashReceived = 0;
            decimal cashApplied = 0;
            decimal cardAmount = 0;
            decimal linkAmount = 0;
            decimal changeAmount = 0;

            if (fullDiscountSale)
            {
                // No money is collected for a fully discounted invoice. Stock still posts normally.
                isCash = true;
                isCard = false;
                isSplit = false;
                isLink = false;
            }
            else if (isCash)
            {
                cashReceived = Math.Round(formdata.Ds_Cash, 3);

                if (cashReceived <= 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Enter cash amount."
                    });
                }

                if (cashReceived < grandTotal)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "Cash amount cannot be less than payable amount. Remaining: " +
                            Math.Round(grandTotal - cashReceived, 3)
                                .ToString("0.000", CultureInfo.InvariantCulture)
                    });
                }

                cashApplied = grandTotal;

                changeAmount = Math.Round(
                    cashReceived - grandTotal,
                    3
                );
            }
            else if (isLink)
            {
                // LINK is a full non-cash payment. It never contributes to Cash/Knet or Split.
                linkAmount = grandTotal;
            }
            else if (isCard)
            {
                cashReceived = 0;
                cashApplied = 0;
                cardAmount = grandTotal;
                changeAmount = 0;
            }
            else
            {
                // SPLIT PAYMENT
                cashReceived = Math.Round(formdata.Ds_Cash, 3);
                cardAmount = Math.Round(formdata.Ds_Knet, 3);

              
                if (cardAmount <= 0 || cardAmount >= grandTotal)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "For split payment, Card / WAMD amount must be greater than zero " +
                            "and less than total payable."
                    });
                }

                decimal cashRequired = Math.Round(
                    grandTotal - cardAmount,
                    3
                );

                if (cashReceived <= 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Enter cash amount."
                    });
                }

                if (cashReceived < cashRequired)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "Cash amount is less than remaining amount. Remaining: " +
                            Math.Round(cashRequired - cashReceived, 3)
                                .ToString("0.000", CultureInfo.InvariantCulture)
                    });
                }

                cashApplied = cashRequired;

                changeAmount = Math.Round(
                    cashReceived - cashRequired,
                    3
                );
            }

            string payMode = isSplit
                ? "SPLIT"
                : isCard
                    ? "KNET"
                    : isLink ? "LINK" : "CASH";

            string payMode2 = cardAmount > 0
                ? "KNET"
                : isLink ? "LINK" : "";

            int custCode = formdata.Ds_CustCode;
            string custName = formdata.Ds_CustName ?? "";
            string mobileNo = formdata.MobileNo ?? "";
            decimal custBalance = formdata.Ds_CustBalance;

            POS_ShareHolder custDetails = null;

            if (custCode > 0 || !string.IsNullOrWhiteSpace(mobileNo))
            {
                string custCodeText = custCode.ToString();

                custDetails = _unitOfWork
                    .GetRepositoryInstance<POS_ShareHolder>()
                    .GetListParameter(x =>
                        x.Custno == custCode ||
                        x.MobileNo == custCodeText ||
                        x.MobileNo == mobileNo)
                    .FirstOrDefault();

                if (custDetails != null)
                {
                    custCode = custDetails.Custno ?? 0;

                    custName = !string.IsNullOrWhiteSpace(custDetails.CustomerName)
                        ? custDetails.CustomerName
                        : custName;

                    mobileNo = !string.IsNullOrWhiteSpace(custDetails.MobileNo)
                        ? custDetails.MobileNo
                        : mobileNo;

                    custBalance = ToDecimal(custDetails.Purchaseamt);
                }
                else if (!string.IsNullOrWhiteSpace(custName) ||
                         !string.IsNullOrWhiteSpace(mobileNo))
                {
                    if (custCode <= 0 ||
                        (!string.IsNullOrWhiteSpace(mobileNo) &&
                         custCode.ToString() == mobileNo))
                    {
                        int maxCustNo =
                            db.POS_ShareHolder.Max(x => (int?)x.Custno) ?? 0;

                        custCode = maxCustNo + 1;
                    }
                }
            }
            else
            {
                custCode = 0;
                custName = "";
                mobileNo = "";
                custBalance = 0;
            }

            DateTime now = DateTime.Now;

            string time = now.ToString(
                "HH:mm:ss",
                CultureInfo.InvariantCulture
            );

            string date = now.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture
            );

            int dateNo = int.Parse(
                now.ToString(
                    "yyyyMMdd",
                    CultureInfo.InvariantCulture
                )
            );

            using (var tran =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    db.Database.CommandTimeout = 90;

                    //string stockError = db.Database.SqlQuery<string>(@"SELECT TOP 1 'Not Enough Stock for Item ' + T.ItemCode + '. Available: ' + CONVERT(varchar(30),CAST(ISNULL(S.AvailableQty,0) AS decimal(18,3))) + ', Required: ' + CONVERT(varchar(30),CAST(T.RequiredQty AS decimal(18,3))) FROM (SELECT LTRIM(RTRIM(ISNULL(Ds_BarCode,''))) ItemCode,ISNULL(UOM_ID,0) UomId,SUM(ABS(CAST(ISNULL(Ds_Qty,0) AS decimal(18,3)))) RequiredQty FROM dbo.POS_TempDayTran WHERE LTRIM(RTRIM(ISNULL(Store_No,'')))=@StoreNo AND ISNULL(Ds_PosNo,0)=@PosNo AND ISNULL(Ds_Rate,0)>=0 GROUP BY LTRIM(RTRIM(ISNULL(Ds_BarCode,''))),ISNULL(UOM_ID,0)) T OUTER APPLY (SELECT SUM(CAST(ISNULL(StockQty,0) AS decimal(18,3))) AvailableQty FROM dbo.POS_Stock WHERE LTRIM(RTRIM(ISNULL(Store_Code,'')))=@StoreNo AND LTRIM(RTRIM(ISNULL(ItemCode,'')))=T.ItemCode AND ISNULL(uomid,0)=T.UomId) S WHERE EXISTS (SELECT 1 FROM dbo.POS_AppSetup WHERE LTRIM(RTRIM(ISNULL(store_code,'')))=@StoreNo AND ISNULL(PosNo,0)=@PosNo AND UPPER(LTRIM(RTRIM(ISNULL(Stock,''))))='Y') AND ISNULL(S.AvailableQty,0)<T.RequiredQty", new SqlParameter("@StoreNo", storeNo.Trim()), new SqlParameter("@PosNo", posNo)).FirstOrDefault();

                    db.Database.ExecuteSqlCommand("EXEC dbo.usp_InventoryBegin;");

                    string stockError = db.Database.SqlQuery<string>(@"
;WITH Cart AS
(
    SELECT T.Ds_BarCode, T.Ds_ProdID,
        ABS(CONVERT(decimal(18,6),ISNULL(T.Ds_Qty,0))) Qty,
        M.Product_No, M.FactorToBase
    FROM dbo.POS_TempDayTran T
    LEFT JOIN dbo.POS_InventoryUnitMap M
        ON M.Barcode=LTRIM(RTRIM(T.Ds_BarCode))
        AND M.UOM_ID=T.UOM_ID
        AND M.Product_No=LTRIM(RTRIM(T.Ds_ProdID))
    WHERE LTRIM(RTRIM(T.Store_No))=@StoreNo
    AND T.Ds_PosNo=@PosNo AND ISNULL(T.Ds_Rate,0)>=0
AND T.Ds_PosNo=@PosNo AND ISNULL(T.Ds_Rate,0)>=0 AND ISNULL(T.Ds_ProdID,N'')<>N'0'
), Required AS
(
    SELECT Product_No,SUM(Qty*FactorToBase) RequiredBaseQty
    FROM Cart WHERE Product_No IS NOT NULL GROUP BY Product_No
), Errors AS
(
    SELECT 0 Priority,CAST(N'Invalid inventory conversion for barcode '
        +ISNULL(Ds_BarCode,N'') AS nvarchar(4000)) Message
    FROM Cart WHERE Product_No IS NULL
    UNION ALL
    SELECT 1,CAST(N'Not enough base-unit stock for product '+R.Product_No
        +N'. Available: '+CONVERT(nvarchar(40),ISNULL(B.BaseStockQty,0))
        +N'. Required: '+CONVERT(nvarchar(40),R.RequiredBaseQty)
        AS nvarchar(4000))
    FROM Required R
    LEFT JOIN dbo.vw_InventoryBaseBalance B
        ON B.Product_No=R.Product_No
       AND LTRIM(RTRIM(B.Store_Code))=@StoreNo
    WHERE ISNULL(B.BaseStockQty,0)<R.RequiredBaseQty
      AND EXISTS (SELECT 1 FROM dbo.POS_AppSetup A
          WHERE LTRIM(RTRIM(A.store_code))=@StoreNo AND A.PosNo=@PosNo
            AND UPPER(LTRIM(RTRIM(A.Stock)))='Y')
)
SELECT TOP(1) Message FROM Errors ORDER BY Priority;",
new SqlParameter("@StoreNo", storeNo.Trim()),
new SqlParameter("@PosNo", posNo)).FirstOrDefault();

                    if (!string.IsNullOrWhiteSpace(stockError))
                        return Json(new { success = false, message = stockError });

                    db.Database.ExecuteSqlCommand(@"
                UPDATE POS_TempDayTran
                   SET Ds_InvoiceNo = @InvoiceNo,
                       Ds_CustCode = @CustCode,
                       Ds_Cashier = @Cashier,
                       Ds_Zno = @ShiftNo
                 WHERE Store_No = @StoreNo
                   AND Ds_PosNo = @PosNo",
                        new SqlParameter("@InvoiceNo", invoiceNo),
                        new SqlParameter("@CustCode", custCode),
                        new SqlParameter("@Cashier", cashier),
                        new SqlParameter("@ShiftNo", shiftNo),
                        new SqlParameter("@StoreNo", storeNo.Trim()),
                        new SqlParameter("@PosNo", posNo)
                    );

                    db.Database.ExecuteSqlCommand(@"
                INSERT INTO POS_DayTran
                (
                    Sno,
                    Ds_PosNo,
                    Ds_InvoiceNo,
                    Ds_Rate,
                    Ds_Qty,
                    Ds_Total,
                    Ds_Cashier,
                    Ds_BarCode,
                    Ds_ProdID,
                    Transfer_State,
                    sup_no,
                    group_code,
                    Ds_PName,
                    ProfitPer,
                    Ds_CustCode,
                    Ds_Zno,
                    Ds_Zflag,
                    tran_tr,
                    Ds_Cost,
                    IUC_ID,
                    Store_No,
                    UOM_ID,
                    Packing,
                    SUPP_CODE,
                    SUPP_NAME,
                    Product_CostPrice,
                    Ds_PnameEng,
                    Ds_Date,
                    Ds_Time,
                    Ds_DateNo,
                    Ds_RetFlag, ItemDiscountMode, ItemDiscountValue, ItemDiscountAmount
                )
                SELECT
                    Sno,
                    Ds_PosNo,
                    Ds_InvoiceNo,
                    Ds_Rate,
                    Ds_Qty,
                    Ds_Total,
                    Ds_Cashier,
                    Ds_BarCode,
                    Ds_ProdID,
                    Transfer_State,
                    sup_no,
                    group_code,
                    Ds_PName,
                    ProfitPer,
                    Ds_CustCode,
                    Ds_Zno,
                    Ds_Zflag,
                    tran_tr,
                    Ds_Cost,
                    IUC_ID,
                    Store_No,
                    UOM_ID,
                    Packing,
                    SUPP_CODE,
                    SUPP_NAME,
                    Product_CostPrice,
                    Ds_PnameEng,
                    @Date,
                    @Time,
                    @DateNo,
                    0, ItemDiscountMode, ItemDiscountValue, ItemDiscountAmount
                FROM POS_TempDayTran
                WHERE Store_No = @StoreNo
                  AND Ds_PosNo = @PosNo",
                        new SqlParameter("@Date", date),
                        new SqlParameter("@Time", time),
                        new SqlParameter("@DateNo", dateNo),
                        new SqlParameter("@StoreNo", storeNo.Trim()),
                        new SqlParameter("@PosNo", posNo)
                    );

                    //if (tempRows.Any(x => ToDecimal(x.Ds_Rate) < 0))
                    //{
                    //    db.Database.ExecuteSqlCommand(@"
                    //INSERT INTO POS_Stock
                    //(
                    //    Doctype,
                    //    ItemCode,
                    //    InvoiceNo,
                    //    Tran_Date,
                    //    uomid,
                    //    SalesReturn,
                    //    StockQty,
                    //    Store_Code,
                    //    Store_Name
                    //)
                    //SELECT
                    //    'Sale Return',
                    //    Ds_BarCode,
                    //    Ds_InvoiceNo,
                    //    @Date,
                    //    UOM_ID,
                    //    Ds_Qty,
                    //    Ds_Qty,
                    //    @StoreNo,
                    //    @StoreName
                    //FROM POS_TempDayTran
                    // WHERE LTRIM(RTRIM(Store_No)) = @StoreNo
                    //  AND Ds_PosNo = @PosNo",
                    //        new SqlParameter("@Date", date),
                    //        new SqlParameter("@StoreNo", storeNo.Trim()),
                    //         new SqlParameter("@StoreNo", storeNo),
                    //         new SqlParameter("@StoreName", storeName),
                    //        new SqlParameter("@PosNo", posNo)
                    //    );
                    //}
                    //else
                    //{
                    //    db.Database.ExecuteSqlCommand(@"
                    //INSERT INTO POS_Stock
                    //(
                    //    Doctype,
                    //    ItemCode,
                    //    InvoiceNo,
                    //    Tran_Date,
                    //    uomid,
                    //    Sales,
                    //    StockQty,
                    //    Store_Code,
                    //    Store_Name

                    //)
                    //SELECT
                    //    'Sale',
                    //    Ds_BarCode,
                    //    Ds_InvoiceNo,
                    //    @Date,
                    //    UOM_ID,
                    //    Ds_Qty,
                    //    -Ds_Qty,
                    //    @StoreNo,
                    //    @StoreName

                    //FROM POS_TempDayTran
                    //WHERE Store_No = @StoreNo
                    //  AND Ds_PosNo = @PosNo",
                    //        new SqlParameter("@Date", date),
                    //        new SqlParameter("@StoreNo", storeNo.Trim()),

                    //       new SqlParameter("@StoreName", storeName),
                    //        new SqlParameter("@PosNo", posNo)
                    //    );
                    //}

                    db.Database.ExecuteSqlCommand(@"
INSERT INTO dbo.POS_Stock
(Doctype,ItemCode,InvoiceNo,Tran_Date,uomid,
 Sales,SalesReturn,StockQty,Store_Code,Store_Name)
SELECT
 CASE WHEN ISNULL(T.Ds_Rate,0)<0 THEN N'Sale Return' ELSE N'Sale' END,
 T.Ds_BarCode,T.Ds_InvoiceNo,@Date,T.UOM_ID,
 CASE WHEN ISNULL(T.Ds_Rate,0)<0 THEN 0 ELSE ABS(ISNULL(T.Ds_Qty,0)) END,
 CASE WHEN ISNULL(T.Ds_Rate,0)<0 THEN ABS(ISNULL(T.Ds_Qty,0)) ELSE 0 END,
 CASE WHEN ISNULL(T.Ds_Rate,0)<0 THEN ABS(ISNULL(T.Ds_Qty,0))
      ELSE -ABS(ISNULL(T.Ds_Qty,0)) END,
 @StoreNo,@StoreName
FROM dbo.POS_TempDayTran T
WHERE LTRIM(RTRIM(T.Store_No))=@StoreNo AND T.Ds_PosNo=@PosNo AND ISNULL(T.Ds_ProdID,N'')<>N'0';",
new SqlParameter("@Date", date),
new SqlParameter("@StoreNo", storeNo.Trim()),
new SqlParameter("@StoreName", storeName ?? ""),
new SqlParameter("@PosNo", posNo));

                    decimal totalCost =
                        tempRows.Sum(x => ToDecimal(x.Ds_Cost));

                    var dayMast = new POS_DayMast();

                    dayMast.Ds_InvoiceNo = invoiceNo;
                    dayMast.Ds_PosNo = posNo;
                    dayMast.Ds_Cashier = cashier;
                    dayMast.Ds_Date = date;
                    dayMast.Ds_DateNo = dateNo;
                    dayMast.Ds_Time = time;

                    
                    dayMast.Ds_Amount = grandTotal;
                    dayMast.DiscAmt = discount;

                    // Cash amount actually applied against invoice
                    dayMast.Ds_Amount1 = cashApplied;

                    // Existing Knet amount; LINK is saved separately in Ds_Link.
                    dayMast.Ds_Amount2 = cardAmount;
                    dayMast.Ds_Link = linkAmount;

                    dayMast.Ds_PayMode = payMode;
                    dayMast.Ds_PayMode2 = payMode2;

                    
                    dayMast.Ds_PayAmt =
                        Math.Round(cashReceived + cardAmount + linkAmount, 3);

                    dayMast.Ds_Change = changeAmount;

                    // Cash portion retained against invoice
                    dayMast.Ds_Cash = cashApplied;

                    // Card / WAMD portion
                    dayMast.Ds_Knet = cardAmount;

                    dayMast.Ds_Visa = 0;
                    dayMast.Ds_Master = 0;
                    dayMast.Ds_AmEx = 0;
                    dayMast.Ds_Coupon = 0;
                    dayMast.Ds_RetAmt = 0;

                    dayMast.Ds_Shift = shiftNo;
                    dayMast.Ds_ZNo = shiftNo;

                    dayMast.Pre_InvoiceNo =
                        formdata.Pre_InvoiceNo;

                    dayMast.Ds_Barcode =
                        dateNo.ToString(CultureInfo.InvariantCulture) +
                        invoiceNo.ToString(CultureInfo.InvariantCulture);

                    dayMast.Ds_ZFlag = 0;
                    dayMast.Store_No = storeNo.Trim();
                    dayMast.Ds_CustCode = custCode;
                    dayMast.Ds_CustName = custName;
                    dayMast.Ds_CustBalance = custBalance;
                    dayMast.Pre_PosNo = formdata.Pre_PosNo;
                    dayMast.Ds_CostAmount = totalCost;
                    dayMast.Transfer_State = "0";
                    dayMast.Ds_Cancel = 0;
                    dayMast.Navart = 0;

                    _unitOfWork
                        .GetRepositoryInstance<POS_DayMast>()
                        .Insert(dayMast);

                    db.Database.ExecuteSqlCommand(@"
    UPDATE dbo.POS_DayMast
       SET DeliveryCharges =
           @DeliveryCharges
     WHERE LTRIM(RTRIM(Store_No)) =
           @StoreNo
       AND Ds_PosNo =
           @PosNo
       AND Ds_InvoiceNo =
           @InvoiceNo",
    new SqlParameter(
        "@DeliveryCharges",
        deliveryCharges
    ),
    new SqlParameter(
        "@StoreNo",
        storeNo.Trim()
    ),
    new SqlParameter(
        "@PosNo",
        posNo
    ),
    new SqlParameter(
        "@InvoiceNo",
        invoiceNo
    )
);



                    db.Database.ExecuteSqlCommand(@"
                UPDATE POS_AppSetup
                   SET LastInv = @InvoiceNo
                 WHERE store_code = @StoreNo
                   AND PosNo = @PosNo",
                        new SqlParameter("@InvoiceNo", invoiceNo),
                        new SqlParameter("@StoreNo", storeNo.Trim()),
                        new SqlParameter("@PosNo", posNo)
                    );

                    db.Database.ExecuteSqlCommand(@"
                DELETE FROM POS_TempDayTran
                 WHERE Store_No = @StoreNo
                   AND Ds_PosNo = @PosNo",
                        new SqlParameter("@StoreNo", storeNo.Trim()),
                        new SqlParameter("@PosNo", posNo)
                    );

                    if (custCode != 0)
                    {
                        decimal shareAmount =
                            custBalance + grandTotal;

                        if (custDetails == null)
                        {
                            db.Database.ExecuteSqlCommand(@"
                        INSERT INTO POS_ShareHolder
                        (
                            Custno,
                            Purchaseamt,
                            CustomerName,
                            MobileNo
                        )
                        VALUES
                        (
                            @CustNo,
                            @Amt,
                            @CustomerName,
                            @MobileNo
                        )",
                                new SqlParameter("@CustNo", custCode),
                                new SqlParameter("@Amt", shareAmount),
                                new SqlParameter(
                                    "@CustomerName",
                                    string.IsNullOrWhiteSpace(custName)
                                        ? (object)DBNull.Value
                                        : custName
                                ),
                                new SqlParameter(
                                    "@MobileNo",
                                    string.IsNullOrWhiteSpace(mobileNo)
                                        ? (object)DBNull.Value
                                        : mobileNo
                                )
                            );
                        }
                        else
                        {
                            db.Database.ExecuteSqlCommand(@"
                        UPDATE POS_ShareHolder
                           SET Purchaseamt = @Amt,
                               CustomerName =
                                   COALESCE(
                                       NULLIF(@CustomerName, ''),
                                       CustomerName
                                   ),
                               MobileNo =
                                   COALESCE(
                                       NULLIF(@MobileNo, ''),
                                       MobileNo
                                   )
                         WHERE Custno = @CustNo",
                                new SqlParameter("@Amt", shareAmount),
                                new SqlParameter(
                                    "@CustomerName",
                                    custName ?? ""
                                ),
                                new SqlParameter(
                                    "@MobileNo",
                                    mobileNo ?? ""
                                ),
                                new SqlParameter("@CustNo", custCode)
                            );
                        }
                    }
                    db.Database.ExecuteSqlCommand(@"
DECLARE @Enforce bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.POS_AppSetup
WHERE LTRIM(RTRIM(store_code))=@StoreNo AND PosNo=@PosNo
AND UPPER(LTRIM(RTRIM(Stock)))='Y') THEN 1 ELSE 0 END;
EXEC dbo.usp_InventoryAssertChanged @Enforce=@Enforce;",
new SqlParameter("@StoreNo", storeNo.Trim()),
new SqlParameter("@PosNo", posNo));
                    tran.Commit();

                    //try
                    //{
                    //    PrintInvoice(
                    //        storeNo.Trim(),
                    //        posNo.ToString(CultureInfo.InvariantCulture),
                    //        invoiceNo.ToString(CultureInfo.InvariantCulture)
                    //    );
                    //}


                    try
                    {
                        //string currentLayout = db.Database.SqlQuery<string>(
                        //    "SELECT TOP 1 ISNULL(Layout, 'A5') FROM dbo.POS_AppSetup"
                        //).FirstOrDefault() ?? "A5";

                        //if (!currentLayout.Trim().Equals(
                        //        "A5",
                        //        StringComparison.OrdinalIgnoreCase))
                        //{
                        //    PrintInvoice(
                        //        storeNo.Trim(),
                        //        posNo.ToString(CultureInfo.InvariantCulture),
                        //        invoiceNo.ToString(CultureInfo.InvariantCulture)
                        //    );
                        //}
                    }
                    catch (Exception printEx)  
                    {
                        return Json(new
                        {
                            success = true,
                            printSuccess = false,
                            message =
                                "Sale saved successfully, but invoice print failed: " +
                                printEx.Message,
                            invoiceNo = invoiceNo,
                            payMode = payMode,
                            total = grandTotal,
                            cashReceived = cashReceived,
                            cashApplied = cashApplied,
                            cardAmount = cardAmount,
                            change = changeAmount,
                            invoicePath =
                                Url.Content("~/TempFiles/Invoice.pdf"),
                            a5InvoicePath =
                                Url.Action(
                                    "PrintTouchInvoiceA5",
                                    "Sales",
                                    new
                                    {
                                        storeNo = storeNo.Trim(),
                                        posNo = posNo,
                                        invoiceNo = invoiceNo
                                    }
                                )
                        });
                    }

                    return Json(new
                    {
                        success = true,
                        printSuccess = true,
                        message = "Sale saved successfully",
                        invoiceNo = invoiceNo,
                        payMode = payMode,
                        total = grandTotal,
                        cashReceived = cashReceived,
                        cashApplied = cashApplied,
                        cardAmount = cardAmount,
                        change = changeAmount,
                        invoicePath =
                            Url.Content("~/TempFiles/Invoice.pdf"),
                        a5InvoicePath =
                            Url.Action(
                                "PrintTouchInvoiceA5",
                                "Sales",
                                new
                                {
                                    storeNo = storeNo.Trim(),
                                    posNo = posNo,
                                    invoiceNo = invoiceNo
                                }
                            )
                    });
                }
                catch (Exception ex)
                {
                    tran.Rollback();

                    return Json(new
                    {
                        success = false,
                        message = ex.Message
                    });
                }
            }
        }


        [HttpGet]
        public ActionResult OpenReceipt(
    string storeno,
    string posno,
    string invno)
        {
            PrintInvoice(storeno, posno, invno);

            return File(
                Server.MapPath("~/TempFiles/Invoice.pdf"),
                "application/pdf"
            );
        }

        [HttpGet]
        public JsonResult GetPrintLayout(string storeNo, short? posNo)
        {
            try
            {
                string layout;

                if (!string.IsNullOrWhiteSpace(storeNo) && posNo.HasValue)
                {
                    layout = db.Database.SqlQuery<string>(
                        @"SELECT TOP 1 ISNULL(Layout, 'A5')
                        FROM dbo.POS_AppSetup WHERE LTRIM(RTRIM(store_code)) = @StoreNo
                    AND PosNo = @PosNo",
                        new SqlParameter("@StoreNo", storeNo.Trim()),
                   new SqlParameter("@PosNo", posNo)
                    ).FirstOrDefault();
                }
                else
                {
                    layout = db.Database.SqlQuery<string>(
                        @"SELECT TOP 1 ISNULL(Layout, 'A5')
                  FROM dbo.POS_AppSetup"
                    ).FirstOrDefault();
                }

                layout = string.IsNullOrWhiteSpace(layout)
                    ? "A5"
                    : layout.Trim();

                return Json(
                    new
                    {
                        success = true,
                        layout = layout
                    },
                    JsonRequestBehavior.AllowGet
                );
            }
            catch (Exception)
            {
                return Json(
                    new
                    {
                        success = false,
                        layout = "A5"
                    },
                    JsonRequestBehavior.AllowGet
                );
            }
        }


        // [HttpPost]
        //    public JsonResult SaveTouchPayment(TouchPaymentRequest formdata)
        //    {
        //        if (Session["UserName"] == null)
        //            return Json(new { success = false, message = "Session expired. Please login again." });

        //        if (formdata == null)
        //            return Json(new { success = false, message = "Invalid payment data" });

        //        string storeNo = GetStoreNo();
        //        short posNo = GetPosNo();
        //        string cashier = GetUserName();
        //        int invoiceNo = formdata.Ds_InvoiceNo > 0 ? formdata.Ds_InvoiceNo : GetInvoiceNo(storeNo, posNo);
        //        int shiftNo = formdata.Ds_Shift > 0 ? formdata.Ds_Shift : GetShiftNo(storeNo, posNo);

        //        var tempRows = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>()
        //            .GetListParameter(x => x.Store_No == storeNo.Trim() && x.Ds_PosNo == posNo)
        //            .ToList();

        //        if (tempRows.Count == 0)
        //            return Json(new { success = false, message = "No item selected" });

        //        decimal subTotal = tempRows.Sum(x => ToDecimal(x.Ds_Total));
        //        decimal discount = formdata.Discount < 0 ? 0 : formdata.Discount;
        //        if (discount > subTotal) discount = subTotal;

        //        decimal grandTotal = Math.Round(subTotal - discount, 3);
        //        if (grandTotal < 0) grandTotal = 0;

        //        //bool isCard = formdata.PaymentTypeId == 2;
        //        //decimal cashAmount = isCard ? 0 : grandTotal;
        //        //decimal knetAmount = isCard ? grandTotal : 0;
        //        bool isCard = formdata.PaymentTypeId == 2;

        //        decimal cashReceived = 0;
        //        decimal changeAmount = 0;
        //        decimal cashSaleAmount = 0;
        //        decimal knetAmount = 0;

        //        if (isCard)
        //        {
        //            cashReceived = 0;
        //            changeAmount = 0;
        //            cashSaleAmount = 0;
        //            knetAmount = grandTotal;
        //        }
        //        else
        //        {
        //            cashReceived = Math.Round(
        //                formdata.Ds_Cash,
        //                3
        //            );

        //            if (cashReceived <= 0)
        //            {
        //                return Json(new
        //                {
        //                    success = false,
        //                    message = "Enter cash amount."
        //                });
        //            }

        //            if (cashReceived < grandTotal)
        //            {
        //                return Json(new
        //                {
        //                    success = false,
        //                    message =
        //                        "Cash amount cannot be less than payable amount. Remaining: " +
        //                        Math.Round(
        //                            grandTotal - cashReceived,
        //                            3
        //                        ).ToString("0.000")
        //                });
        //            }

        //            changeAmount = Math.Round(
        //                cashReceived - grandTotal,
        //                3
        //            );

        //            cashSaleAmount = grandTotal;
        //        }
        //        string payMode = isCard ? "KNET" : "CASH";

        //        int custCode = formdata.Ds_CustCode;
        //        string custName = formdata.Ds_CustName ?? "";
        //        string mobileNo = formdata.MobileNo ?? "";
        //        decimal custBalance = formdata.Ds_CustBalance;

        //        POS_ShareHolder custDetails = null;
        //        if (custCode > 0 || !string.IsNullOrWhiteSpace(mobileNo))
        //        {
        //            string custCodeText = custCode.ToString();
        //            custDetails = _unitOfWork.GetRepositoryInstance<POS_ShareHolder>()
        //                .GetListParameter(x => x.Custno == custCode || x.MobileNo == custCodeText || x.MobileNo == mobileNo)
        //                .FirstOrDefault();

        //            if (custDetails != null)
        //            {
        //                custCode = custDetails.Custno ?? 0;
        //                custName = !string.IsNullOrWhiteSpace(custDetails.CustomerName) ? custDetails.CustomerName : custName;
        //                mobileNo = !string.IsNullOrWhiteSpace(custDetails.MobileNo) ? custDetails.MobileNo : mobileNo;
        //                custBalance = ToDecimal(custDetails.Purchaseamt);
        //            }
        //            else if (!string.IsNullOrWhiteSpace(custName) || !string.IsNullOrWhiteSpace(mobileNo))
        //            {
        //                // New customer entered from Touch POS. If only mobile was typed as customer no,
        //                // give a new Custno; otherwise keep the entered customer number.
        //                if (custCode <= 0 || (!string.IsNullOrWhiteSpace(mobileNo) && custCode.ToString() == mobileNo))
        //                {
        //                    int maxCustNo = db.POS_ShareHolder.Max(x => (int?)x.Custno) ?? 0;
        //                    custCode = maxCustNo + 1;
        //                }
        //            }
        //        }
        //        else
        //        {
        //            custCode = 0;
        //            custName = "";
        //            mobileNo = "";
        //            custBalance = 0;
        //        }

        //        DateTime now = DateTime.Now;
        //        string time = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        //        string date = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        //        int dateNo = int.Parse(now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));

        //        using (var tran = db.Database.BeginTransaction(IsolationLevel.Serializable))
        //        {
        //            try
        //            {
        //                db.Database.CommandTimeout = 90;

        //                db.Database.ExecuteSqlCommand(@"
        //                    UPDATE POS_TempDayTran
        //                       SET Ds_InvoiceNo = @InvoiceNo,
        //                           Ds_CustCode = @CustCode,
        //                           Ds_Cashier = @Cashier,
        //                           Ds_Zno = @ShiftNo
        //                     WHERE Store_No = @StoreNo
        //                       AND Ds_PosNo = @PosNo",
        //                    new SqlParameter("@InvoiceNo", invoiceNo),
        //                    new SqlParameter("@CustCode", custCode),
        //                    new SqlParameter("@Cashier", cashier),
        //                    new SqlParameter("@ShiftNo", shiftNo),
        //                    new SqlParameter("@StoreNo", storeNo.Trim()),
        //                    new SqlParameter("@PosNo", posNo));

        //                db.Database.ExecuteSqlCommand(@"
        //                    INSERT INTO POS_DayTran
        //                    (
        //                        Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty, Ds_Total,
        //                        Ds_Cashier, Ds_BarCode, Ds_ProdID, Transfer_State, sup_no,
        //                        group_code, Ds_PName, ProfitPer, Ds_CustCode, Ds_Zno,
        //                        Ds_Zflag, tran_tr, Ds_Cost, IUC_ID, Store_No, UOM_ID,
        //                        Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice,
        //                        Ds_PnameEng, Ds_Date, Ds_Time, Ds_DateNo, Ds_RetFlag
        //                    )
        //                    SELECT
        //                        Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty, Ds_Total,
        //                        Ds_Cashier, Ds_BarCode, Ds_ProdID, Transfer_State, sup_no,
        //                        group_code, Ds_PName, ProfitPer, Ds_CustCode, Ds_Zno,
        //                        Ds_Zflag, tran_tr, Ds_Cost, IUC_ID, Store_No, UOM_ID,
        //                        Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice,
        //                        Ds_PnameEng, @Date, @Time, @DateNo, 0
        //                    FROM POS_TempDayTran
        //                    WHERE Store_No = @StoreNo
        //                      AND Ds_PosNo = @PosNo",
        //                    new SqlParameter("@Date", date),
        //                    new SqlParameter("@Time", time),
        //                    new SqlParameter("@DateNo", dateNo),
        //                    new SqlParameter("@StoreNo", storeNo.Trim()),
        //                    new SqlParameter("@PosNo", posNo));

        //                if (tempRows.Any(x => ToDecimal(x.Ds_Rate) < 0))
        //                {
        //                    db.Database.ExecuteSqlCommand(@"
        //                        INSERT INTO POS_Stock
        //                        (Doctype, ItemCode, InvoiceNo, Tran_Date, uomid, SalesReturn, StockQty)
        //                        SELECT 'Sale Return', Ds_BarCode, Ds_InvoiceNo, @Date, UOM_ID, Ds_Qty, Ds_Qty
        //                        FROM POS_TempDayTran
        //                        WHERE Store_No = @StoreNo
        //                          AND Ds_PosNo = @PosNo",
        //                        new SqlParameter("@Date", date),
        //                        new SqlParameter("@StoreNo", storeNo.Trim()),
        //                        new SqlParameter("@PosNo", posNo));
        //                }
        //                else
        //                {
        //                    db.Database.ExecuteSqlCommand(@"
        //                        INSERT INTO POS_Stock
        //                        (Doctype, ItemCode, InvoiceNo, Tran_Date, uomid, Sales, StockQty)
        //                        SELECT 'Sale', Ds_BarCode, Ds_InvoiceNo, @Date, UOM_ID, Ds_Qty, -Ds_Qty
        //                        FROM POS_TempDayTran
        //                        WHERE Store_No = @StoreNo
        //                          AND Ds_PosNo = @PosNo",
        //                        new SqlParameter("@Date", date),
        //                        new SqlParameter("@StoreNo", storeNo.Trim()),
        //                        new SqlParameter("@PosNo", posNo));
        //                }

        //                decimal totalCost = tempRows.Sum(x => ToDecimal(x.Ds_Cost));

        //                POS_DayMast dayMast = new POS_DayMast();
        //                dayMast.Ds_InvoiceNo = invoiceNo;
        //                dayMast.Ds_PosNo = posNo;
        //                dayMast.Ds_Cashier = cashier;
        //                dayMast.Ds_Date = date;
        //                dayMast.Ds_DateNo = dateNo;
        //                dayMast.Ds_Time = time;
        //                dayMast.Ds_Amount = grandTotal;

        //                //dayMast.Ds_Amount1 = cashAmount;
        //                dayMast.Ds_Amount1 = isCard ? 0 : grandTotal;

        //                dayMast.Ds_Amount2 = 0;
        //                //dayMast.Ds_PayMode = payMode;
        //                dayMast.Ds_PayMode = isCard ? "KNET" : "CASH";




        //                dayMast.Ds_PayMode2 = isCard ? "KNET" : "";
        //               // dayMast.Ds_PayAmt = grandTotal;
        //                dayMast.Ds_PayAmt = isCard ? grandTotal : cashReceived;

        //               //dayMast.Ds_Change = changeAmount
        //;
        //                dayMast.Ds_Change = isCard ? 0 : changeAmount;


        //                //dayMast.Ds_Change = 0;
        //                dayMast.Ds_Shift = shiftNo;
        //                dayMast.Ds_ZNo = shiftNo;
        //                //dayMast.Ds_Cash = cashAmount;

        //                //dayMast.Ds_Cash = cashSaleAmount;
        //                dayMast.Ds_Cash = isCard ? 0 : grandTotal;

        //                dayMast.Ds_Knet = isCard ? grandTotal : 0;

        //                dayMast.Ds_Knet = knetAmount;
        //                dayMast.Ds_Visa = 0;
        //                dayMast.Ds_Master = 0;
        //                dayMast.Ds_AmEx = 0;
        //                dayMast.Ds_Coupon = 0;
        //                dayMast.Ds_RetAmt = 0;
        //                dayMast.Pre_InvoiceNo = formdata.Pre_InvoiceNo;
        //                dayMast.Ds_Barcode = dateNo.ToString(CultureInfo.InvariantCulture) + invoiceNo.ToString(CultureInfo.InvariantCulture);
        //                dayMast.Ds_ZFlag = 0;
        //                dayMast.Store_No = storeNo.Trim();
        //                dayMast.Ds_CustCode = custCode;
        //                dayMast.Ds_CustName = custName;
        //                dayMast.Ds_CustBalance = custBalance;
        //                dayMast.Pre_PosNo = formdata.Pre_PosNo;
        //                dayMast.Ds_CostAmount = totalCost;
        //                dayMast.Transfer_State = "0";
        //                dayMast.Ds_Cancel = 0;
        //                dayMast.Navart = 0;

        //                _unitOfWork.GetRepositoryInstance<POS_DayMast>().Insert(dayMast);

        //                db.Database.ExecuteSqlCommand(@"
        //                    UPDATE POS_AppSetup
        //                       SET LastInv = @InvoiceNo
        //                     WHERE store_code = @StoreNo
        //                       AND PosNo = @PosNo",
        //                    new SqlParameter("@InvoiceNo", invoiceNo),
        //                    new SqlParameter("@StoreNo", storeNo.Trim()),
        //                    new SqlParameter("@PosNo", posNo));

        //                db.Database.ExecuteSqlCommand(@"
        //                    DELETE FROM POS_TempDayTran
        //                     WHERE Store_No = @StoreNo
        //                       AND Ds_PosNo = @PosNo",
        //                    new SqlParameter("@StoreNo", storeNo.Trim()),
        //                    new SqlParameter("@PosNo", posNo));

        //                if (custCode != 0)
        //                {
        //                    decimal shareAmount = custBalance + grandTotal;
        //                    if (custDetails == null)
        //                    {
        //                        db.Database.ExecuteSqlCommand(@"
        //                            INSERT INTO POS_ShareHolder
        //                            (Custno, Purchaseamt, CustomerName, MobileNo)
        //                            VALUES (@CustNo, @Amt, @CustomerName, @MobileNo)",
        //                            new SqlParameter("@CustNo", custCode),
        //                            new SqlParameter("@Amt", shareAmount),
        //                            new SqlParameter("@CustomerName", string.IsNullOrWhiteSpace(custName) ? (object)DBNull.Value : custName),
        //                            new SqlParameter("@MobileNo", string.IsNullOrWhiteSpace(mobileNo) ? (object)DBNull.Value : mobileNo));
        //                    }
        //                    else
        //                    {
        //                        db.Database.ExecuteSqlCommand(@"
        //                            UPDATE POS_ShareHolder
        //                               SET Purchaseamt = @Amt,
        //                                   CustomerName = COALESCE(NULLIF(@CustomerName, ''), CustomerName),
        //                                   MobileNo = COALESCE(NULLIF(@MobileNo, ''), MobileNo)
        //                             WHERE Custno = @CustNo",
        //                            new SqlParameter("@Amt", shareAmount),
        //                            new SqlParameter("@CustomerName", custName ?? ""),
        //                            new SqlParameter("@MobileNo", mobileNo ?? ""),
        //                            new SqlParameter("@CustNo", custCode));
        //                    }
        //                }

        //                tran.Commit();

        //                try
        //                {
        //                    // Same old Dashboard invoice print flow, but executed inside SalesController.
        //                    // This creates /TempFiles/Invoice.pdf after Touch POS sale is saved.
        //                    PrintInvoice(storeNo.Trim(), posNo.ToString(CultureInfo.InvariantCulture), invoiceNo.ToString(CultureInfo.InvariantCulture));
        //                }
        //                catch (Exception printEx)
        //                {
        //                    return Json(new
        //                    {
        //                        success = true,
        //                        printSuccess = false,
        //                        message = "Sale saved successfully, but invoice print failed: " + printEx.Message,
        //                        invoiceNo = invoiceNo,
        //                        payMode = payMode,
        //                        invoicePath = Url.Content("~/TempFiles/Invoice.pdf")
        //                    });
        //                }

        //                return Json(new
        //                {
        //                    success = true,
        //                    printSuccess = true,
        //                    message = "Sale saved successfully",
        //                    invoiceNo = invoiceNo,
        //                    payMode = payMode,
        //                    invoicePath = Url.Content("~/TempFiles/Invoice.pdf")
        //                });
        //            }
        //            catch (Exception ex)
        //            {
        //                tran.Rollback();
        //                return Json(new { success = false, message = ex.Message });
        //            }
        //        }
        //    }

        [HttpGet]
        public ActionResult PrintTouchInvoiceA5(
            string storeNo,
            short posNo,
            int invoiceNo)
        {
            if (Session["UserName"] == null)
                return Content("Session expired. Please login again.");

            if (string.IsNullOrWhiteSpace(storeNo))
                storeNo = GetStoreNo();

            if (posNo <= 0)
                posNo = GetPosNo();

            if (invoiceNo <= 0)
                return Content("Invalid invoice number.");

            const string sql = @"
SELECT
    CAST(DM.Ds_InvoiceNo AS INT) AS InvoiceNo,
    CAST(DM.Ds_PosNo AS INT) AS PosNo,
    CAST(ISNULL(DM.Store_No, '') AS NVARCHAR(20)) AS StoreNo,
    CAST(ISNULL(DM.Ds_Date, '') AS NVARCHAR(30)) AS InvoiceDate,
    CAST(ISNULL(DM.Ds_Time, '') AS NVARCHAR(30)) AS InvoiceTime,
    CAST(ISNULL(DM.Ds_Shift, 0) AS INT) AS ShiftNo,
    CAST(ISNULL(DM.Ds_Cashier, '') AS NVARCHAR(100)) AS Cashier,
    CAST(ISNULL(DM.Ds_CustName, '') AS NVARCHAR(250)) AS CustomerName,
    CAST(ISNULL(DM.Ds_PayMode, '') AS NVARCHAR(50)) AS PaymentMode,
    CAST(ISNULL(DM.Ds_Amount, 0) AS DECIMAL(18,3)) AS GrandTotal,
CAST(ISNULL(DM.DeliveryCharges, 0) AS DECIMAL(18,3)) AS DeliveryCharges,
    CAST(ISNULL(DM.Ds_Cash, 0) AS DECIMAL(18,3)) AS CashAmount,
    CAST(ISNULL(DM.Ds_Knet, 0) AS DECIMAL(18,3)) AS CardAmount,
    CAST(ISNULL(DM.Ds_Link, 0) AS DECIMAL(18,3)) AS LinkAmount,
    CAST(ISNULL(DM.Ds_PayAmt, 0) AS DECIMAL(18,3)) AS PaidAmount,
    CAST(ISNULL(DM.Ds_Change, 0) AS DECIMAL(18,3)) AS ChangeAmount,

    CAST(ISNULL(AP.CompanyName, '') AS NVARCHAR(250)) AS CompanyName,
    CAST(ISNULL(AP.CompanyNameArb, '') AS NVARCHAR(250)) AS CompanyNameArb,
    CAST(ISNULL(AP.BranchNameArb, '') AS NVARCHAR(250)) AS BranchNameArb,
    CAST(ISNULL(AP.Address1, '') AS NVARCHAR(500)) AS AddressEng,
    CAST(ISNULL(AP.AddressArb1, '') AS NVARCHAR(500)) AS AddressArb,
    CAST(ISNULL(AP.Phone, '') AS NVARCHAR(100)) AS Phone,
    CAST(ISNULL(AP.Whatsapp_no, '') AS NVARCHAR(100)) AS WhatsappNo,
    CAST(ISNULL(AP.Email, '') AS NVARCHAR(250)) AS Email,
    CAST(ISNULL(ASTUP.InvMes1, '') AS NVARCHAR(500)) AS InvoiceMessage1,
    CAST(ISNULL(ASTUP.InvMes2, '') AS NVARCHAR(500)) AS InvoiceMessage2,
    AP.Image1 AS LogoImage,
    AP.Image2 AS QrImage,

    CAST(ISNULL(DT.Sno, 0) AS INT) AS SNo,
    CAST(ISNULL(DT.Ds_ProdID, '') AS NVARCHAR(50)) AS ProductNo,
    CAST(ISNULL(DT.Ds_BarCode, '') AS NVARCHAR(100)) AS Barcode,
    CAST(ISNULL(DT.Ds_PnameEng, '') AS NVARCHAR(250)) AS ItemNameEng,
    CAST(ISNULL(DT.Ds_PName, '') AS NVARCHAR(250)) AS ItemNameArb,
    CAST(ISNULL(U.UOM, '') AS NVARCHAR(100)) AS UomEng,
    CAST(ISNULL(U.UOM_AR, '') AS NVARCHAR(100)) AS UomArb,
    CAST(ISNULL(DT.Ds_Qty, 0) AS DECIMAL(18,3)) AS Qty,
    CAST(ISNULL(DT.Ds_Rate, 0) AS DECIMAL(18,3)) AS UnitPrice,
    CAST(ISNULL(DT.Ds_Total, 0) AS DECIMAL(18,3)) AS TotalAmount
FROM dbo.POS_DayMast DM
INNER JOIN dbo.POS_DayTran DT
    ON DM.Store_No = DT.Store_No
   AND DM.Ds_PosNo = DT.Ds_PosNo
   AND DM.Ds_InvoiceNo = DT.Ds_InvoiceNo
LEFT JOIN dbo.POS_AppCompany AP
    ON DM.Store_No = AP.Store_Code
   AND DM.Ds_PosNo = AP.PosNo
LEFT JOIN dbo.POS_AppSetup ASTUP
    ON DM.Store_No = ASTUP.store_code
   AND DM.Ds_PosNo = ASTUP.PosNo
LEFT JOIN dbo.POS_UOM U
    ON DT.UOM_ID = U.UOM_ID
WHERE DM.Store_No = @StoreNo
  AND DM.Ds_PosNo = @PosNo
  AND DM.Ds_InvoiceNo = @InvoiceNo
ORDER BY DT.Sno;";

            try
            {
                List<TouchInvoicePrintFlatRow> rows =
                    db.Database.SqlQuery<TouchInvoicePrintFlatRow>(
                        sql,
                        new SqlParameter("@StoreNo", storeNo.Trim()),
                        new SqlParameter("@PosNo", posNo),
                        new SqlParameter("@InvoiceNo", invoiceNo)
                    ).ToList();

                if (rows.Count == 0)
                    return Content(
                        "Invoice data not found. Invoice No: " +
                        invoiceNo
                    );

                TouchInvoicePrintFlatRow first = rows[0];

                decimal lineTotal =
                    rows.Sum(x => x.TotalAmount);

                //decimal discount =
                //    Math.Round(lineTotal - first.GrandTotal, 3);

                decimal discount = Math.Round(lineTotal + first.DeliveryCharges - first.GrandTotal, 3);
                if (discount < 0)
                    discount = 0;

                string paymentMode =
                    first.CashAmount > 0 && first.CardAmount > 0
                        ? "Cash + Card / WAMD"
                        : first.CardAmount > 0
                            ? "Card / WAMD"
                            : first.CashAmount > 0
                                ? "Cash"
                                : first.PaymentMode;

                var model = new TouchInvoicePrintVm
                {
                    InvoiceNo = first.InvoiceNo,
                    PosNo = first.PosNo,
                    StoreNo = first.StoreNo,
                    InvoiceDate = first.InvoiceDate,
                    InvoiceTime = first.InvoiceTime,
                    ShiftNo = first.ShiftNo,
                    Cashier = first.Cashier,
                    CustomerName = first.CustomerName,
                    PaymentMode = paymentMode,
                    GrandTotal = first.GrandTotal,
                    CashAmount = first.CashAmount,
                    CardAmount = first.CardAmount,
                    LinkAmount = first.LinkAmount,
                    PaidAmount = first.PaidAmount,
                    ChangeAmount = first.ChangeAmount,
                    DiscountAmount = discount,
                    CompanyName = first.CompanyName,
                    CompanyNameArb = first.CompanyNameArb,
                    BranchNameArb = first.BranchNameArb,
                    AddressEng = first.AddressEng,
                    AddressArb = first.AddressArb,
                    Phone = first.Phone,
                    WhatsappNo = first.WhatsappNo,
                    Email = first.Email,
                    InvoiceMessage1 = first.InvoiceMessage1,
                    InvoiceMessage2 = first.InvoiceMessage2,
                    LogoImage = first.LogoImage,
                    QrImage = first.QrImage,
                    Items = rows.Select(x =>
                        new TouchInvoicePrintLineVm
                        {
                            SNo = x.SNo,
                            ProductNo = x.ProductNo,
                            Barcode = x.Barcode,
                            ItemNameEng = x.ItemNameEng,
                            ItemNameArb = x.ItemNameArb,
                            UomEng = x.UomEng,
                            UomArb = x.UomArb,
                            Qty = x.Qty,
                            UnitPrice = x.UnitPrice,
                            TotalAmount = x.TotalAmount
                        }).ToList()
                };

                Response.Cache.SetCacheability(
                    System.Web.HttpCacheability.NoCache
                );
                Response.Cache.SetNoStore();

                return View(
                    "TouchInvoiceA5",
                    model
                );
            }
            catch (Exception ex)
            {
                return Content(
                    "A5 invoice print failed: " +
                    ex.Message
                );
            }
        }

        protected void PrintInvoice(string storeno, string posno, string invno)
        {
            var qryInvoice = @"SELECT DM.Ds_InvoiceNo, DM.Ds_Date, DM.Ds_DateNo, DM.Ds_Time, DM.Ds_CustCode, DM.Ds_Amount, DM.DeliveryCharges, DM.Ds_Cashier, DM.Ds_PayMode, DM.Ds_PayAmt, DM.Ds_Change, DM.Ds_CustBalance, DM.Ds_Shift, DM.Ds_Cancel, DM.Ds_ZFlag, DM.Ds_ZNo, DM.Transfer_State, DM.Store_No, DM.Ds_Cash, DM.Ds_Knet, DM.Ds_Link, DM.Ds_Visa, DM.Ds_Master, DM.Ds_AmEx, DM.Ds_Coupon, DM.Ds_RetAmt,   DM.Ds_CostAmount, AP.CompanyName, AP.CompanyNameArb, AP.BranchNameArb, AP.AddressArb1, DT.Ds_Rate, DT.Ds_Qty, DT.Ds_BarCode, DT.Ds_ProdID, DT.Ds_Pname, COALESCE(NULLIF(LTRIM(RTRIM(DT.Ds_PnameEng)),N''),NULLIF(LTRIM(RTRIM(ReceiptItem.Product_NameEng)),N''),N'') AS Ds_PnameEng, DT.SUPP_CODE, DT.Group_code, DT.Ds_Total, DT.ItemDiscountMode, DT.ItemDiscountValue, DT.ItemDiscountAmount, AP.Image1, AP.Image2, AP.Whatsapp_no, AP.Phone, AP.Email, ASTUP.InvMes1, ASTUP.InvMes2, DM.DiscAmt FROM POS_DayMast DM INNER JOIN POS_DayTran DT ON DM.Ds_PosNo = DT.Ds_PosNo AND DM.Ds_InvoiceNo = DT.Ds_InvoiceNo AND DM.Store_No = DT.Store_No INNER JOIN POS_AppCompany AP ON DM.Store_No = AP.Store_Code AND DM.Ds_PosNo = Ap.PosNo INNER JOIN POS_AppSetup ASTUP ON DM.Store_No = ASTUP.store_code AND DM.Ds_PosNo = ASTUP.PosNo OUTER APPLY (SELECT TOP (1) I.Product_NameEng FROM dbo.POS_ITEM I WHERE I.Product_No=DT.Ds_ProdID ORDER BY I.id) ReceiptItem WHERE DM.STORE_NO=@StoreNo AND DM.Ds_PosNo=@PosNo AND DM.Ds_InvoiceNo=@InvoiceNo";

            ReportViewer reportViewer = new ReportViewer();
            reportViewer.ProcessingMode = ProcessingMode.Local;

            string path = Server.MapPath(@"~\TempFiles");
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            string lang = GetSessionValue();
            ViewBag.lang = lang;
            SetLanguage(lang);

            // Old flow also uses Invoice2arb.rdlc for both languages.
            // reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\InvoiceArbA5.rdlc");
            //reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\Invoice2arb.rdlc");
            reportViewer.LocalReport.ReportPath =
    Server.MapPath(@"~\Reports\InvoiceFashionReceipt80mm.rdlc");

            var rst = db.Database.SqlQuery<PrintInvoice>(
                qryInvoice,
                new SqlParameter("@StoreNo", storeno.Trim()),
                new SqlParameter("@PosNo", posno.Trim()),
                new SqlParameter("@InvoiceNo", invno.Trim())
            ).ToList();

            // Receipt dates are display-only; preserve the stored transaction date.
            foreach (var invoiceRow in rst)
            {
                DateTime receiptDate;
                if (DateTime.TryParseExact(
                    (invoiceRow.Ds_Date ?? string.Empty).Trim(),
                    new[] { "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss.fff",
                        "yyyy-MM-ddTHH:mm:ss", "dd-MM-yyyy", "dd/MM/yyyy", "yyyy/MM/dd" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out receiptDate))
                {
                    invoiceRow.Ds_Date = receiptDate.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
                }
            }
            POS.Models.PrintInvoice.PrepareDiscountPrint(rst);

            ReportDataSource reportDataSource = new ReportDataSource();
            reportDataSource.Name = "DataSet1";
            reportDataSource.Value = rst;
            reportViewer.LocalReport.DataSources.Add(reportDataSource);

            ReportParameter reportParameter = new ReportParameter("ReportParameter1", "Print");
            reportViewer.LocalReport.SetParameters(new ReportParameter[] { reportParameter });

            Warning[] warnings;
            string[] streamids;
            string mimeType, encoding, filenameExtension;
            byte[] bytes = reportViewer.LocalReport.Render("Pdf", null, out mimeType, out encoding, out filenameExtension, out streamids, out warnings);

            string fileName = "Invoice.pdf";
            string filePath = HttpContext.Server.MapPath(@"~\TempFiles\") + fileName;

            PdfReader reader = new PdfReader(bytes);
            FileStream output = new FileStream(filePath, FileMode.Create);
            string agent = Convert.ToString(HttpContext.Request.Headers["User-Agent"]);
            PdfStamper pdfStamper = new PdfStamper(reader, output, '0', true);

            if (!string.IsNullOrWhiteSpace(agent) && agent.Contains("Firefox"))
                pdfStamper.JavaScript = "var res = app.loaded('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);');";
            else
                pdfStamper.JavaScript = "var res = app.setTimeOut('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);', 200);";

            pdfStamper.FormFlattening = false;
            pdfStamper.Close();
            reader.Close();
        }

        private List<TouchItemSearchViewModel> GetItemList(string search  ,bool includeImage = true)
        {
            // Checked with your POS_ItemPacking schema:
            // Product_SalePrice comes from POS_ItemPacking.SaleLast DECIMAL(18,3).
            // Packing comes from POS_ItemPacking.Packing INT, so we read it as string for UI.
            // ADO.NET reader is used here instead of SqlQuery<T> to avoid EF materialization cast errors
            // like INT -> nullable DECIMAL.

            var items = new List<TouchItemSearchViewModel>();
            var parameters = new List<SqlParameter>();

            string where = @"
                WHERE ISNULL(P.BarCode, '') <> ''
                  AND ISNULL(P.Product_No, '') <> ''
                  AND ISNULL(I.Product_No, '') <> ''";

            if (!string.IsNullOrWhiteSpace(search))
            {
                where += @"
                  AND
                  (
                       P.BarCode LIKE @Search
                    OR P.Product_No LIKE @Search
                    OR I.Product_No LIKE @Search
                    OR I.Product_NameEng LIKE @Search
                    OR I.Product_NameArb LIKE @Search
                  )";

                parameters.Add(new SqlParameter("@Search", "%" + search.Trim() + "%"));
            }
            string itemImageColumn = includeImage
    ? "I.ItemImage AS ItemImage"
    : "CAST(NULL AS VARBINARY(MAX)) AS ItemImage";
            string sql = @"
                SELECT
                    ISNULL(P.SaleLast, 0) AS Product_SalePrice,
                    ISNULL(P.CostAvg, 0) AS CostAvg,
                    CONVERT(NVARCHAR(50), ISNULL(P.BarCode, '')) AS BarCode,
                    CONVERT(NVARCHAR(50), ISNULL(P.Product_No, '')) AS Product_No,
                    CONVERT(NVARCHAR(250), ISNULL(I.Product_NameEng, '')) AS Product_NameEng,
                    CONVERT(NVARCHAR(250), ISNULL(I.Product_NameArb, '')) AS Product_NameArb,
                    CONVERT(NVARCHAR(50), ISNULL(U.UOM, '')) AS UOM,
                    CONVERT(NVARCHAR(50), ISNULL(U.UOM_AR, '')) AS UOM_AR,
                    CONVERT(NVARCHAR(50), ISNULL(P.Packing, 0)) AS Packing,
                    CONVERT(NVARCHAR(50), ISNULL(I.Store_No, '')) AS Store_No,
                    CONVERT(NVARCHAR(250), ISNULL(I.SUPP_NAME, '')) AS SUPP_NAME,
                   {ITEM_IMAGE_COLUMN}
                FROM POS_ItemPacking P
                INNER JOIN POS_ITEM I ON P.Product_No = I.Product_No
                LEFT JOIN POS_UOM U ON P.UnitID = U.UOM_ID
                " + where + @"
                ORDER BY
                    ISNULL(TRY_CONVERT(INT, NULLIF(I.Modify_DateNo, '')), 0) DESC,
                    CASE
                        WHEN @IsArabic = 1 THEN ISNULL(NULLIF(I.Product_NameArb, ''), I.Product_NameEng)
                        ELSE ISNULL(NULLIF(I.Product_NameEng, ''), I.Product_NameArb)
                    END,

                    P.Product_No,
                    P.BarCode";



            sql = sql.Replace(
    "{ITEM_IMAGE_COLUMN}",
    includeImage
        ? "I.ItemImage AS ItemImage"
        : "CAST(NULL AS VARBINARY(MAX)) AS ItemImage"
);

            parameters.Add(new SqlParameter("@IsArabic", IsArabicLanguage() ? 1 : 0));

            var connection = db.Database.Connection;
            bool closeConnection = false;

            if (connection.State != ConnectionState.Open)
            {
                connection.Open();
                closeConnection = true;
            }

            try
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.CommandType = CommandType.Text;
                    command.CommandTimeout = 90;

                    foreach (var parameter in parameters)
                    {
                        command.Parameters.Add(parameter);
                    }

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new TouchItemSearchViewModel
                            {
                                Product_SalePrice = ReadDecimal(reader, "Product_SalePrice"),
                                BarCode = ReadString(reader, "BarCode"),
                                Product_No = ReadString(reader, "Product_No"),
                                Product_NameEng = ReadString(reader, "Product_NameEng"),
                                Product_NameArb = ReadString(reader, "Product_NameArb"),
                                UOM = ReadString(reader, "UOM"),
                                UOM_AR = ReadString(reader, "UOM_AR"),
                                Packing = ReadString(reader, "Packing"),
                                Store_No = ReadString(reader, "Store_No"),
                                SUPP_NAME = ReadString(reader, "SUPP_NAME"),
                                ItemImage = reader["ItemImage"] == DBNull.Value ? null : (byte[])reader["ItemImage"]
                            });
                        }
                    }
                }
            }
            finally
            {
                if (closeConnection) connection.Close();
            }

            return items;
        }

        private JsonResult CartJson(bool success, string message)
        {
            string storeNo = GetStoreNo();
            short posNo = GetPosNo();
            string cashier = GetUserName();
            bool isArabic = IsArabicLanguage();

            if (string.IsNullOrWhiteSpace(storeNo))
            {
                return Json(new
                {
                    success = false,
                    message = "Store code was not found in session."
                });
            }

            string storeName = db.Database.SqlQuery<string>(@"
    SELECT TOP 1 ISNULL(Store_Name, '')
    FROM POS_Stores_definition
    WHERE LTRIM(RTRIM(Store_Code)) = @StoreNo",
                new SqlParameter("@StoreNo", storeNo)
            ).FirstOrDefault();

            storeName = (storeName ?? "").Trim();

            if (string.IsNullOrWhiteSpace(storeName))
            {
                return Json(new
                {
                    success = false,
                    message = "Store name was not found for Store " + storeNo + "."
                });
            }

            var rows = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>()
                .GetListParameter(x => x.Store_No == storeNo && x.Ds_PosNo == posNo)
                .ToList()
                //.OrderBy(x => x.Sno)
                .OrderByDescending(x => x.Sno)
                .Select(x => new
                {
                    sno = x.Sno,
                    barcode = x.Ds_BarCode,
                    productNo = x.Ds_ProdID,
                    name = isArabic
                        ? (!string.IsNullOrWhiteSpace(x.Ds_PName) ? x.Ds_PName : x.Ds_PnameEng)
                        : (!string.IsNullOrWhiteSpace(x.Ds_PnameEng) ? x.Ds_PnameEng : x.Ds_PName),
                    nameEng = x.Ds_PnameEng,
                    nameAr = x.Ds_PName,
                    quantity = ToDecimal(x.Ds_Qty),
                    rate = ToDecimal(x.Ds_Rate),
                    total = ToDecimal(x.Ds_Total),
                    itemDiscountMode = x.ItemDiscountMode ?? "A",
                    itemDiscountValue = x.ItemDiscountValue ?? 0,
                    itemDiscountAmount = x.ItemDiscountAmount ?? 0
                })
                .ToList();

            decimal subTotal = rows.Sum(x => x.total);
            decimal totalQty = rows.Sum(x => x.quantity);

            return Json(new
            {
                success = success,
                message = message,
                cart = rows,
                subTotal = subTotal,
                totalQty = totalQty,
                itemCount = rows.Count
            }, JsonRequestBehavior.AllowGet);
        }

        private int GetInvoiceNo(string storeNo, short posNo)
        {
            try
            {
                var setup = _unitOfWork.GetRepositoryInstance<POS_AppSetup>()
                    .GetListParameter(x => x.PosNo == posNo && x.store_code == storeNo.Trim())
                    .FirstOrDefault();

                //if (setup != null && setup.LastInv != null)
                //    return Convert.ToInt32(setup.LastInv) + 1;




                if (setup != null && setup.LastInv != null)
                {
                    int invoiceNo = Convert.ToInt32(setup.LastInv) + 1;

                    bool exists = _unitOfWork
                        .GetRepositoryInstance<POS_DayMast>()
                        .GetListParameter(x =>
                            x.Store_No == storeNo.Trim() &&
                            x.Ds_PosNo == posNo &&
                            x.Ds_InvoiceNo == invoiceNo)
                        .Any();

                    if (!exists)
                        return invoiceNo;
                }
            }
            catch { }

            try
            {
                int? max = _unitOfWork.GetRepositoryInstance<POS_DayMast>()
                    .GetListParameter(x => x.Store_No == storeNo.Trim() && x.Ds_PosNo == posNo)
                    .Max(x => (int?)x.Ds_InvoiceNo);

                return (max ?? 0) + 1;
            }
            catch
            {
                return 1;
            }
        }

        private int GetShiftNo(string storeNo, short posNo)
        {
            try
            {
                int? max = _unitOfWork.GetRepositoryInstance<POS_DayMast>()
                    .GetListParameter(x => x.Store_No == storeNo.Trim() && x.Ds_PosNo == posNo)
                    .Max(x => (int?)x.Ds_Shift);

                return max ?? 1;
            }
            catch
            {
                return 1;
            }
        }

        private void ReorderTempSno(string storeNo, short posNo)
        {
            var rows = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>()
                .GetListParameter(x => x.Store_No == storeNo.Trim() && x.Ds_PosNo == posNo)
                .ToList()
                .OrderBy(x => x.Sno)
                .ToList();

            int sno = 1;
            foreach (var row in rows)
            {
                db.Database.ExecuteSqlCommand(@"
                    UPDATE POS_TempDayTran
                       SET Sno = @NewSno
                     WHERE Store_No = @StoreNo
                       AND Ds_PosNo = @PosNo
                       AND Sno = @OldSno",
                    new SqlParameter("@NewSno", sno),
                    new SqlParameter("@StoreNo", storeNo),
                    new SqlParameter("@PosNo", posNo),
                    new SqlParameter("@OldSno", row.Sno));
                sno++;
            }
        }



        private int ParseCustomerCode(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return 0;
            int output;
            return int.TryParse(value.Trim(), out output) ? output : 0;
        }

        private string GetSessionValue()
        {
            if (Session["lang"] != null) return Convert.ToString(Session["lang"]);
            if (Session["Language"] != null) return Convert.ToString(Session["Language"]);
            else
                return "en";
           // return CultureInfo.CurrentCulture.TwoLetterISOLanguageName;

           
        }
        private string GetLanguage()
        {
            if (Session["lang"] != null)
                return Convert.ToString(Session["lang"]);
            if (Session["Language"] != null)
                return Convert.ToString(Session["Language"]);
            return "en";
        }
        private void SetLanguage(string lang)
        {
            //if (string.IsNullOrWhiteSpace(lang)) lang = "en";
            //ViewBag.lang = lang;
            //Session["lang"] = lang;
            //try
            //{
            //    Thread.CurrentThread.CurrentUICulture = new CultureInfo(lang == "arb" ? "ar" : lang);
            //    Thread.CurrentThread.CurrentCulture = new CultureInfo(lang == "arb" ? "ar" : lang);
            //}
            //catch { }

            lang = IsArabicLanguage()
      ? "arb"
      : "en";
            if (string.IsNullOrWhiteSpace(lang))
                lang = "en";

            string cultureName = IsArabicLanguage() ? "arb" : lang;
            try
            {
                Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);
                Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
            }
            catch
            {
                Thread.CurrentThread.CurrentUICulture = new CultureInfo("en");
                Thread.CurrentThread.CurrentCulture = new CultureInfo("en");
            }

            Session["lang"] = lang;
            ViewBag.lang = lang;
        }

        private bool IsArabicLanguage()
        {
            string lang = GetSessionValue();
            return string.Equals(lang, "ar", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(lang, "arb", StringComparison.OrdinalIgnoreCase);
            //string lang = GetSessionValue();
            //return lang.Equals("ar", StringComparison.OrdinalIgnoreCase)
            //    || lang.Equals("arb", StringComparison.OrdinalIgnoreCase)
            //    || CultureInfo.CurrentCulture.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase);
        }

        private string GetStoreNo()
        {
            if (Session["Storeno"] != null) return Convert.ToString(Session["Storeno"]).Trim();
            if (Session["Store_No"] != null) return Convert.ToString(Session["Store_No"]).Trim();
            if (Session["StoreNo"] != null) return Convert.ToString(Session["StoreNo"]).Trim();
            return "1";
        }

        private short GetPosNo()
        {
            string value = "1";
            if (Session["Posno"] != null) value = Convert.ToString(Session["Posno"]);
            else if (Session["POS_No"] != null) value = Convert.ToString(Session["POS_No"]);
            else if (Session["PosNo"] != null) value = Convert.ToString(Session["PosNo"]);

            short posNo;
            if (!short.TryParse(value, out posNo)) posNo = 1;
            return posNo;
        }

        private string GetUserName()
        {
            if (Session["UserName"] != null) return Convert.ToString(Session["UserName"]);
            if (User != null && User.Identity != null && User.Identity.IsAuthenticated) return User.Identity.Name;
            return "admin";
        }

        private static decimal ToDecimal(object value)
        {
            if (value == null) return 0;
            decimal output;
            return decimal.TryParse(Convert.ToString(value), NumberStyles.Any, CultureInfo.InvariantCulture, out output)
                ? output
                : 0;
        }

        private static string ReadString(IDataRecord reader, string columnName)
        {
            object value = reader[columnName];
            return value == null || value == DBNull.Value ? "" : Convert.ToString(value);
        }

        private static decimal ReadDecimal(IDataRecord reader, string columnName)
        {
            object value = reader[columnName];
            if (value == null || value == DBNull.Value) return 0;

            decimal output;
            return decimal.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out output)
                ? output
                : 0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }

    public class TouchItemSearchViewModel
    {
        public decimal Product_SalePrice { get; set; }
        public string BarCode { get; set; }
        public string Product_No { get; set; }
        public string Product_NameEng { get; set; }
        public string Product_NameArb { get; set; }
        public string UOM { get; set; }
        public string UOM_AR { get; set; }
        public string Packing { get; set; }
        public string Store_No { get; set; }
        public string SUPP_NAME { get; set; }
        public byte[] ItemImage { get; set; }
    }




    public class TouchPaymentRequest
    {
        public int PaymentTypeId { get; set; }
        public int CustomerId { get; set; }
        public short Ds_PosNo { get; set; }
        public int Ds_InvoiceNo { get; set; }
        public int Ds_CustCode { get; set; }
        public string Ds_CustName { get; set; }
        public string MobileNo { get; set; }
        public decimal Ds_CustBalance { get; set; }
        public string Userid { get; set; }
        public string Ds_Cashier { get; set; }
        public decimal Ds_Change { get; set; }
        public int Ds_Shift { get; set; }
        public decimal Ds_Cash { get; set; }
        public decimal Ds_Knet { get; set; }
        public decimal Ds_Visa { get; set; }
        public decimal Ds_Master { get; set; }
        public decimal Ds_AmEx { get; set; }
        public decimal Ds_Coupon { get; set; }
        public decimal Ds_RetAmt { get; set; }
        public string Ds_PayMode { get; set; }
        public string Ds_PayMode2 { get; set; }
        public string Store_No { get; set; }
        public decimal Ds_Total { get; set; }
        public int Pre_PosNo { get; set; }
        public int Pre_InvoiceNo { get; set; }
        public decimal Discount { get; set; }
        public decimal DeliveryCharges { get; set; }

        

    }

    public class TouchAddItemRequest
    {
        public string Barcode { get; set; }
        public decimal Quantity { get; set; }
        public string CustomerNo { get; set; }
    }

    public class TouchCustomerViewModel
    {
        public bool found { get; set; }
        public string Customerno { get; set; }
        public string Customername { get; set; }
        public string MobileNo { get; set; }
        public decimal amt { get; set; }
    }

    public class TouchInvoicePrintVm
    {
        public int InvoiceNo { get; set; }
        public int PosNo { get; set; }
        public string StoreNo { get; set; }
        public string InvoiceDate { get; set; }
        public string InvoiceTime { get; set; }
        public int ShiftNo { get; set; }
        public string Cashier { get; set; }
        public string CustomerName { get; set; }
        public string PaymentMode { get; set; }

        public decimal GrandTotal { get; set; }
        public decimal CashAmount { get; set; }
        public decimal CardAmount { get; set; }
        public decimal LinkAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal ChangeAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal DeliveryCharges { get; set; }

        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchNameArb { get; set; }
        public string AddressEng { get; set; }
        public string AddressArb { get; set; }
        public string Phone { get; set; }
        public string WhatsappNo { get; set; }
        public string Email { get; set; }
        public string InvoiceMessage1 { get; set; }
        public string InvoiceMessage2 { get; set; }
        public byte[] LogoImage { get; set; }
        public byte[] QrImage { get; set; }

        public IList<TouchInvoicePrintLineVm> Items { get; set; }

        public TouchInvoicePrintVm()
        {
            Items = new List<TouchInvoicePrintLineVm>();
        }
    }

    public class TouchInvoicePrintLineVm
    {
        public int SNo { get; set; }
        public string ProductNo { get; set; }
        public string Barcode { get; set; }
        public string ItemNameEng { get; set; }
        public string ItemNameArb { get; set; }
        public string UomEng { get; set; }
        public string UomArb { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class TouchInvoicePrintFlatRow
    {
        public int InvoiceNo { get; set; }
        public int PosNo { get; set; }
        public string StoreNo { get; set; }
        public string InvoiceDate { get; set; }
        public string InvoiceTime { get; set; }
        public int ShiftNo { get; set; }
        public string Cashier { get; set; }
        public string CustomerName { get; set; }
        public string PaymentMode { get; set; }
        public decimal GrandTotal { get; set; }
        public decimal DeliveryCharges { get; set; }
        public decimal CashAmount { get; set; }
        public decimal CardAmount { get; set; }
        public decimal LinkAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal ChangeAmount { get; set; }

        public string CompanyName { get; set; }
        public string CompanyNameArb { get; set; }
        public string BranchNameArb { get; set; }
        public string AddressEng { get; set; }
        public string AddressArb { get; set; }
        public string Phone { get; set; }
        public string WhatsappNo { get; set; }
        public string Email { get; set; }
        public string InvoiceMessage1 { get; set; }
        public string InvoiceMessage2 { get; set; }
        public byte[] LogoImage { get; set; }
        public byte[] QrImage { get; set; }

        public int SNo { get; set; }
        public string ProductNo { get; set; }
        public string Barcode { get; set; }
        public string ItemNameEng { get; set; }
        public string ItemNameArb { get; set; }
        public string UomEng { get; set; }
        public string UomArb { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
