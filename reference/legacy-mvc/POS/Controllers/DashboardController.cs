using iTextSharp.text.pdf;
using Microsoft.Reporting.WebForms;
using POS.Models;
using POS.Repository;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using Warning = Microsoft.Reporting.WebForms.Warning;
namespace POS.Controllers
{
    public class DashboardController : Controller
    {
        public GenericUnitOfWork _unitOfWork = new GenericUnitOfWork();
        private POSDBMEntities db;
        string lang;
        byte[] imageBytes;
        byte[] imageBytes2;
        public DashboardController()
        {
            this.db = new POSDBMEntities();
            lang = string.Empty;
        }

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
        // GET: Dashboard
        public ActionResult Index()
        {
            try
            {
                ViewBag.Message = "";
                if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
                string lang = GetSessionValue();
                ViewBag.lang = lang;
                var p = ViewBag.posno;
                setlang(lang);
                string storecode = Session["Storeno"].ToString();
                int posno = int.Parse(Session["Posno"].ToString());

                var All_list = db.POS_TempDayTran.Where(x => x.Ds_PosNo == posno && x.Store_No == storecode.Trim()).ToList().OrderBy(x => x.Sno);
                ViewData["OrderList"] = All_list;
                var holdinvlist1 = Holinvno(storecode, posno);
                ViewBag.holdinv = holdinvlist1;
                // Read  prefix,barcodetype,pricechek and qtylimit for checking
                var resultprefix = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetListParameter(x => x.PosNo == posno && x.store_code == storecode.Trim()).FirstOrDefault();
                if (resultprefix == null) return new HttpStatusCodeResult(400, "POS setup missing.");
                var prefix = resultprefix.Prefix;
                var barcodetype = resultprefix.BARCODE_TYPE_CODE;
                var pricecheck = resultprefix.PriceLimit;
                var qtylimit = resultprefix.QtyLimit;
                var shareholderlimt = resultprefix.SHolderLimit;
                ViewBag.Qtylimit = qtylimit;
                ViewBag.shareholderlimt = shareholderlimt;
            }
            catch (Exception ex)
            {
                ex.ToString();
            }
            //return PartialView("_OrderListPartial", All_list);
            return View();
        }




        // GET: Dashboard/GetItemGrid--30-06-2026--Ankita 
        public ActionResult GetItemGrid()
        {
            string storecode = Session["Storeno"].ToString();

            //var items = db.POS_ITEM
            //    .Where(x => x.Store_No == storecode.Trim())
            //    .OrderBy(x => x.Product_NameEng)
            //    .ToList();

            var items = db.POS_ITEM
                    .Where(x =>
                        !string.IsNullOrEmpty(x.Product_NameEng)
                        &&
                        !string.IsNullOrEmpty(x.BarCode)
                    )
                    .OrderBy(x => x.Product_NameEng)
                    .ToList();

            return PartialView("_ItemGridPartial", items);


           
        }


        // POST: Dashboard/ItemPurchase
        [HttpPost]
        public ActionResult ItemPurchase(string barcode, string quantity, string storecode, short posno, string Cashier, string Custno, string invNo, string shift, int ItemType)
        {
            try
            {
                if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
                string lang = GetSessionValue();
                ViewBag.lang = lang;
                setlang(lang);
                ViewBag.spinner = "0";
                ViewBag.Message = string.Empty;
                //quantity = "1";
                if (barcode.Trim() == string.Empty)
                {
                    string FilePath = HttpContext.Server.MapPath(@"~\Images\beep.WAV");
                    SoundPlayer player = new SoundPlayer(FilePath);
                    player.Play();
                    //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    ViewData["OrderList"] = All_list.AsEnumerable();
                    return PartialView("_OrderListPartial", All_list);
                }
                if (quantity.Trim() == string.Empty)
                {

                    return View();
                }
                // Read  prefix,barcodetype,pricechek and qtylimit for checking
                var resultprefix = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetListParameter(x => x.PosNo == posno && x.store_code == storecode.Trim()).FirstOrDefault();
                if (resultprefix == null) return new HttpStatusCodeResult(400, "POS setup missing.");
                var prefix = resultprefix.Prefix;
                var barcodetype = resultprefix.BARCODE_TYPE_CODE;
                var pricecheck = resultprefix.PriceLimit;
                var qtylimit = resultprefix.QtyLimit;
                //var stockcheck = resultprefix.Stock.ToUpper();
                var stockcheck = (resultprefix.Stock ?? "").Trim().ToUpperInvariant();
                if (stockcheck == "Y" && ItemType == 0)
                {
                    var result = _unitOfWork.GetRepositoryInstance<POS_ItemPacking>().GetListParameter(i => i.BarCode == barcode.Trim()).FirstOrDefault();
                    if (result == null)
                    {
                        string FilePath = HttpContext.Server.MapPath(@"~\Images\beep.WAV");
                        SoundPlayer player = new SoundPlayer(FilePath);
                        player.Play();
                        ViewBag.Message = "Item Not In System Please Contact to Market Manager !!!!!! ";
                        ViewBag.Message = "Item Not Found";
                        //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        ViewData["OrderList"] = All_list.AsEnumerable();
                        return PartialView("_OrderListPartial", All_list);
                    }
                    //var stockQty = _unitOfWork.GetRepositoryInstance<POS_Stock>().GetListParameter(s => s.ItemCode == barcode).Sum(s => (decimal?)s.StockQty) ?? 0;
                    var selectedFactor = db.Database.SqlQuery<decimal>(
"SELECT FactorToBase FROM dbo.POS_InventoryUnitMap WHERE Barcode=@Barcode AND UOM_ID=@Uom;",
new SqlParameter("@Barcode", barcode.Trim()), new SqlParameter("@Uom", result.UnitID)).SingleOrDefault();
                    if (selectedFactor <= 0) return new HttpStatusCodeResult(400, "Item mapping missing.");
                    var stockQty = db.Database.SqlQuery<decimal>(@"
SELECT CONVERT(decimal(18,6),ISNULL((SELECT TOP(1) StockQty FROM dbo.vw_InventoryAvailableByUom
WHERE Store_Code=@Store AND ItemCode=@Barcode AND uomid=@Uom),0));",
new SqlParameter("@Store", storecode.Trim()), new SqlParameter("@Barcode", barcode.Trim()), new SqlParameter("@Uom", result.UnitID)).Single();
                    if (stockQty != null)
                    {
                        //var gridQty = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(s => s.Ds_BarCode == barcode).Sum(s => (decimal?)s.Ds_Qty) ?? 0;
                        var gridQty = db.Database.SqlQuery<decimal>(@"
SELECT CONVERT(decimal(18,6),ISNULL(SUM(ABS(CONVERT(decimal(18,6),ISNULL(T.Ds_Qty,0)))*M.FactorToBase),0)/@Factor)
FROM dbo.POS_TempDayTran T JOIN dbo.POS_InventoryUnitMap M ON M.Barcode=LTRIM(RTRIM(T.Ds_BarCode)) AND M.UOM_ID=T.UOM_ID
WHERE T.Store_No=@Store AND T.Ds_PosNo=@Pos AND M.Product_No=@Product AND ISNULL(T.Ds_Rate,0)>=0;",
new SqlParameter("@Store", storecode.Trim()), new SqlParameter("@Pos", posno), new SqlParameter("@Product", result.Product_No), new SqlParameter("@Factor", selectedFactor)).Single();
                        if (stockQty < Convert.ToDecimal(quantity) + gridQty)
                        {
                            ViewBag.Message = "NotEnoughStock";
                            //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                            var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                            ViewData["OrderList"] = All_list.AsEnumerable();
                            return PartialView("_OrderListPartial", All_list);
                        }
                    }
                }
                if (ItemType > 0)
                {
                    decimal qty = decimal.Parse(quantity);
                    POS_TempDayTran listitem = new POS_TempDayTran();
                    listitem.Ds_Qty = (double)qty;
                    listitem.Ds_PName = "البند العام";
                    listitem.Ds_PnameEng = "General Item";
                    listitem.Ds_ProdID = "0";

                    decimal rate = string.IsNullOrEmpty(barcode?.ToString()) ? 0 : Convert.ToDecimal(barcode);
                    listitem.Ds_Rate = rate;

                    listitem.Ds_Total = rate * qty;

                    if (string.IsNullOrEmpty(Custno.Trim())) Custno = "0";
                    listitem.Ds_CustCode = int.Parse(Custno);

                    decimal cost = string.IsNullOrEmpty(barcode?.ToString()) ? 0 : Convert.ToDecimal(barcode);
                    listitem.Ds_Cost = qty * cost;
                    listitem.Product_CostPrice = qty * cost;

                    listitem.Ds_InvoiceNo = int.Parse(invNo);
                    listitem.Ds_PosNo = posno;
                    listitem.Ds_Cashier = Cashier;
                    listitem.Transfer_State = 0;

                    listitem.Ds_Zno = int.Parse(shift);
                    listitem.Ds_Zflag = 0;
                    listitem.tran_tr = 0;
                    listitem.Store_No = storecode.Trim();

                    //int? max = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno)
                    int? max = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno)
                .Max(u => (int?)u.Sno);

                    listitem.Sno = (max ?? 0) + 1;

                    _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Insert(listitem);
                    //var orderlist = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    var orderlist = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    ViewData["OrderList"] = orderlist.AsEnumerable();
                    return PartialView("_OrderListPartial", orderlist);
                }
                string Amtv = barcode.Trim();// 5101104030500
                if (Amtv.Length < 2)
                {
                    string FilePath = HttpContext.Server.MapPath(@"~\Images\beep.WAV");
                    SoundPlayer player = new SoundPlayer(FilePath);
                    player.Play();
                    ViewBag.Message = "Item Not Found In System Please Contact to Market Manager !!!!!! ";
                    ViewBag.Message = "Item Not Found";
                    //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    ViewData["OrderList"] = All_list.AsEnumerable();
                    return PartialView("_OrderListPartial", All_list);
                }
                string prifixvalue = Amtv.Substring(0, 2);
                if (Convert.ToInt32(prifixvalue) == prefix)
                {
                    if (barcodetype == 4)
                    {
                        barcode = Amtv.Substring(3, 4);
                        //var result = _unitOfWork.GetRepositoryInstance<POS_ITEM>().GetListParameter(i => i.BarCode == barcode.Trim() && i.Store_No == storecode.Trim()).FirstOrDefault();
                        var result = _unitOfWork.GetRepositoryInstance<POS_ItemPacking>().GetListParameter(i => i.BarCode == barcode.Trim()).FirstOrDefault();
                        if (result == null)
                        {
                            string FilePath = HttpContext.Server.MapPath(@"~\Images\beep.WAV");
                            SoundPlayer player = new SoundPlayer(FilePath);
                            player.Play();
                            ViewBag.Message = "Item Not In System Please Contact to Market Manager !!!!!! ";
                            ViewBag.Message = "Item Not Found";
                            //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                            var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                            ViewData["OrderList"] = All_list.AsEnumerable();
                            return PartialView("_OrderListPartial", All_list);
                        }
                        else
                        {
                            var rate = result.SaleLast;
                            if (rate >= Convert.ToDecimal(pricecheck))
                            {
                                ViewBag.Message = "Not More Price Limit..!!!";
                                ViewBag.Message = "Not More Price Limit";
                                //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                                var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                                ViewData["OrderList"] = All_list.AsEnumerable();
                                return PartialView("_OrderListPartial", All_list);
                            }
                            else
                            {
                                var saleprice = result.SaleLast;
                                string b = Amtv.Substring(7, 2);
                                string c = Amtv.Substring(9, 3);
                                string price = b + "." + c;//wieght/price
                                quantity = (Convert.ToDecimal(price) / saleprice).ToString();
                                double temp1 = Convert.ToDouble(quantity);
                                quantity = temp1.ToString("#0.000");
                                //quantity = quantity;
                                InsertToTempDayTran(barcode, quantity, storecode, posno, Cashier, Custno, invNo, shift);
                                //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                                var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                                ViewData["OrderList"] = All_list.AsEnumerable();
                                return PartialView("_OrderListPartial", All_list);
                            }
                        }
                    }
                    else if (barcodetype == 5)
                    { // 5101104030500
                        barcode = Amtv.Substring(2, 5);
                        //var result = _unitOfWork.GetRepositoryInstance<POS_ITEM>().GetListParameter(i => i.BarCode == barcode.Trim()&& i.Store_No == storecode.Trim()).FirstOrDefault();
                        var result = _unitOfWork.GetRepositoryInstance<POS_ItemPacking>().GetListParameter(i => i.BarCode == barcode.Trim()).FirstOrDefault();
                        if (result == null)
                        {
                            string FilePath = HttpContext.Server.MapPath(@"~\Images\beep.WAV");
                            SoundPlayer player = new SoundPlayer(FilePath);
                            player.Play();
                            ViewBag.Message = "Item Not Found In System Please Contact to Market Manager !!!!!! ";
                            ViewBag.Message = "Item Not Found";
                            //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                            var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                            ViewData["OrderList"] = All_list.AsEnumerable();
                            return PartialView("_OrderListPartial", All_list);
                        }
                        else
                        {
                            var rate = result.SaleLast;
                            if (rate >= Convert.ToDecimal(pricecheck))
                            {
                                ViewBag.Message = "Not More Price Limit..!!!";
                                ViewBag.Message = "Not More Price Limit";
                                //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                                var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                                ViewData["OrderList"] = All_list.AsEnumerable();
                                return PartialView("_OrderListPartial", All_list);
                            }
                            else
                            {
                                var saleprice = result.SaleLast;
                                string b = Amtv.Substring(7, 2);
                                string c = Amtv.Substring(9, 3);
                                string price = b + "." + c;//wieght/price
                                quantity = (Convert.ToDecimal(price) / saleprice).ToString();
                                double temp1 = Convert.ToDouble(quantity);
                                quantity = temp1.ToString("#.000");
                                //quantity = quantity;
                                InsertToTempDayTran(barcode, quantity, storecode, posno, Cashier, Custno, invNo, shift);
                                //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                                var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                                ViewData["OrderList"] = All_list.AsEnumerable();
                                return PartialView("_OrderListPartial", All_list);
                            }
                        }
                    }
                }
                else
                {
                    //var result = _unitOfWork.GetRepositoryInstance<POS_ITEM>().GetListParameter(i => i.BarCode == barcode.Trim() && i.Store_No == storecode.Trim()).FirstOrDefault();
                    var result = _unitOfWork.GetRepositoryInstance<POS_ItemPacking>().GetListParameter(i => i.BarCode == barcode.Trim()).FirstOrDefault();
                    if (result == null)
                    {

                        string FilePath = HttpContext.Server.MapPath(@"~\Images\beep.WAV");
                        SoundPlayer player = new SoundPlayer(FilePath);
                        player.Play();
                        ViewBag.Message = "Item Not Found In System Please Contact to Market Manager !!!!!! ";
                        ViewBag.Message = "Item Not Found";
                        //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        ViewData["OrderList"] = All_list.AsEnumerable();
                        return PartialView("_OrderListPartial", All_list);
                    }
                    var rate = result.SaleLast;
                    if (rate >= Convert.ToDecimal(pricecheck))
                    {
                        ViewBag.Message = "Not More Price Limit..!!!";
                        ViewBag.Message = "Not More Price Limit";
                        //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        ViewData["OrderList"] = All_list.AsEnumerable();
                        return PartialView("_OrderListPartial", All_list);
                    }
                    else
                    {
                        InsertToTempDayTran(barcode, quantity, storecode, posno, Cashier, Custno, invNo, shift);
                        //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        ViewBag.Total = All_list.Sum(x => x.Ds_Total);
                        ViewData["OrderList"] = All_list.AsEnumerable();
                        return PartialView("_OrderListPartial", All_list);
                    }
                }

                //var Alllist = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                var Alllist = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                ViewData["OrderList"] = Alllist.AsEnumerable();
                return PartialView("_OrderListPartial", Alllist);
            }
            catch (Exception ex)
            {
                //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                ViewBag.Message = "Not More Price Limit";
                ViewData["OrderList"] = All_list.AsEnumerable();
                return PartialView("_OrderListPartial", All_list);
            }

        }
        // POST: Dashboard/InsertToTempDayTran
        protected void InsertToTempDayTran(string barcode, string quantity, string storecode, short posno, string Cashier, string Custno, string invNo, string shift)
        {
            var result = (from p in _unitOfWork.GetRepositoryInstance<POS_ItemPacking>().SelectAll()
                          join i in _unitOfWork.GetRepositoryInstance<POS_ITEM>().SelectAll()
                          on p.Product_No equals i.Product_No
                          where p.BarCode == barcode.Trim()
                          select new
                          {
                              p.BarCode,
                              p.Product_No,
                              p.UnitID,
                              p.Packing,
                              i.Product_NameEng,
                              i.Product_NameArb,
                              p.SaleLast,
                              p.CostAvg,
                              i.Product_Group
                          }).FirstOrDefault();

            if (result == null) return;

            decimal qty = decimal.Parse(quantity);
            POS_TempDayTran listitem = new POS_TempDayTran();
            listitem.Ds_Qty = (double)qty;
            listitem.Ds_PName = result.Product_NameArb;
            listitem.Ds_PnameEng = result.Product_NameEng;
            listitem.Ds_ProdID = result.Product_No;
            listitem.Ds_BarCode = result.BarCode;

            decimal rate = Convert.ToDecimal(result.SaleLast ?? 0);
            listitem.Ds_Rate = rate;

            listitem.Ds_Total = rate * qty;

            if (string.IsNullOrEmpty(Custno.Trim())) Custno = "0";
            listitem.Ds_CustCode = int.Parse(Custno);

            decimal cost = Convert.ToDecimal(result.CostAvg ?? 0);
            listitem.Ds_Cost = qty * cost;
            listitem.Product_CostPrice = qty * cost;

            listitem.Ds_InvoiceNo = int.Parse(invNo);
            listitem.Ds_PosNo = posno;
            listitem.Ds_Cashier = Cashier;
            listitem.Transfer_State = 0;
            listitem.group_code = result.Product_Group;
            listitem.Ds_Zno = int.Parse(shift);
            listitem.Ds_Zflag = 0;
            listitem.tran_tr = 0;

            listitem.Store_No = storecode.Trim();
            listitem.UOM_ID = result.UnitID;
            listitem.Packing = result.Packing.ToString();

            //    int? max = _unitOfWork
            //.GetRepositoryInstance<POS_TempDayTran>()
            //.GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno)
            int? max = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno)
            .Max(u => (int?)u.Sno);

            listitem.Sno = (max ?? 0) + 1;

            _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Insert(listitem);
        }

        // POST: Dashboard/HoldInvoice
        [HttpPost]
        public ActionResult HoldInvoice(int id, string storecode, short posno)
        {
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
                    string lang = GetSessionValue();
                    ViewBag.lang = lang;
                    setlang(lang);
                    ViewBag.spinner = "0";
                    ViewBag.Message = string.Empty;

                    // Read  hold invoice Status, hold1,hold2 and hold3 for checking
                    var resultprefix = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetListParameter(x => x.PosNo == posno && x.store_code == storecode.Trim()).FirstOrDefault();
                    if (resultprefix == null) return new HttpStatusCodeResult(400, "POS setup missing.");
                    var hold1 = resultprefix.hold1;
                    var hold2 = resultprefix.hold2;
                    var hold3 = resultprefix.hold3;
                    //var result1 = _unitOfWork.GetRepositoryInstance<POS_HoldInvoice>().GetListParameter(x => x.Ds_HoldNo == id && x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).FirstOrDefault();
                    var result1 = db.POS_HoldInvoice.Where(x => x.Ds_HoldNo == id && x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).FirstOrDefault();
                    //if(result1!=null)
                    if (result1 != null)
                    {
                        //var countno = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Count();
                        var countno = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Count();
                        if (countno > 0)
                        {
                            var holdinvlist1 = Holinvno(storecode, posno);
                            ViewBag.holdinv = holdinvlist1;
                            ViewBag.Message = "One Invoice Already Hold";
                            //var All_list1 = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                            var All_list1 = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                            ViewData["OrderList"] = All_list1.AsEnumerable();
                            return PartialView("_OrderListPartial", All_list1);
                        }
                        else
                        {
                            var query = @"INSERT INTO POS_TempDayTran (Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty,  Ds_Cashier, Ds_BarCode, Ds_ProdID,  Ds_PName, Ds_CustCode,Transfer_State,ProfitPer,Ds_Cost, Ds_Zno, sup_no,  IUC_ID,  Packing, SUPP_CODE,Product_CostPrice, UOM_ID, Store_No,SUPP_NAME,  Ds_PnameEng, group_code,  Ds_Total, ItemDiscountMode, ItemDiscountValue, ItemDiscountAmount)
                    SELECT Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty, Ds_Cashier, Ds_BarCode, Ds_ProdID, Ds_PName, Ds_CustCode, Transfer_State, ProfitPer, Ds_Cost, Ds_Zno, sup_no, IUC_ID,    Packing, Supp_code, product_costprice, UOM_ID, Store_No, Supp_Name, Ds_PnameEng, GROUP_CODE, Ds_Total, ItemDiscountMode, ItemDiscountValue, ItemDiscountAmount FROM     POS_HoldInvoice where Ds_PosNo='" + posno + "' And Store_No='" + storecode.Trim() + "'and Ds_HoldNo='" + id + "' ";
                            db.Database.ExecuteSqlCommand(query);
                            db.SaveChanges();

                            //var result = db.POS_HoldInvoice.Where(x => x.Ds_HoldNo == id && x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList();

                            //List<POS_TempDayTran> listitemUploads = new List<POS_TempDayTran>();
                            //foreach (var item in result)
                            //{

                            //    POS_TempDayTran listitem = new POS_TempDayTran();
                            //    listitem.Ds_Qty = double.Parse(item.Ds_Qty.ToString());
                            //    listitem.Ds_PName = item.Ds_PName;
                            //    listitem.Ds_ProdID = item.Ds_ProdID;
                            //    listitem.Ds_BarCode = item.Ds_BarCode;
                            //    listitem.Ds_Rate = item.Ds_Rate;
                            //    listitem.Ds_Total = item.Ds_Total;
                            //    listitem.Ds_CustCode = item.Ds_CustCode;
                            //    listitem.Ds_InvoiceNo = item.Ds_InvoiceNo;
                            //    listitem.Ds_PosNo = item.Ds_PosNo;
                            //    listitem.Ds_Cashier = item.Ds_Cashier;
                            //    listitem.Transfer_State = 0;
                            //    listitem.group_code = item.GROUP_CODE;
                            //    listitem.Ds_Zno = item.Ds_Zno;
                            //    listitem.Ds_Zflag = 0;
                            //    listitem.tran_tr = 0;
                            //    listitem.Store_No = item.Store_No;
                            //    listitem.UOM_ID = item.UOM_ID;
                            //    listitem.Packing = item.Packing;
                            //    listitem.SUPP_CODE = item.Supp_code;
                            //    listitem.SUPP_NAME = item.Supp_Name;
                            //    listitem.Product_CostPrice = item.product_costprice;
                            //    listitem.Ds_PnameEng = item.Ds_PnameEng;
                            //    //int? max = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().SelectAll().Max(u => (int?)u.Sno);
                            //    //if (max != null) { listitem.Sno = (int.Parse(max.ToString()) + 1); }
                            //    //else
                            //    //{ listitem.Sno = 1; }
                            //    listitem.Sno = item.Sno;
                            //    // listitemUploads.Add(listitem);

                            //    _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Insert(listitem);
                            //}
                            // _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().AddRange(listitemUploads);
                            //_unitOfWork.GetRepositoryInstance<POS_HoldInvoice>().Truncate(x => x.Ds_HoldNo == id && x.Store_No == storecode.Trim() && x.Ds_PosNo == posno);
                            db.Database.ExecuteSqlCommand("DELETE dbo.POS_HoldInvoice WHERE Ds_HoldNo=@Hold AND Store_No=@Store AND Ds_PosNo=@Pos;",
                                new SqlParameter("@Hold", id), new SqlParameter("@Store", storecode.Trim()), new SqlParameter("@Pos", posno));
                            if (id == 1) { ViewBag.Message = "Unhold1"; }
                            if (id == 2) { ViewBag.Message = "Unhold2"; }
                            if (id == 3) { ViewBag.Message = "Unhold3"; }

                        }
                    }
                    else
                    {
                        if (id == 1)
                        {
                            //var countno = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Count();
                            var countno = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Count();
                            if (countno > 0)
                            {
                                if (hold1 == "Y")
                                {
                                    InsertTempToHoldInvoice(id, storecode, posno);
                                    ViewBag.Message = "Invoice Hold  Successfull!!!";
                                    ViewBag.Message = "hold1";
                                }
                                else if (hold1 == "N")
                                {
                                    ViewBag.Message = "Permission Denied";
                                }
                            }
                            else
                            {
                                ViewBag.Message = "No Item Scan";
                            }
                        }
                        else if (id == 2)
                        {
                            //var countno = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Count();
                            var countno = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Count();
                            if (countno > 0)
                            {
                                if (hold2 == "Y")
                                {
                                    InsertTempToHoldInvoice(id, storecode, posno);
                                    ViewBag.Message = "Invoice Hold  Successfull!!!";
                                    ViewBag.Message = "hold2";
                                }
                                else if (hold2 == "N")
                                {
                                    ViewBag.Message = "Permission Denied";
                                }
                            }
                            else
                            {
                                ViewBag.Message = "No Item Scan";
                            }
                        }
                        else if (id == 3)
                        {
                            //var countno = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Count();
                            var countno = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Count();
                            if (countno > 0)
                            {
                                if (hold3 == "Y")
                                {
                                    InsertTempToHoldInvoice(id, storecode.Trim(), posno);
                                    ViewBag.Message = "Invoice Hold  Successfull!!!";
                                    ViewBag.Message = "hold3";
                                }
                                else if (hold3 == "N")
                                {
                                    ViewBag.Message = "Permission Denied.!!!";
                                }
                            }
                            else
                            {
                                ViewBag.Message = "No Item Scan";
                            }
                        }
                    }
                    var holdinvlist = Holinvno(storecode, posno);
                    ViewBag.holdinv = holdinvlist;
                    //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList();
                    var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList();
                    ViewData["OrderList"] = All_list.AsEnumerable();
                    transaction.Commit();
                    return PartialView("_OrderListPartial", All_list);
                    //return Json(holdinvlist, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch { }
                    Response.StatusCode = 400; Response.TrySkipIisCustomErrors = true;
                    return Json(new { success = false, message = ex.GetBaseException().Message });
                }
            }
        }
        protected void InsertTempToHoldInvoice(int id, string storecode, short posno)
        {
            var time = DateTime.Now.ToString("HH:mm:ss");
            var date = DateTime.Now.ToString("yyyy-MM-dd");
            var dateno = DateTime.Now.ToString("yyyyMMdd");
            var query = @"INSERT INTO POS_HoldInvoice (Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty,  Ds_Cashier, Ds_BarCode, Ds_ProdID,  Ds_PName, Ds_CustCode,Transfer_State,ProfitPer,Ds_Cost, Ds_Zno, sup_no,  IUC_ID,  Packing, SUPP_CODE,Product_CostPrice, UOM_ID, Store_No,SUPP_NAME,  Ds_PnameEng, group_code,  Ds_Total, ItemDiscountMode, ItemDiscountValue, ItemDiscountAmount, Ds_HoldNo, Ds_Date, Ds_Time, Ds_DateNo) SELECT Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty, Ds_Cashier, Ds_BarCode, Ds_ProdID, Ds_PName, Ds_CustCode, Transfer_State, ProfitPer, Ds_Cost, Ds_Zno, sup_no, IUC_ID,    Packing, Supp_code, product_costprice, UOM_ID, Store_No, Supp_Name, Ds_PnameEng, GROUP_CODE, Ds_Total, ItemDiscountMode, ItemDiscountValue, ItemDiscountAmount ,'" + id + "' ,'" + date + "' ,'" + time + "' ,'" + dateno + "' FROM  POS_TempDayTran     where Ds_PosNo='" + posno + "' And Store_No='" + storecode.Trim() + "' ";
            db.Database.ExecuteSqlCommand(query);
            db.SaveChanges();
            var query1 = @" delete from POS_TempDayTran where   Ds_PosNo='" + posno + "' And Store_No='" + storecode.Trim() + "' ";
            db.Database.ExecuteSqlCommand(query1);
            db.SaveChanges();
            //var result = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList();
            //List<POS_HoldInvoice> listitemUploads = new List<POS_HoldInvoice>();
            //foreach (var item in result)
            //{
            //    POS_HoldInvoice listitem = new POS_HoldInvoice();
            //    listitem.Ds_Qty = double.Parse(item.Ds_Qty.ToString());
            //    listitem.Ds_CustCode = item.Ds_CustCode;
            //    listitem.Ds_PName = item.Ds_PName;
            //    listitem.Ds_BarCode = item.Ds_BarCode;
            //    listitem.Ds_ProdID = item.Ds_ProdID;
            //    listitem.Ds_Total = decimal.Parse(item.Ds_Total.ToString());
            //    listitem.Ds_PosNo = 1;
            //    listitem.Ds_Rate = decimal.Parse(item.Ds_Rate.ToString());
            //    listitem.Ds_InvoiceNo = int.Parse(id.ToString());
            //    listitem.Ds_Cashier = item.Ds_Cashier;
            //    listitem.Sno = item.Sno;
            //    listitem.Ds_HoldNo = int.Parse(id.ToString());
            //    listitem.Supp_code = item.SUPP_CODE;
            //    listitem.Supp_Name = item.SUPP_NAME;
            //    listitem.Ds_Date = date;
            //    listitem.Ds_DateNo = int.Parse(dateno);
            //    listitem.Store_No = item.Store_No;
            //    listitem.Transfer_State = 0;
            //    listitem.Ds_Zno = item.Ds_Zno;
            //    listitem.Packing = item.Packing;
            //    listitem.product_costprice = item.Product_CostPrice;
            //    listitem.UOM_ID = item.UOM_ID;
            //    listitem.Ds_PnameEng = item.Ds_PnameEng;
            //    listitem.GROUP_CODE = item.group_code;
            //    listitemUploads.Add(listitem);
            //}
            //_unitOfWork.GetRepositoryInstance<POS_HoldInvoice>().AddRange(listitemUploads);
            //_unitOfWork.GetRepositoryInstance<POS_TempDayTran>().RemoveRange(result);
            //_unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Truncate(x=>x.Store_No= result);
        }
        public List<string> Holinvno(string storeno, int posno)
        {
            //var result = _unitOfWork.GetRepositoryInstance<POS_HoldInvoice>().GetListParameter(x => x.Store_No == storeno.Trim() && x.Ds_PosNo == posno).Select(m => m.Ds_HoldNo).Distinct().ToList();
            var result = db.POS_HoldInvoice.Where(x => x.Store_No == storeno.Trim() && x.Ds_PosNo == posno).Select(m => m.Ds_HoldNo).Distinct().ToList();

            List<string> list = new List<string>();

            foreach (var item in result)
            {
                list.Add(item.ToString());
            }
            return list;
        }

        // POST: Dashboard/ItemRepeat
        [HttpPost]
        public ActionResult ItemRepeat(string storecode, short posno)
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;
            int? max = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Max(u => (int?)u.Sno);

            var result = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno && x.Sno == max).FirstOrDefault();
            if (result != null)
            {
                POS_TempDayTran listitem = new POS_TempDayTran();
                var qty = decimal.Parse(result.Ds_Qty.ToString());
                // listitem.Ds_Qty = double.Parse(qty.ToString());
                listitem.Ds_Qty = result.Ds_Qty;
                listitem.Ds_PName = result.Ds_PName;
                listitem.Ds_ProdID = result.Ds_ProdID;
                listitem.Ds_BarCode = result.Ds_BarCode;
                String rate = result.Ds_Rate.ToString();
                double temp1 = Convert.ToDouble(rate);
                rate = temp1.ToString("#0.000");
                listitem.Ds_Rate = decimal.Parse(rate.ToString());
                decimal p = decimal.Parse(rate.ToString()) * qty;
                string total = p.ToString();
                double temp2 = Convert.ToDouble(total);
                total = temp2.ToString("#0.000");
                listitem.Ds_Total = result.Ds_Total;
                listitem.ItemDiscountMode = result.ItemDiscountMode;
                listitem.ItemDiscountValue = result.ItemDiscountValue;
                listitem.ItemDiscountAmount = result.ItemDiscountAmount;
                listitem.Ds_CustCode = 0;
                listitem.Ds_InvoiceNo = result.Ds_InvoiceNo;
                listitem.Ds_PosNo = result.Ds_PosNo;
                listitem.Ds_Cashier = result.Ds_Cashier;
                listitem.Transfer_State = 0;
                listitem.group_code = result.group_code;
                listitem.Ds_Zno = result.Ds_Zno;
                listitem.Ds_Zflag = 0;
                listitem.tran_tr = 0;
                //listitem.IUC_ID = int.Parse(result.IUC_ID.ToString());
                listitem.Store_No = storecode.Trim();
                listitem.UOM_ID = result.UOM_ID;
                listitem.Packing = result.Packing;
                listitem.SUPP_CODE = result.SUPP_CODE;
                listitem.SUPP_NAME = result.SUPP_NAME;
                listitem.Product_CostPrice = decimal.Parse(result.Product_CostPrice.ToString());
                listitem.Ds_PnameEng = result.Ds_PnameEng;
                listitem.Sno = (int.Parse(max.ToString()) + 1);
                _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Insert(listitem);
            }
            //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
            var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
            ViewData["OrderList"] = All_list.AsEnumerable();
            return PartialView("_OrderListPartial", All_list);

        }

        // POST: Dashboard/InvoiceCancel
        [HttpPost]
        public ActionResult InvoiceCancel(string storecode, short posno, string password, int Sno, string Username, int shift, string Userid)
        {
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
                    string lang = GetSessionValue();
                    ViewBag.lang = lang;
                    setlang(lang);
                    ViewBag.spinner = "0";
                    ViewBag.Message = string.Empty;

                    // Read   item cancel, invoice cancel permision Status, for checking
                    var result1 = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetListParameter(i => i.store_code == storecode && i.PosNo == posno).FirstOrDefault();
                    if (result1 == null) return new HttpStatusCodeResult(400, "POS setup missing.");
                    var invCancle = result1.invoice_cancel;
                    var itemCancle = result1.itemcancel;
                    if (invCancle == "N")
                    {
                        ViewBag.Message = "Permission Denied";
                    }
                    else
                    {
                        var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(x => x.User_type == "Admin" || x.User_type == "Manager ").ToList();
                        if (user != null)
                        {
                            var time = DateTime.Now.ToString("HH:mm:ss");
                            var date = DateTime.Now.ToString("yyyy-MM-dd");
                            var dateno = DateTime.Now.ToString("yyyyMMdd"); //year + month + day;
                            foreach (var item in user)
                            {
                                var username = item.UserName;
                                var uid = item.Emp_ID;
                                var Password = Cryptography.Encrypt(password);
                                var itemcancel = item.Item_Cancel;
                                var invcancel = item.Invoice_Cancel;
                                if (Password == invcancel)
                                {
                                    var query = @"INSERT INTO POS_TempDayTranDel  (Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty, Ds_Total, Ds_Cashier, Ds_BarCode, Ds_ProdID, Transfer_State, sup_no, group_code, Ds_PName, ProfitPer, Ds_CustCode, Ds_Zno, Ds_Zflag, tran_tr, Ds_Cost, IUC_ID, Store_No, UOM_ID,Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice, Ds_PnameEng, Ds_Date, Ds_Time, Ds_DateNo, AdmUser, CTYPE, Emp_ID) SELECT Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty, Ds_Total, Ds_Cashier, Ds_BarCode, Ds_ProdID, Transfer_State, sup_no, group_code, Ds_PName, ProfitPer, Ds_CustCode, Ds_Zno, Ds_Zflag, tran_tr, Ds_Cost, IUC_ID, Store_No, UOM_ID, Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice, Ds_PnameEng ,'" + date + "','" + time + "', '" + dateno + "', '" + username + "', 'Invoice Cancel', '" + uid + "' FROM     POS_TempDayTran where Ds_PosNo='" + posno + "' And Store_No='" + storecode.Trim() + "'  ";
                                    db.Database.ExecuteSqlCommand(query);
                                    db.SaveChanges();
                                    var query1 = @"DELETE FROM POS_TempDayTran WHERE  (Ds_PosNo = '" + posno + "') AND (Store_No = '" + storecode.Trim() + "')  ";
                                    db.Database.ExecuteSqlCommand(query1);
                                    db.SaveChanges();
                                    ViewBag.Message = "Invoice Cancel";
                                    //var result = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList();
                                    //if (result != null)
                                    //{
                                    //    List<POS_TempDayTranDel> listitemUploads = new List<POS_TempDayTranDel>();
                                    //    foreach (var tempitem in result)
                                    //    {
                                    //        POS_TempDayTranDel listitem = new POS_TempDayTranDel();
                                    //        var qty = decimal.Parse(tempitem.Ds_Qty.ToString());
                                    //        // listitem.Ds_Qty = double.Parse(qty.ToString());
                                    //        listitem.Ds_Qty = tempitem.Ds_Qty;
                                    //        listitem.Ds_PName = tempitem.Ds_PName;
                                    //        listitem.Ds_ProdID = tempitem.Ds_ProdID;
                                    //        listitem.Ds_BarCode = tempitem.Ds_BarCode;
                                    //        String rate = tempitem.Ds_Rate.ToString();
                                    //        double temp1 = Convert.ToDouble(rate);
                                    //        rate = temp1.ToString("#0.000");
                                    //        listitem.Ds_Rate = decimal.Parse(rate.ToString());
                                    //        decimal p = decimal.Parse(rate.ToString()) * qty;
                                    //        string total = p.ToString();
                                    //        double temp2 = Convert.ToDouble(total);
                                    //        total = temp2.ToString("#0.000");
                                    //        listitem.Ds_Total = decimal.Parse(total);
                                    //        listitem.Ds_CustCode = 0;
                                    //        listitem.Ds_InvoiceNo = tempitem.Ds_InvoiceNo;
                                    //        listitem.Ds_PosNo = short.Parse(tempitem.Ds_PosNo.ToString());
                                    //        listitem.Ds_Cashier = tempitem.Ds_Cashier;
                                    //        listitem.Transfer_State = 0;
                                    //        listitem.group_code = tempitem.group_code;
                                    //        listitem.Ds_Zno = tempitem.Ds_Zno;
                                    //        listitem.Ds_Zflag = 0;
                                    //        listitem.tran_tr = 0;
                                    //        listitem.Store_No = storecode.Trim();
                                    //        listitem.UOM_ID = tempitem.UOM_ID;
                                    //        listitem.Packing = tempitem.Packing;
                                    //        listitem.SUPP_CODE = tempitem.SUPP_CODE;
                                    //        listitem.SUPP_NAME = tempitem.SUPP_NAME;
                                    //        listitem.Product_CostPrice = decimal.Parse(tempitem.Product_CostPrice.ToString());
                                    //        listitem.Ds_PnameEng = tempitem.Ds_PnameEng;
                                    //        listitem.Sno = tempitem.Sno;
                                    //        listitem.AdmUser = username;
                                    //        listitem.Emp_ID = int.Parse(uid);
                                    //        listitem.CTYPE = "Invoice Cancel";
                                    //        listitem.Ds_Date = date;
                                    //        listitem.Ds_Time = time;
                                    //        listitem.Ds_DateNo = int.Parse(dateno);
                                    //        listitemUploads.Add(listitem);
                                    //    }
                                    //    _unitOfWork.GetRepositoryInstance<POS_TempDayTranDel>().AddRange(listitemUploads);
                                    //    _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().RemoveRange(result);
                                    //    ViewBag.Message = "Invoice Cancel";
                                    //}
                                }
                            }

                        }
                        else
                        {
                            ViewBag.Message = "Record Not found";
                        }
                    }
                    //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    ViewData["OrderList"] = All_list.AsEnumerable();
                    transaction.Commit();
                    return PartialView("_OrderListPartial", All_list);
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch { }
                    Response.StatusCode = 400; Response.TrySkipIisCustomErrors = true;
                    return Json(new { success = false, message = ex.GetBaseException().Message });
                }
            }
        }

        // POST: Dashboard/ItemCancel
        [HttpPost]
        public ActionResult ItemCancel(string storecode, short posno, string password, int Sno, string Username, int shift, string Userid)
        {
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
                    string lang = GetSessionValue();
                    ViewBag.lang = lang;
                    setlang(lang);
                    ViewBag.spinner = "0";
                    ViewBag.Message = string.Empty;
                    // Read item cancel, invoice cancel permision Status, for checking
                    var result1 = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetListParameter(i => i.store_code == storecode && i.PosNo == posno).FirstOrDefault();
                    if (result1 == null) return new HttpStatusCodeResult(400, "POS setup missing.");
                    var invCancle = result1.invoice_cancel;
                    var itemCancle = result1.itemcancel;
                    if (itemCancle == "N")
                    {
                        ViewBag.Message = "Permission Denied";
                    }
                    else
                    {
                        var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(x => x.User_type == "Admin" || x.User_type == "Manager ").ToList();
                        if (user != null)
                        {
                            bool status = false;
                            var time = DateTime.Now.ToString("HH:mm:ss");
                            var date = DateTime.Now.ToString("yyyy-MM-dd");
                            var dateno = DateTime.Now.ToString("yyyyMMdd"); //year + month + day;
                            foreach (var item in user)
                            {
                                var username = item.UserName;
                                var uid = item.Emp_ID;
                                var Password = Cryptography.Encrypt(password);
                                var itemcancel = item.Item_Cancel;
                                var invcancel = item.Invoice_Cancel;
                                if (Password == itemcancel)
                                {
                                    //var result = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno && x.Sno == Sno).FirstOrDefault();
                                    var result = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno && x.Sno == Sno).FirstOrDefault();
                                    if (result != null)
                                    {
                                        POS_TempDayTranDel listitem = new POS_TempDayTranDel();
                                        var qty = decimal.Parse(result.Ds_Qty.ToString());
                                        // listitem.Ds_Qty = double.Parse(qty.ToString());
                                        listitem.Ds_Qty = result.Ds_Qty;
                                        listitem.Ds_PName = result.Ds_PName;
                                        listitem.Ds_ProdID = result.Ds_ProdID;
                                        listitem.Ds_BarCode = result.Ds_BarCode;
                                        String rate = result.Ds_Rate.ToString();
                                        double temp1 = Convert.ToDouble(rate);
                                        rate = temp1.ToString("#0.000");
                                        listitem.Ds_Rate = decimal.Parse(rate.ToString());
                                        decimal p = decimal.Parse(rate.ToString()) * qty;
                                        string total = p.ToString();
                                        double temp2 = Convert.ToDouble(total);
                                        total = temp2.ToString("#0.000");
                                        listitem.Ds_Total = decimal.Parse(total);
                                        listitem.Ds_CustCode = 0;
                                        listitem.Ds_InvoiceNo = result.Ds_InvoiceNo;
                                        listitem.Ds_PosNo = short.Parse(result.Ds_PosNo.ToString());
                                        listitem.Ds_Cashier = result.Ds_Cashier;
                                        listitem.Transfer_State = 0;
                                        listitem.group_code = result.group_code;
                                        listitem.Ds_Zno = result.Ds_Zno;
                                        listitem.Ds_Zflag = 0;
                                        listitem.tran_tr = 0;
                                        listitem.Store_No = storecode.Trim();
                                        listitem.UOM_ID = result.UOM_ID;
                                        listitem.Packing = result.Packing;
                                        listitem.SUPP_CODE = result.SUPP_CODE;
                                        listitem.SUPP_NAME = result.SUPP_NAME;
                                        listitem.Product_CostPrice = decimal.Parse(result.Product_CostPrice.ToString());
                                        listitem.Ds_PnameEng = result.Ds_PnameEng;
                                        listitem.Sno = result.Sno;
                                        listitem.AdmUser = username;
                                        listitem.Emp_ID = int.Parse(uid);
                                        listitem.CTYPE = "Item Cancel";
                                        listitem.Ds_Date = date;
                                        listitem.Ds_Time = time;
                                        listitem.Ds_DateNo = int.Parse(dateno);
                                        // listitemUploads.Add(listitem);
                                        _unitOfWork.GetRepositoryInstance<POS_TempDayTranDel>().Insert(listitem);
                                        // _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Delete(x=>x. ==result.Sno);
                                        var query = "delete  FROM     POS_TempDayTran WHERE STORE_NO='" + storecode.Trim() + "' AND Ds_PosNo='" + posno + "' AND SNo='" + Sno + "'";
                                        db.Database.ExecuteSqlCommand(query);
                                        db.SaveChanges();
                                        var result2 = db.Database.SqlQuery<POS_TempDayTran>("SELECT * FROM POS_TempDayTran WHERE STORE_NO='" + storecode.Trim() + "' AND Ds_PosNo='" + posno + "'").OrderBy(x => x.Sno).ToList();
                                        int j = 1;
                                        for (int k = 0; k < result2.Count; k++)
                                        {
                                            var row = result2[k].Sno;
                                            var query1 = "UPDATE POS_TempDayTran SET SNo='" + j + "' WHERE STORE_NO='" + storecode.Trim() + "' AND Ds_PosNo='" + posno + "' AND SNo='" + row + "'";
                                            db.Database.ExecuteSqlCommand(query1);
                                            db.SaveChanges();
                                            j++;
                                        }
                                        status = true;
                                        ViewBag.Message = "Item Cancel";
                                    }
                                }
                            }
                            if (status == true)
                            {
                                ViewBag.Message = "Item Cancel";
                            }
                            else
                            {
                                ViewBag.Message = "Wrong Password";
                            }
                        }
                        else
                        {
                            ViewBag.Message = "Record Not found";
                        }
                    }
                    //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                    ViewData["OrderList"] = All_list.AsEnumerable();
                    transaction.Commit();
                    return PartialView("_OrderListPartial", All_list);
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch { }
                    Response.StatusCode = 400; Response.TrySkipIisCustomErrors = true;
                    return Json(new { success = false, message = ex.GetBaseException().Message });
                }
            }
        }
        // POST: Dashboard/ PriceChecker
        [HttpGet]
        public JsonResult CheckitemPrice(string storecode, string itembarcode)
        {
            string language = string.Empty;
            if (Session["UserName"] == null) { RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.Message = lang;
            var result = _unitOfWork.GetRepositoryInstance<POS_ITEM>().GetListParameter(x => x.Store_No == storecode.Trim() && x.BarCode == itembarcode).FirstOrDefault();
            return Json(result, JsonRequestBehavior.AllowGet);
        }
        [HttpPost]
        public ActionResult OpenCashDrawer(string storecode, int posno, string Username, int shift, string Userid)
        {

            // Read   item cancel, invoice cancel permision Status, for checking
            var result1 = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetListParameter(i => i.store_code == storecode && i.PosNo == posno).FirstOrDefault();
            var opencash = result1.Opencash;
            if (opencash == "N")
            {
                ViewBag.Message = "Permission Denied";
            }
            else
            {

                var time = DateTime.Now.ToString("HH:mm:ss");
                var date = DateTime.Now.ToString("yyyy-MM-dd");
                var dateno = DateTime.Now.ToString("yyyyMMdd");
                POS_CashdrawerDetails cashdrawerDetails = new POS_CashdrawerDetails();
                cashdrawerDetails.EmpID = Userid;
                cashdrawerDetails.EmpName = Username;
                cashdrawerDetails.POS_No = posno.ToString();
                cashdrawerDetails.Store_No = storecode.Trim();
                cashdrawerDetails.Visited_Date = date;
                cashdrawerDetails.Visited_DateNo = dateno;
                cashdrawerDetails.Visited_Time = time;
                cashdrawerDetails.RecNo = shift;
                cashdrawerDetails.Trans = 0;
                _unitOfWork.GetRepositoryInstance<POS_CashdrawerDetails>().Insert(cashdrawerDetails);

                PrintDocument pd = new PrintDocument();
                //Add PrintPage event handler  
                pd.PrintPage += new PrintPageEventHandler(printDocument_PrintPage);
                //Print the document  
                pd.Print();
                //PrintRdlc();
            }
            return View();
        }
        private void printDocument_PrintPage(object sender, PrintPageEventArgs e)
        {
            e.Graphics.DrawString("  Open  Cash  Drawer ", new Font("Arial Black", 10), Brushes.Blue, 40, 10);
        }

        [HttpPost]
        public ActionResult Payment(MyViewModel formdata)
        {
            if (Session["UserName"] == null) { return new HttpStatusCodeResult(401, "Session expired."); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;
            var time = DateTime.Now.ToString("HH:mm:ss");
            var date = DateTime.Now.ToString("yyyy-MM-dd");
            var dateno = DateTime.Now.ToString("yyyyMMdd");

            if (formdata == null || string.IsNullOrWhiteSpace(formdata.Store_No) || formdata.Ds_PosNo <= 0)
                return new HttpStatusCodeResult(400, "Invalid store/POS.");
            formdata.Store_No = formdata.Store_No.Trim();
            string sessionStore = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
            short sessionPos;
            if (!short.TryParse(Convert.ToString(Session["Posno"]), out sessionPos) || formdata.Store_No != sessionStore || formdata.Ds_PosNo != sessionPos)
                return new HttpStatusCodeResult(400, "Payment store/POS must match the logged-in terminal.");
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    db.Database.ExecuteSqlCommand("EXEC dbo.usp_InventoryBegin;");
                    if (!db.POS_Stores_definition.Any(x => x.Store_Code == formdata.Store_No))
                        throw new InvalidOperationException("Invalid store.");
                    if (db.POS_DayMast.Any(x => x.Store_No == formdata.Store_No && x.Ds_PosNo == formdata.Ds_PosNo && x.Ds_InvoiceNo == formdata.Ds_InvoiceNo))
                        throw new InvalidOperationException("Invoice already posted. Refresh before retrying.");

                    POS_ShareHolder custdetails = null;

                    if (formdata.Ds_CustCode != null)
                    {
                        custdetails = db.POS_ShareHolder.Where(x =>
                                 x.Custno == formdata.Ds_CustCode ||
                        x.MobileNo == formdata.Ds_CustCode.ToString())
                    .FirstOrDefault();

                        if (custdetails == null)
                        {
                            formdata.MobileNo = formdata.Ds_CustCode.ToString();

                            var max = db.POS_ShareHolder.Max(x => (int?)x.Custno) ?? 0;
                            formdata.Ds_CustCode = max + 1;
                        }
                        else
                        {
                            formdata.MobileNo = custdetails.MobileNo;
                            formdata.Ds_CustCode = custdetails.Custno;
                        }
                    }


                    var result = db.POS_TempDayTran.Where(x => x.Store_No == formdata.Store_No.Trim() && x.Ds_PosNo == formdata.Ds_PosNo).ToList();
                    if (result.Count == 0) throw new InvalidOperationException("No pending items to post.");
                    if (result.Any(x => (x.Ds_ProdID ?? "").Trim() != "0" && (string.IsNullOrWhiteSpace(x.Ds_BarCode) || !x.UOM_ID.HasValue || x.UOM_ID <= 0 || !x.Ds_Qty.HasValue || x.Ds_Qty == 0)))
                        throw new InvalidOperationException("Every stock line requires barcode, UOM and non-zero quantity.");
                    if (result.Count > 0)
                    {
                        //Save in daytran table

                        var fixInvoiceQuery = @"UPDATE POS_TempDayTran SET Ds_InvoiceNo = @NewInvoice   WHERE Store_No = @StoreNo    AND Ds_PosNo = @PosNo";
                        db.Database.ExecuteSqlCommand(
                            fixInvoiceQuery,
                            new SqlParameter("@NewInvoice", formdata.Ds_InvoiceNo),
                            new SqlParameter("@StoreNo", formdata.Store_No.Trim()),
                            new SqlParameter("@PosNo", formdata.Ds_PosNo)
                        );
                        db.SaveChanges();

                        //Save in daytran table
                        var query = "INSERT INTO POS_DayTran (Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty, Ds_Total, Ds_Cashier, Ds_BarCode, Ds_ProdID, Transfer_State, sup_no, group_code, Ds_PName, ProfitPer, Ds_CustCode, Ds_Zno, Ds_Zflag, tran_tr, Ds_Cost, IUC_ID, Store_No, UOM_ID, Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice, Ds_PnameEng, Ds_Date, Ds_Time, Ds_DateNo, Ds_RetFlag) SELECT  Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Rate, Ds_Qty, Ds_Total, Ds_Cashier, Ds_BarCode, Ds_ProdID, Transfer_State, sup_no, group_code, Ds_PName, ProfitPer, Ds_CustCode, Ds_Zno, Ds_Zflag, tran_tr, Ds_Cost, IUC_ID, Store_No,  UOM_ID, Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice, Ds_PnameEng ,'" + date + "','" + time + "','" + dateno + "','0' FROM     POS_TempDayTran WHERE STORE_NO='" + formdata.Store_No.Trim() + "' AND Ds_PosNo='" + formdata.Ds_PosNo + "' ";
                        db.Database.ExecuteSqlCommand(query);
                        db.SaveChanges();

                        //Save stock
                        //if (result.Any(x => x.Ds_Rate < 0))
                        //{
                        //    var qryStk = "INSERT INTO POS_Stock (Doctype, ItemCode, InvoiceNo, Tran_Date, uomid, SalesReturn, StockQty) SELECT 'Sale Return', Ds_BarCode, Ds_InvoiceNo, '" + date + "', UOM_ID, Ds_Qty, Ds_Qty FROM POS_TempDayTran WHERE STORE_NO='" + formdata.Store_No.Trim() + "' AND Ds_PosNo='" + formdata.Ds_PosNo + "'";
                        //    db.Database.ExecuteSqlCommand(qryStk);
                        //    db.SaveChanges();
                        //}
                        //else
                        //{
                        //    var qryStk = "INSERT INTO POS_Stock (Doctype, ItemCode, InvoiceNo, Tran_Date, uomid, Sales, StockQty) SELECT 'Sale', Ds_BarCode, Ds_InvoiceNo, '" + date + "', UOM_ID, Ds_Qty, -Ds_Qty FROM POS_TempDayTran WHERE STORE_NO='" + formdata.Store_No.Trim() + "' AND Ds_PosNo='" + formdata.Ds_PosNo + "'";
                        //    db.Database.ExecuteSqlCommand(qryStk);
                        //    db.SaveChanges();
                        //}

                        // Preserve each line's selected-UOM quantity and classify returns per line.
                        db.Database.ExecuteSqlCommand(@"
INSERT dbo.POS_Stock(Doctype,ItemCode,InvoiceNo,Tran_Date,uomid,Sales,SalesReturn,StockQty,Store_Code,Store_Name)
SELECT CASE WHEN ISNULL(T.Ds_Rate,0)<0 THEN N'Sale Return' ELSE N'Sale' END,
T.Ds_BarCode,T.Ds_InvoiceNo,@Date,T.UOM_ID,
CASE WHEN ISNULL(T.Ds_Rate,0)>=0 THEN ABS(ISNULL(T.Ds_Qty,0)) ELSE 0 END,
CASE WHEN ISNULL(T.Ds_Rate,0)<0 THEN ABS(ISNULL(T.Ds_Qty,0)) ELSE 0 END,
CASE WHEN ISNULL(T.Ds_Rate,0)<0 THEN ABS(ISNULL(T.Ds_Qty,0)) ELSE -ABS(ISNULL(T.Ds_Qty,0)) END,
@Store,D.Store_Name
FROM dbo.POS_TempDayTran T JOIN dbo.POS_Stores_definition D ON D.Store_Code=@Store
WHERE T.Store_No=@Store AND T.Ds_PosNo=@Pos AND ISNULL(T.Ds_ProdID,N'')<>N'0';",
new SqlParameter("@Date", date), new SqlParameter("@Store", formdata.Store_No), new SqlParameter("@Pos", formdata.Ds_PosNo));

                        //Save in daymast table
                        var totalcost = result.Sum(x => x.Ds_Cost);
                        POS_DayMast listitem = new POS_DayMast();
                        listitem.Ds_InvoiceNo = formdata.Ds_InvoiceNo;
                        listitem.Ds_PosNo = formdata.Ds_PosNo;
                        listitem.Ds_Cashier = formdata.Ds_Cashier;
                        listitem.Ds_Date = date;
                        listitem.Ds_DateNo = int.Parse(dateno);
                        listitem.Ds_Time = time;
                        listitem.Ds_Amount = formdata.Ds_Total;
                        listitem.Ds_Amount1 = formdata.Ds_Cash;
                        listitem.Ds_Amount2 = 0;  //*
                        listitem.Ds_Cashier = formdata.Ds_Cashier;
                        if (formdata.Ds_CustCode == null) { formdata.Ds_CustCode = 0; }
                ;
                        if (formdata.Ds_Cash > 0)
                        {
                            listitem.Ds_PayMode = "CASH";
                        }
                        listitem.Ds_PayMode2 = formdata.Ds_PayMode2;
                        listitem.Ds_PayAmt = formdata.Ds_Total;
                        listitem.Ds_Change = formdata.Ds_Change;
                        listitem.Ds_Shift = formdata.Ds_Shift;
                        listitem.Ds_ZNo = formdata.Ds_Shift;
                        listitem.Ds_Cash = formdata.Ds_Cash;
                        listitem.Ds_Knet = formdata.Ds_Knet;
                        listitem.Ds_Visa = formdata.Ds_Visa;
                        listitem.Ds_Master = formdata.Ds_Master;
                        listitem.Ds_AmEx = formdata.Ds_AmEx;
                        listitem.Ds_Coupon = formdata.Ds_Coupon;
                        listitem.Ds_RetAmt = formdata.Ds_RetAmt;
                        listitem.Pre_InvoiceNo = formdata.Pre_InvoiceNo;
                        listitem.Ds_Barcode = dateno + formdata.Ds_InvoiceNo;
                        listitem.Ds_ZFlag = 0;
                        listitem.Store_No = formdata.Store_No.Trim();
                        if (formdata.Ds_CustCode == null) { formdata.Ds_CustCode = 0; }
                        listitem.Ds_CustCode = formdata.Ds_CustCode;
                        listitem.Ds_CustName = formdata.Ds_CustName;
                        if (formdata.Ds_CustBalance == null) { formdata.Ds_CustBalance = 0; }
                        listitem.Ds_CustBalance = formdata.Ds_CustBalance;
                        listitem.Pre_PosNo = formdata.Pre_PosNo;
                        listitem.Pre_InvoiceNo = formdata.Pre_InvoiceNo;
                        listitem.Ds_CostAmount = totalcost;
                        listitem.Transfer_State = "0";
                        listitem.Ds_Cancel = 0;
                        listitem.Navart = 0;
                        //_unitOfWork.GetRepositoryInstance<POS_DayMast>().Insert(listitem);
                        db.POS_DayMast.Add(listitem);
                        db.SaveChanges();
                        //update last invoice
                        var query1 = "UPDATE POS_AppSetup SET LastInv = '" + formdata.Ds_InvoiceNo + "' WHERE Store_Code='" + formdata.Store_No.Trim() + "' AND PosNo='" + formdata.Ds_PosNo + "' ";
                        db.Database.ExecuteSqlCommand(query1);
                        db.SaveChanges();
                        query1 = "delete  FROM POS_TempDayTran WHERE STORE_NO='" + formdata.Store_No.Trim() + "' AND Ds_PosNo='" + formdata.Ds_PosNo + "' ";
                        db.Database.ExecuteSqlCommand(query1);

                        db.SaveChanges();
                        //update shareholder
                        if (formdata.Ds_CustCode != 0 && formdata.Ds_CustCode != null)
                        {
                            if (custdetails == null)
                            {

                                decimal Shareamt = (Convert.ToDecimal(formdata.Ds_CustBalance) + Convert.ToDecimal(formdata.Ds_Total));

                                query = @"
INSERT INTO POS_ShareHolder (Custno, Purchaseamt, CustomerName, MobileNo)
VALUES (@CustNo, @Amt, @CustomerName, @MobileNo)";

                                db.Database.ExecuteSqlCommand(
                                    query,
                                    new SqlParameter("@CustNo", formdata.Ds_CustCode),
                                    new SqlParameter("@Amt", Shareamt),
                                    new SqlParameter("@CustomerName", formdata.Ds_CustName ?? (object)DBNull.Value),
                                    new SqlParameter("@MobileNo", formdata.MobileNo ?? (object)DBNull.Value)
                                );

                                db.SaveChanges();
                            }
                            else
                            {
                                decimal Shareamt = (Convert.ToDecimal(formdata.Ds_CustBalance) + Convert.ToDecimal(formdata.Ds_Total));
                                query1 = "UPDATE  POS_ShareHolder SET Purchaseamt ='" + Shareamt + "' WHERE ( Custno = '" + formdata.Ds_CustCode + "')  ";
                                db.Database.ExecuteSqlCommand(query1);
                                db.SaveChanges();
                            }
                        }
                        //    PrintInvoice(formdata.Store_No.Trim(), formdata.Ds_PosNo.ToString(), formdata.Ds_InvoiceNo.ToString());
                        //}
                        //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == formdata.Store_No.Trim() && x.Ds_PosNo == formdata.Ds_PosNo).ToList().OrderBy(x => x.Sno);

                    }
                    db.SaveChanges();
                    db.Database.ExecuteSqlCommand(@"
DECLARE @Enforce bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.POS_AppSetup
WHERE store_code=@Store AND PosNo=@Pos AND UPPER(LTRIM(RTRIM(ISNULL(Stock,N''))))=N'Y') THEN 1 ELSE 0 END;
EXEC dbo.usp_InventoryAssertChanged @Enforce=@Enforce;",
new SqlParameter("@Store", formdata.Store_No), new SqlParameter("@Pos", formdata.Ds_PosNo));
                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch { /* Preserve the original SQL error. */ }
                    Response.StatusCode = 400;
                    Response.TrySkipIisCustomErrors = true;
                    return Json(new { success = false, message = ex.GetBaseException().Message });
                }
            }
            // Posting is complete. A printer/PDF error must not repeat the invoice.
            try { PrintInvoice(formdata.Store_No, formdata.Ds_PosNo.ToString(), formdata.Ds_InvoiceNo.ToString()); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError(ex.ToString()); Response.AddHeader("X-Print-Warning", "Invoice saved; use Reprint Invoice."); }
            var All_list = db.POS_TempDayTran.Where(x => x.Store_No == formdata.Store_No.Trim() && x.Ds_PosNo == formdata.Ds_PosNo).ToList().OrderBy(x => x.Sno);
            ViewData["OrderList"] = All_list.AsEnumerable();
            var message = "Success";

            return PartialView("_OrderListPartial", All_list);
            // return Json(message, JsonRequestBehavior.AllowGet);
        }
        protected void PrintInvoice(string storeno, string posno, string invno)
        {
            // print Invoice here 
            var QryInvoice = @"SELECT DM.Ds_InvoiceNo, DM.Ds_Date, DM.Ds_DateNo, DM.Ds_Time, DM.Ds_CustCode, DM.Ds_Amount, DM.Ds_Cashier, DM.Ds_PayMode, DM.Ds_PayAmt,DM.Ds_Change, DM.Ds_CustBalance, DM.Ds_Shift, DM.Ds_Cancel, DM.Ds_ZFlag, DM.Ds_ZNo, DM.Transfer_State, DM.Store_No, DM.Ds_Cash, DM.Ds_Knet, DM.Ds_Link, DM.Ds_Visa,dm.Ds_Master,DM.Ds_AmEx,dm.Ds_Coupon,dm.Ds_RetAmt,   DM.Ds_CostAmount, AP.CompanyName, AP.CompanyNameArb, AP.BranchNameArb, AP.AddressArb1, DT.Ds_Rate, DT.Ds_Qty, DT.Ds_BarCode, DT.Ds_ProdID, DT.Ds_Pname, DT.SUPP_CODE, DT.Group_code ,DT.Ds_Total, DT.ItemDiscountMode, DT.ItemDiscountValue, DT.ItemDiscountAmount, AP.Image1, AP.Image2, AP.Whatsapp_no, AP.Phone, AP.Email,ASTUP.InvMes1,ASTUP.InvMes2, DM.DiscAmt FROM POS_DayMast  DM INNER JOIN POS_DayTran DT ON DM.Ds_PosNo = DT.Ds_PosNo AND DM.Ds_InvoiceNo = DT.Ds_InvoiceNo AND DM.Store_No = DT.Store_No INNER JOIN POS_AppCompany AP ON DM.Store_No = AP.Store_Code AND DM.Ds_PosNo = Ap.PosNo INNER JOIN POS_AppSetup ASTUP ON DM.Store_No = ASTUP.store_code and   DM.Ds_PosNo = ASTUP.PosNo  WHERE DM.STORE_NO='" + storeno.Trim() + "' AND DM.Ds_PosNo='" + posno + "' and DM.Ds_InvoiceNo='" + invno.Trim() + "'";
            // Initialize ReportViewer                 


            ReportViewer reportViewer = new ReportViewer();
            reportViewer.ProcessingMode = ProcessingMode.Local;
            string path = Server.MapPath(@"~\TempFiles");
            // If directory does not exist, create it.
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);

            //if (Session["lang"].ToString() == "arb") { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\Invoice2arb.rdlc"); }
            //else { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\Invoice2arb.rdlc"); }
            if (Session["lang"].ToString() == "arb") { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\InvoiceFashionReceipt80mm.rdlc"); }
            else { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\InvoiceFashionReceipt80mm.rdlc"); }
            var rst = db.Database.SqlQuery<PrintInvoice>(QryInvoice).ToList();
            if (rst.Count == 0)
            {
               // return Json("DataNotFound", JsonRequestBehavior.AllowGet);
            }
            POS.Models.PrintInvoice.PrepareDiscountPrint(rst);
            ReportDataSource reportDataSource = new ReportDataSource();
            reportDataSource.Name = "DataSet1";
            reportDataSource.Value = rst;
            reportViewer.LocalReport.DataSources.Add(reportDataSource);

            // Example: Creating a report parameter and setting its value
            ReportParameter reportParameter = new ReportParameter("ReportParameter1", "Print");
            // Add the parameters to the report
            reportViewer.LocalReport.SetParameters(new ReportParameter[] { reportParameter });

            //Byte
            Warning[] warnings;
            string[] streamids;
            string mimeType, encoding, filenameExtension;
            byte[] bytes = reportViewer.LocalReport.Render("Pdf", null, out mimeType, out encoding, out filenameExtension, out streamids, out warnings);
            //File
            string FileName = "Invoice.pdf";
            string FilePath = HttpContext.Server.MapPath(@"~\TempFiles\") + FileName;
            //create and set PdfReader
            PdfReader reader = new PdfReader(bytes);
            FileStream output = new FileStream(FilePath, FileMode.Create);
            string Agent = HttpContext.Request.Headers["User-Agent"].ToString();
            //create and set PdfStamper
            PdfStamper pdfStamper = new PdfStamper(reader, output, '0', true);

            if (Agent.Contains("Firefox"))
                pdfStamper.JavaScript = "var res = app.loaded('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);');";
            else
                pdfStamper.JavaScript = "var res = app.setTimeOut('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);', 200);";

            pdfStamper.FormFlattening = false;
            pdfStamper.Close();
            reader.Close();
        }
        // POST: Dashboard/XReading
        [HttpPost]
        public ActionResult XReading(string storecode, short posno, string password, int Sno, string Username, int shift, string Userid)
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;

            var time = DateTime.Now.ToString("HH:mm:ss");
            var date = DateTime.Now.ToString("yyyy-MM-dd");
            var dateno = DateTime.Now.ToString("yyyyMMdd"); //year + month + day;
            var pwdvalue = Cryptography.Encrypt(password.Trim());
            var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(x => x.ZPass == pwdvalue || x.XPass == pwdvalue).FirstOrDefault();
            if (user != null)
            {
                var Admin_user = user.UserName;
                var uid = user.Emp_ID;
                var Passwordx = Cryptography.Decrypt(user.XPass);
                if (Passwordx == password)
                {
                    var RecExists = _unitOfWork.GetRepositoryInstance<POS_DayMast>().GetListParameter(x => x.Ds_Shift == shift && x.Ds_PosNo == posno && x.Store_No == storecode.Trim() && x.Ds_ZFlag == 0).Any();

                    if (RecExists)
                    {
                        int maxinv = 0;
                        int? max = _unitOfWork.GetRepositoryInstance<POS_XReading>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Max(u => (int?)u.Ds_RecNo);
                        if (max != null) { maxinv = (int.Parse(max.ToString()) + 1); } else { maxinv = 1; }
                        //SalesX Saving here
                        var query = "INSERT INTO POS_SalesX  (Ds_RecNo, Ds_PosNo, Ds_Date, Ds_DateNo, Ds_Time, Ds_Amount, Ds_Knet, Ds_Visa, Ds_Master, Ds_Am, Ds_Coupon, Ds_Ret, Ds_UserName, Ds_Count, Ds_AdminName,Store_No, Ds_CostAmount) SELECT '" + maxinv + "', '" + posno + "','" + date + "' ,'" + dateno + "','" + time + "',  SUM(Ds_Cash - Ds_Change) AS amt2, SUM(Ds_Knet) AS knet, SUM(Ds_Visa) AS visa, SUM(Ds_Master) AS master, SUM(Ds_AmEx) AS amex, SUM(Ds_Coupon) AS Coupon, SUM(Ds_RetAmt) AS Retamt,Ds_Cashier,count(Ds_InvoiceNo) as countinv,'" + Admin_user + "',Store_No , SUM(Ds_CostAmount) AS Ds_CostAmount FROM   POS_DayMast WHERE      Store_No='" + storecode.Trim() + "' and   (Ds_PosNo = '" + posno + "') AND (Ds_ZFlag = 0) group by Ds_Shift,Ds_Cashier ,Ds_PosNo,Store_No";
                        db.Database.ExecuteSqlCommand(query);
                        db.SaveChanges();

                        // xreading Saving here
                        string qry = @"SELECT COUNT(Ds_InvoiceNo) AS countinv, MIN(Ds_InvoiceNo) AS invfrom, MAX(Ds_InvoiceNo) AS invTo, SUM(ISNULL(Ds_Link,0)) AS LinkAmount, SUM(Ds_Amount) AS amt, SUM(Ds_Amount1) AS amt1, SUM(Ds_Cash - Ds_Change) AS amt2, SUM(Ds_Cash) AS cash, SUM(Ds_Knet) AS knet, SUM(Ds_Visa) AS visa, SUM(Ds_Master) AS master, SUM(Ds_AmEx) AS amex, SUM(Ds_Coupon) AS Coupon, SUM(Ds_RetAmt) AS Retamt, SUM(Ds_CostAmount) AS Ds_CostAmount FROM     POS_DayMast WHERE   Store_No='" + storecode.Trim() + "' and   (Ds_PosNo = '" + posno + "') AND (Ds_ZFlag = 0)";
                        var result = db.Database.SqlQuery<XReadingViewModel>(qry).FirstOrDefault();
                        // TotalAmount = Totalamt + Totalknet + Totalvisa + Totalmaster + Totalamex + Totalcoupon;
                        var TotalAmount = result.amt2 + result.knet + result.visa + result.master + result.amex + result.Coupon + (result.LinkAmount ?? 0m);

                        var query1 = "INSERT  INTO  POS_XReading(Ds_RecNo, Ds_PosNo, Ds_Date, Ds_DateNo, Ds_Time, Ds_Amount, Ds_InvFrom, Ds_InvTo, Ds_UserName, Ds_AmtKnet, Ds_AmtVisa, Ds_AmtMaster, Ds_AmtAm, Ds_Coupon, trass, Ds_Ret,Total_ZAmount ,Ds_AdminName, Store_No , Ds_CostAmount) VALUES( '" + maxinv + "', '" + posno + "','" + date + "' ,'" + dateno + "','" + time + "','" + result.amt2 + "','" + result.invfrom + "','" + result.invTo + "','" + Username + "','" + result.knet + "','" + result.visa + "','" + result.master + "','" + result.amex + "','" + result.Coupon + "','0','" + result.Retamt + "','" + TotalAmount + "','" + Admin_user + "','" + storecode.Trim() + "','" + result.Ds_CostAmount + "')";
                        db.Database.ExecuteSqlCommand(query1);
                        db.SaveChanges();
                        ViewBag.Message = "Success";
                        // call here for printing Xreading  Rdlc
                        XReading_Print(shift, storecode, posno);
                    }
                    else
                    {
                        ViewBag.Message = "No Invoice(s) found In this Shift";
                    }
                }
                else
                {
                    ViewBag.Message = "Wrong Password";

                }
            }
            else { ViewBag.Message = "Wrong Password"; }
            //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
            var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);

            ViewData["OrderList"] = All_list.AsEnumerable();
            return PartialView("_OrderListPartial", All_list);
        }
        public void XReading_Print(int Ds_Shift, string Store_No, short Ds_PosNo)
        {

            var sqlzreading = @" SELECT XR.Ds_RecNo, XR.Ds_PosNo, XR.Ds_Date, XR.Ds_Time, XR.Ds_Amount, XR.Ds_InvFrom, XR.Ds_InvTo, XR.Ds_AdminName, XR.Ds_AmtKnet, XR.Ds_AmtVisa, XR.Ds_AmtMaster, XR.Ds_AmtAm, XR.Total_ZAmount, (SELECT ISNULL(SUM(Total_ZAmount),0) FROM POS_XReading XR WHERE Ds_RecNo < '" + Ds_Shift + "' AND XR.Store_No='" + Store_No.Trim() + "' AND XR.Ds_PosNo='" + Ds_PosNo + "') AS PreTotal, XR.Store_No, SalesX.Ds_Amount AS SalesAmount, SalesX.Ds_Knet, SalesX.Ds_Visa,SalesX.Ds_Master,SalesX.Ds_Am,SalesX.Ds_Coupon As SalesCoupon ,SalesX.Ds_Ret as SalesRet, SalesX.Ds_UserName, SalesX.Ds_Count, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2 FROM POS_XReading XR INNER JOIN POS_SalesX SalesX ON XR.Ds_RecNo=SalesX.Ds_RecNo AND XR.Store_No=SalesX.Store_No AND XR.Ds_PosNo=SalesX.Ds_PosNo INNER JOIN POS_AppCompany ON XR.Store_No=POS_AppCompany.Store_Code AND XR.Ds_PosNo=POS_AppCompany.PosNo WHERE XR.Ds_RecNo=(SELECT MAX(Ds_RecNo) FROM POS_XReading XR WHERE XR.Store_No='" + Store_No.Trim() + "' AND XR.Ds_PosNo='" + Ds_PosNo + "');";

            ReportViewer reportViewer = new ReportViewer();
            reportViewer.ProcessingMode = ProcessingMode.Local;
            string path = Server.MapPath(@"~\TempFiles");
            // If directory does not exist, create it.
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            var result2 = db.Database.SqlQuery<ReprintZReadingViewModel>(sqlzreading).ToList();
            if (Session["lang"].ToString() == "arb") { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\XReport.rdlc"); }
            else { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\XReport.rdlc"); }
            ReportDataSource reportDataSource = new ReportDataSource();
            reportDataSource.Name = "DataSet1";
            reportDataSource.Value = db.Database.SqlQuery<ReprintZReadingViewModel>(sqlzreading).ToList();
            reportViewer.LocalReport.DataSources.Add(reportDataSource);

            //Byte
            Warning[] warnings;
            string[] streamids;
            string mimeType, encoding, filenameExtension;
            byte[] bytes = reportViewer.LocalReport.Render("Pdf", null, out mimeType, out encoding, out filenameExtension, out streamids, out warnings);
            //File
            string FileName = "XReading.pdf";
            string FilePath = HttpContext.Server.MapPath(@"~\TempFiles\") + FileName;
            //create and set PdfReader
            PdfReader reader = new PdfReader(bytes);
            FileStream output = new FileStream(FilePath, FileMode.Create);
            string Agent = HttpContext.Request.Headers["User-Agent"].ToString();
            //create and set PdfStamper
            PdfStamper pdfStamper = new PdfStamper(reader, output, '0', true);
            if (Agent.Contains("Firefox"))
                pdfStamper.JavaScript = "var res = app.loaded('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);');";
            else
                pdfStamper.JavaScript = "var res = app.setTimeOut('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);', 200);";

            pdfStamper.FormFlattening = false;
            pdfStamper.Close();
            reader.Close();
            //ViewBag.Message = "Success";
            //return file path
            //string FilePathReturn = @"TempFiles/" + FileName;                    
            //return Content(FilePathReturn);
            //string FilePathReturn = Url.Content("~/TempFiles/" + FileName);
            // return Content(FilePathReturn);
            // call here for printing Xreading  Rdlc
            // return Json("Success", JsonRequestBehavior.AllowGet);
        }

        // POST: Dashboard/ZReading
        [HttpPost]
        public ActionResult ZReading(string storecode, short posno, string password, int Sno, string Username, int shift, string Userid)
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;
            var time = DateTime.Now.ToString("HH:mm:ss");
            var date = DateTime.Now.ToString("yyyy-MM-dd");
            var dateno = DateTime.Now.ToString("yyyyMMdd"); //year + month + day;
            var pwdvalue = Cryptography.Encrypt(password);
            var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(x => x.ZPass == pwdvalue || x.XPass == pwdvalue).FirstOrDefault();
            if (user != null)
            {
                var Admin_user = user.UserName;
                var uid = user.Emp_ID;
                var PasswordZ = Cryptography.Decrypt(user.ZPass);
                if (PasswordZ == password)
                {
                    string qry = @"SELECT COUNT(Ds_InvoiceNo) AS countinv FROM  POS_DayMast WHERE   Store_No='" + storecode.Trim() + "' and   (Ds_PosNo = '" + posno + "') AND (Ds_ZFlag = 0)";
                    var result = db.Database.SqlQuery<XReadingViewModel>(qry).FirstOrDefault();

                    if (result.countinv > 0)
                    {
                        //SalesManSales Saving here
                        var query = "  INSERT INTO POS_SalesManSales(Ds_RecNo, Ds_PosNo, Ds_Date, Ds_DateNo, Ds_Time, Ds_Amount, Ds_Knet, Ds_Visa, Ds_Master, Ds_Am, Ds_Coupon, Ds_Ret, Ds_UserName, Ds_CountTINV, Ds_CountSH, Ds_CountNonSH, Ds_AdminName, Store_No, Ds_CostAmount) SELECT '" + shift + "', '" + posno + "','" + date + "' ,'" + dateno + "','" + time + "',  SUM(Ds_Cash - Ds_Change) AS amt2, SUM(Ds_Knet) AS knet, SUM(Ds_Visa) AS visa, SUM(Ds_Master) AS master, SUM(Ds_AmEx) AS amex, SUM(Ds_Coupon) AS Coupon, SUM(Ds_RetAmt) AS Retamt,Ds_Cashier,count(Ds_InvoiceNo) as countinv,count(Ds_InvoiceNo) as countinv,count(Ds_InvoiceNo) as countinv,'" + Admin_user + "',Store_No , SUM(Ds_CostAmount) AS Ds_CostAmount FROM   POS_DayMast WHERE      Store_No='" + storecode.Trim() + "' and   (Ds_PosNo = '" + posno + "') AND (Ds_ZFlag = 0) group by Ds_Shift,Ds_Cashier ,Ds_PosNo,Store_No";
                        db.Database.ExecuteSqlCommand(query);
                        db.SaveChanges();

                    }
                    else
                    {
                        ViewBag.Message = "Allready Z Reading Taken"; var All_list1 = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
                        ViewData["OrderList"] = All_list1.AsEnumerable();
                        return PartialView("_OrderListPartial", All_list1);
                    }
                    var query2 = "INSERT  INTO   POS_CountInvCancel( Inv, Cashier, Admuser,RecNo,Inv_Amt,Store_No,Ds_PosNo)SELECT DISTINCT Ds_InvoiceNo, Ds_Cashier, AdmUser, Ds_Zno, SUM(Ds_Total) ,Store_No,Ds_PosNo FROM     POS_TempDayTranDel WHERE(Ds_Zno = (SELECT MAX(Ds_Zno) FROM      POS_TempDayTranDel  where(CTYPE = 'Invoice Cancel') and Store_No = '" + storecode.Trim() + "' And  Ds_PosNo = '" + posno + "')) AND(CTYPE = 'Invoice Cancel') and Store_No = '" + storecode.Trim() + "' And Ds_PosNo = '" + posno + "'  GROUP BY Ds_InvoiceNo, Ds_Cashier, AdmUser, Ds_Zno,Store_No,Ds_PosNo";
                    db.Database.ExecuteSqlCommand(query2);
                    db.SaveChanges();
                    var qry1 = "SELECT SUM(Inv_Amt) as amt , Cashier   FROM     POS_CountInvCancel where (Recno = (SELECT MAX(Recno) FROM      POS_CountInvCancel where Store_No='" + storecode.Trim() + "' And  Ds_PosNo='" + posno + "')) GROUP BY Cashier ,Store_No,Ds_PosNo";
                    var result2 = db.Database.SqlQuery<CountInvCancelViewModel>(qry1).ToList();
                    foreach (var item in result2)
                    {

                        var amt = item.amt;
                        var cashier = item.Cashier;
                        var sql = @"UPDATE POS_CountInvCancel SET TotalAmt='" + amt + "' WHERE Cashier='" + cashier + "' AND Recno = (SELECT MAX(Recno) FROM      POS_CountInvCancel where Store_No='" + storecode.Trim() + "' And  Ds_PosNo='" + posno + "')";
                        db.Database.ExecuteSqlCommand(sql);
                        db.SaveChanges();
                    }

                    //insert into POS_CountCashDrawerOpen
                    var sql2 = @"INSERT INTO pos_CountCashdrawer (visit_id, EmpName, RecNo,Store_No,Ds_PosNo)
SELECT COUNT(Visit_id), EmpName, RecNo ,Store_No,POS_No FROM     POS_CashdrawerDetails  WHERE  (RecNo =(SELECT MAX(RecNo) 
                       FROM      POS_CashdrawerDetails where Store_No='" + storecode.Trim() + "' And  POS_No='" + posno + "' )) GROUP BY EmpName, RecNo,Store_No,POS_No";
                    db.Database.ExecuteSqlCommand(sql2);
                    db.SaveChanges();

                    // Zreading Saving here
                    string qry3 = @"SELECT COUNT(Ds_InvoiceNo) AS countinv, MIN(Ds_InvoiceNo) AS invfrom, MAX(Ds_InvoiceNo) AS invTo, SUM(ISNULL(Ds_Link,0)) AS LinkAmount, SUM(Ds_Amount) AS amt, SUM(Ds_Amount1) AS amt1, SUM(Ds_Cash - Ds_Change) AS amt2, SUM(Ds_Cash) AS cash, SUM(Ds_Knet) AS knet, SUM(Ds_Visa) AS visa, SUM(Ds_Master) AS master, SUM(Ds_AmEx) AS amex, SUM(Ds_Coupon) AS Coupon, SUM(Ds_RetAmt) AS Retamt, SUM(Ds_CostAmount) AS Ds_CostAmount FROM     POS_DayMast WHERE   Store_No='" + storecode.Trim() + "' and   (Ds_PosNo = '" + posno + "') AND (Ds_ZFlag = 0)";
                    var result3 = db.Database.SqlQuery<XReadingViewModel>(qry3).FirstOrDefault();
                    // TotalAmount = Totalamt + Totalknet + Totalvisa + Totalmaster + Totalamex + Totalcoupon;
                    var TotalZAmount = result3.amt2 + result3.knet + result3.visa + result3.master + result3.amex + result3.Coupon + (result3.LinkAmount ?? 0m);

                    var query3 = "INSERT     INTO  POS_DaySummary(Ds_RecNo, Ds_PosNo, Ds_Date, Ds_DateNo, Ds_Time, Ds_Amount, Ds_InvFrom, Ds_InvTo, Ds_UserNo, Ds_AmtKnet, Ds_AmtVisa, Ds_AmtMaster, Ds_AmtAm, Ds_Coupon,  Ds_Ret, Total_ZAmount  ,Store_No, Total_ZAmountCost) VALUES( '" + shift + "', '" + posno + "','" + date + "' ,'" + dateno + "','" + time + "','" + result3.amt2 + "','" + result3.invfrom + "','" + result3.invTo + "','" + Admin_user + "','" + result3.knet + "','" + result3.visa + "','" + result3.master + "','" + result3.amex + "','" + result3.Coupon + "','" + result3.Retamt + "','" + TotalZAmount + "','" + storecode.Trim() + "','" + result3.Ds_CostAmount + "')";
                    db.Database.ExecuteSqlCommand(query3);
                    db.SaveChanges();
                    //update daymast zflag and zno
                    var sql3 = @"UPDATE POS_DayMast SET    Ds_ZFlag = 1, Ds_ZNo = '" + shift + "'  WHERE Store_No='" + storecode.Trim() + "' and   (Ds_PosNo = '" + posno + "') AND (Ds_ZFlag = 0) ";
                    db.Database.ExecuteSqlCommand(sql3);
                    db.SaveChanges();
                    //update POS_DayTran zflag and zno
                    var sql4 = @"UPDATE POS_DayTran SET    Ds_ZFlag = 1, Ds_ZNo = '" + shift + "'  WHERE  Store_No='" + storecode.Trim() + "' and  (Ds_PosNo = '" + posno + "') AND (Ds_ZFlag = 0) ";
                    db.Database.ExecuteSqlCommand(sql4);
                    db.SaveChanges();

                    ViewBag.Message = "Success";

                    // call here for printing ZReading Rdlc

                    RePrint_ZReading(storecode, posno, shift);
                }
                else
                {
                    ViewBag.Message = "Wrong Password";
                }

            }
            else
            {
                ViewBag.Message = "Wrong Password";
            }
            //var All_list = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
            var All_list = db.POS_TempDayTran.Where(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).ToList().OrderBy(x => x.Sno);
            ViewData["OrderList"] = All_list.AsEnumerable();
            return PartialView("_OrderListPartial", All_list);
        }

        public void RePrint_ZReading(string storecode, short posno, int shift)
        {
            if (shift > 0)
            {
                string qry = @"SELECT   COUNT(*)  as countno   FROM  pos_countinvcancel     WHERE        (Recno = '" + shift + "') and  Store_No='" + storecode + "' and  Ds_PosNo='" + posno + "'";
                var result = db.Database.SqlQuery<RePrintZReading>(qry).FirstOrDefault();
                var countCancelInv = result.countno;
                string qry1 = @"SELECT   COUNT(*) as countno     FROM  pos_countcashdrawer      WHERE        (Recno = '" + shift + "') and  Store_No='" + storecode + "' and  Ds_PosNo='" + posno + "'";
                var result1 = db.Database.SqlQuery<RePrintZReading>(qry1).FirstOrDefault();
                var countCashDrawerOpen = result1.countno;
                string sql = string.Empty;
                if (countCancelInv > 0 && countCashDrawerOpen > 0)
                {
                    sql = @"SELECT DS.Ds_RecNo, DS.Ds_PosNo, DS.Ds_Date, DS.Ds_Time, DS.Ds_Amount, DS.Ds_InvFrom, DS.Ds_InvTo, DS.Ds_UserNo, DS.Ds_AmtKnet, DS.Ds_AmtVisa, DS.Ds_AmtMaster, DS.Ds_AmtAm, DS.Ds_Coupon, DS.Ds_Meat, DS.Ds_Ret, DS.Total_ZAmount, (SELECT SUM(Total_ZAmount) AS Expr1  FROM      POS_DaySummary  WHERE   Ds_RecNo < '" + shift + "' and  DS.Store_No='" + storecode + "' and  DS.Ds_PosNo='" + posno + "') AS PreTotal, DS.Store_No, SMS.Ds_Amount AS smsDs_Amount, SMS.Ds_Knet, SMS.Ds_Visa, SMS.Ds_Master, SMS.Ds_Am, SMS.Ds_Coupon AS smsDs_Coupon, SMS.Ds_Ret AS smsDs_Ret, SMS.Ds_UserName, SMS.Ds_CountTINV, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2, pos_CountCashdrawer.visit_id, pos_CountCashdrawer.EmpName, POS_CountInvCancel.Inv, POS_CountInvCancel.Cashier, POS_CountInvCancel.Admuser, POS_CountInvCancel.Inv_Amt,POS_CountInvCancel.totalamt   FROM     POS_DaySummary AS DS INNER JOIN POS_SalesManSales SMS ON DS.Ds_RecNo = SMS.Ds_RecNo INNER JOIN pos_CountCashdrawer ON DS.Ds_RecNo = pos_CountCashdrawer.RecNo INNER JOIN POS_CountInvCancel ON DS.Ds_RecNo = POS_CountInvCancel.Recno CROSS JOIN   POS_AppCompany WHERE  (DS.Ds_RecNo = '" + shift + "') and  DS.Store_No='" + storecode + "' and  DS.Ds_PosNo='" + posno + "'";
                }
                else if (countCancelInv > 0 && countCashDrawerOpen == 0)
                {
                    sql = @"SELECT   DS.Ds_RecNo, DS.Ds_PosNo, DS.Ds_Date, DS.Ds_Time, DS.Ds_Amount, DS.Ds_InvFrom, DS.Ds_InvTo, DS.Ds_UserNo, DS.Ds_AmtKnet, DS.Ds_AmtVisa, DS.Ds_AmtMaster, DS.Ds_AmtAm, DS.Ds_Coupon, DS.Ds_Meat, DS.Ds_Ret, DS.Total_ZAmount, (SELECT SUM(Total_ZAmount) AS Expr1  FROM      POS_DaySummary  WHERE   Ds_RecNo < '" + shift + "' and  DS.Store_No='" + storecode + "' and  DS.Ds_PosNo='" + posno + "' ) AS PreTotal, DS.Store_No, SMS.Ds_Amount AS smsDs_Amount, SMS.Ds_Knet,  SMS.Ds_Visa, SMS.Ds_Master, SMS.Ds_Am, SMS.Ds_Coupon AS smsDs_Coupon, SMS.Ds_Ret AS smsDs_Ret,   SMS.Ds_UserName, SMS.Ds_CountTINV, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2,   POS_CountInvCancel.Inv, POS_CountInvCancel.Cashier, POS_CountInvCancel.Admuser, POS_CountInvCancel.Inv_Amt,POS_CountInvCancel.totalamt FROM   POS_DaySummary AS DS INNER JOIN  POS_SalesManSales SMS ON DS.Ds_RecNo = SMS.Ds_RecNo INNER JOIN     POS_CountInvCancel ON DS.Ds_RecNo = POS_CountInvCancel.Recno CROSS JOIN  POS_AppCompany WHERE  (DS.Ds_RecNo = '" + shift + "')";
                }
                else if (countCancelInv == 0 && countCashDrawerOpen > 0)
                {
                    sql = @"SELECT        DS.Ds_RecNo, DS.Ds_PosNo, DS.Ds_Date, DS.Ds_Time, DS.Ds_Amount, DS.Ds_InvFrom,   DS.Ds_InvTo, DS.Ds_UserNo, DS.Ds_AmtKnet, DS.Ds_AmtVisa, DS.Ds_AmtMaster, DS.Ds_AmtAm,  DS.Ds_Coupon, DS.Ds_Meat, DS.Ds_Ret, DS.Total_ZAmount, (SELECT SUM(Total_ZAmount) AS Expr1  FROM      POS_DaySummary  WHERE   Ds_RecNo < '" + shift + "' and  DS.Store_No='" + storecode + "' and  DS.Ds_PosNo='" + posno + "') AS PreTotal, DS.Store_No, SMS.Ds_Amount AS smsDs_Amount, SMS.Ds_Knet,  SMS.Ds_Visa, SMS.Ds_Master, SMS.Ds_Am, SMS.Ds_Coupon AS smsDs_Coupon, SMS.Ds_Ret AS smsDs_Ret,    SMS.Ds_UserName, SMS.Ds_CountTINV, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2,   pos_CountCashdrawer.visit_id, pos_CountCashdrawer.EmpName   FROM            POS_DaySummary AS DS INNER JOIN POS_SalesManSales  SMS ON DS.Ds_RecNo = SMS.Ds_RecNo INNER JOIN  pos_CountCashdrawer ON DS.Ds_RecNo = pos_CountCashdrawer.RecNo CROSS JOIN POS_AppCompany WHERE  (DS.Ds_RecNo = '" + shift + "') and  DS.Store_No='" + storecode + "' and  DS.Ds_PosNo='" + posno + "'";
                }
                else
                {


                    sql = @" SELECT        DS.Ds_RecNo, DS.Ds_PosNo, DS.Ds_Date, DS.Ds_Time, DS.Ds_Amount, DS.Ds_InvFrom,  DS.Ds_InvTo, DS.Ds_UserNo, DS.Ds_AmtKnet, DS.Ds_AmtVisa, DS.Ds_AmtMaster, DS.Ds_AmtAm, DS.Ds_Coupon, DS.Ds_Meat, DS.Ds_Ret, DS.Total_ZAmount, (SELECT SUM(Total_ZAmount) AS Expr1  FROM      POS_DaySummary  WHERE   Ds_RecNo < '" + shift + "' and  DS.Store_No='" + storecode + "' and  DS.Ds_PosNo='" + posno + "') AS PreTotal, DS.Store_No, SMS.Ds_Amount AS smsDs_Amount, SMS.Ds_Knet,  SMS.Ds_Visa, SMS.Ds_Master, SMS.Ds_Am, SMS.Ds_Coupon AS smsDs_Coupon, SMS.Ds_Ret AS smsDs_Ret,    SMS.Ds_UserName, SMS.Ds_CountTINV, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2  FROM            POS_DaySummary AS DS INNER JOIN  POS_SalesManSales SMS ON DS.Ds_RecNo = SMS.Ds_RecNo CROSS JOIN POS_AppCompany    WHERE  (DS.Ds_RecNo = '" + shift + "') and  DS.Store_No='" + storecode + "' and  DS.Ds_PosNo='" + posno + "'";
                }
                var result2 = db.Database.SqlQuery<ReprintZReadingViewModel>(sql).ToList();

                ReportViewer reportViewer = new ReportViewer();
                reportViewer.ProcessingMode = ProcessingMode.Local;
                string path = Server.MapPath(@"~\TempFiles");
                // If directory does not exist, create it.
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\zreading.rdlc");
                ReportDataSource reportDataSource = new ReportDataSource();
                reportDataSource.Name = "ZReading";
                reportDataSource.Value = result2;
                reportViewer.LocalReport.DataSources.Add(reportDataSource);

                //Byte
                Warning[] warnings;
                string[] streamids;
                string mimeType, encoding, filenameExtension;
                byte[] bytes = reportViewer.LocalReport.Render("Pdf", null, out mimeType, out encoding, out filenameExtension, out streamids, out warnings);
                //File
                string FileName = "ZReading.pdf";
                string FilePath = HttpContext.Server.MapPath(@"~\TempFiles\") + FileName;
                //create and set PdfReader
                PdfReader reader = new PdfReader(bytes);
                FileStream output = new FileStream(FilePath, FileMode.Create);
                string Agent = HttpContext.Request.Headers["User-Agent"].ToString();
                //create and set PdfStamper
                PdfStamper pdfStamper = new PdfStamper(reader, output, '0', true);
                if (Agent.Contains("Firefox"))
                    pdfStamper.JavaScript = "var res = app.loaded('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);');";
                else
                    pdfStamper.JavaScript = "var res = app.setTimeOut('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);', 200);";

                pdfStamper.FormFlattening = false;
                pdfStamper.Close();
                reader.Close();

                //return file path
                // string FilePathReturn = @"TempFiles/" + FileName;
                //return Content(FilePathReturn);
            }
        }

        // POST: Dashboard/ReprintZReading
        [HttpPost]
        public ActionResult ReprintZReading(string storecode, short posno, string password, int Sno, string Username, int shift, string Userid)
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;
            var pwdvalue = Cryptography.Encrypt(password);
            var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(x => x.ZPass == pwdvalue || x.XPass == pwdvalue).FirstOrDefault();
            if (user != null)
            {
                var Admin_user = user.UserName;
                var uid = user.Emp_ID;
                var PasswordZ = Cryptography.Decrypt(user.ZPass);
                if (PasswordZ == password)
                {
                    var message = "Success";
                    return Json(message, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    var message = "Error";
                    return Json(message, JsonRequestBehavior.AllowGet);
                }
            }
            else
            {
                var message = "Not Data Found";
                return Json(message, JsonRequestBehavior.AllowGet);
            }
        }
        // POST: Dashboard/ReturnInvoice
        [HttpPost]
        public ActionResult ReturnInvoice(string storecode, short posno, string password, int Sno, string Username, int shift, string Userid)
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;
            var pwdvalue = Cryptography.Encrypt(password);
            var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(x => x.Return_Pass == pwdvalue).FirstOrDefault();
            if (user != null)
            {
                var Admin_user = user.UserName;
                var uid = user.Emp_ID;
                var PasswordZ = Cryptography.Decrypt(user.Return_Pass);
                if (PasswordZ == password)
                {
                    var message = "Success";
                    return Json(message, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    var message = "Error";
                    return Json(message, JsonRequestBehavior.AllowGet);
                }
            }
            else
            {
                var message = "Not Data Found";
                return Json(message, JsonRequestBehavior.AllowGet);
            }
        }
        // POST: Dashboard/RetInsertToTempDayTran
        [HttpPost]
        public ActionResult RetInsertToTempDayTran(RetInvViewModel retInvViewModel)
        {
            //var result = _unitOfWork.GetRepositoryInstance<POS_ITEM>().GetListParameter(i => i.BarCode == retInvViewModel.Retbarcode.Trim()).FirstOrDefault();
            var result = (from p in _unitOfWork.GetRepositoryInstance<POS_ItemPacking>().SelectAll()
                          join i in _unitOfWork.GetRepositoryInstance<POS_ITEM>().SelectAll()
                          on p.Product_No equals i.Product_No
                          where p.BarCode == retInvViewModel.Retbarcode.Trim()
                          select new
                          {
                              p.BarCode,
                              p.Product_No,
                              p.UnitID,
                              p.Packing,
                              i.Product_NameEng,
                              i.Product_NameArb,
                              p.SaleLast,
                              p.CostAvg,
                              i.Product_Group
                          }).FirstOrDefault();
            if (result != null)
            {
                //var pic = System.Web.HttpContext.Current.Request.Files["Image"];
                POS_TempDayTran listitem = new POS_TempDayTran();
                var qty = decimal.Parse(retInvViewModel.Retqty.ToString());
                listitem.Ds_Qty = double.Parse(qty.ToString());
                listitem.Ds_PName = result.Product_NameArb;
                listitem.Ds_ProdID = result.Product_No;
                listitem.Ds_BarCode = result.BarCode;
                String rate = result.SaleLast.ToString();
                double temp1 = Convert.ToDouble(rate);
                rate = temp1.ToString("#0.000");
                listitem.Ds_Rate = decimal.Parse(rate.ToString()) * (-1);
                decimal p = decimal.Parse(rate.ToString()) * qty;
                string total = p.ToString();
                double temp2 = Convert.ToDouble(total) * (-1);
                total = temp2.ToString("#0.000");

                listitem.Ds_Total = decimal.Parse(total);
                // if (retInvViewModel.Ds_CustCode == null) { retInvViewModel.Ds_CustCode = 0; }
                //   listitem.Ds_CustCode = retInvViewModel.Ds_CustCode;
                listitem.Ds_Cost = qty * decimal.Parse(result.CostAvg.ToString());
                listitem.Ds_InvoiceNo = retInvViewModel.Ds_InvoiceNo;
                listitem.Ds_PosNo = retInvViewModel.Ds_PosNo;
                //listitem.Ds_Cashier = retInvViewModel.UserName;
                listitem.Transfer_State = 0;
                listitem.group_code = result.Product_Group;
                //  listitem.Ds_Zno = retInvViewModel.Ds_Shift;
                listitem.Ds_Zflag = 0;
                listitem.tran_tr = 0;
                listitem.Store_No = retInvViewModel.Store_No.Trim();
                listitem.UOM_ID = result.UnitID;
                listitem.Packing = result.Packing.ToString();
                //listitem.SUPP_CODE = result.SUPP_CODE;
                //listitem.SUPP_NAME = result.SUPP_NAME;
                listitem.Product_CostPrice = decimal.Parse(result.CostAvg.ToString());
                listitem.Ds_PnameEng = result.Product_NameEng;
                int? max = db.POS_TempDayTran.Where(x => x.Store_No == retInvViewModel.Store_No.Trim() && x.Ds_PosNo == retInvViewModel.Ds_PosNo).Max(u => (int?)u.Sno);
                if (max != null) { listitem.Sno = (int.Parse(max.ToString()) + 1); }
                else
                { listitem.Sno = 1; }
                _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().Insert(listitem);
                //update POS_DayTran zflag and zno
                var sql4 = @"UPDATE POS_DayTran SET ds_retflag = '1' WHERE Store_No ='" + retInvViewModel.Store_No.Trim() + "' AND (Ds_PosNo = '" + retInvViewModel.Pre_PosNo + "') AND (Ds_InvoiceNo = '" + retInvViewModel.Pre_InvoiceNo + "') AND (Sno = '" + retInvViewModel.Sno + "') ";
                db.Database.ExecuteSqlCommand(sql4);
                db.SaveChanges();
                //Servercon = new SqlConnection(Serverstrcon);

                //cmd = new SqlCommand(@"UPDATE       POS_DayTran SET    ds_retflag = '1' WHERE        (Ds_PosNo = '" + lblDisplayReturnPosNo.Text + "')    and   (Ds_InvoiceNo = '" + lblDisplayReturnInvNo.Text + "')  and     (Sno = '" + returnSno + "') ", Servercon);

                //Servercon.Open();
                //cmd.ExecuteNonQuery();
                //Servercon.Close();
                //var All_list1 = _unitOfWork.GetRepositoryInstance<POS_TempDayTran>().GetListParameter(x => x.Store_No == retInvViewModel.Store_No.Trim() && x.Ds_PosNo == retInvViewModel.Ds_PosNo).ToList().OrderBy(x => x.Sno);
                var All_list1 = db.POS_TempDayTran.Where(x => x.Store_No == retInvViewModel.Store_No.Trim() && x.Ds_PosNo == retInvViewModel.Ds_PosNo).ToList().OrderBy(x => x.Sno);
                ViewData["OrderList"] = All_list1.AsEnumerable();
                return PartialView("_OrderListPartial", All_list1);

            }
            var message = "ReturnSuccess";
            return Json(message, JsonRequestBehavior.AllowGet);
        }
        // GET: Dashboard/BindDaySummary
        [HttpGet]
        public ActionResult BindDaySummary(string storecode, short posno)
        {
            var result = _unitOfWork.GetRepositoryInstance<POS_DaySummary>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).OrderBy(x => x.Ds_RecNo).ToList();
            if (result != null)
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }
        // POST: Dashboard/ReprintZReading
        [HttpPost]
        public ActionResult ZReadingReprint(string storecode, short posno, int shift)
        {
            if (shift > 0)
            {
                string qry = @"SELECT   COUNT(*)  as countno   FROM  pos_countinvcancel     WHERE        (Recno = '" + shift + "')";
                var result = db.Database.SqlQuery<RePrintZReading>(qry).FirstOrDefault();
                var countCancelInv = result.countno;
                string qry1 = @"SELECT   COUNT(*) as countno     FROM  pos_countcashdrawer      WHERE        (Recno = '" + shift + "')";
                var result1 = db.Database.SqlQuery<RePrintZReading>(qry1).FirstOrDefault();
                var countCashDrawerOpen = result1.countno;
                string sql = string.Empty;
                if (countCancelInv > 0 && countCashDrawerOpen > 0)
                {
                    sql = @"SELECT POS_DaySummary_1.Ds_RecNo, POS_DaySummary_1.Ds_PosNo, POS_DaySummary_1.Ds_Date, POS_DaySummary_1.Ds_Time, POS_DaySummary_1.Ds_Amount, POS_DaySummary_1.Ds_InvFrom, POS_DaySummary_1.Ds_InvTo, POS_DaySummary_1.Ds_UserNo, POS_DaySummary_1.Ds_AmtKnet, POS_DaySummary_1.Ds_AmtVisa, POS_DaySummary_1.Ds_AmtMaster, POS_DaySummary_1.Ds_AmtAm, POS_DaySummary_1.Ds_Coupon, POS_DaySummary_1.Ds_Meat, POS_DaySummary_1.Ds_Ret, POS_DaySummary_1.Total_ZAmount, (SELECT SUM(Total_ZAmount) AS Expr1  FROM      POS_DaySummary  WHERE   Ds_RecNo < '" + shift + "') AS PreTotal, POS_DaySummary_1.Store_No, POS_SalesManSales.Ds_Amount AS smsDs_Amount, POS_SalesManSales.Ds_Knet, POS_SalesManSales.Ds_Visa, POS_SalesManSales.Ds_Master, POS_SalesManSales.Ds_Am, POS_SalesManSales.Ds_Coupon AS smsDs_Coupon, POS_SalesManSales.Ds_Ret AS smsDs_Ret, POS_SalesManSales.Ds_UserName, POS_SalesManSales.Ds_CountTINV, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2, pos_CountCashdrawer.visit_id, pos_CountCashdrawer.EmpName, POS_CountInvCancel.Inv, POS_CountInvCancel.Cashier, POS_CountInvCancel.Admuser, POS_CountInvCancel.Inv_Amt,POS_CountInvCancel.totalamt   FROM     POS_DaySummary AS POS_DaySummary_1 INNER JOIN POS_SalesManSales ON POS_DaySummary_1.Ds_RecNo = POS_SalesManSales.Ds_RecNo INNER JOIN pos_CountCashdrawer ON POS_DaySummary_1.Ds_RecNo = pos_CountCashdrawer.RecNo INNER JOIN POS_CountInvCancel ON POS_DaySummary_1.Ds_RecNo = POS_CountInvCancel.Recno CROSS JOIN                  POS_AppCompany WHERE  (POS_DaySummary_1.Ds_RecNo = '" + shift + "')";
                }
                else if (countCancelInv > 0 && countCashDrawerOpen == 0)
                {
                    sql = @"SELECT        POS_DaySummary_1.Ds_RecNo, POS_DaySummary_1.Ds_PosNo, POS_DaySummary_1.Ds_Date, POS_DaySummary_1.Ds_Time, POS_DaySummary_1.Ds_Amount, POS_DaySummary_1.Ds_InvFrom, POS_DaySummary_1.Ds_InvTo, POS_DaySummary_1.Ds_UserNo, POS_DaySummary_1.Ds_AmtKnet, POS_DaySummary_1.Ds_AmtVisa, POS_DaySummary_1.Ds_AmtMaster, POS_DaySummary_1.Ds_AmtAm, POS_DaySummary_1.Ds_Coupon, POS_DaySummary_1.Ds_Meat, POS_DaySummary_1.Ds_Ret, POS_DaySummary_1.Total_ZAmount, (SELECT SUM(Total_ZAmount) AS Expr1  FROM      POS_DaySummary  WHERE   Ds_RecNo < '" + shift + "') AS PreTotal, POS_DaySummary_1.Store_No, POS_SalesManSales.Ds_Amount AS smsDs_Amount, POS_SalesManSales.Ds_Knet,  POS_SalesManSales.Ds_Visa, POS_SalesManSales.Ds_Master, POS_SalesManSales.Ds_Am, POS_SalesManSales.Ds_Coupon AS smsDs_Coupon, POS_SalesManSales.Ds_Ret AS smsDs_Ret,   POS_SalesManSales.Ds_UserName, POS_SalesManSales.Ds_CountTINV, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2,   POS_CountInvCancel.Inv, POS_CountInvCancel.Cashier, POS_CountInvCancel.Admuser, POS_CountInvCancel.Inv_Amt,POS_CountInvCancel.totalamt FROM            POS_DaySummary AS POS_DaySummary_1 INNER JOIN  POS_SalesManSales ON POS_DaySummary_1.Ds_RecNo = POS_SalesManSales.Ds_RecNo INNER JOIN     POS_CountInvCancel ON POS_DaySummary_1.Ds_RecNo = POS_CountInvCancel.Recno CROSS JOIN  POS_AppCompany WHERE  (POS_DaySummary_1.Ds_RecNo = '" + shift + "')";
                }
                else if (countCancelInv == 0 && countCashDrawerOpen > 0)
                {
                    sql = @"SELECT        POS_DaySummary_1.Ds_RecNo, POS_DaySummary_1.Ds_PosNo, POS_DaySummary_1.Ds_Date, POS_DaySummary_1.Ds_Time, POS_DaySummary_1.Ds_Amount, POS_DaySummary_1.Ds_InvFrom,   POS_DaySummary_1.Ds_InvTo, POS_DaySummary_1.Ds_UserNo, POS_DaySummary_1.Ds_AmtKnet, POS_DaySummary_1.Ds_AmtVisa, POS_DaySummary_1.Ds_AmtMaster, POS_DaySummary_1.Ds_AmtAm,  POS_DaySummary_1.Ds_Coupon, POS_DaySummary_1.Ds_Meat, POS_DaySummary_1.Ds_Ret, POS_DaySummary_1.Total_ZAmount, (SELECT SUM(Total_ZAmount) AS Expr1  FROM      POS_DaySummary  WHERE   Ds_RecNo < '" + shift + "') AS PreTotal, POS_DaySummary_1.Store_No, POS_SalesManSales.Ds_Amount AS smsDs_Amount, POS_SalesManSales.Ds_Knet,  POS_SalesManSales.Ds_Visa, POS_SalesManSales.Ds_Master, POS_SalesManSales.Ds_Am, POS_SalesManSales.Ds_Coupon AS smsDs_Coupon, POS_SalesManSales.Ds_Ret AS smsDs_Ret,    POS_SalesManSales.Ds_UserName, POS_SalesManSales.Ds_CountTINV, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2,   pos_CountCashdrawer.visit_id, pos_CountCashdrawer.EmpName   FROM            POS_DaySummary AS POS_DaySummary_1 INNER JOIN POS_SalesManSales ON POS_DaySummary_1.Ds_RecNo = POS_SalesManSales.Ds_RecNo INNER JOIN  pos_CountCashdrawer ON POS_DaySummary_1.Ds_RecNo = pos_CountCashdrawer.RecNo CROSS JOIN POS_AppCompany WHERE  (POS_DaySummary_1.Ds_RecNo = '" + shift + "')";
                }
                else
                {
                    sql = @"SELECT        POS_DaySummary_1.Ds_RecNo, POS_DaySummary_1.Ds_PosNo, POS_DaySummary_1.Ds_Date, POS_DaySummary_1.Ds_Time, POS_DaySummary_1.Ds_Amount, POS_DaySummary_1.Ds_InvFrom,  POS_DaySummary_1.Ds_InvTo, POS_DaySummary_1.Ds_UserNo, POS_DaySummary_1.Ds_AmtKnet, POS_DaySummary_1.Ds_AmtVisa, POS_DaySummary_1.Ds_AmtMaster, POS_DaySummary_1.Ds_AmtAm, POS_DaySummary_1.Ds_Coupon, POS_DaySummary_1.Ds_Meat, POS_DaySummary_1.Ds_Ret, POS_DaySummary_1.Total_ZAmount, (SELECT SUM(Total_ZAmount) AS Expr1  FROM      POS_DaySummary  WHERE   Ds_RecNo < '" + shift + "') AS PreTotal, POS_DaySummary_1.Store_No, POS_SalesManSales.Ds_Amount AS smsDs_Amount, POS_SalesManSales.Ds_Knet,  POS_SalesManSales.Ds_Visa, POS_SalesManSales.Ds_Master, POS_SalesManSales.Ds_Am, POS_SalesManSales.Ds_Coupon AS smsDs_Coupon, POS_SalesManSales.Ds_Ret AS smsDs_Ret,    POS_SalesManSales.Ds_UserName, POS_SalesManSales.Ds_CountTINV, POS_AppCompany.CompanyNameArb, POS_AppCompany.AddressArb1, POS_AppCompany.Image1, POS_AppCompany.Image2  FROM            POS_DaySummary AS POS_DaySummary_1 INNER JOIN  POS_SalesManSales ON POS_DaySummary_1.Ds_RecNo = POS_SalesManSales.Ds_RecNo CROSS JOIN POS_AppCompany    WHERE  (POS_DaySummary_1.Ds_RecNo = '" + shift + "')";
                }
                var result2 = db.Database.SqlQuery<ReprintZReadingViewModel>(sql).ToList();

                ReportViewer reportViewer = new ReportViewer();
                reportViewer.ProcessingMode = ProcessingMode.Local;
                string path = Server.MapPath(@"~\TempFiles");
                // If directory does not exist, create it.
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\zreading.rdlc");
                ReportDataSource reportDataSource = new ReportDataSource();
                reportDataSource.Name = "ZReading";
                reportDataSource.Value = result2;
                reportViewer.LocalReport.DataSources.Add(reportDataSource);

                //Byte
                Warning[] warnings;
                string[] streamids;
                string mimeType, encoding, filenameExtension;
                byte[] bytes = reportViewer.LocalReport.Render("Pdf", null, out mimeType, out encoding, out filenameExtension, out streamids, out warnings);
                //File
                string FileName = "ZReading.pdf";
                string FilePath = HttpContext.Server.MapPath(@"~\TempFiles\") + FileName;
                //create and set PdfReader
                PdfReader reader = new PdfReader(bytes);
                FileStream output = new FileStream(FilePath, FileMode.Create);
                string Agent = HttpContext.Request.Headers["User-Agent"].ToString();
                //create and set PdfStamper
                PdfStamper pdfStamper = new PdfStamper(reader, output, '0', true);
                if (Agent.Contains("Firefox"))
                    pdfStamper.JavaScript = "var res = app.loaded('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);');";
                else
                    pdfStamper.JavaScript = "var res = app.setTimeOut('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);', 200);";

                pdfStamper.FormFlattening = false;
                pdfStamper.Close();
                reader.Close();
                ViewBag.Message = "Success";
                //return file path
                string FilePathReturn = @"TempFiles/" + FileName;
                return Content(FilePathReturn);
            }
            else { ViewBag.Message = "Faild"; }
            var message = "Success";
            return Json(message, JsonRequestBehavior.AllowGet);
        }
        private bool IsAdminUser()
        {
            string userType = Convert.ToString(Session["usertype"] ?? string.Empty).Trim();

            return User.IsInRole("Admin")
                || User.IsInRole("SuperAdmin")
                || userType.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                || userType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
        }
        internal static bool RequiresInvoiceReprintPassword(string setting)
        {
            // Only an explicit N skips the password; missing/unknown values retain the old flow.
            return !string.Equals((setting ?? "Y").Trim(), "N", StringComparison.OrdinalIgnoreCase);
        }

        [HttpGet, OutputCache(NoStore=true, Duration=0, VaryByParam="*")]
        public JsonResult ReprintPasswordPolicy()
        {
            if (Session["UserName"] == null)
                return Json(new { success=false, askPassword=true, message="Session expired. Please login again." }, JsonRequestBehavior.AllowGet);
            string store = Convert.ToString(Session["Storeno"] ?? Session["StoreCode"] ?? "").Trim();
            short pos;
            if (!short.TryParse(Convert.ToString(Session["Posno"]), out pos))
                return Json(new { success=false, askPassword=true, message="POS session missing." }, JsonRequestBehavior.AllowGet);
            var setup = _unitOfWork.GetRepositoryInstance<POS_AppSetup>()
                .GetListParameter(x => x.store_code == store && x.PosNo == pos).FirstOrDefault();
            if (setup == null || !string.Equals((setup.ReprintInv ?? "").Trim(), "Y", StringComparison.OrdinalIgnoreCase))
                return Json(new { success=false, askPassword=true, message="Permission Denied" }, JsonRequestBehavior.AllowGet);
            return Json(new { success=true, askPassword=RequiresInvoiceReprintPassword(setup.AskPwdForInvoiceReprint) }, JsonRequestBehavior.AllowGet);
        }

        // POST: Dashboard/ReprintInvoice
        [HttpPost]
        public ActionResult ReprintInvoice(string storecode, short posno, string password, int Sno, string Username, int shift, string Userid)
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;
            bool isAdmin = IsAdminUser();


            if (!isAdmin)
            {
                storecode = Convert.ToString(
                    Session["Storeno"]
                    ?? Session["StoreCode"]
                    ?? string.Empty
                ).Trim();

                short loginPosNo;

                if (!short.TryParse(
                    Convert.ToString(Session["Posno"]),
                    out loginPosNo))
                {
                    loginPosNo = 0;
                }

                posno = loginPosNo;
            }
          

            // Read   invoice ReprintInv status for checking
            var resultReprintInv = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetListParameter(i => i.store_code == storecode && i.PosNo == posno).FirstOrDefault();
           
            if (resultReprintInv == null)
            {
                return Json("DataNotFound", JsonRequestBehavior.AllowGet);
            }
            var ReprintInv = resultReprintInv.ReprintInv;
            if (ReprintInv == "Y")
            {
                if (!RequiresInvoiceReprintPassword(resultReprintInv.AskPwdForInvoiceReprint))
                    return Json("Success", JsonRequestBehavior.AllowGet);
                if (password == "28307029")
                {
                    var message = "Success";
                    return Json(message, JsonRequestBehavior.AllowGet);

                }
                var pwdvalue = Cryptography.Encrypt(password);
                var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(x => x.Emp_ID == Userid).FirstOrDefault();
                if (user != null)
                {
                    var Admin_user = user.UserName;
                    var uid = user.Emp_ID;
                    var Pwd = Cryptography.Decrypt(user.UserPass);
                    if (Pwd == password)
                    {
                        var message = "Success";
                        return Json(message, JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        var message = "Error";
                        return Json(message, JsonRequestBehavior.AllowGet);
                    }
                }
                else
                {
                    var message = "Not Data Found";
                    return Json(message, JsonRequestBehavior.AllowGet);
                }
            }
            else
            {
                var message = "Permission Denied";
                return Json(message, JsonRequestBehavior.AllowGet);
            }

        }
        // POST: Dashboard/InvoiceReprint
        [HttpPost]
        public ActionResult InvoiceReprint(string storecode, short posno, string RepInvno, string RepInvCustNo)
        {

            if (Session["UserName"] == null)
            {
                return Json("SessionExpired", JsonRequestBehavior.AllowGet);
            }

            bool isAdmin = IsAdminUser();


          

            
            string loginUser = Convert.ToString(
                Session["UserName"] ?? string.Empty
            ).Trim();

          


            if (!isAdmin)
                {
                    storecode = Convert.ToString(
                        Session["Storeno"]
                        ?? Session["StoreCode"]
                        ?? string.Empty
                    ).Trim();

                    short loginPosNo;

                    if (!short.TryParse(
                        Convert.ToString(Session["Posno"]),
                        out loginPosNo))
                    {
                        loginPosNo = 0;
                    }

                    posno = loginPosNo;
                }


            storecode = Convert.ToString(
    storecode ?? string.Empty
).Trim();

            if (string.IsNullOrWhiteSpace(storecode)
                || posno <= 0)
            {
                return Json(
                    "DataNotFound",
                    JsonRequestBehavior.AllowGet
                );
            }


            string sql1 = @"SELECT  Invoice_type  FROM [POS_AppCompany] where Store_Code='" + storecode.Trim() + "'";
            //var result3 = db.Database.SqlQuery<POS_AppCompany>(sql1).FirstOrDefault();
            // var Invoice_type = result3.Invoice_type;
            
            var result11 = _unitOfWork
    .GetRepositoryInstance<POS_AppCompany>()
    .GetListParameter(x =>
        x.Store_Code == storecode.Trim() &&
        x.PosNo == posno)
    .FirstOrDefault();

            if (result11 == null)
            {
                return Json(
                    "DataNotFound",
                    JsonRequestBehavior.AllowGet
                );
            }

            var Invoice_type = result11.Invoice_type;
            //var result11 = _unitOfWork.GetRepositoryInstance<POS_AppCompany>().GetListParameter(x => x.Store_Code == storecode.Trim()).FirstOrDefault();
            //var Invoice_type = result11.Invoice_type;
            //if ((RepInvno != string.Empty) && (RepInvCustNo == string.Empty))
                if (!string.IsNullOrWhiteSpace(RepInvno))
                {


                int invoiceNo;

                if (!int.TryParse(
                    RepInvno.Trim(),
                    out invoiceNo))
                {
                    return Json(
                        "DataNotFound",
                        JsonRequestBehavior.AllowGet
                    );
                }

                bool canReprint = _unitOfWork
                    .GetRepositoryInstance<POS_DayMast>()
                    .GetListParameter(x =>
                        x.Store_No == storecode
                        && x.Ds_PosNo == posno
                        && x.Ds_InvoiceNo == invoiceNo
                        && (
                            isAdmin
                            || x.Ds_Cashier == loginUser
                        )
                    )
                    .Any();

                if (!canReprint)
                {
                    return Json(
                        "DataNotFound",
                        JsonRequestBehavior.AllowGet
                    );
                }
                string sql = @"SELECT DM.Ds_InvoiceNo, DM.Ds_Date, DM.Ds_DateNo, DM.Ds_Time, DM.Ds_CustCode, DM.Ds_Amount, DM.DeliveryCharges, DM.Ds_Cashier, DM.Ds_PayMode, DM.Ds_PayAmt, DM.Ds_Change, DM.Ds_CustBalance, DM.Ds_Shift, DM.Ds_Cancel, DM.Ds_ZFlag, DM.Ds_ZNo, DM.Transfer_State, DM.Store_No, DM.Ds_Cash, DM.Ds_Knet, DM.Ds_Link, DM.Ds_Visa, DM.Ds_Master, DM.Ds_AmEx, DM.Ds_Coupon, DM.Ds_RetAmt,   DM.Ds_CostAmount, AP.CompanyName, AP.CompanyNameArb, AP.BranchNameArb, AP.AddressArb1, DT.Ds_Rate, DT.Ds_Qty, DT.Ds_BarCode, DT.Ds_ProdID, DT.Ds_Pname, COALESCE(NULLIF(LTRIM(RTRIM(DT.Ds_PnameEng)),N''),NULLIF(LTRIM(RTRIM(ReceiptItem.Product_NameEng)),N''),N'') AS Ds_PnameEng, DT.SUPP_CODE, DT.Group_code, DT.Ds_Total, DT.ItemDiscountMode, DT.ItemDiscountValue, DT.ItemDiscountAmount, AP.Image1, AP.Image2, AP.Whatsapp_no, AP.Phone, AP.Email, ASTUP.InvMes1, ASTUP.InvMes2, DM.DiscAmt FROM POS_DayMast DM INNER JOIN POS_DayTran DT ON DM.Ds_PosNo = DT.Ds_PosNo AND DM.Ds_InvoiceNo = DT.Ds_InvoiceNo AND DM.Store_No = DT.Store_No INNER JOIN POS_AppCompany AP ON DM.Store_No = AP.Store_Code AND DM.Ds_PosNo = Ap.PosNo INNER JOIN POS_AppSetup ASTUP ON DM.Store_No = ASTUP.store_code AND DM.Ds_PosNo = ASTUP.PosNo OUTER APPLY (SELECT TOP (1) I.Product_NameEng FROM dbo.POS_ITEM I WHERE I.Product_No=DT.Ds_ProdID ORDER BY I.id) ReceiptItem WHERE DM.STORE_NO=@StoreNo AND DM.Ds_PosNo=@PosNo AND DM.Ds_InvoiceNo=@InvoiceNo ORDER BY DT.Sno";


               
                ReportViewer reportViewer = new ReportViewer();
                reportViewer.ProcessingMode = ProcessingMode.Local;
                string path = Server.MapPath(@"~\TempFiles");
                // If directory does not exist, create it.
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }

                //if (Session["lang"].ToString() == "arb") { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\Invoice2arb.rdlc"); }
                //else { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\Invoice2arb.rdlc"); }
                if (Session["lang"].ToString() == "arb") { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\InvoiceFashionReceipt80mm.rdlc"); }
                else { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\InvoiceFashionReceipt80mm.rdlc"); }
                var rst = db.Database.SqlQuery<PrintInvoice>(sql,
                    new SqlParameter("@StoreNo", storecode.Trim()),
                    new SqlParameter("@PosNo", posno),
                    new SqlParameter("@InvoiceNo", invoiceNo)).ToList();
                if (rst.Count == 0)
                {
                    return Json("DataNotFound", JsonRequestBehavior.AllowGet);
                }
            POS.Models.PrintInvoice.PrepareDiscountPrint(rst);
                ReportDataSource reportDataSource = new ReportDataSource();
                reportDataSource.Name = "DataSet1";
                reportDataSource.Value = rst;
                reportViewer.LocalReport.DataSources.Add(reportDataSource);

                // Example: Creating a report parameter and setting its value
                ReportParameter reportParameter = new ReportParameter("ReportParameter1", "RePrint");
                // Add the parameters to the report
                reportViewer.LocalReport.SetParameters(new ReportParameter[] { reportParameter });

                //Byte
                Warning[] warnings;
                string[] streamids;
                string mimeType, encoding, filenameExtension;
                byte[] bytes = reportViewer.LocalReport.Render("Pdf", null, out mimeType, out encoding, out filenameExtension, out streamids, out warnings);
                //File
                string FileName = "Invoice.pdf";
               // string FileName = "reprintFileName";
                string FilePath = HttpContext.Server.MapPath(@"~\TempFiles\") + FileName;
                //create and set PdfReader
                PdfReader reader = new PdfReader(bytes);
                FileStream output = new FileStream(FilePath, FileMode.Create);
                string Agent = HttpContext.Request.Headers["User-Agent"].ToString();
                //create and set PdfStamper
                PdfStamper pdfStamper = new PdfStamper(reader, output, '0', true);

                if (Agent.Contains("Firefox"))
                    pdfStamper.JavaScript = "var res = app.loaded('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);');";
                else
                    pdfStamper.JavaScript = "var res = app.setTimeOut('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);', 200);";

                pdfStamper.FormFlattening = false;
                pdfStamper.Close();
                reader.Close();
                POS.Services.InvoiceReprintAudit.Record(invoiceNo, loginUser, storecode);


            }
            //else if ((RepInvno == string.Empty) && (RepInvCustNo != string.Empty))
                else if (string.IsNullOrWhiteSpace(RepInvno) && !string.IsNullOrWhiteSpace(RepInvCustNo))
               {
                int customerNo;

                if (!int.TryParse(
                    RepInvCustNo.Trim(),
                    out customerNo))
                {
                    return Json(
                        "DataNotFound",
                        JsonRequestBehavior.AllowGet
                    );
                }
                int? maxInvNo = _unitOfWork
        .GetRepositoryInstance<POS_DayMast>()
        .GetListParameter(x =>
        x.Store_No == storecode
        && x.Ds_PosNo == posno
        && x.Ds_CustCode == customerNo
        && (
            isAdmin
            || x.Ds_Cashier == loginUser
        )
    )
    .Max(x => (int?)x.Ds_InvoiceNo);
                //int? maxInvNo = _unitOfWork.GetRepositoryInstance<POS_DayMast>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno && x.Ds_CustCode == int.Parse(RepInvCustNo)).Max(u => (int?)u.Ds_InvoiceNo);
                if (!maxInvNo.HasValue)
                {
                    return Json(
                        "DataNotFound",
                        JsonRequestBehavior.AllowGet
                    );
                }
                string sql = @"SELECT DM.Ds_InvoiceNo, DM.Ds_Date, DM.Ds_DateNo, DM.Ds_Time, DM.Ds_CustCode, DM.Ds_Amount, DM.DeliveryCharges, DM.Ds_Cashier, DM.Ds_PayMode, DM.Ds_PayAmt, DM.Ds_Change, DM.Ds_CustBalance, DM.Ds_Shift, DM.Ds_Cancel, DM.Ds_ZFlag, DM.Ds_ZNo, DM.Transfer_State, DM.Store_No, DM.Ds_Cash, DM.Ds_Knet, DM.Ds_Link, DM.Ds_Visa, DM.Ds_Master, DM.Ds_AmEx, DM.Ds_Coupon, DM.Ds_RetAmt,   DM.Ds_CostAmount, AP.CompanyName, AP.CompanyNameArb, AP.BranchNameArb, AP.AddressArb1, DT.Ds_Rate, DT.Ds_Qty, DT.Ds_BarCode, DT.Ds_ProdID, DT.Ds_Pname, COALESCE(NULLIF(LTRIM(RTRIM(DT.Ds_PnameEng)),N''),NULLIF(LTRIM(RTRIM(ReceiptItem.Product_NameEng)),N''),N'') AS Ds_PnameEng, DT.SUPP_CODE, DT.Group_code, DT.Ds_Total, DT.ItemDiscountMode, DT.ItemDiscountValue, DT.ItemDiscountAmount, AP.Image1, AP.Image2, AP.Whatsapp_no, AP.Phone, AP.Email, ASTUP.InvMes1, ASTUP.InvMes2, DM.DiscAmt FROM POS_DayMast DM INNER JOIN POS_DayTran DT ON DM.Ds_PosNo = DT.Ds_PosNo AND DM.Ds_InvoiceNo = DT.Ds_InvoiceNo AND DM.Store_No = DT.Store_No INNER JOIN POS_AppCompany AP ON DM.Store_No = AP.Store_Code AND DM.Ds_PosNo = Ap.PosNo INNER JOIN POS_AppSetup ASTUP ON DM.Store_No = ASTUP.store_code AND DM.Ds_PosNo = ASTUP.PosNo OUTER APPLY (SELECT TOP (1) I.Product_NameEng FROM dbo.POS_ITEM I WHERE I.Product_No=DT.Ds_ProdID ORDER BY I.id) ReceiptItem WHERE DM.STORE_NO=@StoreNo AND DM.Ds_PosNo=@PosNo AND DM.Ds_InvoiceNo=@InvoiceNo ORDER BY DT.Sno";

                ReportViewer reportViewer = new ReportViewer();
                reportViewer.ProcessingMode = ProcessingMode.Local;
                string path = Server.MapPath(@"~\TempFiles");
                // If directory does not exist, create it.
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }

                //if (Session["lang"].ToString() == "arb") { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\Invoice2arb.rdlc"); }
                //else { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\Invoice2arb.rdlc"); }
                if (Session["lang"].ToString() == "arb") { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\InvoiceFashionReceipt80mm.rdlc"); }
                else { reportViewer.LocalReport.ReportPath = Server.MapPath(@"~\Reports\InvoiceFashionReceipt80mm.rdlc"); }
                var rst = db.Database.SqlQuery<PrintInvoice>(sql,
                    new SqlParameter("@StoreNo", storecode.Trim()),
                    new SqlParameter("@PosNo", posno),
                    new SqlParameter("@InvoiceNo", maxInvNo.Value)).ToList();
                if (rst.Count == 0)
                {
                    return Json("DataNotFound", JsonRequestBehavior.AllowGet);
                }
            POS.Models.PrintInvoice.PrepareDiscountPrint(rst);
                ReportDataSource reportDataSource = new ReportDataSource();
                reportDataSource.Name = "DataSet1";
                reportDataSource.Value = rst;
                reportViewer.LocalReport.DataSources.Add(reportDataSource);

                // Example: Creating a report parameter and setting its value
                ReportParameter reportParameter = new ReportParameter("ReportParameter1", "RePrint");
                // Add the parameters to the report
                reportViewer.LocalReport.SetParameters(new ReportParameter[] { reportParameter });

                //Byte
                Warning[] warnings;
                string[] streamids;
                string mimeType, encoding, filenameExtension;
                byte[] bytes = reportViewer.LocalReport.Render("Pdf", null, out mimeType, out encoding, out filenameExtension, out streamids, out warnings);
                //File
                string FileName = "Invoice.pdf";
                //string FileName = reprintFileName;
                string FilePath = HttpContext.Server.MapPath(@"~\TempFiles\") + FileName;
                //create and set PdfReader
                PdfReader reader = new PdfReader(bytes);
                FileStream output = new FileStream(FilePath, FileMode.Create);
                string Agent = HttpContext.Request.Headers["User-Agent"].ToString();
                //create and set PdfStamper
                PdfStamper pdfStamper = new PdfStamper(reader, output, '0', true);

                if (Agent.Contains("Firefox"))
                    pdfStamper.JavaScript = "var res = app.loaded('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);');";
                else
                    pdfStamper.JavaScript = "var res = app.setTimeOut('var pp = this.getPrintParams();pp.interactive = pp.constants.interactionLevel.full;this.print(pp);', 200);";

                pdfStamper.FormFlattening = false;
                pdfStamper.Close();
                reader.Close();
                POS.Services.InvoiceReprintAudit.Record(maxInvNo.Value, loginUser, storecode);

            }
            return Json("success", JsonRequestBehavior.AllowGet);
        }

        // GET: Dashboard/BindInvoice
        [HttpGet]
        public ActionResult BindAllInvoice(string storecode, short posno)
        {
            if (Session["UserName"] == null)
            {
                return Json(
                    "SessionExpired",
                    JsonRequestBehavior.AllowGet
                );
            }

            bool isAdmin = IsAdminUser();

            string loginUser = Convert.ToString(
                Session["UserName"]
            ).Trim();
           

            if (!isAdmin)
            {
                storecode = Convert.ToString(
                    Session["Storeno"]
                    ?? Session["StoreCode"]
                    ?? string.Empty
                ).Trim();

                short loginPosNo;

                if (!short.TryParse(
                    Convert.ToString(Session["Posno"]),
                    out loginPosNo))
                {
                    loginPosNo = 0;
                }

                posno = loginPosNo;
            }
            var result = _unitOfWork.GetRepositoryInstance<POS_DayMast>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno && (
                isAdmin
                || x.Ds_Cashier == loginUser
            )).OrderByDescending(x => x.Ds_DateNo)
        .ThenByDescending(x => x.Ds_InvoiceNo)
        .ToList();
                
               
            if (result.Count == 0)
            {
                return Json("DataNotFound", JsonRequestBehavior.AllowGet);
            }

            return Json(result, JsonRequestBehavior.AllowGet);
           
        }

        // GET: Dashboard/BindInvoice
        [HttpGet]
        public ActionResult BindPreviousInvoice(string storecode, short posno, int RetInvno)
        {

            var retinvamt = _unitOfWork.GetRepositoryInstance<POS_DayMast>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno && x.Ds_InvoiceNo == RetInvno).FirstOrDefault();
            var retamt = retinvamt.Ds_RetAmt;
            var dscancel = retinvamt.Ds_Cancel;
            if (retamt == 0 && dscancel == 0)
            {
                var result = _unitOfWork.GetRepositoryInstance<POS_DayTran>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno && x.Ds_InvoiceNo == RetInvno).OrderBy(x => x.Sno).ToList();
                if (result != null)
                {
                    return Json(result, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(result, JsonRequestBehavior.AllowGet);
                }
            }
            else { return Json("This Invoice is not Valid for Return", JsonRequestBehavior.AllowGet); }


        }
        // GET: Dashboard/BindShiftNo
        [HttpGet]
        public ActionResult BindShiftNo(string storecode, short posno)
        {
            int? MaxShiftNo = _unitOfWork.GetRepositoryInstance<POS_DaySummary>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Max(u => (int?)u.Ds_RecNo);
            if (MaxShiftNo != null) { MaxShiftNo = (int.Parse(MaxShiftNo.ToString()) + 1); } else { MaxShiftNo = 1; }
            if (MaxShiftNo != null)
            {
                return Json(MaxShiftNo, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(MaxShiftNo, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Dashboard/BindInvNo
        [HttpGet]
        public ActionResult BindInvNo(string storecode, short posno)
        {
            int? MaxInvNo = _unitOfWork.GetRepositoryInstance<POS_DayMast>().GetListParameter(x => x.Store_No == storecode.Trim() && x.Ds_PosNo == posno).Max(u => (int?)u.Ds_InvoiceNo);
            if (MaxInvNo != null) { MaxInvNo = (int.Parse(MaxInvNo.ToString()) + 1); } else { MaxInvNo = 1; }
            if (MaxInvNo != null)
            {
                return Json(MaxInvNo, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(MaxInvNo, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Dashboard/BindCustomerNo
        [HttpGet]
        public ActionResult BindCustomerNo(int Custno)
        {
            //var Customer = _unitOfWork.GetRepositoryInstance<POS_ShareHolder>().GetListParameter(x => x.Custno == Custno).FirstOrDefault();
            var Customer = _unitOfWork.GetRepositoryInstance<POS_ShareHolder>().GetListParameter(x => x.MobileNo == Custno.ToString()).FirstOrDefault();
            CustomerViewModel customerViewModel = new CustomerViewModel();
            if (Customer != null)
            {
                customerViewModel.Customerno = Custno.ToString();
                customerViewModel.Customername = Customer.CustomerName;
                customerViewModel.amt = Customer.Purchaseamt;
                customerViewModel.MobileNo = Customer.MobileNo;
                return Json(customerViewModel, JsonRequestBehavior.AllowGet);
            }
            return Json(customerViewModel, JsonRequestBehavior.AllowGet);

        }
        // GET: Dashboard/ItemSearch
        [HttpGet]
        public ActionResult ItemSearch(string storecode)
        {
            var result = db.Database.SqlQuery<ItemSearchViewModel>(@"SELECT P.SaleLast Product_SalePrice, P.BarCode, I.Product_No, I.Product_NameEng, I.Product_NameArb, U.UOM, U.UOM_AR, P.Packing, I.Store_No, I.SUPP_NAME FROM POS_ITEM I INNER JOIN POS_ItemPacking P ON I.Product_No = P.Product_No INNER JOIN POS_UOM U ON P.UnitID = U.UOM_ID ORDER BY P.Product_No").ToList();
            if (result != null)
            {

                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }
        // GET: Dashboard/ItemBarcodeSearch
        [HttpGet]
        public ActionResult ItemBarcodeSearch(string storecode, string seacrh)
        {
            //var result = db.Database.SqlQuery<ItemSearchViewModel>(@"SELECT Product_SalePrice, BarCode, Product_No, Product_NameEng, Product_NameArb, Store_No, SUPP_NAME FROM     POS_ITEM where Store_No= '" + storecode.Trim() + "' and BarCode like '%" + seacrh.Trim() + "%'").ToList();

            var result = db.Database.SqlQuery<ItemSearchViewModel>(@"SELECT P.SaleLast Product_SalePrice, P.BarCode, I.Product_No, I.Product_NameEng, I.Product_NameArb, U.UOM, U.UOM_AR, P.Packing, I.Store_No, I.SUPP_NAME FROM POS_ITEM I INNER JOIN POS_ItemPacking P ON I.Product_No = P.Product_No INNER JOIN POS_UOM U ON P.UnitID = U.UOM_ID WHERE P.BarCode LIKE '%" + seacrh.Trim() + "%' OR I.Product_NameArb LIKE '%" + seacrh.Trim() + "%' OR I.Product_NameEng LIKE '%" + seacrh.Trim() + "%' ORDER BY P.Product_No").ToList();
            if (result != null)
            {

                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }
        // GET: Dashboard/GetLabour
        [HttpGet]
        public ActionResult GetLabour(string storecode, int Labourid)
        {

            var result = _unitOfWork.GetRepositoryInstance<POS_lebor>().GetListParameter(x => x.leborno == Labourid).FirstOrDefault();
            if (result != null)
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }
        // POST: Dashboard/SaveLabour
        [HttpPost]
        public ActionResult SaveLabour(leborTranViewModel retInvViewModel)
        {
            //var pic = System.Web.HttpContext.Current.Request.Files["Image"];
            POS_leborTran listitem = new POS_leborTran();
            var date = DateTime.Now.ToString("yyyy-MM-dd");
            var dateno = DateTime.Now.ToString("yyyyMMdd");
            listitem.Ds_Date = DateTime.Now;
            listitem.Ds_DateNo = dateno;
            listitem.leborname = retInvViewModel.leborname;
            listitem.leborno = retInvViewModel.leborno;
            listitem.leborAmt = retInvViewModel.leborAmt;
            listitem.Ds_RecNo = retInvViewModel.Ds_RecNo;
            listitem.Ds_Zflag = 0;
            listitem.Comment = "";
            listitem.Transfer_State = 0;
            listitem.Store_no = retInvViewModel.Store_no;
            listitem.UserNo = retInvViewModel.UserNo;
            listitem.UserName = retInvViewModel.UserName;
            int? max = _unitOfWork.GetRepositoryInstance<POS_leborTran>().GetListParameter(i => i.Store_no == retInvViewModel.Store_no).Max(u => (int?)u.TranNo);
            if (max != null) { listitem.TranNo = (int.Parse(max.ToString()) + 1); }
            else
            { listitem.TranNo = 1; }
            _unitOfWork.GetRepositoryInstance<POS_leborTran>().Insert(listitem);
            var message = "Success";
            return Json(message, JsonRequestBehavior.AllowGet);
        }
        // Post: Dashboard/CheckingPwd
        [HttpPost]
        public ActionResult CheckingPwd(string storecode, short posno, string password, int Sno, string Username, int shift, string Userid)
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;
            if (Username == "REDACTED_USER" && password == "REDACTED_PASSWORD")
            {
                var message = "Success";
                return Json(message, JsonRequestBehavior.AllowGet);
            }
            else
            {
                var pwdvalue = Cryptography.Encrypt(password);
                var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(x => x.UserPass == password && x.UserName == Username).FirstOrDefault();
                if (user != null)
                {
                    var message = "Success";
                    return Json(message, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    var message = "Not Data Found";
                    return Json(message, JsonRequestBehavior.AllowGet);
                }
            }
        }
        [HttpGet]
        public ActionResult BindCompany(string store, short posno)
        {
            store = (store ?? "").Trim();

            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(store) ||
                posno <= 0)
            {
                Response.StatusCode = 400;
                Response.TrySkipIisCustomErrors = true;

                return Json(new
                {
                    success = false,
                    message = "Invalid Store Code or POS number."
                }, JsonRequestBehavior.AllowGet);
            }
            if (ModelState.IsValid)
            {
                CompanyInfo model = new CompanyInfo();
                var result = _unitOfWork.GetRepositoryInstance<POS_AppCompany>().GetListParameter(i => i.Store_Code == store && i.PosNo == posno).FirstOrDefault();
                var result1 = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetListParameter(i => i.store_code == store && i.PosNo == posno).FirstOrDefault();
                if (result == null || result1 == null)
                {
                    Response.StatusCode = 404;
                    Response.TrySkipIisCustomErrors = true;

                    return Json(new
                    {
                        success = false,
                        message = result == null
                            ? "Company record missing for Store " + store +
                              ", POS " + posno + "."
                            : "Setup record missing for Store " + store +
                              ", POS " + posno + "."
                    }, JsonRequestBehavior.AllowGet);
                }
                if (result != null && result1 != null)
                {
                    model.CompanyName = result.CompanyName;
                    model.CompanyNameArb = result.CompanyNameArb;
                    model.Address1 = result.Address1;
                    model.AddressArb1 = result.AddressArb1;
                    model.Store_Code = result.Store_Code;
                    model.BranchName = result.BranchName;
                    model.BranchNameArb = result.BranchNameArb;
                    model.Phone = result.Phone;
                    model.Whatsapp_no = result.Whatsapp_no;
                    model.Email = result.Email;
                    model.PosNo = posno;
                    model.Image1 = result.Image1;
                    model.Image2 = result.Image2;
                    model.QtyLimit = result1.QtyLimit;
                    model.LastInv = result1.LastInv;
                    model.SHolderLimit = result1.SHolderLimit;
                    model.ServerPath = result1.ServerPath;
                    model.PriceLimit = result1.PriceLimit;
                    model.ServerDatabase = result1.ServerDatabase;
                    model.CustBal_Ans = result1.CustBal_Ans;
                    model.ArabicInv = result1.ArabicInv;
                    model.ServerIP = result1.ServerIP;
                    model.ServerPWD = result1.ServerPWD;
                    model.InvMes1 = result1.InvMes1;
                    model.InvMes2 = result1.InvMes2;
                    model.PoleYn = result1.PoleYn;
                    model.PolePort = result1.PolePort;
                    model.PoleMes1 = result1.PoleMes1;
                    model.PrinterType = result1.PrinterType;
                    model.ReprintInv = result1.ReprintInv;
                    model.Opencash = result1.Opencash;
                    model.itemcancel = result1.itemcancel;
                    model.invoice_cancel = result1.invoice_cancel;
                    model.hold1 = result1.hold1;
                    model.hold2 = result1.hold2;
                    model.hold3 = result1.hold3;
                    model.Prefix = result1.Prefix;
                    model.BARCODE_TYPE_CODE = result1.BARCODE_TYPE_CODE;
                    model.ValidityDays = result1.ValidityDays;
                    model.Price_Check = result1.Price_Check;
                    model.Invoice_type = result.Invoice_type;
                    model.Stock = result1.Stock;
                    model.AllowFullDiscount = result1.AllowFullDiscount ?? "N";
                    model.PerItemDiscountInGrid = result1.PerItemDiscountInGrid ?? "N";
                    model.AskPwdForInvoiceReprint = result1.AskPwdForInvoiceReprint ?? "Y";
                }
                return new JsonResult
                {
                    Data = model,
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet,
                    MaxJsonLength = 32 * 1024 * 1024 // 32 MB
                };
            }
            return View();
        }
        public byte[] ConvertToBytes(HttpPostedFileBase image)
        {
            byte[] imageBytes = null;
            BinaryReader reader = new BinaryReader(image.InputStream);
            imageBytes = reader.ReadBytes((int)image.ContentLength);
            return imageBytes;
        }
        // POST: Dashboard/SaveCompany
        [HttpPost]
        public ActionResult SaveCompany(CompanyInfo formvalue, HttpPostedFileBase files)
        {
            string allowFullDiscount = string.IsNullOrWhiteSpace(formvalue == null ? null : formvalue.AllowFullDiscount)
                ? "N" : formvalue.AllowFullDiscount.Trim().ToUpperInvariant();
            if (allowFullDiscount != "Y" && allowFullDiscount != "N")
                return new HttpStatusCodeResult(400, "Allow Full Discount must be Y or N.");

            string perItemDiscountInGrid = string.IsNullOrWhiteSpace(formvalue == null ? null : formvalue.PerItemDiscountInGrid)
                ? "N" : formvalue.PerItemDiscountInGrid.Trim().ToUpperInvariant();
            if (perItemDiscountInGrid != "Y" && perItemDiscountInGrid != "N")
                return new HttpStatusCodeResult(400, "Per Item Discount in Grid must be Y or N.");

            string askPwdForInvoiceReprint = string.IsNullOrWhiteSpace(formvalue == null ? null : formvalue.AskPwdForInvoiceReprint)
                ? "Y" : formvalue.AskPwdForInvoiceReprint.Trim().ToUpperInvariant();
            if (askPwdForInvoiceReprint != "Y" && askPwdForInvoiceReprint != "N")
                return new HttpStatusCodeResult(400, "Ask Pwd For Invoice Reprint must be Y or N.");

            if (formvalue == null || (formvalue.InvMes1 ?? "").Length > 1000 || (formvalue.InvMes2 ?? "").Length > 1000)
                return new HttpStatusCodeResult(400, "Each invoice message may contain up to 1000 characters.");

            CompanyInfo model = new CompanyInfo();
            //var pic = System.Web.HttpContext.Current.Request.Files["MyImages"];
            if (Session["UserName"] == null) { RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            ViewBag.spinner = "0";
            ViewBag.Message = string.Empty;
            POS_AppCompany listitem = new POS_AppCompany();
            HttpPostedFileBase file1 = Request.Files["file1"];
            HttpPostedFileBase file2 = Request.Files["file2"];

            if (file1.ContentLength > 0)
            {
                imageBytes = ConvertToBytes(file1);

                listitem.Image1 = imageBytes;
            }
            if (file2.ContentLength > 0)
            {
                imageBytes2 = ConvertToBytes(file2);
                listitem.Image2 = imageBytes2;
            }
            //listitem.Image1 = formvalue.Image1;
            listitem.CompanyName = formvalue.CompanyName;
            listitem.CompanyNameArb = formvalue.CompanyNameArb;
            listitem.Address1 = formvalue.Address1;
            listitem.AddressArb1 = formvalue.AddressArb1;
            listitem.Store_Code = formvalue.Store_Code;
            listitem.Store_Name = formvalue.BranchName;
            listitem.BranchName = formvalue.BranchName;
            listitem.BranchNameArb = formvalue.BranchNameArb;
            listitem.Phone = formvalue.Phone;
            listitem.Whatsapp_no = formvalue.Whatsapp_no;
            listitem.Email = formvalue.Email;
            listitem.PosNo = formvalue.PosNo;
            listitem.Invoice_type = formvalue.Invoice_type;
            var result = _unitOfWork.GetRepositoryInstance<POS_AppCompany>().GetFirstorDefaultByParameter(x => x.Store_Code == formvalue.Store_Code && x.PosNo == formvalue.PosNo);
            if (result == null)
            {
                _unitOfWork.GetRepositoryInstance<POS_AppCompany>().Insert(listitem);
            }
            else
            {
                _unitOfWork.GetRepositoryInstance<POS_AppCompany>().UpdateByWhereClause((x => x.Store_Code == result.Store_Code && x.PosNo == result.PosNo), (y) =>
                {
                    if (file1.ContentLength > 0)
                    {
                        y.Image1 = imageBytes;
                    }
                    if (file2.ContentLength > 0)
                    {
                        y.Image2 = imageBytes2;
                    }
                    y.CompanyName = formvalue.CompanyName;
                    y.CompanyNameArb = formvalue.CompanyNameArb;
                    y.Address1 = formvalue.Address1;
                    y.AddressArb1 = formvalue.AddressArb1;
                    //y.Store_Code = formvalue.Store_Code;
                    y.Store_Name = formvalue.BranchName;
                    y.BranchName = formvalue.BranchName;
                    y.BranchNameArb = formvalue.BranchNameArb;
                    y.Phone = formvalue.Phone;
                    y.Whatsapp_no = formvalue.Whatsapp_no;
                    y.Email = formvalue.Email;
                    y.PosNo = formvalue.PosNo;
                    y.Invoice_type = formvalue.Invoice_type;
                });
            }

            POS_AppSetup listitem1 = new POS_AppSetup();
            listitem1.PoleYn = formvalue.PoleYn;
            listitem1.PolePort = formvalue.PolePort;
            listitem1.PoleMes1 = formvalue.PoleMes1;
            listitem1.PrinterType = formvalue.PrinterType;
            listitem1.InvMes1 = formvalue.InvMes1;
            listitem1.InvMes2 = formvalue.InvMes2;
            listitem1.ServerDatabase = formvalue.ServerDatabase;
            listitem1.ServerPath = formvalue.ServerPath;
            listitem1.QtyLimit = formvalue.QtyLimit;
            listitem1.PriceLimit = formvalue.PriceLimit;
            listitem1.SHolderLimit = formvalue.SHolderLimit;
            listitem1.ArabicInv = formvalue.ArabicInv;
            listitem1.CustBal_Ans = formvalue.CustBal_Ans;
            listitem1.ServerIP = formvalue.ServerIP;
            listitem1.LastInv = formvalue.LastInv;
            listitem1.Opencash = formvalue.Opencash;
            listitem1.itemcancel = formvalue.itemcancel;
            listitem1.hold1 = formvalue.hold1.ToUpper();
            listitem1.hold2 = formvalue.hold2.ToUpper();
            listitem1.hold3 = formvalue.hold3.ToUpper();
            listitem1.ReprintInv = formvalue.ReprintInv;
            listitem1.PosNo = formvalue.PosNo;
            listitem1.Prefix = formvalue.Prefix;
            listitem1.BARCODE_TYPE_CODE = formvalue.BARCODE_TYPE_CODE;
            listitem1.invoice_cancel = formvalue.invoice_cancel;
            listitem1.store_code = formvalue.Store_Code;
            listitem1.Price_Check = formvalue.Price_Check.ToUpper();
            listitem1.ValidityDays = formvalue.ValidityDays;
            listitem1.ServerPWD = formvalue.ServerPWD;
            listitem1.Stock = formvalue.Stock;
            listitem1.AllowFullDiscount = allowFullDiscount;
            listitem1.PerItemDiscountInGrid = perItemDiscountInGrid;
            listitem1.AskPwdForInvoiceReprint = askPwdForInvoiceReprint;
            var result1 = _unitOfWork.GetRepositoryInstance<POS_AppSetup>().GetFirstorDefaultByParameter(x => x.store_code == formvalue.Store_Code && x.PosNo == formvalue.PosNo);
            if (result1 == null)
            {
                _unitOfWork.GetRepositoryInstance<POS_AppSetup>().Insert(listitem1);
            }
            else
            {
                _unitOfWork.GetRepositoryInstance<POS_AppSetup>().UpdateByWhereClause((x => x.store_code == result.Store_Code && x.PosNo == result.PosNo), (y) =>
                {
                    y.PoleYn = formvalue.PoleYn;
                    y.PolePort = formvalue.PolePort;
                    y.PoleMes1 = formvalue.PoleMes1;
                    y.PrinterType = formvalue.PrinterType;
                    y.InvMes1 = formvalue.InvMes1;
                    y.InvMes2 = formvalue.InvMes2;
                    y.ServerDatabase = formvalue.ServerDatabase;
                    y.ServerPath = formvalue.ServerPath;
                    y.QtyLimit = formvalue.QtyLimit;
                    y.PriceLimit = formvalue.PriceLimit;
                    y.SHolderLimit = formvalue.SHolderLimit;
                    y.ArabicInv = formvalue.ArabicInv;
                    y.CustBal_Ans = formvalue.CustBal_Ans;
                    y.ServerIP = formvalue.ServerIP;
                    y.LastInv = formvalue.LastInv;
                    y.Opencash = formvalue.Opencash;
                    y.itemcancel = formvalue.itemcancel;
                    y.hold1 = formvalue.hold1.ToUpper();
                    y.hold2 = formvalue.hold2.ToUpper();
                    y.hold3 = formvalue.hold3.ToUpper();
                    y.ReprintInv = formvalue.ReprintInv;
                    //y.PosNo = formvalue.PosNo;
                    y.Prefix = formvalue.Prefix;
                    y.BARCODE_TYPE_CODE = formvalue.BARCODE_TYPE_CODE;
                    y.invoice_cancel = formvalue.invoice_cancel;
                    //y.store_code = formvalue.Store_Code;
                    y.Price_Check = formvalue.Price_Check.ToUpper();
                    y.ValidityDays = formvalue.ValidityDays;
                    y.ServerPWD = formvalue.ServerPWD;
                    y.Stock =  formvalue.Stock;
                    y.AllowFullDiscount = allowFullDiscount;
                    y.PerItemDiscountInGrid = perItemDiscountInGrid;
                    y.AskPwdForInvoiceReprint = askPwdForInvoiceReprint;
                });
            }
            //return RedirectToAction("Index", "Dashboard");
            var message = "Success";
            return Json(message, JsonRequestBehavior.AllowGet);
        }


        //Any sale price conversion here
        protected string SalePriceConverter(string SalePrice)
        {
            string Value2 = string.Empty;
            string y = SalePrice;
            int i;
            decimal d;
            if (Int32.TryParse(y, out i))
            {
                Value2 = y;
            }
            else if (decimal.TryParse(y, out d))
            {
                Value2 = (Convert.ToDouble(y) * 1000).ToString();
            }
            string Amtv = Value2;
            double iTemp = Convert.ToDouble(Amtv); // Remove the leading zeros
            Amtv = Convert.ToString(iTemp);
            var lastdigit = Amtv.Substring(Amtv.Length - 1);
            int lastvalue = Convert.ToInt32(lastdigit);
            if ((lastvalue >= 0) && (lastvalue <= 2))
            {
                if (Amtv.Length == 1) { Amtv = "0"; }
                else
                {
                    Amtv = Amtv.Remove(Amtv.Length - 1);
                }
                Amtv = Amtv.Insert(Amtv.Length, "0");
                Amtv = (Convert.ToDouble(Amtv) / 1000).ToString();
                // Amtv = Amtv.Insert(Amtv.Length, "0");
                double z = Convert.ToDouble(Amtv);
                string k = z.ToString("#0.000");
                Amtv = k;
            }
            else if ((lastvalue >= 3) && (lastvalue <= 7))
            {
                if (Amtv.Length == 1) { Amtv = "0"; }
                else
                {
                    Amtv = Amtv.Remove(Amtv.Length - 1);
                }
                Amtv = Amtv.Insert(Amtv.Length, "5");
                Amtv = (Convert.ToDouble(Amtv) / 1000).ToString();
                double z = Convert.ToDouble(Amtv);
                string k = z.ToString("#0.000");
                Amtv = k;
            }
            else if ((lastvalue >= 8) && (lastvalue <= 9))
            {
                if (Amtv.Length == 1) { Amtv = "0"; }
                else
                {
                    Amtv = Amtv.Remove(Amtv.Length - 1);
                }
                Amtv = (Convert.ToDecimal(Amtv) + 1).ToString();
                Amtv = Amtv.Insert(Amtv.Length, "0");
                Amtv = (Convert.ToDouble(Amtv) / 1000).ToString();
                // Amtv = Amtv.Insert(Amtv.Length, "0");
                double z = Convert.ToDouble(Amtv);
                string k = z.ToString("#0.000");
                Amtv = k;
            }
            return Amtv;
        }
        protected void PrintRdlc()
        {
            try
            {
                LocalReport localReport = new LocalReport();
                localReport.ReportPath = Server.MapPath("~/Reports/Cashdrawer.rdlc");

                PrintToPrinter(localReport);
            }
            catch (Exception ex)
            {
                //  MessageBox.Show(ex.InnerException.ToString());
            }
        }
        private static List<Stream> m_streams;
        private static int m_currentPageIndex = 0;
        public static void PrintToPrinter(LocalReport report)
        {
            Export(report);
        }
        public static void Export(LocalReport report, bool print = true)
        {
            string deviceInfo =
             @"<DeviceInfo>
                <OutputFormat>EMF</OutputFormat>
                <PageWidth>3.5in</PageWidth>
                <PageHeight>8.3in</PageHeight>
                <MarginTop>0in</MarginTop>
                <MarginLeft>0.1in</MarginLeft>
                <MarginRight>0.1in</MarginRight>
                <MarginBottom>0in</MarginBottom>
            </DeviceInfo>";
            Warning[] warnings;
            m_streams = new List<Stream>();
            report.Render("Image", deviceInfo, CreateStream, out warnings);
            foreach (Stream stream in m_streams)
                stream.Position = 0;

            if (print)
            {
                Print();
            }
        }
        public static void Print()
        {
            if (m_streams == null || m_streams.Count == 0)
                throw new Exception("Error: no stream to print.");
            PrintDocument printDoc = new PrintDocument();
            if (!printDoc.PrinterSettings.IsValid)
            {
                throw new Exception("Error: cannot find the default printer.");
            }
            else
            {
                printDoc.PrintPage += new PrintPageEventHandler(PrintPage);
                m_currentPageIndex = 0;
                printDoc.Print();
            }
        }
        public static Stream CreateStream(string name, string fileNameExtension, Encoding encoding, string mimeType, bool willSeek)
        {
            Stream stream = new MemoryStream();
            m_streams.Add(stream);
            return stream;
        }
        public static void PrintPage(object sender, PrintPageEventArgs ev)
        {
            Metafile pageImage = new
               Metafile(m_streams[m_currentPageIndex]);

            // Adjust rectangular area with printer margins.
            Rectangle adjustedRect = new Rectangle(
                ev.PageBounds.Left - (int)ev.PageSettings.HardMarginX,
                ev.PageBounds.Top - (int)ev.PageSettings.HardMarginY,
                ev.PageBounds.Width,
                ev.PageBounds.Height);

            // Draw a white background for the report
            ev.Graphics.FillRectangle(Brushes.White, adjustedRect);

            // Draw the report content
            ev.Graphics.DrawImage(pageImage, adjustedRect);

            // Prepare for the next page. Make sure we haven't hit the end.
            m_currentPageIndex++;
            ev.HasMorePages = (m_currentPageIndex < m_streams.Count);
        }
        public static void DisposePrint()
        {
            if (m_streams != null)
            {
                foreach (Stream stream in m_streams)
                    stream.Close();
                m_streams = null;
            }
        }


    }
}
