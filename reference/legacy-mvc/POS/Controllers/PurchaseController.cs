using Microsoft.Reporting.WebForms;
using POS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace POS.Controllers
{
    public class PurchaseController : Controller
    {
        private string connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["POSReportDB"].ConnectionString;

        private POSDBMEntities db;
        string lang;
        public PurchaseController()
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
        // GET: Purchase
        public ActionResult Index()
        {
            if (Session["UserName"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            string lang = GetSessionValue();

            bool isAdmin =
                User.IsInRole("Admin") ||
                User.IsInRole("SuperAdmin") ||
                string.Equals(
                    Convert.ToString(Session["usertype"]),
                    "Admin",
                    StringComparison.OrdinalIgnoreCase
                );

            string storeCode =
                Convert.ToString(Session["StoreCode"] ?? "");

            string storeName =
                Convert.ToString(Session["StoreName"] ?? "");

            ViewBag.IsAdmin = isAdmin;

            // Admin khud store select karega
            ViewBag.StoreCode = isAdmin ? "" : storeCode;
            ViewBag.StoreName = isAdmin ? "" : storeName;

            ViewBag.lang = lang;
            setlang(lang);

            return View();
        }


        [HttpGet]
        public JsonResult GetStoreByCode(string storeCode)
        {
            if (string.IsNullOrWhiteSpace(storeCode))
            {
                return Json(new
                {
                    success = false,
                    message = "Enter store code."
                }, JsonRequestBehavior.AllowGet);
            }

            string code = storeCode.Trim();

            var store = db.POS_Stores_definition
                .Where(x => x.Store_Code == code)
                .Select(x => new
                {
                    StoreCode = x.Store_Code,
                    StoreName = x.Store_Name
                })
                .FirstOrDefault();

            if (store == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Store not found."
                }, JsonRequestBehavior.AllowGet);
            }

            return Json(new
            {
                success = true,
                storeCode = store.StoreCode,
                storeName = store.StoreName
            }, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public JsonResult SearchStores(string code, string name)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            code = Convert.ToString(code ?? string.Empty).Trim();
            name = Convert.ToString(name ?? string.Empty).Trim();

            try
            {
                var rawStores = db.POS_Stores_definition
                    .Where(x => (code == "" || x.Store_Code.Contains(code))
                             && (name == "" || x.Store_Name.Contains(name)))
                    .Select(x => new
                    {
                        StoreCode = x.Store_Code,
                        StoreName = x.Store_Name
                    })
                    .ToList();

                var stores = rawStores
                    .Select(x => new
                    {
                        storeCode = Convert.ToString(x.StoreCode ?? string.Empty).Trim(),
                        storeName = Convert.ToString(x.StoreName ?? string.Empty).Trim()
                    })
                    .Where(x => x.storeCode != "")
                    .OrderBy(x =>
                    {
                        int numericCode;
                        return int.TryParse(x.storeCode, out numericCode)
                            ? numericCode
                            : int.MaxValue;
                    })
                    .ThenBy(x => x.storeCode)
                    .ToList();

                return Json(new { success = true, stores = stores }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult Index(InventoryTransViewModel model)
        {
            try
            {

                if (Session["UserName"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "Session expired. Please login again."
                    });
                }

                if (model == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Invalid purchase data."
                    });
                }
                string userType =
    Convert.ToString(
        Session["usertype"] ?? ""
    ).Trim();

                bool isAdmin =
                    User.IsInRole("Admin") ||
                    User.IsInRole("SuperAdmin") ||
                    userType.Equals(
                        "Admin",
                        StringComparison.OrdinalIgnoreCase
                    ) ||
                    userType.Equals(
                        "SuperAdmin",
                        StringComparison.OrdinalIgnoreCase
                    );

                string storeCode;

                if (isAdmin)
                {
                    /*
                       Admin ke liye screen par selected store use hoga.
                    */
                    storeCode =
                        Convert.ToString(
                            model.StoreCode ?? ""
                        ).Trim();
                }
                else
                {
                    /*
                       Manager / Cashier ke liye request ka StoreCode
                       trust nahi karna. Login session store hi use hoga.
                    */
                    storeCode =
                        Convert.ToString(
                            Session["StoreCode"] ?? ""
                        ).Trim();
                }

                if (string.IsNullOrWhiteSpace(storeCode))
                {
                    return Json(new
                    {
                        success = false,
                        message = isAdmin
                            ? "Please select Store Code."
                            : "Login Store Code is missing. Please login again."
                    });
                }

                var selectedStore =
                    db.POS_Stores_definition
                      .FirstOrDefault(
                          x => x.Store_Code == storeCode
                      );

                if (selectedStore == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Invalid Store Code."
                    });
                }

                string storeName =
                    Convert.ToString(
                        selectedStore.Store_Name ?? ""
                    ).Trim();

                if (string.IsNullOrWhiteSpace(storeName))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Store Name not found for selected Store Code."
                    });
                }



                if (model.listDetailViewModel == null ||
           !model.listDetailViewModel.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = "No items found to save."
                    });
                }

                //            string storeCode =
                //                Convert.ToString(model.StoreCode ?? "").Trim();

                //            if (string.IsNullOrWhiteSpace(storeCode))
                //            {
                //                return Json(new
                //                {
                //                    success = false,
                //                    message = "Store Code is required."
                //                });
                //            }

                //            var selectedStore = db.POS_Stores_definition
                //.FirstOrDefault(x => x.Store_Code == storeCode);

                //if (selectedStore == null)
                //{
                //    return Json(new
                //    {
                //        success = false,
                //        message = "Invalid Store Code."
                //    });
                //}

                //string storeName =
                //    Convert.ToString(selectedStore.Store_Name ?? "");



                string lang = GetSessionValue();
                //DateTime now = DateTime.Now;
                //var date = now.ToString("yyyy-MM-dd");
                //string time = now.ToString("hh:mm");
                //int dateno = int.Parse(now.ToString("yyyyMMdd"));

                //***************05-10-2026*************//
                DateTime transactionDate;

                string selectedDate = string.IsNullOrWhiteSpace(model.Tran_Date)
                    ? model.Ds_Date
                    : model.Tran_Date;

                string[] acceptedFormats =
                {
    "dd-MM-yyyy",
    "yyyy-MM-dd",
    "dd/MM/yyyy"
};

                if (!DateTime.TryParseExact(
                        (selectedDate ?? "").Trim(),
                        acceptedFormats,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out transactionDate)
                    || transactionDate.Year < 1753)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Enter a valid Gregorian transaction date."
                    });
                }

                DateTime now = DateTime.Now;

                string date = transactionDate.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture);

                string time = now.ToString(
                    "HH:mm", CultureInfo.InvariantCulture);

                int dateno = int.Parse(
                    transactionDate.ToString(
                        "yyyyMMdd", CultureInfo.InvariantCulture),
                    CultureInfo.InvariantCulture);

                var cashier = Session["UserName"]?.ToString() ?? "";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SavePurchase", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // ================= PARAMETERS =================
                        cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode;
                        cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar, 150).Value = storeName;

                        cmd.Parameters.AddWithValue("@TransType", model.TransType);
                        cmd.Parameters.AddWithValue("@Ds_TransNo", (object)model.Ds_TransNo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Ds_InvoiceNo", (object)model.Ds_InvoiceNo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@SUPP_CODE", model.SUPP_CODE ?? "");
                        cmd.Parameters.AddWithValue("@SUPP_NAME", model.SUPP_NAME ?? "");
                        cmd.Parameters.AddWithValue("@InvType", model.InvType ?? "");
                        cmd.Parameters.AddWithValue("@NetTotal", model.NetTotal ?? 0);
                        //cmd.Parameters.AddWithValue("@Ds_Date", date);
                        cmd.Parameters.Add("@Ds_Date", SqlDbType.Date).Value = transactionDate.Date;
                        cmd.Parameters.AddWithValue("@UserName", Session["UserName"]?.ToString() ?? "");
                        cmd.Parameters.AddWithValue("@DiscAmt", model.DiscAmt ?? 0);
                        cmd.Parameters.AddWithValue("@DiscPer", model.DiscPer ?? 0);
                        cmd.Parameters.AddWithValue("@FreeAmt", model.FreeAmt ?? 0);
                        cmd.Parameters.AddWithValue("@FreePer", model.FreePer ?? 0);
                        cmd.Parameters.AddWithValue("@NetTotalSale", model.NetTotalSale ?? 0);


                        decimal netTotalWholeSale =
    model.listDetailViewModel
        .Where(x =>
            !string.IsNullOrWhiteSpace(x.Ds_ProdID) &&
            !string.IsNullOrWhiteSpace(x.Ds_BarCode))
        .Sum(x => x.TotalWholeSale ?? 0m);


                        SqlParameter wholeSaleTotalParam = cmd.Parameters.Add("@NetTotalWholeSale", SqlDbType.Decimal);


                        wholeSaleTotalParam.Precision = 18;
                        wholeSaleTotalParam.Scale = 3;
                        wholeSaleTotalParam.Value = netTotalWholeSale;
                        if (model.listDetailViewModel == null || !model.listDetailViewModel.Any())
                        {
                            return Json(new
                            {
                                success = false,
                                message = "No items found to save."
                            });
                        }

                        // ================= DATATABLE =================
                        DataTable dt = new DataTable();

                        dt.Columns.Add("Sno", typeof(int));
                        dt.Columns.Add("Product_CostPrice", typeof(decimal));
                        dt.Columns.Add("Ds_Rate", typeof(decimal));
                        dt.Columns.Add("Ds_Qty", typeof(decimal));
                        dt.Columns.Add("FreeQty", typeof(decimal));
                        dt.Columns.Add("Ds_Total", typeof(decimal));
                        dt.Columns.Add("TotalSale", typeof(decimal));
                        dt.Columns.Add("Ds_BarCode", typeof(string));
                        dt.Columns.Add("Ds_ProdID", typeof(string));
                        dt.Columns.Add("group_code", typeof(string));
                        dt.Columns.Add("Ds_PName", typeof(string));
                        dt.Columns.Add("UOM_ID", typeof(int)).AllowDBNull = true;
                        dt.Columns.Add("NetTotal", typeof(decimal));
                        dt.Columns.Add("costforCal", typeof(decimal));

                        dt.Columns.Add("ProfitPer", typeof(decimal));
                        dt.Columns.Add("WholeSalePrice", typeof(decimal));
                        dt.Columns.Add("TotalWholeSale", typeof(decimal));

                        int i = 1;
                        //foreach (var item in model.listDetailViewModel)
                        //{
                        //    dt.Rows.Add(
                        //        i,
                        //        item.Product_CostPrice,
                        //        item.Ds_Rate,
                        //        item.Ds_Qty,
                        //        item.FreeQty,
                        //        item.Ds_Total,
                        //        item.TotalSale,
                        //        item.Ds_BarCode ?? "",
                        //        item.Ds_ProdID ?? "",
                        //        item.group_code ?? "",
                        //        item.Ds_PName ?? "",
                        //        item.UOM_ID ?? (object)DBNull.Value,
                        //        item.NetTotal,
                        //       item.costforCal,
                        //         item.ProfitPer ?? 0,
                        //         item.WholeSalePrice ?? 0,
                        //         item.TotalWholeSale ?? 0
                        //    );
                        //    i++;
                        //}

                        foreach (var item in model.listDetailViewModel)
                        {
                            dt.Rows.Add(
                                i,
                                item.Product_CostPrice ?? 0,
                                item.Ds_Rate ?? 0,

                                Convert.ToDecimal(item.Ds_Qty ?? 0),
                                Convert.ToDecimal(item.FreeQty ?? 0),

                                item.Ds_Total ?? 0,
                                item.TotalSale ?? 0,

                                item.Ds_BarCode ?? "",
                                item.Ds_ProdID ?? "",
                                item.group_code ?? "",
                                item.Ds_PName ?? "",

                                item.UOM_ID ?? (object)DBNull.Value,
                                item.NetTotal ?? 0,
                                item.costforCal ?? 0,

                                item.ProfitPer ?? 0,
                                item.WholeSalePrice ?? 0,
                                item.TotalWholeSale ?? 0
                            );

                            i++;
                        }

                        SqlParameter tvp = cmd.Parameters.AddWithValue("@Detail", dt);
                        tvp.SqlDbType = SqlDbType.Structured;
                        tvp.TypeName = "POS_PurchaseItemType";

                        // ================= EXECUTE =================
                        conn.Open();
                        string tranNo = string.Empty;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {

                                int success = Convert.ToInt32(reader["Success"]);
                                string message = reader["Message"].ToString();

                                if (success == 1)
                                {
                                    tranNo = reader["TranNo"].ToString();
                                    message = (lang == "arb") ? "تم حفظ عملية الشراء بنجاح" : "Purchase saved successfully";
                                    return Json(new
                                    {
                                        tranNo = tranNo,
                                        success = true,
                                        message = message
                                    });
                                }
                                else
                                {
                                    return Json(new
                                    {
                                        success = false,
                                        message = message   // Duplicate ya error message
                                    });
                                }
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Unknown error" });
            }
            catch (SqlException ex)
            {
                // SQL Error (Duplicate RAISERROR bhi yahan aa sakta hai)
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
        [HttpPost]
        public JsonResult Indexchangetoproc(InventoryTransViewModel InventoryTransviewModel)
        {
            if (InventoryTransviewModel.listDetailViewModel == null || !InventoryTransviewModel.listDetailViewModel.Any())
            {
                return Json(new { success = false, message = "No items to save." });
            }
            if (InventoryTransviewModel.TransType == "New")
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlTransaction transaction = conn.BeginTransaction();

                    try
                    {
                        DataTable dt = new DataTable();
                        SqlDataAdapter adapt = new SqlDataAdapter(@"SELECT 1 FROM POS_PurchaseHd 
                                            WHERE SUPP_CODE=@SUPP
                                            AND Ds_InvoiceNo=@INV
                                            AND Doc_Type=@DOC", conn);

                        adapt.SelectCommand.Transaction = transaction;
                        adapt.SelectCommand.Parameters.AddWithValue("@SUPP", InventoryTransviewModel.SUPP_CODE);
                        adapt.SelectCommand.Parameters.AddWithValue("@INV", InventoryTransviewModel.Ds_InvoiceNo);
                        adapt.SelectCommand.Parameters.AddWithValue("@DOC", "Purchase");
                        adapt.Fill(dt);
                        if (dt.Rows.Count > 0)
                        {
                            transaction.Rollback();
                            return Json(new { success = false, message = "This invoice already exists." });
                        }
                        // ================== HEADER ==================
                        // Get Max TransNo / InvoiceNo
                        int maxTransNo = 0;
                        int maxInvoiceNo = 0;
                        using (SqlCommand cmdMax = new SqlCommand("SELECT ISNULL(MAX(Ds_TransNo), 1000) AS MaxTransNo, ISNULL(MAX(Ds_InvoiceNo), 0) AS MaxInvoiceNo FROM POS_PurchaseHD", conn, transaction))
                        {
                            using (SqlDataReader reader = cmdMax.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    maxTransNo = Convert.ToInt32(reader["MaxTransNo"]);
                                    maxInvoiceNo = Convert.ToInt32(reader["MaxInvoiceNo"]);
                                }
                            }
                        }

                        int dsTransNo = InventoryTransviewModel.Ds_TransNo ?? (maxTransNo + 1);
                        string dsInvoiceNo = dsTransNo.ToString();
                        DateTime now = DateTime.Now;
                        string time = now.ToString("HH:mm");
                        int dateno = int.Parse(now.ToString("yyyyMMdd"));
                        var cashier = Session["UserName"]?.ToString() ?? "";
                        // Insert Header
                        string insertHeader = @"
                    INSERT INTO POS_PurchaseHD 
                    (Doc_Type, Ds_TransNo, Ds_InvoiceNo, SUPP_CODE, SUPP_NAME, Ds_Cashier, NetTotal,    NetTotalWholeSale, Ds_Date, Ds_Time, Ds_DateNo, CreatedAt)
                    VALUES
                    (@DocType, @DsTransNo, @DsInvoiceNo, @SuppCode, @SuppName, @Cashier, @NetTotal, @NetTotalWholeSale, @DsDate, @DsTime, @DsDateNo, @CreatedAt)";

                        using (SqlCommand cmd = new SqlCommand(insertHeader, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@DocType", "Purchase");
                            cmd.Parameters.AddWithValue("@DsTransNo", dsTransNo);
                            cmd.Parameters.AddWithValue("@DsInvoiceNo", dsInvoiceNo);
                            cmd.Parameters.AddWithValue("@SuppCode", InventoryTransviewModel.SUPP_CODE ?? "");
                            cmd.Parameters.AddWithValue("@SuppName", InventoryTransviewModel.SUPP_NAME ?? "");
                            cmd.Parameters.AddWithValue("@Cashier", cashier);
                            cmd.Parameters.AddWithValue("@NetTotal", InventoryTransviewModel.NetTotal ?? 0);
                            cmd.Parameters.AddWithValue("@NetTotalWholeSale", InventoryTransviewModel.NetTotalWholeSale ?? 0);

                            cmd.Parameters.AddWithValue("@DsDate", InventoryTransviewModel.Ds_Date);
                            cmd.Parameters.AddWithValue("@DsTime", time);
                            cmd.Parameters.AddWithValue("@DsDateNo", dateno);
                            cmd.Parameters.AddWithValue("@CreatedAt", now);

                            cmd.ExecuteNonQuery();
                        }

                        // ================== DETAILS ==================
                        string insertDetail = @"   INSERT INTO POS_Purchase (Doc_Type, Ds_TransNo, Ds_InvoiceNo, Ds_ProdID, Ds_BarCode,Ds_PName,Sno, Ds_Qty ,Ds_RetQty,Ds_BalQty, Ds_Rate, Product_CostPrice, Ds_Total,NetTotal, Ds_Date,Ds_Time, Ds_DateNo,Ds_Cashier, SUPP_CODE, SUPP_NAME, CreatedAt,group_code)        VALUES   (@DocType, @DsTransNo, @DsInvoiceNo, @ProdID,@Ds_BarCode, @PName ,@Sno, @Qty ,@Ds_RetQty,@Ds_BalQty, @Rate, @CostPrice, @Total,@NetTotal, @DsDate,@Ds_Time, @Ds_DateNo,@Ds_Cashier, @SUPP_CODE, @SUPP_NAME, @CreatedAt,@group_code)";

                        foreach (var item in InventoryTransviewModel.listDetailViewModel)
                        {
                            using (SqlCommand cmd = new SqlCommand(insertDetail, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Sno", item.Sno);
                                cmd.Parameters.AddWithValue("@DocType", "Purchase");
                                cmd.Parameters.AddWithValue("@DsTransNo", dsTransNo);
                                cmd.Parameters.AddWithValue("@DsInvoiceNo", dsInvoiceNo);
                                cmd.Parameters.AddWithValue("@ProdID", item.Ds_ProdID ?? "");
                                cmd.Parameters.AddWithValue("@Ds_BarCode", item.Ds_BarCode ?? "");
                                cmd.Parameters.AddWithValue("@PName", item.Ds_PName ?? "");
                                cmd.Parameters.AddWithValue("@Qty", item.Ds_Qty);
                                cmd.Parameters.AddWithValue("@Ds_RetQty", 0);
                                cmd.Parameters.AddWithValue("@Ds_BalQty", item.Ds_Qty);
                                cmd.Parameters.AddWithValue("@Rate", item.Ds_Rate);
                                cmd.Parameters.AddWithValue("@CostPrice", item.Product_CostPrice);
                                cmd.Parameters.AddWithValue("@Total", item.Ds_Total);
                                cmd.Parameters.AddWithValue("@NetTotal", InventoryTransviewModel.NetTotal ?? 0);
                                cmd.Parameters.AddWithValue("@DsDate", InventoryTransviewModel.Ds_Date);
                                cmd.Parameters.AddWithValue("@Ds_Time", time);
                                cmd.Parameters.AddWithValue("@Ds_DateNo", dateno);
                                cmd.Parameters.AddWithValue("@Ds_Cashier", cashier);
                                cmd.Parameters.AddWithValue("@SUPP_CODE", InventoryTransviewModel.SUPP_CODE);
                                cmd.Parameters.AddWithValue("@SUPP_NAME", InventoryTransviewModel.SUPP_NAME);
                                cmd.Parameters.AddWithValue("@CreatedAt", now);
                                cmd.Parameters.AddWithValue("@group_code", item.group_code ?? "");


                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return Json(new { success = true, message = "Purchase saved successfully." });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return Json(new { success = false, message = ex.Message });
                    }
                }
            }
            else
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlTransaction transaction = conn.BeginTransaction();

                    try
                    {
                        DateTime now = DateTime.Now;
                        string time = now.ToString("HH:mm");
                        int dateno = int.Parse(now.ToString("yyyyMMdd"));
                        var cashier = Session["UserName"]?.ToString() ?? "";

                        string sql = @"
INSERT INTO POS_PurchaseHD_LOG
(Ds_InvoiceNo, Ds_TransNo, Ds_Date, Ds_Time, Ds_DateNo, Ds_Cashier,
 Transfer_State, SUPP_CODE, SUPP_NAME, Doc_Type, NetTotal,NetTotalWholeSale, EditBy, EditDate)
SELECT Ds_InvoiceNo, Ds_TransNo, Ds_Date, Ds_Time, Ds_DateNo, Ds_Cashier,
       Transfer_State, SUPP_CODE, SUPP_NAME, Doc_Type, NetTotal,NetTotalWholeSale @UserName, @EditDate
FROM POS_PurchaseHD
WHERE Doc_Type='Purchase' AND SUPP_CODE=@SUPP_CODE AND Ds_TransNo=@TransNo;

INSERT INTO POS_Purchase_LOG (Sno, Ds_PosNo, Ds_InvoiceNo, Ds_TransNo, Ds_Date, Ds_Time, Ds_DateNo, Ds_Rate, Ds_Qty, Ds_Total, Ds_Cashier, Ds_BarCode, Ds_ProdID, Transfer_State, sup_no, group_code, Ds_PName, ProfitPer, Ds_CustCode, Ds_Zno, Ds_Zflag, 
                  tran_tr, Ds_Cost, IUC_ID, Store_No, UOM_ID, Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice, Ds_RetFlag, Doc_Type, NetTotal, PayMode1, PayMode2, PayAmt1, PayAmt2, Change, Discount, DiscountAmt, Ds_RetQty, Ds_BalQty, 
                  Ds_PreInvoiceNo, Ds_mobileNo, Ds_CustomerName, Ds_Approv_Code, Ds_Address, DelAddress , EditBy,EditDate)
SELECT Sno, Ds_PosNo, Ds_InvoiceNo, Ds_TransNo, Ds_Date, Ds_Time, Ds_DateNo, Ds_Rate, Ds_Qty, Ds_Total, Ds_Cashier, Ds_BarCode, Ds_ProdID, Transfer_State, sup_no, group_code, Ds_PName, ProfitPer, Ds_CustCode, Ds_Zno, Ds_Zflag, 
                  tran_tr, Ds_Cost, IUC_ID, Store_No, UOM_ID, Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice, Ds_RetFlag, Doc_Type, NetTotal, PayMode1, PayMode2, PayAmt1, PayAmt2, Change, Discount, DiscountAmt, Ds_RetQty, Ds_BalQty, 
                  Ds_PreInvoiceNo, Ds_mobileNo, Ds_CustomerName, Ds_Approv_Code, Ds_Address, DelAddress, @UserName, @EditDate
FROM POS_Purchase
WHERE Doc_Type='Purchase' AND SUPP_CODE=@SUPP_CODE AND Ds_TransNo=@TransNo;

DELETE FROM POS_PurchaseHD
WHERE Doc_Type='Purchase' AND Ds_TransNo=@TransNo AND SUPP_CODE=@SUPP_CODE;

DELETE FROM POS_Purchase
WHERE Doc_Type='Purchase' AND Ds_TransNo=@TransNo AND SUPP_CODE=@SUPP_CODE;

";

                        using (SqlCommand cmd = new SqlCommand(sql, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@TransNo", InventoryTransviewModel.Ds_TransNo);
                            cmd.Parameters.AddWithValue("@SUPP_CODE", InventoryTransviewModel.SUPP_CODE);
                            cmd.Parameters.AddWithValue("@UserName", cashier);
                            cmd.Parameters.AddWithValue("@EditDate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                            cmd.ExecuteNonQuery();
                        }
                        // Insert Header
                        string insertHeader = @"INSERT INTO POS_PurchaseHD   (Doc_Type, Ds_TransNo, Ds_InvoiceNo, SUPP_CODE, SUPP_NAME, Ds_Cashier, NetTotal, Ds_Date, Ds_Time, Ds_DateNo, CreatedAt)  VALUES  (@DocType, @DsTransNo, @DsInvoiceNo, @SuppCode, @SuppName, @Cashier, @NetTotal, @DsDate, @DsTime, @DsDateNo, @CreatedAt)";

                        using (SqlCommand cmd = new SqlCommand(insertHeader, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@DocType", "Purchase");
                            cmd.Parameters.AddWithValue("@DsTransNo", InventoryTransviewModel.Ds_TransNo);
                            cmd.Parameters.AddWithValue("@DsInvoiceNo", InventoryTransviewModel.Ds_InvoiceNo);
                            cmd.Parameters.AddWithValue("@SuppCode", InventoryTransviewModel.SUPP_CODE ?? "");
                            cmd.Parameters.AddWithValue("@SuppName", InventoryTransviewModel.SUPP_NAME ?? "");
                            cmd.Parameters.AddWithValue("@Cashier", cashier);
                            cmd.Parameters.AddWithValue("@NetTotal", InventoryTransviewModel.NetTotal ?? 0);
                            cmd.Parameters.AddWithValue("@NetTotalWholeSale", InventoryTransviewModel.NetTotalWholeSale ?? 0);
                            cmd.Parameters.AddWithValue("@DsDate", InventoryTransviewModel.Ds_Date);
                            cmd.Parameters.AddWithValue("@DsTime", time);
                            cmd.Parameters.AddWithValue("@DsDateNo", dateno);
                            cmd.Parameters.AddWithValue("@CreatedAt", now);

                            cmd.ExecuteNonQuery();
                        }

                        // ================== DETAILS ==================
                        string insertDetail = @"   INSERT INTO POS_Purchase (Doc_Type, Ds_TransNo, Ds_InvoiceNo, Ds_ProdID, Ds_BarCode,Ds_PName,Sno, Ds_Qty ,Ds_RetQty,Ds_BalQty, Ds_Rate, Product_CostPrice, Ds_Total,NetTotal, Ds_Date,Ds_Time, Ds_DateNo,Ds_Cashier,SUPP_CODE,SUPP_NAME, CreatedAt,group_code)        VALUES  (@DocType, @DsTransNo, @DsInvoiceNo, @ProdID,@Ds_BarCode, @PName ,@Sno, @Qty ,@Ds_RetQty,@Ds_BalQty, @Rate, @CostPrice, @Total,@NetTotal, @DsDate,@Ds_Time, @Ds_DateNo,@Ds_Cashier, @SUPP_CODE,@SUPP_NAME,@CreatedAt,@group_code)";

                        foreach (var item in InventoryTransviewModel.listDetailViewModel)
                        {
                            using (SqlCommand cmd = new SqlCommand(insertDetail, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Sno", item.Sno);
                                cmd.Parameters.AddWithValue("@DocType", "Purchase");
                                cmd.Parameters.AddWithValue("@DsTransNo", InventoryTransviewModel.Ds_TransNo);
                                cmd.Parameters.AddWithValue("@DsInvoiceNo", InventoryTransviewModel.Ds_InvoiceNo);
                                cmd.Parameters.AddWithValue("@ProdID", item.Ds_ProdID ?? "");
                                cmd.Parameters.AddWithValue("@Ds_BarCode", item.Ds_BarCode ?? "");
                                cmd.Parameters.AddWithValue("@PName", item.Ds_PName ?? "");
                                cmd.Parameters.AddWithValue("@Qty", item.Ds_Qty);
                                cmd.Parameters.AddWithValue("@Ds_RetQty", 0);
                                cmd.Parameters.AddWithValue("@Ds_BalQty", item.Ds_Qty);
                                cmd.Parameters.AddWithValue("@Rate", item.Ds_Rate);
                                cmd.Parameters.AddWithValue("@CostPrice", item.Product_CostPrice);
                                cmd.Parameters.AddWithValue("@Total", item.Ds_Total);
                                cmd.Parameters.AddWithValue("@NetTotal", InventoryTransviewModel.NetTotal ?? 0);
                                cmd.Parameters.AddWithValue("@DsDate", InventoryTransviewModel.Ds_Date);
                                cmd.Parameters.AddWithValue("@Ds_Time", time);
                                cmd.Parameters.AddWithValue("@Ds_DateNo", dateno);
                                cmd.Parameters.AddWithValue("@Ds_Cashier", cashier);
                                cmd.Parameters.AddWithValue("@SUPP_CODE", InventoryTransviewModel.SUPP_CODE);
                                cmd.Parameters.AddWithValue("@SUPP_NAME", InventoryTransviewModel.SUPP_NAME);
                                cmd.Parameters.AddWithValue("@CreatedAt", now);
                                cmd.Parameters.AddWithValue("@group_code", item.group_code ?? "");


                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return Json(new { success = true, message = "Purchase saved successfully." });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return Json(new { success = false, message = ex.Message });
                    }
                }
            }
        }
        [HttpGet]
        public JsonResult GetSuppCode(string SuppCode)
        {
            var result = db.POS_Suppliers.FirstOrDefault(x => x.SUPP_CODE == SuppCode);
            if (result == null)
                return Json("NoRecord", JsonRequestBehavior.AllowGet);
            else
                return Json(result, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetPurchaseInvoice(string SuppCode, string Invoiceno, string storeCode)
        {
            bool isAdmin =
                User.IsInRole("Admin") ||
                User.IsInRole("SuperAdmin") ||
                string.Equals(Convert.ToString(Session["usertype"]), "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Convert.ToString(Session["usertype"]), "SuperAdmin", StringComparison.OrdinalIgnoreCase);

            storeCode = isAdmin
                ? Convert.ToString(storeCode ?? string.Empty).Trim()
                : Convert.ToString(Session["StoreCode"] ?? Session["Storeno"] ?? string.Empty).Trim();

            SuppCode = Convert.ToString(SuppCode ?? string.Empty).Trim();
            Invoiceno = Convert.ToString(Invoiceno ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(storeCode))
            {
                return Json(
                    new List<PurchaseItemViewModel>(),
                    JsonRequestBehavior.AllowGet
                );
            }
            string lang = GetSessionValue();
            var sql = @"SELECT 
    HD.InvType,
    HD.Ds_InvoiceNo,
    HD.Ds_TransNo,
    HD.Ds_Date,
    HD.Ds_Time,
    HD.Ds_DateNo,
    HD.Ds_Cashier,
    HD.Transfer_State,
    HD.SUPP_CODE,
    CASE 
        WHEN @Language = 'arb' THEN s.SUPP_NAME 
        ELSE S.SUPP_NAME_ENG 
    END AS SUPP_NAME,
    S.Phone,
    HD.Doc_Type,

    CAST(ISNULL(HD.DiscAmt,0) AS decimal(18,3)) AS DiscAmt,
    CAST(ISNULL(HD.DiscPer,0) AS decimal(18,3)) AS DiscPer,
    CAST(ISNULL(HD.FreeAmt,0) AS decimal(18,3)) AS FreeAmt,
    CAST(ISNULL(HD.FreePer,0) AS decimal(18,3)) AS FreePer,
    CAST(ISNULL(HD.NetTotal,0) AS decimal(18,3)) AS NetTotal,
    CAST(ISNULL(HD.NetTotalSale,0) AS decimal(18,3)) AS NetTotalSale,
    CAST(ISNULL(HD.NetTotalWholeSale,0) AS decimal(18,3)) AS NetTotalWholeSale,

    P.Sno,

    CAST(P.Product_CostPrice AS decimal(18,3)) AS Product_CostPrice,
    CAST(P.Ds_Rate AS decimal(18,3)) AS Product_SalePrice,
    CAST(P.Ds_Total AS decimal(18,3)) AS Ds_Total,
    CAST(P.TotalSale AS decimal(18,3)) AS TotalSale,

CAST(ISNULL(P.ProfitPer, 0)
    AS decimal(18,3)) AS ProfitPer,

CAST(ISNULL(P.WholeSalePrice, 0)
    AS decimal(18,3)) AS WholeSalePrice,

CAST(ISNULL(P.TotalWholeSale, 0)
    AS decimal(18,3)) AS TotalWholeSale,

    P.Ds_BarCode AS BarCode,
    P.Ds_ProdID AS Product_No,

     CASE 
            WHEN @Language = 'arb' THEN I.Product_NameArb 
            ELSE I.Product_NameEng 
        END AS Product_NameArb,
    I.Product_NameEng,

    CAST(ISNULL(P.Ds_RetQTY, 0) AS decimal(18,3)) AS Ds_RetQTY,
    CAST(ISNULL(P.freeqty, 0) AS decimal(18,3)) AS Freeqty,
    CAST(P.Ds_Qty AS decimal(18,3)) AS Ds_Qty,

    IPCK.UnitID AS UOM_ID,
    	CASE 
            WHEN @Language = 'arb' THEN u.UOM_AR
            ELSE u.UOM
        END AS UOM ,
    P.costforCal

FROM POS_PurchaseHD HD
INNER JOIN POS_Purchase P 
    ON HD.Ds_TransNo = P.Ds_TransNo
   AND HD.Doc_Type = P.Doc_Type
 AND HD.Store_Code = P.Store_Code
LEFT JOIN POS_ItemPacking IPCK 
    ON LTRIM(RTRIM(IPCK.BarCode)) = LTRIM(RTRIM(P.Ds_BarCode))
   AND (P.UOM_ID IS NULL OR IPCK.UnitID = P.UOM_ID)
LEFT JOIN POS_ITEM I 
    ON I.Product_No = COALESCE(NULLIF(P.Ds_ProdID, ''), IPCK.Product_No)
LEFT JOIN POS_UOM U 
    ON IPCK.UnitID = U.UOM_ID
inner join POS_Suppliers S on S.SUPP_CODE= HD.Supp_Code

WHERE P.Doc_Type = 'Purchase'
  AND P.Ds_TransNo = @InvNo
  AND LTRIM(RTRIM(P.Store_Code)) = @StoreCode
  AND LTRIM(RTRIM(HD.Store_Code)) = @StoreCode
  AND (@SuppCode = '' OR LTRIM(RTRIM(HD.SUPP_CODE)) = @SuppCode)

ORDER BY Sno";
            var list = db.Database.SqlQuery<PurchaseItemViewModel>(sql,
                             new SqlParameter("@SuppCode", SuppCode),
                             new SqlParameter("@InvNo", Invoiceno),
                             new SqlParameter("@StoreCode", storeCode),
                             new SqlParameter("@Language", lang)
                             ).ToList();
            if (list == null)
                return Json("NoRecord", JsonRequestBehavior.AllowGet);
            else
                return Json(list, JsonRequestBehavior.AllowGet);
        }
        // GET: Purchase/MaxInvoiceNo
        [HttpGet]
        public JsonResult MaxInvoiceNo(int id, string storeCode)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            bool isAdmin =
                User.IsInRole("Admin") ||
                User.IsInRole("SuperAdmin") ||
                string.Equals(Convert.ToString(Session["usertype"]), "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Convert.ToString(Session["usertype"]), "SuperAdmin", StringComparison.OrdinalIgnoreCase);

            string effectiveStoreCode = isAdmin
                ? Convert.ToString(storeCode ?? string.Empty).Trim()
                : Convert.ToString(Session["StoreCode"] ?? Session["Storeno"] ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(effectiveStoreCode))
                return Json(new { success = false, message = "Select Store first." }, JsonRequestBehavior.AllowGet);

            bool storeExists = db.POS_Stores_definition.Any(
                x => x.Store_Code.Trim() == effectiveStoreCode
            );

            if (!storeExists)
                return Json(new { success = false, message = "Invalid Store Code." }, JsonRequestBehavior.AllowGet);

            try
            {
                const string sql = @"
SELECT ISNULL(MAX(TRY_CONVERT(INT, Ds_TransNo)), 0) + 1
FROM dbo.POS_PurchaseHD
WHERE Doc_Type = 'Purchase'
  AND LTRIM(RTRIM(ISNULL(Store_Code, ''))) = @StoreCode;";

                int nextNo;
                using (SqlConnection con = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = effectiveStoreCode;
                    con.Open();
                    nextNo = Convert.ToInt32(cmd.ExecuteScalar());
                }

                return Json(new
                {
                    success = true,
                    nextNo = nextNo <= 0 ? 1 : nextNo,
                    storeCode = effectiveStoreCode
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public JsonResult GetSupplierList()
        {
            var list = db.POS_Suppliers
                         .Select(x => new
                         {
                             x.SUPP_CODE,
                             x.SUPP_NAME_ENG,
                             x.SUPP_NAME,
                             x.Phone
                         })
                         .OrderByDescending(x => x.SUPP_CODE)
                         .ToList();

            return Json(list, JsonRequestBehavior.AllowGet);
        }


        [HttpGet]
        public ActionResult GetItem(string code)
        {
            string lang = GetSessionValue();
            code = Convert.ToString(code ?? "").Trim();

            if (string.IsNullOrWhiteSpace(code))
            {
                return Json(
                    new List<ItemGroupVM>(),
                    JsonRequestBehavior.AllowGet
                );
            }

            const string sql = @"
SELECT TOP (1)
    I.Product_No,

    CASE
        WHEN @Language = 'arb'
            THEN COALESCE(
                NULLIF(I.Product_NameArb, ''),
                I.Product_NameEng
            )
        ELSE COALESCE(
                NULLIF(I.Product_NameEng, ''),
                I.Product_NameArb
            )
    END AS Product_NameArb,

    CAST(
        ISNULL(
            NULLIF(P.CostLast, 0),
            ISNULL(P.Cost, 0)
        )
        AS DECIMAL(18,3)
    ) AS Product_CostPrice,

    CAST(
        ISNULL(
            NULLIF(P.SaleLast, 0),
            ISNULL(P.Price, 0)
        )
        AS DECIMAL(18,3)
    ) AS Product_SalePrice,

    CAST(
        ISNULL(P.UnitPer, 0)
        AS DECIMAL(18,3)
    ) AS ProfitPer,

    CAST(
        ISNULL(P.Price, 0)
        AS DECIMAL(18,3)
    ) AS WholeSalePrice,

    LTRIM(RTRIM(ISNULL(P.BarCode, ''))) AS BarCode,

    P.UnitID AS UOM_ID,

    CASE
        WHEN @Language = 'arb'
            THEN COALESCE(
                NULLIF(U.UOM_AR, ''),
                U.UOM
            )
        ELSE COALESCE(
                NULLIF(U.UOM, ''),
                U.UOM_AR
            )
    END AS UOM,

    I.Product_Group AS GROUP_CODE,

    CASE
        WHEN @Language = 'arb'
            THEN COALESCE(
                NULLIF(G.GROUP_NAME_Arb, ''),
                G.GROUP_NAME_ENG
            )
        ELSE COALESCE(
                NULLIF(G.GROUP_NAME_ENG, ''),
                G.GROUP_NAME_Arb
            )
    END AS GROUP_NAME_Arb

FROM dbo.POS_ITEM I

INNER JOIN dbo.POS_ItemPacking P
    ON LTRIM(RTRIM(P.Product_No))
       = LTRIM(RTRIM(I.Product_No))

LEFT JOIN dbo.POS_GROUP G
    ON LTRIM(RTRIM(G.GROUP_CODE))
       = LTRIM(RTRIM(I.Product_Group))

INNER JOIN dbo.POS_UOM U
    ON U.UOM_ID = P.UnitID

WHERE
       LTRIM(RTRIM(ISNULL(P.BarCode, ''))) = @Code
    OR LTRIM(RTRIM(ISNULL(P.Product_No, ''))) = @Code
    OR LTRIM(RTRIM(ISNULL(I.Product_No, ''))) = @Code

ORDER BY
    /* Exact barcode ko first priority */
    CASE
        WHEN LTRIM(RTRIM(ISNULL(P.BarCode, ''))) = @Code
            THEN 0
        ELSE 1
    END,

    /* Uske baad exact Product No */
    CASE
        WHEN LTRIM(RTRIM(ISNULL(P.Product_No, ''))) = @Code
            THEN 0
        ELSE 1
    END,

    CASE
        WHEN ISNULL(P.Packing, 0) = 1
            THEN 0
        ELSE 1
    END,

    P.UnitID,
    P.Id;";

            var list = db.Database.SqlQuery<ItemGroupVM>(
                sql,
                new SqlParameter(
                    "@Code",
                    SqlDbType.NVarChar,
                    100
                )
                {
                    Value = code
                },
                new SqlParameter(
                    "@Language",
                    SqlDbType.NVarChar,
                    10
                )
                {
                    Value = lang ?? "en"
                }
            ).ToList();

            return Json(
                list,
                JsonRequestBehavior.AllowGet
            );
        }

        // GET: Purchase/ItemSearch
        [HttpGet]
        public ActionResult ItemSearch(string suppcode)
        {
            string lang = GetSessionValue();
            int pageNumber = 1;
            int pageSize = 100;
            string query = @"
SELECT  
    CAST(P.CostLast AS decimal(18,3)) AS Product_CostPrice,
    CAST(P.SaleLast AS decimal(18,3)) AS Product_SalePrice, 
    P.BarCode, 
    P.Product_No, 

    I.Product_NameEng,
    I.Product_NameArb,

    I.Store_No, 
    I.SUPP_NAME,

    P.UnitID AS UOM_ID, 
    I.Product_Group,

    CASE 
        WHEN @Language = 'arb' THEN U.UOM_AR
        ELSE U.UOM
    END AS UOM 

FROM POS_ITEM I 
INNER JOIN POS_ItemPacking P ON P.Product_No = I.Product_No
LEFT JOIN POS_GROUP G ON G.GROUP_CODE = I.Product_Group
INNER JOIN POS_UOM U ON U.UOM_ID = P.UnitID 

ORDER BY P.Product_No
OFFSET @Offset ROWS 
FETCH NEXT @PageSize ROWS ONLY
";
            var result = db.Database.SqlQuery<ItemSearchViewModel>(
    query,
    new SqlParameter("@Language", lang),
    new SqlParameter("@Offset", (pageNumber - 1) * pageSize),
    new SqlParameter("@PageSize", pageSize)
).ToList();
            return Json(result, JsonRequestBehavior.AllowGet);

        }
        // GET: Purchase/ItemBarcodeSearch
        [HttpGet]
        public ActionResult ItemBarcodeSearch(string suppcode, string search)

        {
            string lang = GetSessionValue();
            // Empty / null safe
            string supp = string.IsNullOrWhiteSpace(suppcode) ? null : suppcode.Trim();
            string srch = string.IsNullOrWhiteSpace(search) ? "" : search.Trim();

            var result = db.Database.SqlQuery<ItemSearchViewModel>(
        @"SELECT 
              CAST(p.CostLast AS decimal(18,3)) AS Product_CostPrice,
              CAST(P.SaleLast AS decimal(18,3)) AS Product_SalePrice,
              P.BarCode, P.Product_No, 
              I.Product_NameEng,
              I.Product_NameArb,
              I.Store_No,
              I.SUPP_NAME,
              I.UOM_ID,
              I.Product_Group,
  CASE 
        WHEN @Language = 'arb' THEN U.UOM_AR
        ELSE U.UOM
    END AS UOM 
          FROM POS_ITEM I
           INNER join POS_ItemPacking P On P.Product_No=I.Product_No
          LEFT JOIN POS_GROUP G ON G.GROUP_CODE = I.Product_Group
     INNER JOIN POS_UOM U ON U.UOM_ID = P.UnitID 
          WHERE (
                    I.Product_No LIKE '%' + @Search + '%'
                  OR  I.BarCode LIKE '%' + @Search + '%'
                 OR I.Product_NameEng LIKE '%' + @Search + '%'
                 OR I.Product_NameArb LIKE '%' + @Search + '%'
                
                )",
        new SqlParameter("@SuppCode", (object)supp ?? DBNull.Value),
        new SqlParameter("@Search", srch),
         new SqlParameter("@Language", lang)
    ).ToList();

            return Json(result, JsonRequestBehavior.AllowGet);
        }


        [HttpGet]
        public ActionResult SupplierSearch(string search)

        {
            string lang = GetSessionValue();
            // Empty / null safe

            string srch = string.IsNullOrWhiteSpace(search) ? "" : search.Trim();

            var result = db.Database.SqlQuery<SupplierViewModel>(@"SELECT  SUPP_CODE, SUPP_NAME, SUPP_NAME_ENG, Phone FROM POS_Suppliers
          WHERE (
                   SUPP_CODE LIKE '%' + @Search + '%'                
                 OR SUPP_NAME_ENG LIKE '%' + @Search + '%'
                 OR SUPP_NAME LIKE N'%' + @Search + '%'
                 OR Phone LIKE '%' + @Search + '%'
                )",
                new SqlParameter("@Search", srch)
            ).ToList();

            return Json(result, JsonRequestBehavior.AllowGet);
        }
        [HttpPost]
        public ActionResult Print(string invno, string suppcode, string suppname, string trandate, string storeCode)
        {
            string language = GetSessionValue();

            bool isAdmin =
                User.IsInRole("Admin") ||
                User.IsInRole("SuperAdmin") ||
                string.Equals(Convert.ToString(Session["usertype"]), "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Convert.ToString(Session["usertype"]), "SuperAdmin", StringComparison.OrdinalIgnoreCase);

            string effectiveStoreCode = isAdmin
                ? Convert.ToString(storeCode ?? string.Empty).Trim()
                : Convert.ToString(Session["StoreCode"] ?? Session["Storeno"] ?? string.Empty).Trim();

            int transNo;
            if (string.IsNullOrWhiteSpace(effectiveStoreCode))
                return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Select Store first.</h2>", "text/html");

            if (!int.TryParse(Convert.ToString(invno), out transNo) || transNo <= 0)
                return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Invalid Purchase Transaction No.</h2>", "text/html");

            A5VoucherPrintViewModel model = BuildPurchaseA5PrintModel(transNo, effectiveStoreCode, suppcode);
            if (model == null || model.Lines == null || model.Lines.Count == 0)
                return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>", "text/html");

            return RenderPurchaseVoucherPdf(model);
        }

        [HttpGet]
        public async Task<ActionResult> SearchTransactions(
            string tranNo,
            string suppCode,
            string SuppName,
            string invoiceNo,
            string storeCode,
            int page = 1,
            int pageSize = 10)
        {
            if (Session["UserName"] == null)
                return Content("<div class='text-center text-danger'>Session expired. Please login again.</div>");

            string language = GetSessionValue();

            bool isAdmin =
                User.IsInRole("Admin") ||
                User.IsInRole("SuperAdmin") ||
                string.Equals(Convert.ToString(Session["usertype"]), "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Convert.ToString(Session["usertype"]), "SuperAdmin", StringComparison.OrdinalIgnoreCase);

            string effectiveStoreCode = isAdmin
                ? Convert.ToString(storeCode ?? string.Empty).Trim()
                : Convert.ToString(Session["StoreCode"] ?? Session["Storeno"] ?? string.Empty).Trim();

            page = page <= 0 ? 1 : page;
            pageSize = pageSize <= 0 ? 10 : Math.Min(pageSize, 100);

            var result = new PagedResult<TransactionModalViewModel>
            {
                Data = new List<TransactionModalViewModel>(),
                PageNumber = page,
                PageSize = pageSize,
                TotalRecords = 0
            };

            if (string.IsNullOrWhiteSpace(effectiveStoreCode))
                return PartialView("_TransactionTable", result);

            const string sql = @"
SELECT
    CAST(HD.Ds_TransNo AS NVARCHAR(50)) AS Ds_TransNo,
    CAST(ISNULL(HD.Ds_InvoiceNo, '') AS NVARCHAR(100)) AS Ds_InvoiceNo,
    COALESCE
    (
        TRY_CONVERT(DATETIME, HD.Ds_Date, 105),
        TRY_CONVERT(DATETIME, HD.Ds_Date, 23),
        TRY_CONVERT(DATETIME, HD.Ds_Date)
    ) AS Ds_Date,
    CAST(ISNULL(HD.SUPP_CODE, '') AS NVARCHAR(50)) AS SUPP_CODE,
    CAST
    (
        CASE WHEN @Language = 'arb'
             THEN COALESCE(NULLIF(S.SUPP_NAME, ''), NULLIF(HD.SUPP_NAME, ''), NULLIF(S.SUPP_NAME_ENG, ''), '')
             ELSE COALESCE(NULLIF(S.SUPP_NAME_ENG, ''), NULLIF(HD.SUPP_NAME, ''), NULLIF(S.SUPP_NAME, ''), '')
        END
        AS NVARCHAR(250)
    ) AS Supp_Name,
    CAST(ISNULL(HD.NetTotal, 0) AS DECIMAL(18,3)) AS NetTotal,
    CAST(ISNULL(HD.NetTotalSale, 0) AS DECIMAL(18,3)) AS NetTotalSale,
    COUNT(1) OVER() AS TotalRecords
FROM dbo.POS_PurchaseHD HD
LEFT JOIN dbo.POS_Suppliers S
    ON LTRIM(RTRIM(S.SUPP_CODE)) = LTRIM(RTRIM(HD.SUPP_CODE))
WHERE HD.Doc_Type = N'Purchase'
  AND LTRIM(RTRIM(ISNULL(HD.Store_Code, ''))) = @StoreCode
  AND (@TranNo = '' OR CAST(HD.Ds_TransNo AS NVARCHAR(50)) LIKE '%' + @TranNo + '%')
  AND (@InvoiceNo = '' OR CAST(ISNULL(HD.Ds_InvoiceNo, '') AS NVARCHAR(100)) LIKE '%' + @InvoiceNo + '%')
  AND (@SuppCode = '' OR ISNULL(HD.SUPP_CODE, '') LIKE '%' + @SuppCode + '%')
  AND
      (
          @SuppName = ''
          OR ISNULL(HD.SUPP_NAME, '') LIKE '%' + @SuppName + '%'
          OR ISNULL(S.SUPP_NAME, '') LIKE '%' + @SuppName + '%'
          OR ISNULL(S.SUPP_NAME_ENG, '') LIKE '%' + @SuppName + '%'
      )
ORDER BY TRY_CONVERT(INT, HD.Ds_TransNo) DESC
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            var list = new List<TransactionModalViewModel>();

            using (SqlConnection con = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = effectiveStoreCode;
                cmd.Parameters.Add("@TranNo", SqlDbType.NVarChar, 50).Value = Convert.ToString(tranNo ?? string.Empty).Trim();
                cmd.Parameters.Add("@InvoiceNo", SqlDbType.NVarChar, 100).Value = Convert.ToString(invoiceNo ?? string.Empty).Trim();
                cmd.Parameters.Add("@SuppCode", SqlDbType.NVarChar, 50).Value = Convert.ToString(suppCode ?? string.Empty).Trim();
                cmd.Parameters.Add("@SuppName", SqlDbType.NVarChar, 250).Value = Convert.ToString(SuppName ?? string.Empty).Trim();
                cmd.Parameters.Add("@Language", SqlDbType.NVarChar, 10).Value = language;
                cmd.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * pageSize;
                cmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

                await con.OpenAsync();

                using (SqlDataReader dr = await cmd.ExecuteReaderAsync())
                {
                    while (await dr.ReadAsync())
                    {
                        DateTime parsedDate;
                        DateTime? transactionDate = null;
                        if (dr["Ds_Date"] != DBNull.Value &&
                            DateTime.TryParse(Convert.ToString(dr["Ds_Date"]), out parsedDate))
                        {
                            transactionDate = parsedDate;
                        }

                        list.Add(new TransactionModalViewModel
                        {
                            Tran_No = Convert.ToString(dr["Ds_TransNo"]),
                            Invoice_No = Convert.ToString(dr["Ds_InvoiceNo"]),
                            Tran_date = transactionDate,
                            Supp_Code = Convert.ToString(dr["SUPP_CODE"]),
                            Supp_Name = Convert.ToString(dr["Supp_Name"]),
                            NetCost = dr["NetTotal"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(dr["NetTotal"]),
                            NetSale = dr["NetTotalSale"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(dr["NetTotalSale"]),
                            TotalRecords = dr["TotalRecords"] == DBNull.Value ? 0 : Convert.ToInt32(dr["TotalRecords"])
                        });
                    }
                }
            }

            result.Data = list;
            result.TotalRecords = list.FirstOrDefault()?.TotalRecords ?? 0;

            return PartialView("_TransactionTable", result);
        }


        [HttpGet]
        public ActionResult PrintInvoiceA5(string invno, string suppcode, string suppname, string trandate, string storeCode)
        {
            // Both print routes use the same validated, store-scoped RDLC renderer.
            return Print(invno, suppcode, suppname, trandate, storeCode);
        }

        private ActionResult RenderPurchaseVoucherPdf(A5VoucherPrintViewModel model)
        {
            using (var report = new LocalReport())
            {
                report.ReportPath = Server.MapPath("~/Reports/PurchaseVoucherProfessional.rdlc");
                report.DataSources.Add(new ReportDataSource("PurchaseLines", model.Lines));
                report.SetParameters(new[]
                {
                    new ReportParameter("CompanyName", model.CompanyName ?? ""),
                    new ReportParameter("CompanyNameAr", model.CompanyNameAr ?? ""),
                    new ReportParameter("Address", model.Address ?? ""),
                    new ReportParameter("AddressAr", model.AddressAr ?? ""),
                    new ReportParameter("Phone", model.Phone ?? ""),
                    new ReportParameter("DocumentNo", model.DocumentNo ?? ""),
                    new ReportParameter("DocumentDate", model.DocumentDate.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
                    new ReportParameter("ReferenceNo", model.ReferenceNo ?? ""),
                    new ReportParameter("Supplier", (model.PartyCode ?? "") + " - " + (model.PartyName ?? "")),
                    new ReportParameter("Store", (model.StoreCode ?? "") + " - " + (model.StoreName ?? "")),
                    new ReportParameter("Discount", model.DiscountAmount.ToString("0.000", CultureInfo.InvariantCulture)),
                    new ReportParameter("NetTotal", model.NetTotal.ToString("0.000", CultureInfo.InvariantCulture))
                });
                byte[] pdf = report.Render("PDF");
                Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                Response.AddHeader("Content-Disposition", "inline; filename=Purchase-" + model.DocumentNo + ".pdf");
                return File(pdf, "application/pdf");
            }
        }

        private A5VoucherPrintViewModel BuildPurchaseA5PrintModel(int transNo, string storeCode, string supplierCode)
        {
            const string sql = @"
SELECT
    ISNULL(HD.Ds_InvoiceNo,'') AS Ds_InvoiceNo,
    ISNULL(HD.Ds_TransNo,0) AS Ds_TransNo,
    COALESCE(TRY_CONVERT(date, HD.Ds_Date, 105), TRY_CONVERT(date, HD.Ds_Date, 23), CONVERT(date, HD.CreatedAt)) AS PurchaseDate,
    ISNULL(HD.SUPP_CODE,'') AS SUPP_CODE,
    COALESCE(NULLIF(HD.SUPP_NAME,''), NULLIF(S.SUPP_NAME_ENG,''), NULLIF(S.SUPP_NAME,''), '') AS SUPP_NAME,
    ISNULL(HD.Store_Code,'') AS Store_Code,
    ISNULL(SD.Store_Name,'') AS Store_Name,
    CAST(ISNULL(HD.DiscAmt,0) AS decimal(18,3)) AS DiscAmt,
    CAST(ISNULL(HD.NetTotal,0) AS decimal(18,3)) AS NetTotal,
    ISNULL(P.Sno,0) AS Sno,
    ISNULL(P.Ds_ProdID,'') AS Ds_ProdID,
    ISNULL(P.Ds_BarCode,'') AS Ds_BarCode,
    COALESCE(NULLIF(P.Ds_PName,''), I.Product_NameEng, I.Product_NameArb, P.Ds_ProdID) AS Ds_PName,
     ISNULL(P.Packing,'') AS Packing,   CAST(ISNULL(P.freeqty,0) AS decimal(18,3)) AS FreeQty,  
    COALESCE(NULLIF(U.UOM,''), NULLIF(U.UOM_AR,''), '') AS UOM,
    CAST(ISNULL(P.Ds_Qty,0) AS decimal(18,3)) AS Ds_Qty,
    CAST(ISNULL(P.Product_CostPrice,0) AS decimal(18,3)) AS Product_CostPrice,
    CAST(ISNULL(P.Ds_Total, ISNULL(P.Ds_Qty,0) * ISNULL(P.Product_CostPrice,0)) AS decimal(18,3)) AS Ds_Total,
CAST(ISNULL(P.Ds_Rate,0) AS decimal(18,3)) AS Ds_Rate,          
CAST(ISNULL(P.TotalSale,0) AS decimal(18,3)) AS TotalSale 
FROM dbo.POS_PurchaseHD HD
INNER JOIN dbo.POS_Purchase P
    ON P.Ds_TransNo = HD.Ds_TransNo
   AND P.Doc_Type = HD.Doc_Type
   AND P.Store_Code = HD.Store_Code
LEFT JOIN dbo.POS_ITEM I ON I.Product_No = P.Ds_ProdID
LEFT JOIN dbo.POS_UOM U ON U.UOM_ID = P.UOM_ID
LEFT JOIN dbo.POS_Suppliers S ON S.SUPP_CODE = HD.SUPP_CODE
LEFT JOIN dbo.POS_Stores_definition SD ON SD.Store_Code = HD.Store_Code
WHERE HD.Doc_Type = N'Purchase'
  AND HD.Ds_TransNo = @TransNo
  AND HD.Store_Code = @StoreCode
  AND (@SupplierCode = N'' OR HD.SUPP_CODE = @SupplierCode)
ORDER BY P.Sno;";

            List<PurchaseA5DbRow> rows = db.Database.SqlQuery<PurchaseA5DbRow>(
                sql,
                new SqlParameter("@TransNo", transNo),
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@SupplierCode", Convert.ToString(supplierCode ?? string.Empty).Trim())
            ).ToList();

            PurchaseA5DbRow first = rows.FirstOrDefault();
            if (first == null)
                return null;

            POS_AppCompany company = db.POS_AppCompany
                .Where(x => x.Store_Code == storeCode)
                .OrderBy(x => x.PosNo)
                .FirstOrDefault();

            var model = new A5VoucherPrintViewModel
            {
                DocumentTitleEn = "Purchase Voucher",
                DocumentTitleAr = "سند مشتريات",
                DocumentNoLabelEn = "Purchase No.",
                DocumentNoLabelAr = "رقم الشراء",
                DocumentNo = first.Ds_TransNo.ToString(),
                ReferenceNo = first.Ds_InvoiceNo,
                DocumentDate = first.PurchaseDate ?? DateTime.Today,
                PartyLabelEn = "Supplier",
                PartyLabelAr = "المورد",
                PartyCode = first.SUPP_CODE,
                PartyName = first.SUPP_NAME,
                StoreCode = first.Store_Code,
                StoreName = first.Store_Name,
                Remarks = string.IsNullOrWhiteSpace(first.Ds_InvoiceNo) ? string.Empty : "Supplier Invoice: " + first.Ds_InvoiceNo,
                Status = "POSTED",
                NetTotal = first.NetTotal,
                DiscountAmount = first.DiscAmt,
                Currency = "K.D.",
                CompanyName = company == null ? string.Empty : (company.CompanyName ?? string.Empty),
                CompanyNameAr = company == null ? string.Empty : (company.CompanyNameArb ?? string.Empty),
                CompanySubTitle = company == null ? string.Empty : (company.BranchName ?? string.Empty),
                CompanySubTitleAr = company == null ? string.Empty : (company.BranchNameArb ?? string.Empty),
                Phone = company == null ? string.Empty : (!string.IsNullOrWhiteSpace(company.Phone) ? company.Phone : (company.Whatsapp_no ?? string.Empty)),
                SocialName = company == null ? string.Empty : (!string.IsNullOrWhiteSpace(company.Email) ? company.Email : (company.Whatsapp_no ?? string.Empty)),
                Address = company == null ? string.Empty : JoinPurchaseAddress(company.Address1, company.Address2, company.Address3),
                AddressAr = company == null ? string.Empty : (company.AddressArb1 ?? string.Empty),
                LogoDataUri = company == null ? string.Empty : PurchaseImageDataUri(company.Image1),
                QrDataUri = company == null ? string.Empty : PurchaseImageDataUri(company.Image2)
            };

            model.Lines = rows.Select((x, index) => new A5VoucherPrintLineViewModel
            {
                SNo = index + 1,
                ItemCode = x.Ds_ProdID,
                Barcode = x.Ds_BarCode,
                Description = x.Ds_PName,
                Packing = x.Packing,
                FreeQty = x.FreeQty,
                Unit = x.UOM,
                Qty = x.Ds_Qty,
                UnitPrice = x.Product_CostPrice,
                TotalAmount = x.Ds_Total,
                SalePrice = x.Ds_Rate,         
                TotalSale = x.TotalSale

            }).ToList();

            if (model.NetTotal == 0)
                model.NetTotal = model.Lines.Sum(x => x.TotalAmount) - first.DiscAmt;

            return model;
        }

        private string JoinPurchaseAddress(params string[] values)
        {
            return string.Join(", ", (values ?? new string[0])
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()));
        }

        private string PurchaseImageDataUri(byte[] image)
        {
            if (image == null || image.Length == 0)
                return string.Empty;

            return "data:image/png;base64," + Convert.ToBase64String(image);
        }

        [HttpGet]
        public async Task<ActionResult> CheckInvoiceDuplicate(string supplierCode, string invoiceNo, string storeCode)
        {
            string lang = GetSessionValue();
            using (SqlConnection con = new SqlConnection(connectionString))
            {

                string query = @" SELECT COUNT(1) FROM POS_PurchaseHD WHERE  Supp_Code = @SupplierCode  AND CAST(Ds_InvoiceNo AS NVARCHAR)  = @InvoiceNo  AND Store_Code = @StoreCode ";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar).Value = supplierCode;
                    cmd.Parameters.Add("@InvoiceNo", SqlDbType.NVarChar).Value = invoiceNo;
                    cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode.Trim();

                    await con.OpenAsync();
                    int isDuplicate = (int)await cmd.ExecuteScalarAsync();

                    string message = "";
                    if (isDuplicate > 0)
                    {
                        message = lang == "arb"
                            ? "رقم الفاتورة مكررة...!!!"
                            : "Duplicate invoice number..!!!";
                    }

                    return Json(new
                    {
                        data = isDuplicate,
                        message = message
                    }, JsonRequestBehavior.AllowGet);
                }
            }
        }
    }
}
