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
    public class InventoryController : Controller
    {
        private string connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["POSReportDB"].ConnectionString;

        private POSDBMEntities db;
        string lang;
        public InventoryController()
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
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            return View();
        }
        [HttpPost]
        public JsonResult Index(InventoryTransViewModel model)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired." });
            string inventoryStore = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
            DateTime inventoryDate;
            string[] formats ={ "yyyy-MM-dd", "dd-MM-yyyy", "dd/MM/yyyy", "yyyy/MM/dd" };
            if (string.IsNullOrWhiteSpace(inventoryStore) || model == null ||
                !DateTime.TryParseExact((model.Ds_Date ?? "").Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out inventoryDate))
                return Json(new { success = false, message = "Select a valid store and inventory date." });
            try
            {
                string lang = GetSessionValue();
                DateTime now = DateTime.Now;
                var date = now.ToString("yyyy-MM-dd");
                string time = now.ToString("hh:mm");
                int dateno = int.Parse(now.ToString("yyyyMMdd"));
                var cashier = Session["UserName"]?.ToString() ?? "";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_SaveInventory", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // ================= PARAMETERS =================
                        cmd.Parameters.AddWithValue("@TransType", model.TransType);
                        cmd.Parameters.AddWithValue("@Ds_TransNo", (object)model.Ds_TransNo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@NetTotal", model.NetTotal ?? 0);
                        cmd.Parameters.Add("@Ds_Date", SqlDbType.Date).Value = inventoryDate.Date;
                        cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = inventoryStore;
                        cmd.Parameters.AddWithValue("@UserName", Session["UserName"]?.ToString() ?? "");
                        cmd.Parameters.AddWithValue("@NetTotalSale", model.NetTotalSale ?? 0);

                        // ================= DATATABLE =================
                        DataTable dt = new DataTable();

                        dt.Columns.Add("Sno", typeof(int));
                        dt.Columns.Add("Product_CostPrice", typeof(decimal));
                        dt.Columns.Add("Ds_Rate", typeof(decimal));
                        dt.Columns.Add("Ds_Qty", typeof(decimal));
                        dt.Columns.Add("Ds_Total", typeof(decimal));
                        dt.Columns.Add("TotalSale", typeof(decimal));
                        dt.Columns.Add("Ds_BarCode", typeof(string));
                        dt.Columns.Add("Ds_ProdID", typeof(string));
                        dt.Columns.Add("group_code", typeof(string));
                        dt.Columns.Add("Ds_PName", typeof(string));
                        dt.Columns.Add("UOM_ID", typeof(int)).AllowDBNull = true;
                        dt.Columns.Add("NetTotal", typeof(decimal));
                        int i = 1;
                        foreach (var item in model.listDetailViewModel)
                        {
                            dt.Rows.Add(
                                i,
                                item.Product_CostPrice,
                                item.Ds_Rate,
                                item.Ds_Qty,
                                item.Ds_Total,
                                item.TotalSale,
                                item.Ds_BarCode ?? "",
                                item.Ds_ProdID ?? "",
                                item.group_code ?? "",
                                item.Ds_PName ?? "",
                                item.UOM_ID ?? (object)DBNull.Value,
                                item.NetTotal
                            );
                            i++;
                        }

                        SqlParameter tvp = cmd.Parameters.AddWithValue("@Detail", dt);
                        tvp.SqlDbType = SqlDbType.Structured;
                        tvp.TypeName = "POS_InventoryItemType";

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
                                    message = (lang == "arb") ? "تم حفظ المخزون بنجاح." : "Inventory saved successfully";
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

        [HttpGet]
        public JsonResult GetPurchaseInvoice(string SuppCode, string Invoiceno)
        {
            string lang = GetSessionValue();
            string scopeStore = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
            if (Session["UserName"] == null) return Json(new object[0], JsonRequestBehavior.AllowGet);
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
    HD.SUPP_NAME,
    '' as Phone,
    HD.Doc_Type,

    CAST(ISNULL(HD.DiscAmt,0) AS decimal(18,3)) AS DiscAmt,
    CAST(ISNULL(HD.DiscPer,0) AS decimal(18,3)) AS DiscPer,
    CAST(ISNULL(HD.FreeAmt,0) AS decimal(18,3)) AS FreeAmt,
    CAST(ISNULL(HD.FreePer,0) AS decimal(18,3)) AS FreePer,
    CAST(ISNULL(HD.NetTotal,0) AS decimal(18,3)) AS NetTotal,
    CAST(ISNULL(HD.NetTotalSale,0) AS decimal(18,3)) AS NetTotalSale,

    P.Sno,

    CAST(P.Product_CostPrice AS decimal(18,3)) AS Product_CostPrice,
    CAST(P.Ds_Rate AS decimal(18,3)) AS Product_SalePrice,
    CAST(P.Ds_Total AS decimal(18,3)) AS Ds_Total,
    CAST(P.TotalSale AS decimal(18,3)) AS TotalSale,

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

    ISNULL(P.UOM_ID,0) AS UOM_ID,
    	CASE 
            WHEN @Language = 'arb' THEN u.UOM_AR
            ELSE u.UOM
        END AS UOM ,
    P.costforCal

FROM POS_PurchaseHD HD
INNER JOIN POS_Purchase P 
    ON HD.Ds_TransNo = P.Ds_TransNo
   AND HD.Doc_Type = P.Doc_Type
AND HD.Store_Code = P.Store_No
LEFT JOIN POS_ItemPacking IPCK 
    ON IPCK.BarCode = P.Ds_BarCode AND IPCK.UnitID=P.UOM_ID AND IPCK.Product_No=P.Ds_ProdID
LEFT JOIN POS_ITEM I 
   ON I.Product_No = P.Ds_ProdID
LEFT JOIN POS_UOM U 
    ON P.UOM_ID = U.UOM_ID


WHERE P.Doc_Type = 'Inventory' AND HD.Store_Code=@StoreCode AND P.Store_No=@StoreCode
     AND P.Ds_TransNo = @InvNo

ORDER BY Sno";
            var list = db.Database.SqlQuery<PurchaseItemViewModel>(sql,
                new SqlParameter("@StoreCode", scopeStore),
                             new SqlParameter("@InvNo", Invoiceno),
                             new SqlParameter("@Language", lang)
                             ).ToList();
            if (list.Count == 0)
                return Json(new object[0], JsonRequestBehavior.AllowGet);
            else
                return Json(list, JsonRequestBehavior.AllowGet);
        }
        // GET: Purchase/MaxInvoiceNo
        [HttpGet]
        public JsonResult MaxInvoiceNo(int id)
        {
            string scopeStore = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
            using (var context = new POSDBMEntities())
            {
                // int nextNo = (context.POS_PurchaseHD.Max(x => (int?)x.Ds_TransNo) ?? 0) + 1;
                int nextNo = (context.POS_PurchaseHD
              .Where(x => x.Doc_Type == "Inventory" && x.Store_Code == scopeStore)
              .Max(x => (int?)x.Ds_TransNo) ?? 0) + 1;
                return Json(nextNo, JsonRequestBehavior.AllowGet);
            }
        }
   
        [HttpGet]
        public ActionResult GetItem(string code)
        {
            string lang = GetSessionValue();
            var sql = @"SELECT
            I.Product_No, 
        CASE 
            WHEN @Language = 'arb' THEN I.Product_NameArb 
            ELSE I.Product_NameEng 
        END AS Product_NameArb,
            CAST(p.CostLast AS decimal(18,3)) AS Product_CostPrice,
            CAST(P.SaleLast AS decimal(18,3)) AS Product_SalePrice,
            P.BarCode,P.UnitID as UOM_ID ,
				CASE 
            WHEN @Language = 'arb' THEN u.UOM_AR
            ELSE u.UOM
        END AS UOM ,
			Product_Group as GROUP_CODE,
		CASE 
            WHEN @Language = 'arb' THEN G.GROUP_NAME_Arb 
            ELSE G.GROUP_NAME_ENG 
        END AS GROUP_NAME_Arb          
        FROM POS_ITEM I
		INNER join POS_ItemPacking P On P.Product_No=I.Product_No
        LEFT JOIN POS_GROUP G ON G.GROUP_CODE = I.Product_Group
		INNER JOIN POS_UOM U ON U.UOM_ID = P.UnitID 
        WHERE P.BarCode = @code ";
            var list = db.Database.SqlQuery<ItemGroupVM>(sql,
                             new SqlParameter("@code", code),
                             new SqlParameter("@Language", lang)
                             ).ToList();

            return Json(list, JsonRequestBehavior.AllowGet);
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
        public ActionResult Print(string invno, string suppcode, string suppname, string trandate)
        {
            string lang = GetSessionValue();
            string scopeStore = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
            var ReportDate = DateTime.ParseExact(trandate, "dd-MM-yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd");
            DataTable dt = new DataTable();
            string rdlcPath = "";

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();
                using (SqlCommand cmd = new SqlCommand(@"SELECT   HD.InvType,
              HD.Ds_InvoiceNo,
              CAST(ISNULL(HD.DiscAmt,0) AS decimal(18,3)) AS DiscountAmt,
              CAST(ISNULL(HD.DiscPer,0) AS decimal(18,3)) AS DiscPer,
              CAST(ISNULL(HD.FreeAmt,0) AS decimal(18,3)) AS FreeAmt,
              CAST(ISNULL(HD.FreePer,0) AS decimal(18,3)) AS FreePer,
              CAST(ISNULL(HD.NetTotal,0) AS decimal(18,3)) AS NetTotal,
              CAST(ISNULL(HD.NetTotalSale,0) AS decimal(18,3)) AS NetTotalSale,
                P.Sno,
                P.Ds_PosNo,
                P.Ds_InvoiceNo,
                P.Ds_TransNo,
                P.Ds_Date,
                P.Ds_Time,
                P.Ds_DateNo,
                P.Ds_Rate,
                P.Ds_Qty,
               P.freeqty as Freeqty,
                P.Ds_Total,
                P.Ds_Cashier,
                P.Ds_BarCode,
                P.Ds_ProdID,
                P.Transfer_State,
                P.sup_no,
                P.group_code,
                P.ProfitPer,
                P.Ds_CustCode,
                P.Ds_Zno,
                P.Ds_Zflag,
                P.tran_tr,
                P.Ds_Cost,
                P.IUC_ID,
                P.Store_No,
                P.UOM_ID,
                P.SUPP_CODE,
               p. SUPP_NAME,
                P.Product_CostPrice,
                P.Ds_RetFlag,
                P.Doc_Type,
                 CASE 
        WHEN @Language = 'arb' THEN  C.CompanyNameArb
        ELSE C.CompanyName
    END AS CompanyNameArb,
                      CASE 
        WHEN @Language = 'arb' THEN     C.AddressArb1
        ELSE    C.AddressArb1
    END AS AddressArb1,
                	 CASE 
        WHEN @Language = 'arb' THEN U.UOM_AR
        ELSE U.UOM
    END AS Packing,
				CASE 
        WHEN @Language = 'arb' THEN I.Product_NameArb 
        ELSE I.Product_NameEng 
    END AS Ds_PName
            FROM  POS_PurchaseHD HD Inner Join POS_Purchase P  ON HD.Ds_TransNo = P.Ds_TransNo
			AND HD.Doc_Type = P.Doc_Type AND HD.Store_Code=P.Store_No
			LEFT JOIN POS_ItemPacking PACK      ON PACK.BarCode = P.Ds_BarCode AND PACK.UnitID=P.UOM_ID AND PACK.Product_No=P.Ds_ProdID
			INNer JOin  POS_ITEM I     ON I.Product_No = P.Ds_ProdID
            LEFT JOIN POS_UOM U ON P.UOM_ID = U.UOM_ID
            CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code=@StoreCode ORDER BY PosNo) C WHERE (P.Doc_Type = N'Inventory') AND HD.Store_Code=@StoreCode AND P.Store_No=@StoreCode
			AND (P.Ds_TransNo = @InvNo)  order by P.Sno", con))
                {
                    cmd.Parameters.AddWithValue("@InvNo", invno);
                    cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = scopeStore;
                    cmd.Parameters.AddWithValue("@Language", lang);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    da.Fill(dt);
                }


                if (lang == "arb")
                {
                    rdlcPath = "~/Reports/InventoryPrintArb.rdlc";
                }
                else
                {
                    rdlcPath = "~/Reports/InventoryPrint.rdlc";
                }



                if (dt.Rows.Count == 0)
                    return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>", "text/html");

                // RDLC
                LocalReport report = new LocalReport();
                report.ReportPath = Server.MapPath(rdlcPath);
                report.DataSources.Add(new ReportDataSource("DataSet1", dt));

                ReportParameter[] parms = {
                        new ReportParameter("DateFrom", trandate),
                        new ReportParameter("invno", invno),
                        new ReportParameter("TranNo",invno),
                        new ReportParameter("SuppCode",suppcode),
                        new ReportParameter("SuppName", suppname),
                        new ReportParameter("DocType", "Inventory")
                      };

                report.SetParameters(parms);

                byte[] bytes = report.Render("PDF");
                Response.AddHeader("Content-Disposition", "inline; filename=InvoiceWiseSale.pdf");
                return File(bytes, "application/pdf");
            }

        }
        [HttpGet]
        public async Task<ActionResult> SearchTransactions(string tranNo, string suppCode, string SuppName, string invoiceNo, int page = 1, int pageSize = 10)
        {
            string lang = GetSessionValue();
            var result = new PagedResult<TransactionModalViewModel>();
            var list = new List<TransactionModalViewModel>();

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                //using (SqlCommand cmd = new SqlCommand("sp_SearchInvTransactionModal", con))
                using (SqlCommand cmd = new SqlCommand("dbo.usp_SearchInventoryTransactionsStore", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 600;

                    //cmd.Parameters.Add("@DocType", SqlDbType.NVarChar).Value = "Inventory";
                    cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
                    cmd.Parameters.Add("@TranNo", SqlDbType.NVarChar).Value = (object)tranNo ?? DBNull.Value;
                    cmd.Parameters.Add("@Language", SqlDbType.NVarChar).Value = lang;
                    cmd.Parameters.Add("@PageNumber", SqlDbType.Int).Value = page;
                    cmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

                    await con.OpenAsync();

                    using (SqlDataReader dr = await cmd.ExecuteReaderAsync())
                    {
                        while (await dr.ReadAsync())
                        {
                            var item = new TransactionModalViewModel
                            {
                                Tran_No = dr["Ds_TransNo"]?.ToString(),
                                Invoice_No = dr["Ds_InvoiceNo"]?.ToString(),
                                Tran_date = dr["Ds_Date"] as DateTime?,
                                Supp_Code = dr["SUPP_CODE"]?.ToString(),
                                Supp_Name = dr["Supp_Name"]?.ToString(),
                                TotalRecords = Convert.ToInt32(dr["TotalRecords"]),
                                NetCost = dr["NetTotal"] as decimal?,
                                NetSale = dr["NetTotalSale"] as decimal?
                            };
                            list.Add(item);
                        }
                    }
                }
            }

            result.Data = list
                .OrderByDescending(x => int.TryParse(x.Tran_No, out var n) ? n : 0)
                .ToList();

            result.TotalRecords = list.FirstOrDefault()?.TotalRecords ?? 0;
            result.PageNumber = page;
            result.PageSize = pageSize;

            return PartialView("_InventoryTable", result);
        }
        [HttpGet]
        public async Task<ActionResult> CheckInvoiceDuplicate(string supplierCode, string invoiceNo)
        {
            string lang = GetSessionValue();
            using (SqlConnection con = new SqlConnection(connectionString))
            {

                //string query = @" SELECT COUNT(1) FROM POS_PurchaseHD WHERE  Supp_Code = @SupplierCode       AND CAST(Ds_InvoiceNo AS NVARCHAR)  = @InvoiceNo";
                string query = @" SELECT COUNT(1) FROM POS_PurchaseHD WHERE Doc_Type=N'Inventory' AND Store_Code=@StoreCode AND Supp_Code = @SupplierCode       AND CAST(Ds_InvoiceNo AS NVARCHAR)  = @InvoiceNo";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    //cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar).Value = supplierCode;
                    cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = Convert.ToString(Session["StoreCode"] ?? Session["Storeno"]).Trim();
                    cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar).Value = (object)supplierCode ?? DBNull.Value;
                    cmd.Parameters.Add("@InvoiceNo", SqlDbType.NVarChar).Value = invoiceNo;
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
