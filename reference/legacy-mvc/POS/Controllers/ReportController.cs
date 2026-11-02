using Microsoft.Reporting.WebForms;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Web.Mvc;
using POS.Models.ViewModels;
using System.Linq;

public partial class ReportController : Controller
{
    string strcon = ConfigurationManager.ConnectionStrings["POSReportDB"].ConnectionString;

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




   



    #region Invoicesalessummery


    public ActionResult Index()
    {
        if (Session["UserName"] == null) 
        { return RedirectToAction("Index", "Home"); }
       



        bool isAdmin = IsInventoryReportAdmin();

        string storeCode = string.Empty;
        string storeName = string.Empty;
        string storeError = string.Empty;

        if (!isAdmin)
        {
            if (!TryResolveInventoryReportStore(
                string.Empty,
                out storeCode,
                out storeName,
                out storeError))
            {
                return InventoryReportError(storeError);
            }
        }

        int loginPosNo = 0;

        if (!isAdmin)
        {
            int.TryParse(
                Convert.ToString(
                    Session["Posno"]
                    ?? Session["POS_No"]
                    ?? Session["PosNo"]
                    ?? string.Empty
                ),
                out loginPosNo
            );
        }

        ViewBag.lang = GetSessionValue();



        //    ViewBag.Today =
        //DateTime.Today.ToString(
        //    "dd/MM/yyyy",
        //    CultureInfo.InvariantCulture
        //);

        //    ViewBag.TodayIso =
        //        DateTime.Today.ToString(
        //            "yyyy-MM-dd",
        //            CultureInfo.InvariantCulture
        //        );

        ViewBag.IsAdmin = isAdmin;
        ViewBag.StoreCode = storeCode;
        ViewBag.StoreName = storeName;
        ViewBag.PosNo = loginPosNo;
        ViewBag.Today = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        return View();
    }

    [HttpPost]
    public ActionResult Index([Bind(Prefix = "DateFrom")] string DateFromText,
    [Bind(Prefix = "DateTo")] string DateToText, string InvoiceFrom, string InvoiceTo, string ReportType, string StoreCode, int? PosNo, string Barcode, string ItemName)
    {

        DateTime DateFrom;
        DateTime DateTo;

        if (!TryParseInventoryReportDate(DateFromText, out DateFrom) ||
            !TryParseInventoryReportDate(DateToText, out DateTo))
        {
            return Content("Invalid date / التاريخ غير صحيح");
        }

        if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
        string lang = GetSessionValue();

        string resolvedStoreCode;
        string resolvedStoreName;
        string storeError;

        if (!TryResolveInventoryReportStore(
            StoreCode, out resolvedStoreCode, out resolvedStoreName, out storeError))
        {
            return InventoryReportError(storeError);
        }

        int resolvedPosNo = 0;

        if (IsInventoryReportAdmin())
        {
            if (!PosNo.HasValue || PosNo.Value <= 0)
            {
                return InventoryReportError(
                    "Please select POS No."
                );
            }

            resolvedPosNo = PosNo.Value;
        }
        else
        {
            int.TryParse(
                Convert.ToString(
                    Session["Posno"]
                    ?? Session["POS_No"]
                    ?? Session["PosNo"]
                    ?? string.Empty
                ),
                out resolvedPosNo
            );

            if (resolvedPosNo <= 0)
            {
                return InventoryReportError(
                    "Login POS No. is missing. Please login again."
                );
            }
        }

        //string DateFromNo = DateFrom.ToString("yyyyMMdd");
        //string DateToNo = DateTo.ToString("yyyyMMdd");

        //string DateFromNo = DateFrom.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

        //string DateToNo = DateTo.ToString( "yyyyMMdd",  CultureInfo.InvariantCulture );


        int DateFromNo = int.Parse(  DateFrom.ToString("yyyyMMdd", CultureInfo.InvariantCulture));

        int DateToNo = int.Parse(DateTo.ToString("yyyyMMdd", CultureInfo.InvariantCulture));


        DataTable dt = new DataTable();
        StringBuilder sb = new StringBuilder();

        sb.Append(@"
        SELECT 
            CASE
        WHEN @Language = 'arb'
        THEN ISNULL(
            NULLIF(LTRIM(RTRIM(AC.CompanyNameArb)), ''),
            AC.CompanyName
        )
        ELSE ISNULL(
            NULLIF(LTRIM(RTRIM(AC.CompanyName)), ''),
            AC.CompanyNameArb
        )
    END AS CompanyNameArb,

    CASE WHEN @Language = 'arb'
        THEN ISNULL( NULLIF(LTRIM(RTRIM(AC.AddressArb1)), ''),
            AC.Address1
        )
        ELSE ISNULL( NULLIF(LTRIM(RTRIM(AC.Address1)), ''),
            AC.AddressArb1
        )
    END AS AddressArb1, AC.AddressArb1,
            DM.Ds_InvoiceNo,
       COALESCE(CONVERT( VARCHAR(10), TRY_CONVERT( DATE,
       NULLIF(  LTRIM(RTRIM(CONVERT(NVARCHAR(30), DM.Ds_Date))),  '' ),23  ),  105 ),
      REPLACE( LTRIM(RTRIM(CONVERT(NVARCHAR(30), DM.Ds_Date))),'/' , '-')
       ) AS Ds_Date,

            DM.Ds_Time, DM.Ds_DateNo,
            DM.Ds_Cashier, DM.Ds_Amount, DM.Ds_Zno,  DM.Ds_AmEx,
            DM.Ds_Cash, DM.Ds_Knet, DM.Ds_Visa,
            DM.Ds_Master  as Ds_Master, DM.Ds_Change,
            DM.ApproveCode AS Ds_Approv_Code,
            ISNULL(DM.DeliveryCharges, 0) AS DeliveryCharges

        FROM POS_Daymast DM

        OUTER APPLY (
            SELECT TOP 1 CompanyName, CompanyNameArb, Address1, AddressArb1
            FROM POS_AppCompany AC
            WHERE AC.Store_Code = DM.Store_No
            ORDER BY AC.Store_Code
        ) AC

        WHERE DM.Ds_DateNo BETWEEN @DateFrom AND @DateTo
     AND LTRIM(RTRIM(  ISNULL(  CAST(DM.Store_No AS NVARCHAR(20)),N'')
    )) = @StoreCode

     AND ISNULL(DM.Ds_PosNo, 0) = @PosNo");

        // Report Type Filter
        if (ReportType == "Sales")
            sb.Append(" AND DM.Ds_Amount <> 0 ");
        else if (ReportType == "Sales Return")
            sb.Append(" AND DM.Ds_Amount < 0 ");

        // Invoice Range Filter
        if (!string.IsNullOrWhiteSpace(InvoiceFrom) && !string.IsNullOrWhiteSpace(InvoiceTo))
            sb.Append(" AND DM.Ds_InvoiceNo BETWEEN @InvFrom AND @InvTo ");

        sb.Append(" ORDER BY DM.Ds_InvoiceNo ");

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(sb.ToString(), con))
        {
            cmd.Parameters.Add("@Language", SqlDbType.NVarChar, 10).Value = lang;
            cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = resolvedStoreCode;
            cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar, 20).Value = resolvedStoreName;
            cmd.Parameters.Add("@PosNo", SqlDbType.Int).Value = resolvedPosNo;

            cmd.Parameters.Add("@DateFrom", SqlDbType.Int).Value = DateFromNo;


            cmd.Parameters.Add("@DateTo", SqlDbType.Int).Value = DateToNo;


            //cmd.Parameters.AddWithValue("@DateFrom", DateFrom);
            //cmd.Parameters.AddWithValue("@DateTo", DateToNo);

            if (!string.IsNullOrWhiteSpace(InvoiceFrom))
                cmd.Parameters.AddWithValue("@InvFrom", InvoiceFrom);

            if (!string.IsNullOrWhiteSpace(InvoiceTo))
                cmd.Parameters.AddWithValue("@InvTo", InvoiceTo);

            SqlDataAdapter da = new SqlDataAdapter(cmd);
            da.Fill(dt);
        }

        if (dt.Rows.Count == 0)
        {
            return Content(
                "<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>",
                "text/html"
            );
        }

        string rdlcPath = string.Empty;
        if (lang == "arb")
        {
            rdlcPath = "~/Reports/InvWiseSaleSummaryArb.rdlc";
        }
        else
        {
            rdlcPath = "~/Reports/InvWiseSaleSummary.rdlc";
        }
        LocalReport report = new LocalReport();
        report.ReportPath = Server.MapPath(rdlcPath);
        report.DataSources.Add(new ReportDataSource("DataSet1", dt));

        ReportParameter[] parms = new ReportParameter[]
        {

        new ReportParameter("datefrom", DateFrom.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
        new ReportParameter( "dateto", DateTo.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
        //new ReportParameter("datefrom", DateFrom.ToString("dd/MM/yyyy")),
       // new ReportParameter("dateto", DateTo.ToString("dd/MM/yyyy")),
        new ReportParameter("Invfrom", InvoiceFrom ?? ""),
        new ReportParameter("Invto", InvoiceTo ?? ""),
         new ReportParameter( "StoreCode",  resolvedStoreCode ?? ""  ),
        new ReportParameter("StoreName", resolvedStoreName ?? ""   ),



        new ReportParameter("Heading", ReportType)
        };

        report.SetParameters(parms);

        string mimeType, encoding, extension;
        string[] streamids;
        Warning[] warnings;

        byte[] bytes = report.Render(
            "PDF", null,
            out mimeType, out encoding, out extension,
            out streamids, out warnings
        );

        Response.AddHeader("Content-Disposition", "inline; filename=InvoiceReport.pdf");

        return File(bytes, "application/pdf");
    }

    #endregion

    #region InvoiceWiseSaleDetails
    public ActionResult InvoiceWiseSaleDetails()
    {
        if (Session["UserName"] == null)
        {
            return RedirectToAction("Index", "Home");
        }

        bool isAdmin = IsInventoryReportAdmin();

        string storeCode = string.Empty;
        string storeName = string.Empty;
        string storeError = string.Empty;

        if (!isAdmin)
        {
            if (!TryResolveInventoryReportStore(
                string.Empty,
                out storeCode,
                out storeName,
                out storeError))
            {
                return InventoryReportError(storeError);
            }
        }

        int loginPosNo = 0;

        if (!isAdmin)
        {
            int.TryParse(
                Convert.ToString(
                    Session["Posno"]
                    ?? Session["POS_No"]
                    ?? Session["PosNo"]
                    ?? string.Empty
                ),
                out loginPosNo
            );
        }

        ViewBag.lang = GetSessionValue();
        ViewBag.IsAdmin = isAdmin;
        ViewBag.StoreCode = storeCode;
        ViewBag.StoreName = storeName;
        ViewBag.PosNo = loginPosNo;
        ViewBag.Today = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);


        return View();
    }
    [HttpPost]
    public ActionResult InvoiceWiseSaleDetails(
        //DateTime DateFrom,
        //DateTime DateTo,
        [Bind(Prefix = "DateFrom")] string DateFromText,
         [Bind(Prefix = "DateTo")] string DateToText,
        string InvoiceFrom, string InvoiceTo, string ReportType, string StoreCode, int? PosNo,
        string Barcode, string ItemName)
    {
        DateTime DateFrom;
        DateTime DateTo;

        if (!TryParseInventoryReportDate(DateFromText, out DateFrom) ||
            !TryParseInventoryReportDate(DateToText, out DateTo))
        {
            return Content("Invalid date / التاريخ غير صحيح");
        }

        if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
        string lang = GetSessionValue();

        string resolvedStoreCode;
        string resolvedStoreName;
        string storeError;

        if (!TryResolveInventoryReportStore(
            StoreCode,
            out resolvedStoreCode,
            out resolvedStoreName,
            out storeError))
        {
            return InventoryReportError(storeError);
        }

        int resolvedPosNo = 0;

        if (IsInventoryReportAdmin())
        {
            if (!PosNo.HasValue || PosNo.Value <= 0)
            {
                return InventoryReportError(
                    "Please select POS No."
                );
            }

            resolvedPosNo = PosNo.Value;
        }
        else
        {
            int.TryParse(
                Convert.ToString(
                    Session["Posno"]
                    ?? Session["POS_No"]
                    ?? Session["PosNo"]
                    ?? string.Empty
                ),
                out resolvedPosNo
            );

            if (resolvedPosNo <= 0)
            {
                return InventoryReportError(
                    "Login POS No. is missing. Please login again."
                );
            }
        }
        //string DateFromNo = DateFrom.ToString("yyyyMMdd");
        //string DateToNo = DateTo.ToString("yyyyMMdd");

        string DateFromNo = DateFrom.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        string DateToNo = DateTo.ToString("yyyyMMdd", CultureInfo.InvariantCulture);


        DataTable dt = new DataTable();
        StringBuilder sb = new StringBuilder();

        sb.Append(@"
        SELECT 
            DT.Sno, DT.Ds_PosNo, DT.Ds_InvoiceNo,
      COALESCE(CONVERT( VARCHAR(10), TRY_CONVERT( DATE,
       NULLIF(  LTRIM(RTRIM(CONVERT(NVARCHAR(30), DT.Ds_Date))),  '' ),23  ),  105 ),
      REPLACE( LTRIM(RTRIM(CONVERT(NVARCHAR(30), DT.Ds_Date))),'/' , '-' )
       ) AS Ds_Date,
            DT.Ds_Time, DT.Ds_DateNo,
            DT.Ds_Rate, DT.Ds_Qty, DT.Ds_Total, DT.Ds_Cashier, DT.Ds_BarCode,
            DT.Ds_ProdID, DT.Transfer_State, DT.sup_no, DT.group_code,
            DT.ProfitPer, DT.Ds_CustCode, DT.Ds_Zno, DT.Ds_Zflag, DT.tran_tr,
            DT.Ds_Cost, DT.IUC_ID, DT.Store_No, DT.UOM_ID, DT.Packing,
            DT.SUPP_CODE, DT.SUPP_NAME, DT.Product_CostPrice, DT.Ds_RetFlag,
ISNULL((
    SELECT TOP 1 DM.DeliveryCharges
    FROM POS_Daymast DM
    WHERE DM.Ds_InvoiceNo = DT.Ds_InvoiceNo
      AND DM.Ds_DateNo = DT.Ds_DateNo
      AND ISNULL(DM.Ds_PosNo, 0) = ISNULL(DT.Ds_PosNo, 0)
      AND DM.Store_No = DT.Store_No
), 0) AS DeliveryCharges,
            			       CASE 
        WHEN @Language = 'arb' THEN  AC.CompanyNameArb
        ELSE AC.CompanyName
    END AS CompanyNameArb,
                      CASE 
        WHEN @Language = 'arb' THEN     AC.AddressArb1
        ELSE    AC.Address1
    END AS AddressArb1,
	 CASE 
        WHEN @Language = 'arb' THEN I.Product_NameArb 
        ELSE I.Product_NameEng 
    END AS Ds_PName

        FROM POS_DayTran DT
LEFT JOIN POS_ItemPacking IPCK 
    ON IPCK.BarCode = DT.Ds_BarCode

LEFT JOIN POS_ITEM I 
    ON I.Product_No = IPCK.Product_No
        OUTER APPLY (
            SELECT TOP 1 CompanyNameArb,CompanyName, AddressArb1,Address1
            FROM POS_AppCompany AC
            WHERE AC.Store_Code = DT.Store_No
            ORDER BY AC.Store_Code
        ) AC

        WHERE DT.Ds_DateNo BETWEEN @DateFrom AND @DateTo
AND LTRIM(RTRIM(
        ISNULL(
            CAST(DT.Store_No AS NVARCHAR(20)),
            N''
        )
    )) = @StoreCode

AND ISNULL(DT.Ds_PosNo, 0) = @PosNo
    ");

        // Report Type Filter
        if (ReportType == "Sales")
            sb.Append(" AND DT.Ds_Rate <> 0 ");
        else if (ReportType == "Sales Return")
            sb.Append(" AND DT.Ds_Rate < 0 ");

        // Invoice Range Filter
        if (!string.IsNullOrWhiteSpace(InvoiceFrom) && !string.IsNullOrWhiteSpace(InvoiceTo))
            sb.Append(" AND DT.Ds_InvoiceNo BETWEEN @InvFrom AND @InvTo ");

        if (!string.IsNullOrWhiteSpace(Barcode))
            sb.Append(" AND DT.Ds_BarCode = @Barcode ");

        if (!string.IsNullOrWhiteSpace(ItemName))
            sb.Append(" AND (CHARINDEX(@ItemName, I.Product_NameEng) > 0 OR CHARINDEX(@ItemName, I.Product_NameArb) > 0) ");

        if (!string.IsNullOrWhiteSpace(Barcode))
            sb.Append(" AND DT.Ds_BarCode = @Barcode ");

        if (!string.IsNullOrWhiteSpace(ItemName))
            sb.Append(" AND (CHARINDEX(@ItemName, I.Product_NameEng) > 0 OR CHARINDEX(@ItemName, I.Product_NameArb) > 0) ");

        sb.Append(" ORDER BY DT.Ds_InvoiceNo ");

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(sb.ToString(), con))
        {
            cmd.Parameters.AddWithValue("@Language", lang);
            cmd.Parameters.Add(
            "@StoreCode", SqlDbType.NVarChar, 20).Value = resolvedStoreCode;
            cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar, 20).Value = resolvedStoreName;
            cmd.Parameters.Add("@PosNo", SqlDbType.Int).Value = resolvedPosNo;
            cmd.Parameters.AddWithValue("@DateFrom", DateFromNo);
            cmd.Parameters.AddWithValue("@DateTo", DateToNo);

            if (!string.IsNullOrWhiteSpace(InvoiceFrom))
                cmd.Parameters.AddWithValue("@InvFrom", InvoiceFrom);

            if (!string.IsNullOrWhiteSpace(InvoiceTo))
                cmd.Parameters.AddWithValue("@InvTo", InvoiceTo);

            if (!string.IsNullOrWhiteSpace(Barcode))
                cmd.Parameters.AddWithValue("@Barcode", Barcode.Trim());

            if (!string.IsNullOrWhiteSpace(ItemName))
                cmd.Parameters.AddWithValue("@ItemName", ItemName.Trim());

            SqlDataAdapter da = new SqlDataAdapter(cmd);
            da.Fill(dt);
        }

        if (dt.Rows.Count == 0)
        {
            return Content("<h3 style='color:red;text-align:center;margin-top:50px'>Record Not Found</h3>", "text/html");
        }

        ReportViewer reportViewer = new ReportViewer();
        reportViewer.ProcessingMode = ProcessingMode.Local;

        string rdlcPath = string.Empty;
        if (lang == "arb")
        {
            rdlcPath = "~/Reports/InvWiseSaleDetailsArb.rdlc";
        }
        else
        {
            rdlcPath = "~/Reports/InvWiseSaleDetails.rdlc";
        }

        reportViewer.LocalReport.ReportPath = Server.MapPath(rdlcPath); 
        reportViewer.LocalReport.DataSources.Add(new ReportDataSource("DataSet1", dt));

        ReportParameter[] parms = new ReportParameter[]
        {
        new ReportParameter("Heading", ReportType),
        new ReportParameter("datefrom", DateFrom.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
        new ReportParameter("dateto", DateTo.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
          new ReportParameter( "StoreCode",  resolvedStoreCode ?? ""  ),
         new ReportParameter("StoreName", resolvedStoreName ?? ""   ),
        new ReportParameter("Invfrom", InvoiceFrom ?? ""),
        new ReportParameter("Invto", InvoiceTo ?? "")
        };

        reportViewer.LocalReport.SetParameters(parms);

        string mimeType, encoding, extension;
        string[] streamids;
        Warning[] warnings;

        byte[] bytes = reportViewer.LocalReport.Render(
            "PDF", null,
            out mimeType, out encoding, out extension,
            out streamids, out warnings
        );

        Response.AddHeader("Content-Disposition", "inline; filename=InvWiseSaleDetails.pdf");

        return File(bytes, "application/pdf");
    }
    #endregion

    //    #region Salereport
    //    public ActionResult Salereport()
    //    {
    //        if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
    //        string lang = GetSessionValue();
    //        ViewBag.lang = lang;
    //        return View();
    //    }

    //    [HttpPost]
    //    public ActionResult Salereport(DateTime DateFrom, DateTime DateTo, string ReportMode)
    //    {
    //        if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
    //        string lang = GetSessionValue();
    //        string DateFromNo = DateFrom.ToString("yyyyMMdd");
    //        string DateToNo = DateTo.ToString("yyyyMMdd");

    //        DataTable dt = new DataTable();
    //        string rdlcPath = "";

    //        using (SqlConnection con = new SqlConnection(strcon))
    //        {
    //            con.Open();          
    //            if (ReportMode == "Details")
    //            {               
    //                using (SqlCommand checkCmd = new SqlCommand(
    //                    "SELECT 1 FROM POS_DayTran WHERE Ds_DateNo BETWEEN @From AND @To", con))
    //                {
    //                    checkCmd.Parameters.AddWithValue("@From", DateFromNo);
    //                    checkCmd.Parameters.AddWithValue("@To", DateToNo);

    //                    object exists = checkCmd.ExecuteScalar();
    //                    if (exists == null)
    //                        return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>", "text/html");
    //                }


    //                new SqlCommand("DELETE FROM TempSalesDetails", con).ExecuteNonQuery();

    //                // 3️⃣ INSERT SALES
    //                using (SqlCommand cmd = new SqlCommand(@"
    //                INSERT INTO TempSalesDetails
    //                (Ds_Date, Ds_invoiceNo, Itemcode, Suppcode, SuppName, SaleQty, RetQty, UnitPrice, Total, Dateno, ItemName, Doc_Type)
    //                SELECT Ds_Date, Ds_invoiceNo, Ds_BarCode, SUPP_CODE, SUPP_NAME,
    //                       Ds_Qty, 0, Ds_Rate, Ds_Total, Ds_DateNo, Ds_PName, 'Sales'
    //                FROM POS_DayTran
    //                WHERE Ds_Rate > 0 AND Ds_DateNo BETWEEN @From AND @To", con))
    //                {
    //                    cmd.Parameters.AddWithValue("@From", DateFromNo);
    //                    cmd.Parameters.AddWithValue("@To", DateToNo);
    //                    cmd.ExecuteNonQuery();
    //                }

    //                // 4️⃣ INSERT SALES RETURN
    //                using (SqlCommand cmd = new SqlCommand(@"
    //                INSERT INTO TempSalesDetails
    //                (Ds_Date, Ds_invoiceNo, Itemcode, Suppcode, SuppName, SaleQty, RetQty, UnitPrice, Total, Dateno, ItemName, Doc_Type)
    //                SELECT Ds_Date, Ds_invoiceNo, Ds_BarCode, SUPP_CODE, SUPP_NAME,
    //                       0, Ds_Qty, Ds_Rate, Ds_Total, Ds_DateNo, Ds_PName, 'Sales Return'
    //                FROM POS_DayTran
    //                WHERE Ds_Rate < 0 AND Ds_DateNo BETWEEN @From AND @To", con))
    //                {
    //                    cmd.Parameters.AddWithValue("@From", DateFromNo);
    //                    cmd.Parameters.AddWithValue("@To", DateToNo);
    //                    cmd.ExecuteNonQuery();
    //                }

    //                // 5️⃣ FETCH REPORT DATA
    //                using (SqlCommand cmd = new SqlCommand(@"
    //                             SELECT T.Ds_Date, T.Ds_invoiceNo, T.Itemcode, T.Suppcode, T.SuppName,
    //        T.SaleQty, T.RetQty, T.UnitPrice, T.Total, T.Dateno,
    //        AC.CompanyNameArb, AC.AddressArb1,  T.discamt, T.Doc_Type,
    //			 CASE 
    //        WHEN @Language = 'arb' THEN  AC.CompanyNameArb
    //        ELSE AC.CompanyName
    //    END AS CompanyNameArb,
    //                      CASE 
    //        WHEN @Language = 'arb' THEN     AC.AddressArb1
    //        ELSE    AC.AddressArb1
    //    END AS AddressArb1,

    //	 CASE 
    //        WHEN @Language = 'arb' THEN I.Product_NameArb 
    //        ELSE I.Product_NameEng 
    //    END AS ItemName
    // FROM TempSalesDetails T
    // LEFT JOIN POS_ItemPacking IPCK 
    //    ON IPCK.BarCode = T.Itemcode

    //LEFT JOIN POS_ITEM I 
    //    ON I.Product_No = IPCK.Product_No
    //  OUTER APPLY (
    //    SELECT TOP 1 CompanyNameArb,CompanyName, AddressArb1,Address1
    //    FROM POS_AppCompany AC    
    //    ORDER BY AC.Store_Code
    //) AC
    // ORDER BY T.Dateno, T.Ds_invoiceNo", con))
    //                {
    //                    cmd.Parameters.AddWithValue("@Language", lang);
    //                    SqlDataAdapter da = new SqlDataAdapter(cmd);
    //                    da.Fill(dt);
    //                }
    //                if (lang == "arb")
    //                {
    //                    rdlcPath = "~/Reports/SaleinvoicewiseDetailsArb.rdlc";
    //                }
    //                else
    //                {
    //                    rdlcPath = "~/Reports/SaleinvoicewiseDetails.rdlc";
    //                }

    //            }

    //            // ================= SUMMARY REPORT (UNCHANGED) =================
    //            else
    //            {
    //                using (SqlCommand cmd = new SqlCommand(@"
    //                 SELECT 
    //            AC.CompanyNameArb, AC.AddressArb1,
    //            DM.Ds_InvoiceNo, DM.Ds_Date, DM.Ds_Time, DM.Ds_DateNo,
    //            DM.Ds_Cashier, DM.Ds_Amount, DM.Ds_Zno,  DM.Ds_AmEx,
    //            DM.Ds_Cash, DM.Ds_Knet, DM.Ds_Visa,
    //            DM.Ds_Master, DM.Ds_Change,
    //            DM.ApproveCode AS Ds_Approv_Code

    //        FROM POS_Daymast DM

    //        OUTER APPLY (
    //            SELECT TOP 1 CompanyNameArb, AddressArb1
    //            FROM POS_AppCompany AC
    //            WHERE AC.Store_Code = DM.Store_No
    //            ORDER BY AC.Store_Code
    //        ) AC

    //        WHERE DM.Ds_DateNo BETWEEN @DateFrom AND @DateTo", con))
    //                {
    //                    cmd.Parameters.AddWithValue("@DateFrom", DateFromNo);
    //                    cmd.Parameters.AddWithValue("@DateTo", DateToNo);

    //                    SqlDataAdapter da = new SqlDataAdapter(cmd);
    //                    da.Fill(dt);
    //                }
    //                if (lang == "arb")
    //                {
    //                    rdlcPath = "~/Reports/SaleinvoicewiseSummaryArb.rdlc";
    //                }
    //                else
    //                {
    //                    rdlcPath = "~/Reports/SaleinvoicewiseSummary.rdlc";
    //                }

    //            }
    //        }

    //        if (dt.Rows.Count == 0)
    //            return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>", "text/html");

    //        // RDLC
    //        LocalReport report = new LocalReport();
    //        report.ReportPath = Server.MapPath(rdlcPath);
    //        report.DataSources.Add(new ReportDataSource("DataSet1", dt));

    //        ReportParameter[] parms = {
    //        new ReportParameter("datefrom", DateFrom.ToString("dd-MM-yyyy")),
    //        new ReportParameter("dateto", DateTo.ToString("dd-MM-yyyy"))
    //    };

    //        report.SetParameters(parms);

    //        byte[] bytes = report.Render("PDF");
    //        Response.AddHeader("Content-Disposition", "inline; filename=InvoiceWiseSale.pdf");
    //        return File(bytes, "application/pdf");
    //    }

    //    //[HttpPost]
    //    //public ActionResult Salereport(DateTime DateFrom, DateTime DateTo, string ReportMode)
    //    //{
    //    //    string DateFromNo = DateFrom.ToString("yyyyMMdd");
    //    //    string DateToNo = DateTo.ToString("yyyyMMdd");

    //    //    DataTable dt = new DataTable();
    //    //    string rdlcPath = "";
    //    //    StringBuilder sb = new StringBuilder();

    //    //    using (SqlConnection con = new SqlConnection(strcon))
    //    //    {
    //    //        con.Open();


    //    //        //  DETAILS REPORT

    //    //        if (ReportMode == "Details")
    //    //        {
    //    //            sb.Append(@"
    //    //            SELECT T.Ds_Date, T.Ds_invoiceNo, T.Itemcode, T.Suppcode, T.SuppName,
    //    //                   T.SaleQty, T.RetQty, T.UnitPrice, T.Total, T.Dateno,
    //    //                   C.CompanyNameArb, C.AddressArb1, T.ItemName, T.discamt, T.Doc_Type
    //    //            FROM TempSalesDetails T
    //    //            CROSS JOIN POS_AppCompany C
    //    //            WHERE T.Dateno BETWEEN @From AND @To
    //    //            ORDER BY T.Dateno, T.Ds_invoiceNo");

    //    //            using (SqlCommand cmd = new SqlCommand(sb.ToString(), con))
    //    //            {
    //    //                cmd.Parameters.AddWithValue("@From", DateFromNo);
    //    //                cmd.Parameters.AddWithValue("@To", DateToNo);

    //    //                SqlDataAdapter da = new SqlDataAdapter(cmd);
    //    //                da.Fill(dt);
    //    //            }

    //    //            rdlcPath = "~/Reports/SaleinvoicewiseDetails.rdlc";
    //    //        }

    //    //        //  SUMMARY REPORT

    //    //        else
    //    //        {
    //    //            sb.Append(@"
    //    //            SELECT C.CompanyNameArb, C.AddressArb1, DM.Ds_InvoiceNo,
    //    //                   FORMAT(TRY_CONVERT(date, DM.Ds_Date), 'dd-MM-yyyy') AS Ds_Date,
    //    //                   DM.Ds_Time, DM.Ds_DateNo, DM.Ds_Cashier, DM.Ds_Amount,
    //    //                   DM.Ds_Zno, DM.Ds_ZFlag, DM.Ds_Cash, DM.Ds_Knet,
    //    //                   DM.Ds_Visa, DM.Ds_Master as DS_Link, DM.Ds_Change,
    //    //                   DM.ApproveCode as Ds_Approv_Code
    //    //            FROM POS_DayMast DM
    //    //            CROSS JOIN POS_AppCompany C
    //    //            WHERE DM.Ds_DateNo BETWEEN @From AND @To
    //    //            ORDER BY DM.Ds_InvoiceNo");

    //    //            using (SqlCommand cmd = new SqlCommand(sb.ToString(), con))
    //    //            {
    //    //                cmd.Parameters.AddWithValue("@From", DateFromNo);
    //    //                cmd.Parameters.AddWithValue("@To", DateToNo);

    //    //                SqlDataAdapter da = new SqlDataAdapter(cmd);
    //    //                da.Fill(dt);
    //    //            }

    //    //            rdlcPath = "~/Reports/SaleinvoicewiseSummary.rdlc";
    //    //        }
    //    //    }

    //    //    if (dt.Rows.Count == 0)
    //    //        return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>", "text/html");


    //    //    LocalReport report = new LocalReport();
    //    //    report.ReportPath = Server.MapPath(rdlcPath);
    //    //    report.DataSources.Add(new ReportDataSource("DataSet1", dt));

    //    //    ReportParameter[] parms = new ReportParameter[]
    //    //    {
    //    //    new ReportParameter("datefrom", DateFrom.ToString("dd-MM-yyyy")),
    //    //    new ReportParameter("dateto", DateTo.ToString("dd-MM-yyyy"))
    //    //    };

    //    //    report.SetParameters(parms);

    //    //    string mimeType, encoding, extension;
    //    //    string[] streamids;
    //    //    Warning[] warnings;

    //    //    byte[] bytes = report.Render("PDF", null, out mimeType, out encoding, out extension, out streamids, out warnings);

    //    //    Response.AddHeader("Content-Disposition", "inline; filename=InvoiceWiseSale.pdf");
    //    //    return File(bytes, "application/pdf");
    //    //}
    //    #endregion


//    #region Salereport --- new 

//    public ActionResult Salereport()
//    {
//        if (Session["UserName"] == null)
//        {
//            return RedirectToAction("Index", "Home");
//        }

//        string lang = GetSessionValue();
//        ViewBag.lang = lang;

//        var model = new SalesReportFilterViewModel
//        {
//            DateFrom = DateTime.Today,
//            DateTo = DateTime.Today,

//            // Default Sales rakha hai.
//            // "Both" remove kiya hai kyunki required dropdown mein
//            // sirf Sales aur Sales Return chahiye.
//            ReportType = "Sales",

//            ReportMode = "Summary"
//        };

//        PrepareSalesReportModel(model);
//        return View(model);
//    }

//    [HttpPost]
//    [ValidateAntiForgeryToken]
//    public ActionResult Salereport(SalesReportFilterViewModel model)
//    {
//        if (Session["UserName"] == null)
//        {
//            return RedirectToAction("Index", "Home");
//        }

//        if (model == null ||
//            !model.DateFrom.HasValue ||
//            !model.DateTo.HasValue)
//        {
//            return ReportError("Date From and Date To are required.");
//        }

//        if (model.DateFrom.Value.Date > model.DateTo.Value.Date)
//        {
//            return ReportError("Date From cannot be greater than Date To.");
//        }

//        if (model.PosNo.HasValue && model.PosNo.Value <= 0)
//        {
//            return ReportError("POS No. must be greater than zero.");
//        }

//        string reportMode =
//            Convert.ToString(model.ReportMode ?? string.Empty).Trim();

//        string reportType =
//            Convert.ToString(model.ReportType ?? string.Empty).Trim();

//        bool isSummary =
//            reportMode.Equals(
//                "Summary",
//                StringComparison.OrdinalIgnoreCase);

//        bool isDetails =
//            reportMode.Equals(
//                "Details",
//                StringComparison.OrdinalIgnoreCase);

//        if (!isSummary && !isDetails)
//        {
//            return ReportError("Invalid Report Type.");
//        }

//        bool isSales =
//            reportType.Equals(
//                "Sales",
//                StringComparison.OrdinalIgnoreCase);

//        bool isSalesReturn =
//            reportType.Equals(
//                "Sales Return",
//                StringComparison.OrdinalIgnoreCase);

//        if (!isSales && !isSalesReturn)
//        {
//            return ReportError("Invalid Sales Type.");
//        }

//        string storeCode;
//        string storeName;
//        string storeError;

//        /*
//            Existing TryResolveStore ko hi use kiya hai.

//            Admin:
//            - Screen se selected Store Code lega.

//            Manager / Cashier:
//            - Browser se bheja Store Code ignore hoga.
//            - Login Session StoreCode / Storeno use hoga.

//            Isliye ek store ka data dusre store mein nahi aayega.
//        */
//        if (!TryResolveStore(
//            model.StoreCode,
//            out storeCode,
//            out storeName,
//            out storeError))
//        {
//            return ReportError(storeError);
//        }

//        string lang = GetSessionValue();

//        string dateFromNo =
//            model.DateFrom.Value.ToString(
//                "yyyyMMdd",
//                CultureInfo.InvariantCulture);

//        string dateToNo =
//            model.DateTo.Value.ToString(
//                "yyyyMMdd",
//                CultureInfo.InvariantCulture);

//        DataTable dt = new DataTable();
//        string rdlcPath;

//        using (SqlConnection con = new SqlConnection(strcon))
//        {
//            con.Open();

//            // =====================================================
//            // DETAILS REPORT
//            // =====================================================
//            if (isDetails)
//            {
//                StringBuilder detailsSql = new StringBuilder(@"
//SELECT
//    CASE
//        WHEN TRY_CONVERT(
//            DATE,
//            NULLIF(LTRIM(RTRIM(DT.Ds_Date)), N''),
//            23) IS NOT NULL
//        THEN CONVERT(
//            VARCHAR(10),
//            TRY_CONVERT(
//                DATE,
//                NULLIF(LTRIM(RTRIM(DT.Ds_Date)), N''),
//                23),
//            103)

//        WHEN TRY_CONVERT(
//            DATE,
//            NULLIF(LTRIM(RTRIM(DT.Ds_Date)), N''),
//            105) IS NOT NULL
//        THEN CONVERT(
//            VARCHAR(10),
//            TRY_CONVERT(
//                DATE,
//                NULLIF(LTRIM(RTRIM(DT.Ds_Date)), N''),
//                105),
//            103)

//        ELSE REPLACE(
//            LTRIM(RTRIM(ISNULL(DT.Ds_Date, N''))),
//            N'-',
//            N'/')
//    END AS Ds_Date,

//    DT.Ds_InvoiceNo AS Ds_invoiceNo,
//    DT.Ds_BarCode AS Itemcode,
//    DT.SUPP_CODE AS Suppcode,
//    DT.SUPP_NAME AS SuppName,

//    CASE
//        WHEN ISNULL(DM.Ds_Amount, 0) > 0
//         AND ISNULL(DT.Ds_Rate, 0) > 0
//        THEN ABS(ISNULL(DT.Ds_Qty, 0))
//        ELSE 0
//    END AS SaleQty,

//    CASE
//        WHEN ISNULL(DM.Ds_Amount, 0) < 0
//         AND ISNULL(DT.Ds_Rate, 0) < 0
//        THEN ABS(ISNULL(DT.Ds_Qty, 0))
//        ELSE 0
//    END AS RetQty,

//    /*
//        Return DB mein rate negative save hota hai.
//        Report par readable price positive dikhaya hai.
//    */
//    ABS(ISNULL(DT.Ds_Rate, 0)) AS UnitPrice,

//    /*
//        Sales total positive.
//        Sales Return total negative.
//        Isse net total mathematically correct rahega.
//    */
//    CASE
//        WHEN ISNULL(DM.Ds_Amount, 0) < 0
//         AND ISNULL(DT.Ds_Rate, 0) < 0
//        THEN -ABS(ISNULL(DT.Ds_Total, 0))
//        ELSE ABS(ISNULL(DT.Ds_Total, 0))
//    END AS Total,

//    DT.Ds_DateNo AS Dateno,

//    CASE
//        WHEN @Language = N'arb'
//        THEN COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(DT.Ds_PName)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(DT.Ds_PnameEng)),
//                N''),
//            DT.Ds_ProdID)
//        ELSE COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(DT.Ds_PnameEng)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(DT.Ds_PName)),
//                N''),
//            DT.Ds_ProdID)
//    END AS ItemName,

//    CAST(0 AS DECIMAL(18,3)) AS discamt,

//    CASE
//        WHEN ISNULL(DM.Ds_Amount, 0) < 0
//         AND ISNULL(DT.Ds_Rate, 0) < 0
//        THEN N'Sales Return'
//        ELSE N'Sales'
//    END AS Doc_Type,

//    CASE
//        WHEN @Language = N'arb'
//        THEN COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(AC.CompanyNameArb)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(AC.CompanyName)),
//                N''))
//        ELSE COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(AC.CompanyName)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(AC.CompanyNameArb)),
//                N''))
//    END AS CompanyNameArb,

//    CASE
//        WHEN @Language = N'arb'
//        THEN COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(AC.AddressArb1)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(AC.Address1)),
//                N''))
//        ELSE COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(AC.Address1)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(AC.AddressArb1)),
//                N''))
//    END AS AddressArb1,

//    LTRIM(RTRIM(DT.Store_No)) AS Store_Code,
//    LTRIM(RTRIM(ISNULL(SD.Store_Name, N''))) AS Store_Name,
//    DT.Ds_PosNo,

//    /*
//        Sales Return mein original invoice reference.
//        Sales mein normally zero rahega.
//    */
//    ISNULL(DM.Pre_PosNo, 0) AS Original_PosNo,
//    ISNULL(DM.Pre_InvoiceNo, 0) AS Original_InvoiceNo

//FROM dbo.POS_DayTran DT

///*
//    LEFT JOIN ko INNER JOIN kiya hai.

//    Reason:
//    Detail row tabhi report mein aani chahiye jab uska exact
//    header same Store + POS + Invoice par milta ho.
//*/
//INNER JOIN dbo.POS_DayMast DM
//    ON LTRIM(RTRIM(ISNULL(DM.Store_No, N'')))
//       =
//       LTRIM(RTRIM(ISNULL(DT.Store_No, N'')))

//   AND ISNULL(DM.Ds_PosNo, 0)
//       =
//       ISNULL(DT.Ds_PosNo, 0)

//   AND ISNULL(DM.Ds_InvoiceNo, 0)
//       =
//       ISNULL(DT.Ds_InvoiceNo, 0)

//LEFT JOIN dbo.POS_Stores_definition SD
//    ON LTRIM(RTRIM(SD.Store_Code))
//       =
//       LTRIM(RTRIM(DT.Store_No))

//OUTER APPLY
//(
//    SELECT TOP (1)
//        C.CompanyNameArb,
//        C.CompanyName,
//        C.AddressArb1,
//        C.Address1
//    FROM dbo.POS_AppCompany C
//    WHERE LTRIM(RTRIM(C.Store_Code))
//          =
//          LTRIM(RTRIM(DT.Store_No))
//    ORDER BY
//        CASE
//            WHEN C.PosNo = DT.Ds_PosNo
//                THEN 0
//            ELSE 1
//        END,
//        C.PosNo
//) AC

//WHERE DT.Ds_DateNo BETWEEN @From AND @To

//  /*
//      Main multi-store filter.
//      Selected/resolved store ke alawa koi row nahi aayegi.
//  */
//  AND LTRIM(RTRIM(ISNULL(DT.Store_No, N'')))
//      = @StoreCode

//  /*
//      Cancelled Sales aur cancelled Sales Return dono exclude.
//  */
//  AND ISNULL(DM.Ds_Cancel, 0) = 0
//");

//                if (isSales)
//                {
//                    detailsSql.Append(@"
//  AND ISNULL(DM.Ds_Amount, 0) > 0
//  AND ISNULL(DT.Ds_Rate, 0) > 0
//");
//                }
//                else
//                {
//                    detailsSql.Append(@"
//  AND ISNULL(DM.Ds_Amount, 0) < 0
//  AND ISNULL(DT.Ds_Rate, 0) < 0
//");
//                }

//                if (model.PosNo.HasValue)
//                {
//                    detailsSql.Append(@"
//  AND DT.Ds_PosNo = @PosNo
//");
//                }

//                detailsSql.Append(@"
//ORDER BY
//    DT.Ds_DateNo,
//    DT.Ds_PosNo,
//    DT.Ds_InvoiceNo,
//    DT.Sno;
//");

//                using (SqlCommand cmd =
//                    new SqlCommand(
//                        detailsSql.ToString(),
//                        con))
//                {
//                    cmd.CommandTimeout = 120;

//                    cmd.Parameters
//                        .Add(
//                            "@Language",
//                            SqlDbType.NVarChar,
//                            10)
//                        .Value =
//                            lang.Equals(
//                                "arb",
//                                StringComparison.OrdinalIgnoreCase)
//                                ? "arb"
//                                : "en";

//                    /*
//                        Existing project mein Ds_DateNo numeric style mein use ho raha hai,
//                        isliye same Int parameter pattern retain kiya hai.
//                    */
//                    cmd.Parameters
//                        .Add(
//                            "@From",
//                            SqlDbType.Int)
//                        .Value =
//                            Convert.ToInt32(
//                                dateFromNo,
//                                CultureInfo.InvariantCulture);

//                    cmd.Parameters
//                        .Add(
//                            "@To",
//                            SqlDbType.Int)
//                        .Value =
//                            Convert.ToInt32(
//                                dateToNo,
//                                CultureInfo.InvariantCulture);

//                    cmd.Parameters
//                        .Add(
//                            "@StoreCode",
//                            SqlDbType.NVarChar,
//                            20)
//                        .Value =
//                            storeCode;

//                    if (model.PosNo.HasValue)
//                    {
//                        cmd.Parameters
//                            .Add(
//                                "@PosNo",
//                                SqlDbType.Int)
//                            .Value =
//                                model.PosNo.Value;
//                    }

//                    new SqlDataAdapter(cmd).Fill(dt);
//                }

//                rdlcPath =
//                    lang.Equals(
//                        "arb",
//                        StringComparison.OrdinalIgnoreCase)
//                        ? "~/Reports/SaleinvoicewiseDetailsArb.rdlc"
//                        : "~/Reports/SaleinvoicewiseDetails.rdlc";
//            }

//            // =====================================================
//            // SUMMARY REPORT
//            // =====================================================
//            else
//            {
//                StringBuilder summarySql = new StringBuilder(@"
//SELECT
//    CASE
//        WHEN @Language = N'arb'
//        THEN COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(AC.CompanyNameArb)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(AC.CompanyName)),
//                N''))
//        ELSE COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(AC.CompanyName)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(AC.CompanyNameArb)),
//                N''))
//    END AS CompanyNameArb,

//    CASE
//        WHEN @Language = N'arb'
//        THEN COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(AC.AddressArb1)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(AC.Address1)),
//                N''))
//        ELSE COALESCE(
//            NULLIF(
//                LTRIM(RTRIM(AC.Address1)),
//                N''),
//            NULLIF(
//                LTRIM(RTRIM(AC.AddressArb1)),
//                N''))
//    END AS AddressArb1,

//    DM.Ds_InvoiceNo,

//    CASE
//        WHEN TRY_CONVERT(
//            DATE,
//            NULLIF(LTRIM(RTRIM(DM.Ds_Date)), N''),
//            23) IS NOT NULL
//        THEN CONVERT(
//            VARCHAR(10),
//            TRY_CONVERT(
//                DATE,
//                NULLIF(LTRIM(RTRIM(DM.Ds_Date)), N''),
//                23),
//            103)

//        WHEN TRY_CONVERT(
//            DATE,
//            NULLIF(LTRIM(RTRIM(DM.Ds_Date)), N''),
//            105) IS NOT NULL
//        THEN CONVERT(
//            VARCHAR(10),
//            TRY_CONVERT(
//                DATE,
//                NULLIF(LTRIM(RTRIM(DM.Ds_Date)), N''),
//                105),
//            103)

//        ELSE REPLACE(
//            LTRIM(RTRIM(ISNULL(DM.Ds_Date, N''))),
//            N'-',
//            N'/')
//    END AS Ds_Date,

//    DM.Ds_Time,
//    DM.Ds_DateNo,
//    DM.Ds_Cashier,
//    DM.Ds_Amount,
//    DM.Ds_Zno,
//    DM.Ds_AmEx,
//    DM.Ds_Cash,
//    DM.Ds_Knet,
//    DM.Ds_Visa,
//    DM.Ds_Master,
//    DM.Ds_Change,
//    DM.ApproveCode AS Ds_Approv_Code,

//    LTRIM(RTRIM(DM.Store_No)) AS Store_Code,
//    LTRIM(RTRIM(ISNULL(SD.Store_Name, N''))) AS Store_Name,
//    DM.Ds_PosNo,

//    CASE
//        WHEN ISNULL(DM.Ds_Amount, 0) < 0
//        THEN N'Sales Return'
//        ELSE N'Sales'
//    END AS Doc_Type,

//    ISNULL(DM.Pre_PosNo, 0) AS Original_PosNo,
//    ISNULL(DM.Pre_InvoiceNo, 0) AS Original_InvoiceNo

//FROM dbo.POS_DayMast DM

//LEFT JOIN dbo.POS_Stores_definition SD
//    ON LTRIM(RTRIM(SD.Store_Code))
//       =
//       LTRIM(RTRIM(DM.Store_No))

//OUTER APPLY
//(
//    SELECT TOP (1)
//        C.CompanyNameArb,
//        C.CompanyName,
//        C.AddressArb1,
//        C.Address1
//    FROM dbo.POS_AppCompany C
//    WHERE LTRIM(RTRIM(C.Store_Code))
//          =
//          LTRIM(RTRIM(DM.Store_No))
//    ORDER BY
//        CASE
//            WHEN C.PosNo = DM.Ds_PosNo
//                THEN 0
//            ELSE 1
//        END,
//        C.PosNo
//) AC

//WHERE DM.Ds_DateNo BETWEEN @DateFrom AND @DateTo

//  AND LTRIM(RTRIM(ISNULL(DM.Store_No, N'')))
//      = @StoreCode

//  AND ISNULL(DM.Ds_Cancel, 0) = 0
//");

//                if (isSales)
//                {
//                    summarySql.Append(@"
//  AND ISNULL(DM.Ds_Amount, 0) > 0
//");
//                }
//                else
//                {
//                    summarySql.Append(@"
//  AND ISNULL(DM.Ds_Amount, 0) < 0
//");
//                }

//                if (model.PosNo.HasValue)
//                {
//                    summarySql.Append(@"
//  AND DM.Ds_PosNo = @PosNo
//");
//                }

//                summarySql.Append(@"
//ORDER BY
//    DM.Ds_DateNo,
//    DM.Ds_PosNo,
//    DM.Ds_InvoiceNo;
//");

//                using (SqlCommand cmd =
//                    new SqlCommand(
//                        summarySql.ToString(),
//                        con))
//                {
//                    cmd.CommandTimeout = 120;

//                    cmd.Parameters
//                        .Add(
//                            "@Language",
//                            SqlDbType.NVarChar,
//                            10)
//                        .Value =
//                            lang.Equals(
//                                "arb",
//                                StringComparison.OrdinalIgnoreCase)
//                                ? "arb"
//                                : "en";

//                    cmd.Parameters
//                        .Add(
//                            "@DateFrom",
//                            SqlDbType.Int)
//                        .Value =
//                            Convert.ToInt32(
//                                dateFromNo,
//                                CultureInfo.InvariantCulture);

//                    cmd.Parameters
//                        .Add(
//                            "@DateTo",
//                            SqlDbType.Int)
//                        .Value =
//                            Convert.ToInt32(
//                                dateToNo,
//                                CultureInfo.InvariantCulture);

//                    cmd.Parameters
//                        .Add(
//                            "@StoreCode",
//                            SqlDbType.NVarChar,
//                            20)
//                        .Value =
//                            storeCode;

//                    if (model.PosNo.HasValue)
//                    {
//                        cmd.Parameters
//                            .Add(
//                                "@PosNo",
//                                SqlDbType.Int)
//                            .Value =
//                                model.PosNo.Value;
//                    }

//                    new SqlDataAdapter(cmd).Fill(dt);
//                }

//                rdlcPath =
//                    lang.Equals(
//                        "arb",
//                        StringComparison.OrdinalIgnoreCase)
//                        ? "~/Reports/SaleinvoicewiseSummaryArb.rdlc"
//                        : "~/Reports/SaleinvoicewiseSummary.rdlc";
//            }
//        }

//        if (dt.Rows.Count == 0)
//        {
//            return ReportError("Record Not Found");
//        }

//        LocalReport report = new LocalReport();
//        report.ReportPath = Server.MapPath(rdlcPath);

//        report.DataSources.Clear();
//        report.DataSources.Add(
//            new ReportDataSource(
//                "DataSet1",
//                dt));

//        /*
//            Report From/To date dd/MM/yyyy.
//            Existing RDLC parameter names same rakhe hain.
//        */
//        ReportParameter[] parms =
//        {
//        new ReportParameter(
//            "datefrom",
//            model.DateFrom.Value.ToString(
//                "dd/MM/yyyy",
//                CultureInfo.InvariantCulture)),

//        new ReportParameter(
//            "dateto",
//            model.DateTo.Value.ToString(
//                "dd/MM/yyyy",
//                CultureInfo.InvariantCulture))
//    };

//        report.SetParameters(parms);

//        byte[] bytes = report.Render("PDF");

//        string fileType =
//            isSalesReturn
//                ? "SalesReturn"
//                : "Sales";

//        Response.AddHeader(
//            "Content-Disposition",
//            "inline; filename=" +
//            fileType +
//            "_" +
//            storeCode +
//            "_" +
//            dateFromNo +
//            "_" +
//            dateToNo +
//            ".pdf");

//        return File(bytes, "application/pdf");
//    }

//    #endregion


    #region ScaleItem

    public ActionResult ScaleItemReport()
    {
        string lang = GetSessionValue();
        ViewBag.lang = lang;
        return View();
    }

    [HttpPost]
    public ActionResult ScaleItemReport(DateTime DateFrom, DateTime DateTo, string ReportType, string ItemType)
    {
        string DateFromNo = DateFrom.ToString("yyyyMMdd");
        string DateToNo = DateTo.ToString("yyyyMMdd");

        DataTable dt = new DataTable();
        string rdlcPath = "";
        StringBuilder sb = new StringBuilder();

        using (SqlConnection con = new SqlConnection(strcon))
        {
            con.Open();

         
            if (ReportType == "Scale Item")
            {
                if (ItemType == "Selling Item")
                {
                    sb.Append(@"SELECT Ds_ProdID, Ds_BarCode, Ds_PName, Ds_Rate,
                            SUM(Ds_Qty) Ds_Qty, SUM(Ds_Total) Ds_Total,
                            Ap.CompanyNameArb, AP.AddressArb1
                            FROM POS_DayTran DT
                            INNER JOIN POS_ITEM I ON I.BarCode = DT.Ds_BarCode AND DT.Ds_ProdID = I.Product_No
                            CROSS JOIN POS_AppCompany AP
                            WHERE DT.Ds_DateNo BETWEEN @From AND @To
                            AND LEN(CAST(DT.Ds_BarCode AS NVARCHAR(20))) < 10
                            GROUP BY Ds_Rate, Ds_BarCode, Ds_ProdID, Ds_PName, Ap.CompanyNameArb, AP.AddressArb1");
                }
                else 
                {
                    sb.Append(@"SELECT Product_No AS Ds_ProdID, BarCode Ds_BarCode, Product_NameArb Ds_PName,
                           (CASE WHEN Ds_ProdID IS NULL THEN Product_SalePrice ELSE Ds_Rate END) AS Ds_Rate,
                           SUM(ISNULL(Ds_Qty,0)) Ds_Qty, SUM(ISNULL(Ds_Total,0)) Ds_Total,
                           Ap.CompanyNameArb, AP.AddressArb1
                           FROM POS_ITEM I
                           LEFT JOIN POS_DayTran DT ON I.BarCode = DT.Ds_BarCode
                           AND DT.Ds_ProdID = I.Product_No
                           AND DT.Ds_DateNo BETWEEN @From AND @To
                           CROSS JOIN POS_AppCompany AP
                           WHERE LEN(CAST(I.BarCode AS NVARCHAR(20))) < 10
                           GROUP BY Product_No, BarCode, Product_NameArb, Ap.CompanyNameArb,
                           AP.AddressArb1, Product_SalePrice, Ds_ProdID, Ds_Rate");
                }

                rdlcPath = "~/Reports/ScaleItemSalesReport.rdlc";
            }

           
            else if (ReportType == "Normal Item")
            {
                if (ItemType == "Selling Item")
                {
                    sb.Append(@"SELECT Ds_ProdID, Ds_BarCode, Ds_PName, Ds_Rate,
                            SUM(Ds_Qty) Ds_Qty, SUM(Ds_Total) Ds_Total,
                            Ap.CompanyNameArb, AP.AddressArb1
                            FROM POS_DayTran DT
                            INNER JOIN POS_ITEM I ON I.BarCode = DT.Ds_BarCode AND DT.Ds_ProdID = I.Product_No
                            CROSS JOIN POS_AppCompany AP
                            WHERE DT.Ds_DateNo BETWEEN @From AND @To
                            AND LEN(CAST(DT.Ds_BarCode AS NVARCHAR(20))) > 10
                            GROUP BY Ds_Rate, Ds_BarCode, Ds_ProdID, Ds_PName, Ap.CompanyNameArb, AP.AddressArb1");
                }
                else
                {
                    sb.Append(@"SELECT I.Product_No AS Ds_ProdID, I.BarCode AS Ds_BarCode,
                            I.Product_NameArb AS Ds_PName,
                            ISNULL(DT.Ds_Rate, I.Product_SalePrice) AS Ds_Rate,
                            SUM(ISNULL(DT.Ds_Qty,0)) AS Ds_Qty,
                            SUM(ISNULL(DT.Ds_Total,0)) AS Ds_Total,
                            AP.CompanyNameArb, AP.AddressArb1
                            FROM POS_ITEM I
                            LEFT JOIN POS_DayTran DT ON I.BarCode = DT.Ds_BarCode
                            AND DT.Ds_ProdID = I.Product_No
                            AND DT.Ds_DateNo BETWEEN @From AND @To
                            CROSS JOIN POS_AppCompany AP
                            WHERE LEN(CAST(I.BarCode AS NVARCHAR(20))) > 10
                            GROUP BY I.Product_No, I.BarCode, I.Product_NameArb,
                            I.Product_SalePrice, DT.Ds_Rate, AP.CompanyNameArb, AP.AddressArb1");
                }

                rdlcPath = "~/Reports/ScaleItemSalesReport.rdlc";
            }

            // ================= ALL ITEMS COMBINED =================
            else
            {
                sb.Append(@"SELECT Ds_ProdID, Ds_BarCode, Ds_PName, Ds_Rate,
                        SUM(Ds_Qty) Ds_Qty, SUM(Ds_Total) Ds_Total,
                        Ap.CompanyNameArb, AP.AddressArb1
                        FROM POS_DayTran DT
                        INNER JOIN POS_ITEM I ON I.BarCode = DT.Ds_BarCode AND DT.Ds_ProdID = I.Product_No
                        CROSS JOIN POS_AppCompany AP
                        WHERE DT.Ds_DateNo BETWEEN @From AND @To
                        GROUP BY Ds_Rate, Ds_BarCode, Ds_ProdID, Ds_PName, Ap.CompanyNameArb, AP.AddressArb1");

                rdlcPath = "~/Reports/ScaleItemSalesReport.rdlc";
            }

            sb.Append(" ORDER BY Ds_ProdID");

            using (SqlCommand cmd = new SqlCommand(sb.ToString(), con))
            {
                cmd.Parameters.AddWithValue("@From", DateFromNo);
                cmd.Parameters.AddWithValue("@To", DateToNo);

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
        }

        if (dt.Rows.Count == 0)
            return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>", "text/html");

     
        LocalReport report = new LocalReport();
        report.ReportPath = Server.MapPath(rdlcPath);
        report.DataSources.Add(new ReportDataSource("DataSet1", dt));

        ReportParameter[] parms = new ReportParameter[]
        {
        new ReportParameter("datefrom", DateFrom.ToString("dd-MM-yyyy")),
        new ReportParameter("dateto", DateTo.ToString("dd-MM-yyyy")),
        new ReportParameter("ReportType", ReportType),
        new ReportParameter("ItemType", ItemType)
        };

        report.SetParameters(parms);

        string mimeType, encoding, extension;
        string[] streamids;
        Warning[] warnings;

        byte[] bytes = report.Render("PDF", null, out mimeType, out encoding, out extension, out streamids, out warnings);

        Response.AddHeader("Content-Disposition", "inline; filename=ScaleItemReport.pdf");
        return File(bytes, "application/pdf");
    }
    #endregion

    #region StockReport

    public ActionResult WholeStockReport()
    {
        return View();
    }
    [HttpPost]
    public ActionResult WholeStockReport(string StoreCode, string StoreName, 
        //DateTime DateFrom, DateTime DateTo,
          [Bind(Prefix = "DateFrom")] string DateFromText,
         [Bind(Prefix = "DateTo")] string DateToText,
        string ItemCode, string ItemName, string ReportType)
    {

        DateTime DateFrom;
        DateTime DateTo;

        if (!TryParseInventoryReportDate(DateFromText, out DateFrom) ||
            !TryParseInventoryReportDate(DateToText, out DateTo))
        {
            return Content("Invalid date / التاريخ غير صحيح");
        }
        if (DateFrom.Date > DateTo.Date || DateTo.Date == DateTime.MaxValue.Date)
            return Content("Invalid date range / نطاق التاريخ غير صحيح");

        ReportType = (ReportType ?? "DETAILS").Trim().ToUpperInvariant();
        if (ReportType != "DETAILS" && ReportType != "SUMMARY")
            return Content("Invalid report type");
        //string lang = GetSessionValue();
        string lang = (GetSessionValue() ?? "").Trim().ToLowerInvariant();
        DataTable dt = new DataTable();
        string rdlcPath = "";

        using (SqlConnection con = new SqlConnection(strcon))   // SAME CONNECTION PATTERN
        {
            // using (SqlCommand cmd = new SqlCommand("WholeStockDeatilsAndSummary", con))
            // {
            //     cmd.CommandType = CommandType.StoredProcedure;
            //     cmd.Parameters.AddWithValue("@Language", lang);
            //     cmd.Parameters.AddWithValue("@StoreCode", string.IsNullOrEmpty(StoreCode) ? (object)DBNull.Value : StoreCode);
            //     cmd.Parameters.AddWithValue("@ItemCode", string.IsNullOrEmpty(ItemCode) ? (object)DBNull.Value : ItemCode);
            //     cmd.Parameters.AddWithValue("@ReportType", ReportType); // DETAILS or SUMMARY
            //     cmd.Parameters.AddWithValue("@DateFrom", DateFrom);
            //     cmd.Parameters.AddWithValue("@DateTo", DateTo);

            //     SqlDataAdapter da = new SqlDataAdapter(cmd);
            //     da.Fill(dt);
            // }
            using (SqlCommand cmd = new SqlCommand("dbo.usp_WholeStockReportBaseUnit", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@Language", SqlDbType.NVarChar, 10).Value = lang;
                cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 100).Value =
                    string.IsNullOrWhiteSpace(StoreCode) ? (object)DBNull.Value : StoreCode.Trim();
                cmd.Parameters.Add("@ItemCode", SqlDbType.NVarChar, 100).Value =
                    string.IsNullOrWhiteSpace(ItemCode) ? (object)DBNull.Value : ItemCode.Trim();
                cmd.Parameters.Add("@ReportType", SqlDbType.NVarChar, 10).Value = ReportType;
                cmd.Parameters.Add("@DateFrom", SqlDbType.Date).Value = DateFrom.Date;
                cmd.Parameters.Add("@DateTo", SqlDbType.Date).Value = DateTo.Date;

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
        }

        if (dt.Rows.Count == 0)
            return Content("<h2 style='color:red;text-align:center;margin-top:50px;'>Record Not Found</h2>", "text/html");



        //if (ReportType == "DETAILS")
        //    rdlcPath = "~/Reports/Wholestockitemwise.rdlc";
        //else
        //    rdlcPath = "~/Reports/WholestockitemwiseSummary.rdlc";

        if (ReportType == "DETAILS")
        {
            rdlcPath = lang == "arb"
                ? "~/Reports/WholestockitemwiseArb.rdlc"
                : "~/Reports/Wholestockitemwise.rdlc";
        }
        else
        {
            rdlcPath = lang == "arb"
                ? "~/Reports/WholestockitemwiseSummaryArb.rdlc"
                : "~/Reports/WholestockitemwiseSummary.rdlc";
        }

        LocalReport report = new LocalReport();
        report.ReportPath = Server.MapPath(rdlcPath);
        report.DataSources.Add(new ReportDataSource("DataSet1", dt));


        ReportParameter[] parms = new ReportParameter[]
        {
    new ReportParameter("StoreCode", StoreCode ?? ""),
    new ReportParameter("StoreName", StoreName ?? ""),
    new ReportParameter("code", ItemCode ?? ""),
    new ReportParameter("name", ItemName ?? ""),
    new ReportParameter("FromDate", DateFrom.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
    new ReportParameter("Todate", DateTo.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture))
        };

        report.SetParameters(parms);

        string mimeType, encoding, extension;
        string[] streamids;
        Warning[] warnings;

        byte[] bytes = report.Render("PDF", null, out mimeType, out encoding, out extension, out streamids, out warnings);

        Response.AddHeader("Content-Disposition", "inline; filename=WholeStockReport.pdf");
        return File(bytes, "application/pdf");
    }
    #endregion
    //new inven
    #region Purchase Report
    public ActionResult PurchaseSaleReport()
    {
        if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
        string lang = GetSessionValue();
        ViewBag.lang = lang;
        //ViewBag.Today = DateTime.Now.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
        ViewBag.Today = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        return View();
    }

    [HttpPost]
    public ActionResult TransactionReport(string StoreCode, string StoreName,
       [Bind(Prefix = "DateFrom")] string DateFromText,
    [Bind(Prefix = "DateTo")] string DateToText,
        string DocType, string SuppCode, string SuppName, string TransNo, string ReportMode, string GroupCode)
    {
        DateTime DateFrom;
        DateTime DateTo;

        string[] dateFormats =
        {
    "yyyy-MM-dd",
    "dd-MM-yyyy",
    "dd/MM/yyyy"
};

        bool validDateFrom = DateTime.TryParseExact(
            (DateFromText ?? "").Trim(),
            dateFormats,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out DateFrom
        );

        bool validDateTo = DateTime.TryParseExact(
            (DateToText ?? "").Trim(),
            dateFormats,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out DateTo
        );

        if (!validDateFrom || !validDateTo)
        {
            return Content("Invalid date / التاريخ غير صحيح");
        }

       

        if (string.IsNullOrEmpty(DocType))
            return Content("<h3 style='color:red;text-align:center'>Please Select Document Type</h3>", "text/html");

        string DateFromNo = DateFrom.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        string DateToNo = DateTo.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

        DataTable dtMain = new DataTable();
        string rdlcPath = "";
        string dataSetName = "DataSet1";

        using (SqlConnection con = new SqlConnection(strcon))
        {
            string lang = GetSessionValue();

            con.Open();
            if (ReportMode == "Details")
            {
                if (DocType == "Purchase" || DocType == "Purchase Return")
                {
                    string baseQuery = @"SELECT PP.*, AC.CompanyNameArb, AC.AddressArb1, AC.CompanyName, AC.Address1
                               FROM POS_Purchase PP
                               CROSS JOIN POS_AppCompany AC
                               WHERE PP.Doc_Type=@DocType
                               AND PP.Ds_DateNo BETWEEN @From AND @To";

                    if (!string.IsNullOrEmpty(StoreCode))
                        baseQuery += " AND PP.Store_Code=@Store_Code";

                    if (!string.IsNullOrEmpty(SuppCode))
                        baseQuery += " AND PP.SUPP_CODE=@SuppCode";

                    if (!string.IsNullOrEmpty(TransNo))
                        baseQuery += " AND PP.Ds_TransNo=@TransNo";

                    using (SqlCommand cmd = new SqlCommand(baseQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@DocType", DocType);
                        cmd.Parameters.AddWithValue("@From", DateFromNo);
                        cmd.Parameters.AddWithValue("@To", DateToNo);
                        cmd.Parameters.AddWithValue("@Store_Code", (object)StoreCode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@SuppCode", (object)SuppCode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@TransNo", (object)TransNo ?? DBNull.Value);

                        new SqlDataAdapter(cmd).Fill(dtMain);
                    }

                    if (dtMain.Rows.Count == 0)
                        return Content("<h3 style='color:red;text-align:center'>Record Not Found</h3>", "text/html");

                }

                //------REPORT DATA------//
                if (DocType == "Purchase" || DocType == "Purchase Return")
                {
                    string suppCodeValue = string.IsNullOrWhiteSpace(SuppCode)
                       ? null
                       : SuppCode;
                    string storeCodeValue = string.IsNullOrWhiteSpace(StoreCode)
                       ? null
                       : StoreCode;
                    new SqlCommand("TRUNCATE TABLE POS_PurchaseSaleSummary", con).ExecuteNonQuery();

                    SqlCommand cmdInsert = new SqlCommand(@"
                  INSERT INTO POS_PurchaseSaleSummary
                  (SuppCode, SuppName, Purchase, PurReturn, Sale, SaleReturn,
                   ItemCode, ItemName, Barcode, Rate,
                   PurQty, PurRetQty, SaleQty, SaleRetQty, Ds_Date, Ds_InvoiceNo)
                  SELECT P.SUPP_CODE, MAX(P.SUPP_NAME),
                  SUM(CASE WHEN P.Doc_Type='Purchase' THEN P.Ds_Total ELSE 0 END),
                  SUM(CASE WHEN P.Doc_Type='Purchase Return' THEN P.Ds_Total ELSE 0 END),
                  SUM(CASE WHEN P.Doc_Type='Sales' THEN P.Ds_Total ELSE 0 END),
                  SUM(CASE WHEN P.Doc_Type='Sales Return' THEN P.Ds_Total ELSE 0 END),
                  P.Ds_ProdID, MAX(CASE @lang WHEN 'arb' THEN I.Product_NameArb ELSE I.Product_NameEng END) AS Ds_PName, P.Ds_BarCode, P.Product_CostPrice,
                  SUM(CASE WHEN P.Doc_Type='Purchase' THEN P.Ds_Qty ELSE 0 END),
                  SUM(CASE WHEN P.Doc_Type='Purchase Return' THEN P.Ds_Qty ELSE 0 END),
                  SUM(CASE WHEN P.Doc_Type='Sales' THEN P.Ds_Qty ELSE 0 END),
                  SUM(CASE WHEN P.Doc_Type='Sales Return' THEN P.Ds_Qty ELSE 0 END),
                  P.Ds_Date, P.Ds_InvoiceNo
                  FROM POS_Purchase P INNER JOIN POS_ITEM I ON P.Ds_ProdID = I.Product_No
                  WHERE Store_Code = @Store_Code AND
                  P.Ds_DateNo BETWEEN @From AND @To
                  AND (@Supp IS NULL OR P.SUPP_CODE=@Supp)
                  GROUP BY P.SUPP_CODE, P.Ds_ProdID, P.Ds_Date, P.Ds_InvoiceNo, P.Ds_BarCode, P.Product_CostPrice", con);

                    cmdInsert.Parameters.AddWithValue("@From", DateFromNo);
                    cmdInsert.Parameters.AddWithValue("@To", DateToNo);
                    cmdInsert.Parameters.AddWithValue("@Store_Code", (object)storeCodeValue ?? DBNull.Value);
                    cmdInsert.Parameters.AddWithValue("@Supp", (object)suppCodeValue ?? DBNull.Value);
                    cmdInsert.Parameters.AddWithValue("@lang", lang);
                    cmdInsert.ExecuteNonQuery();

                    dtMain.Clear();

                    string qry = string.Empty;
                    if (DocType == "Purchase")
                    {
                        qry = lang == "arb" ?
                    "SELECT AC.CompanyNameArb, AC.AddressArb1, PS.SuppCode, PS.SuppName, PS.Purchase, PS.PurReturn, PS.Sale, PS.SaleReturn, PS.ItemCode, PS.ItemName, PS.Barcode, PS.Rate, PS.PurQty, PS.PurRetQty, PS.SaleQty, PS.SaleRetQty, PS.Ds_Date, PS.Ds_InvoiceNo FROM POS_PurchaseSaleSummary PS\r\n\t\t\t CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code = '" + StoreCode + "') AC ORDER BY PS.Ds_Date, CONVERT(NUMERIC, PS.Ds_InvoiceNo)" :
                    "SELECT AC.CompanyName AS CompanyNameArb, AC.Address1 AS AddressArb1, PS.SuppCode, PS.SuppName, PS.Purchase, PS.PurReturn, PS.Sale, PS.SaleReturn, PS.ItemCode, PS.ItemName, PS.Barcode, PS.Rate, PS.PurQty, PS.PurRetQty, PS.SaleQty, PS.SaleRetQty, PS.Ds_Date, PS.Ds_InvoiceNo FROM POS_PurchaseSaleSummary PS\r\n\t\t\t CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code = '" + StoreCode + "') AC ORDER BY PS.Ds_Date, CONVERT(NUMERIC, PS.Ds_InvoiceNo)";

                        new SqlDataAdapter(qry, con).Fill(dtMain);

                        rdlcPath = lang == "arb" ? "~/Reports/RptPurchaseDetailsArb.rdlc" : "~/Reports/RptPurchaseDetails.rdlc";
                        dataSetName = "PurchaseSaleDetails";
                    }
                    else if (DocType == "Purchase Return")
                    {
                        qry = lang == "arb" ?
                        "SELECT AC.CompanyNameArb, AC.AddressArb1, PS.SuppCode, PS.SuppName, PS.Purchase, PS.PurReturn, PS.Sale, PS.SaleReturn, PS.ItemCode, PS.ItemName, PS.Barcode, PS.Rate, PS.PurQty, PS.PurRetQty, PS.SaleQty, PS.SaleRetQty, PS.Ds_Date, PS.Ds_InvoiceNo FROM POS_PurchaseSaleSummary PS\r\n\t\t\t CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code = '" + StoreCode + "') AC WHERE PS.PurReturn>0 ORDER BY PS.Ds_Date, CONVERT(NUMERIC, PS.Ds_InvoiceNo)" :
                        "SELECT AC.CompanyName AS CompanyNameArb, AC.Address1 AS AddressArb1, PS.SuppCode, PS.SuppName, PS.Purchase, PS.PurReturn, PS.Sale, PS.SaleReturn, PS.ItemCode, PS.ItemName, PS.Barcode, PS.Rate, PS.PurQty, PS.PurRetQty, PS.SaleQty, PS.SaleRetQty, PS.Ds_Date, PS.Ds_InvoiceNo FROM POS_PurchaseSaleSummary PS\r\n\t\t\t CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code = '" + StoreCode + "') AC WHERE PS.PurReturn>0 ORDER BY PS.Ds_Date, CONVERT(NUMERIC, PS.Ds_InvoiceNo)";

                        new SqlDataAdapter(qry, con).Fill(dtMain);

                        rdlcPath = lang == "arb" ? "~/Reports/RptPurchaseDetailsArb.rdlc" : "~/Reports/RptPurchaseDetails.rdlc";
                        dataSetName = "PurchaseSaleDetails";
                    }
                }
                else if (DocType == "DAMAGE")
                {

                    string suppCodeValue = string.IsNullOrWhiteSpace(SuppCode)
                      ? null
                      : SuppCode;
                    string storeCodeValue = string.IsNullOrWhiteSpace(StoreCode)
                       ? null
                       : StoreCode;
                    string damageQuery = @" SELECT COALESCE( NULLIF(LTRIM(RTRIM(D.SupplierCode)), ''),
                       NULLIF(LTRIM(RTRIM(H.SupplierCode)), ''),'' ) AS SupplierCode,CASE WHEN @lang = 'arb'
               THEN COALESCE(  NULLIF(S.SUPP_NAME, ''), NULLIF(D.SupplierName, ''), NULLIF(H.SupplierName,''),
            NULLIF(S.SUPP_NAME_ENG, ''),'')
           ELSE COALESCE(NULLIF(S.SUPP_NAME_ENG, ''), NULLIF(D.SupplierName, ''),
            NULLIF(H.SupplierName, ''), NULLIF(S.SUPP_NAME, ''), '' )END AS SupplierName,
             D.ProductNo AS ProductNo,
             CASE  WHEN @lang = 'arb'THEN COALESCE( NULLIF(I.Product_NameArb, ''), NULLIF(D.ItemName, ''),
            NULLIF(I.Product_NameEng, ''), '' )
        ELSE COALESCE( NULLIF(I.Product_NameEng, ''), NULLIF(D.ItemName, ''), NULLIF(I.Product_NameArb, ''),'') END AS ItemName, D.Barcode,CAST(ISNULL(D.UnitCost, 0)AS DECIMAL(18,3)) AS UnitCost,
         CAST(ISNULL(D.UnitPrice, 0)  AS DECIMAL(18,3)) AS UnitPrice, CAST(ISNULL(D.Qty, 0)
         AS DECIMAL(18,3)) AS Qty, CAST(COALESCE(  D.TotalCost,  ISNULL(D.Qty, 0) * ISNULL(D.UnitCost, 0) ) AS DECIMAL(18,3)) AS TotalCost,
    CAST( COALESCE( D.TotalSale,ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0) )AS DECIMAL(18,3) ) AS TotalSale,
    CAST(  COALESCE( D.TotalCost, ISNULL(D.Qty, 0) * ISNULL(D.UnitCost, 0) ) AS DECIMAL(18,3)) AS NetCost,
    CAST( COALESCE(  D.TotalSale,  ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0))  AS DECIMAL(18,3) ) AS NetSale,

    CONVERT(  NVARCHAR(50), ISNULL(I.Product_Group, '')) AS group_code,

    CONVERT( VARCHAR(10),
        CAST(H.VoucherDate AS DATE),
        105
    ) AS VoucherDate,
   CONVERT(NVARCHAR(30), H.VoucherNo) AS VoucherID,
CONVERT(NVARCHAR(30), H.VoucherNo) AS Ds_InvoiceNo,
    CASE WHEN @lang = 'arb'THEN ISNULL(AC.CompanyNameArb, '')
        ELSE ISNULL(AC.CompanyName, '') END AS CompanyNameArb,CASE
        WHEN @lang = 'arb' THEN ISNULL(AC.AddressArb1, '') ELSE ISNULL(AC.Address1, '')
       END AS AddressArb1
        FROM POS_InventoryVoucherHD H
           INNER JOIN POS_InventoryVoucherDTL D
          ON D.VoucherID = H.VoucherID
     OUTER APPLY(
    SELECT TOP 1 X.Product_NameEng, X.Product_NameArb,  X.Product_Group
    FROM POS_ITEM X
    WHERE LTRIM(RTRIM(X.Product_No)) =
          LTRIM(RTRIM(D.ProductNo))
       OR LTRIM(RTRIM(X.BarCode)) =
          LTRIM(RTRIM(D.Barcode))
       ORDER BY CASE
        WHEN LTRIM(RTRIM(X.Product_No)) =
             LTRIM(RTRIM(D.ProductNo))
        THEN 0 ELSE 1 END) I
      LEFT JOIN POS_Suppliers S
      ON LTRIM(RTRIM(S.SUPP_CODE)) =
       LTRIM(RTRIM(
           COALESCE(NULLIF(D.SupplierCode, ''),
                    NULLIF(H.SupplierCode, ''), '') ))
      OUTER APPLY
    (
    SELECT TOP 1
        C.CompanyName, C.CompanyNameArb, C.Address1,
        C.AddressArb1 FROM POS_AppCompany C
        WHERE LTRIM(RTRIM(C.Store_Code)) =
          LTRIM(RTRIM(@Store_Code))
           ORDER BY C.PosNo
     ) AC
      WHERE UPPER(LTRIM(RTRIM(ISNULL(H.VoucherType, '')))) = 'DAMAGE'
      AND UPPER(LTRIM(RTRIM(ISNULL(H.Status, '')))) = 'POSTED'
      AND LTRIM(RTRIM(H.FromStoreCode)) =
      LTRIM(RTRIM(@Store_Code))
      AND CAST(H.VoucherDate AS DATE) BETWEEN @From AND @To
     AND
     (
      @Supp IS NULL
      OR LTRIM(RTRIM(
          COALESCE(NULLIF(D.SupplierCode, ''),
                   NULLIF(H.SupplierCode, ''), '')
      )) = LTRIM(RTRIM(@Supp))
      )
      AND
      (
      @TransNo IS NULL
      OR CONVERT(NVARCHAR(30), H.VoucherNo) = @TransNo
       )
      AND
       (
      @GroupCode IS NULL
      OR LTRIM(RTRIM(ISNULL(I.Product_Group, ''))) =
         LTRIM(RTRIM(@GroupCode))
         )ORDER BY H.VoucherDate, H.VoucherNo, D.SNo";

                    using (SqlCommand cmd = new SqlCommand(damageQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Store_Code", StoreCode);
                        cmd.Parameters.AddWithValue("@From", DateFrom.Date);
                        cmd.Parameters.AddWithValue("@To", DateTo.Date);
                        cmd.Parameters.AddWithValue("@lang", lang);

                        cmd.Parameters.AddWithValue(
                            "@Supp",
                            string.IsNullOrWhiteSpace(SuppCode)
                                ? (object)DBNull.Value
                                : SuppCode.Trim()
                        );

                        cmd.Parameters.AddWithValue(
                            "@TransNo",
                            string.IsNullOrWhiteSpace(TransNo)
                                ? (object)DBNull.Value
                                : TransNo.Trim()
                        );

                        cmd.Parameters.AddWithValue(
                            "@GroupCode",
                            string.IsNullOrWhiteSpace(GroupCode)
                                ? (object)DBNull.Value
                                : GroupCode.Trim()
                        );

                        new SqlDataAdapter(cmd).Fill(dtMain);
                    }

                    if (dtMain.Rows.Count == 0)
                        return Content(
                            "<h3 style='color:red;text-align:center'>Record Not Found</h3>",
                            "text/html"
                        );

                    rdlcPath = lang == "arb"
                        ? "~/Reports/RptDamageDetailsArb.rdlc"
                        : "~/Reports/RptDamageDetails.rdlc";

                    dataSetName = "DataSet1";
                }
                else if (DocType == "TRANSFER")
                {
                    using (SqlCommand cmd = new SqlCommand("sp_rptTransferVoucher", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@Language", lang);
                        cmd.Parameters.AddWithValue("@DocType", DocType);
                        cmd.Parameters.AddWithValue("@StoreCode", string.IsNullOrEmpty(StoreCode) ? (object)DBNull.Value : StoreCode);
                        cmd.Parameters.AddWithValue("@SuppCode", string.IsNullOrEmpty(SuppCode) ? (object)DBNull.Value : SuppCode);
                        cmd.Parameters.AddWithValue("@ReportType", ReportMode); // DETAILS or SUMMARY
                        cmd.Parameters.AddWithValue("@DateFrom", DateFrom);
                        cmd.Parameters.AddWithValue("@DateTo", DateTo);

                        SqlDataAdapter da = new SqlDataAdapter(cmd);
                        da.Fill(dtMain);
                        if (dtMain.Rows.Count == 0)
                        {
                            return Content(
                                "<h3 style='color:red;text-align:center'>Record Not Found</h3>",
                                "text/html"
                            );
                        }

                        rdlcPath = lang == "arb" ? "~/Reports/RptTransferDetailsArb.rdlc" : "~/Reports/RptTransferDetails.rdlc";
                        dataSetName = "DataSet1";
                    }
                }
            }

            //------SUMMARY------//
            else
            {
                if (DocType == "DAMAGE")
                {
                    string damageSummaryQuery = @"
          ;WITH DamageData AS
          ( SELECT COALESCE(NULLIF(LTRIM(RTRIM(D.SupplierCode)), ''),
                 NULLIF(LTRIM(RTRIM(H.SupplierCode)), ''), '') AS SuppCode,
        CASE WHEN @lang = 'arb'
             THEN COALESCE(NULLIF(S.SUPP_NAME, ''),
                           NULLIF(D.SupplierName, ''),
                           NULLIF(H.SupplierName, ''),
                           NULLIF(S.SUPP_NAME_ENG, ''), '')
             ELSE COALESCE(NULLIF(S.SUPP_NAME_ENG, ''),
                           NULLIF(D.SupplierName, ''),
                           NULLIF(H.SupplierName, ''),
                           NULLIF(S.SUPP_NAME, ''), '') END AS SuppName,
        CAST(COALESCE(D.TotalCost, ISNULL(D.Qty, 0) * ISNULL(D.UnitCost, 0))
             AS DECIMAL(18,3)) AS DamageAmount,
        CAST(ISNULL(D.Qty, 0) AS DECIMAL(18,3)) AS DamageQty,
        CAST(COALESCE( D.TotalSale,  ISNULL(D.Qty, 0) * ISNULL(D.UnitPrice, 0) )AS DECIMAL(18,3))
         AS DamageNetSale,
       CONVERT( NVARCHAR(50), ISNULL(I.Product_Group, '')) AS group_code,
        CAST(H.VoucherDate AS DATE) AS Ds_Date, H.VoucherNo,
        CASE WHEN @lang = 'arb'
             THEN ISNULL(AC.CompanyNameArb, '')
             ELSE ISNULL(AC.CompanyName, '')
        END AS CompanyNameArb,
        CASE WHEN @lang = 'arb'
             THEN ISNULL(AC.AddressArb1, '')
             ELSE ISNULL(AC.Address1, '')
        END AS AddressArb1
         FROM POS_InventoryVoucherHD H
        INNER JOIN POS_InventoryVoucherDTL D
        ON D.VoucherID = H.VoucherID
        OUTER APPLY
        (
        SELECT TOP 1 X.Product_Group
        FROM POS_ITEM X
        WHERE LTRIM(RTRIM(X.Product_No)) =
              LTRIM(RTRIM(D.ProductNo))
           OR LTRIM(RTRIM(X.BarCode)) =
              LTRIM(RTRIM(D.Barcode))
        ORDER BY CASE
            WHEN LTRIM(RTRIM(X.Product_No)) =
                 LTRIM(RTRIM(D.ProductNo))
            THEN 0 ELSE 1 END ) I
         LEFT JOIN POS_Suppliers S
        ON LTRIM(RTRIM(S.SUPP_CODE)) =
           LTRIM(RTRIM(
               COALESCE(NULLIF(D.SupplierCode, ''),
                        NULLIF(H.SupplierCode, ''), '') ))
    OUTER APPLY
    ( SELECT TOP 1  C.CompanyName,  C.CompanyNameArb,  C.Address1,
            C.AddressArb1  FROM POS_AppCompany C  WHERE LTRIM(RTRIM(C.Store_Code)) =
              LTRIM(RTRIM(@Store_Code)) ORDER BY C.PosNo  ) AC
    WHERE UPPER(LTRIM(RTRIM(ISNULL(H.VoucherType, '')))) = 'DAMAGE'
      AND UPPER(LTRIM(RTRIM(ISNULL(H.Status, '')))) = 'POSTED'
      AND LTRIM(RTRIM(H.FromStoreCode)) =
          LTRIM(RTRIM(@Store_Code))
      AND CAST(H.VoucherDate AS DATE) BETWEEN @From AND @To
      AND  (@Supp IS NULL OR LTRIM(RTRIM(
              COALESCE(NULLIF(D.SupplierCode, ''),
                       NULLIF(H.SupplierCode, ''), '') )) = LTRIM(RTRIM(@Supp)))
      AND  ( @TransNo IS NULL OR CONVERT(NVARCHAR(30), H.VoucherNo) = @TransNo  )
      AND ( @GroupCode IS NULL OR LTRIM(RTRIM(ISNULL(I.Product_Group, ''))) =  LTRIM(RTRIM(@GroupCode))))

    SELECT
    SuppCode AS SupplierCode,
    MAX(SuppName) AS SupplierName,
    CONVERT(NVARCHAR(30), VoucherNo) AS Ds_InvoiceNo,
    CONVERT(NVARCHAR(30), VoucherNo) AS VoucherNo,
    CAST('DAMAGE' AS NVARCHAR(20)) AS VoucherType,
    Ds_Date AS VoucherDate,
         CAST('' AS NVARCHAR(50)) AS group_code,

    CAST(SUM(DamageQty) AS DECIMAL(18, 3)) AS Qty,
    CAST(0 AS DECIMAL(18, 3)) AS UnitCost,
    CAST(SUM(DamageAmount) AS DECIMAL(18, 3)) AS NetCost,
    CAST(SUM(DamageNetSale) AS DECIMAL(18,3)) AS NetSale,
    MAX(CompanyNameArb) AS CompanyNameArb,
    MAX(AddressArb1) AS AddressArb1
FROM DamageData
GROUP BY SuppCode, Ds_Date, VoucherNo
ORDER BY Ds_Date,  VoucherNo";

                    using (SqlCommand cmd = new SqlCommand(damageSummaryQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Store_Code", StoreCode);
                        cmd.Parameters.AddWithValue("@From", DateFrom.Date);
                        cmd.Parameters.AddWithValue("@To", DateTo.Date);
                        cmd.Parameters.AddWithValue("@lang", lang);

                        cmd.Parameters.AddWithValue(
                            "@Supp",
                            string.IsNullOrWhiteSpace(SuppCode)
                                ? (object)DBNull.Value
                                : SuppCode.Trim()
                        );

                        cmd.Parameters.AddWithValue(
                            "@TransNo",
                            string.IsNullOrWhiteSpace(TransNo)
                                ? (object)DBNull.Value
                                : TransNo.Trim()
                        );

                        cmd.Parameters.AddWithValue(
                            "@GroupCode",
                            string.IsNullOrWhiteSpace(GroupCode)
                                ? (object)DBNull.Value
                                : GroupCode.Trim()
                        );

                        new SqlDataAdapter(cmd).Fill(dtMain);
                    }

                    if (dtMain.Rows.Count == 0)
                        return Content(
                            "<h3 style='color:red;text-align:center'>Record Not Found</h3>",
                            "text/html"
                        );

                    rdlcPath = lang == "arb"
                        ? "~/Reports/RptDamageSummaryArb.rdlc"
                        : "~/Reports/RptDamageSummary.rdlc";

                    dataSetName = "DataSet1";
                }
                else if (DocType == "Purchase" || DocType == "Purchase Return")
                {
                    string suppCodeValue = string.IsNullOrWhiteSpace(SuppCode)
                     ? null
                     : SuppCode;
                    new SqlCommand("TRUNCATE TABLE POS_PurchaseSaleSummary", con).ExecuteNonQuery();

                    SqlCommand cmd = new SqlCommand(@"
              INSERT INTO POS_PurchaseSaleSummary (SuppCode, Purchase, PurReturn, Sale, SaleReturn, Ds_InvoiceNo, Ds_Date)
              SELECT SUPP_CODE,
                     SUM(CASE WHEN Doc_Type='Purchase' THEN Ds_Total ELSE 0 END),
                     SUM(CASE WHEN Doc_Type='Purchase Return' THEN Ds_Total ELSE 0 END),
                     0,0, Ds_InvoiceNo, Ds_Date
              FROM POS_Purchase
              WHERE Store_Code = @Store_Code AND
             Ds_DateNo BETWEEN @From AND @To
             AND (@Supp IS NULL OR SUPP_CODE=@Supp)
              GROUP BY SUPP_CODE, Ds_InvoiceNo, Ds_Date, Ds_TransNo
          ORDER BY Ds_TransNo", con);

                    cmd.Parameters.AddWithValue("@Store_Code", StoreCode);
                    cmd.Parameters.AddWithValue("@From", DateFromNo);
                    cmd.Parameters.AddWithValue("@To", DateToNo);
                    cmd.Parameters.AddWithValue("@Supp", (object)suppCodeValue ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                    string qry = string.Empty;
                    if (DocType == "Purchase")
                    {
                        qry = lang == "arb" ?
                        "SELECT SS.SuppCode, PS.SUPP_NAME AS SuppName, SS.Ds_InvoiceNo, SS.Purchase, SS.PurReturn, SS.Sale, SS.SaleReturn, SS.Ds_Date, AC.CompanyNameArb, AC.AddressArb1 FROM POS_PurchaseSaleSummary SS INNER JOIN POS_Suppliers PS ON SS.SuppCode = PS.SUPP_CODE CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code = '" + StoreCode + "') AC ORDER BY SS.Ds_Date, CONVERT(NUMERIC, SS.Ds_InvoiceNo)" :
                        "SELECT SS.SuppCode, PS.SUPP_NAME_ENG AS SuppName, SS.Ds_InvoiceNo, SS.Purchase, SS.PurReturn, SS.Sale, SS.SaleReturn, SS.Ds_Date, AC.CompanyName AS CompanyNameArb, AC.Address1 AS AddressArb1 FROM POS_PurchaseSaleSummary SS INNER JOIN POS_Suppliers PS ON SS.SuppCode = PS.SUPP_CODE CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code = '" + StoreCode + "') AC ORDER BY SS.Ds_Date, CONVERT(NUMERIC, SS.Ds_InvoiceNo)";

                        new SqlDataAdapter(qry, con).Fill(dtMain);

                        rdlcPath = lang == "arb" ? "~/Reports/RptPurchaseSummaryArb.rdlc" : "~/Reports/RptPurchaseSummary.rdlc";
                        dataSetName = "PurchaseSaleSummary";
                    }
                    else if (DocType == "Purchase Return")
                    {
                        qry = lang == "arb" ?
                        "SELECT SS.SuppCode, PS.SUPP_NAME AS SuppName, SS.Ds_InvoiceNo, SS.Purchase, SS.PurReturn, SS.Sale, SS.SaleReturn, SS.Ds_Date, AC.CompanyNameArb, AC.AddressArb1 FROM POS_PurchaseSaleSummary SS INNER JOIN POS_Suppliers PS ON SS.SuppCode = PS.SUPP_CODE CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code = '" + StoreCode + "') AC WHERE SS.PurReturn>0 ORDER BY SS.Ds_Date, CONVERT(NUMERIC, SS.Ds_InvoiceNo)" :
                        "SELECT SS.SuppCode, PS.SUPP_NAME_ENG AS SuppName, SS.Ds_InvoiceNo, SS.Purchase, SS.PurReturn, SS.Sale, SS.SaleReturn, SS.Ds_Date, AC.CompanyName AS CompanyNameArb, AC.Address1 AS AddressArb1 FROM POS_PurchaseSaleSummary SS INNER JOIN POS_Suppliers PS ON SS.SuppCode = PS.SUPP_CODE CROSS JOIN (SELECT TOP 1 * FROM POS_AppCompany WHERE Store_Code = '" + StoreCode + "') AC WHERE SS.PurReturn>0 ORDER BY SS.Ds_Date, CONVERT(NUMERIC, SS.Ds_InvoiceNo)";

                        new SqlDataAdapter(qry, con).Fill(dtMain);

                        rdlcPath = lang == "arb" ? "~/Reports/RptPurchaseSummaryArb.rdlc" : "~/Reports/RptPurchaseSummary.rdlc";
                        dataSetName = "PurchaseSaleSummary";
                    }
                }
                else if (DocType == "TRANSFER")
                {
                    using (SqlCommand cmd = new SqlCommand("sp_rptTransferVoucher", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@Language", lang);
                        cmd.Parameters.AddWithValue("@DocType", DocType);
                        cmd.Parameters.AddWithValue("@StoreCode", string.IsNullOrEmpty(StoreCode) ? (object)DBNull.Value : StoreCode);
                        cmd.Parameters.AddWithValue("@SuppCode", string.IsNullOrEmpty(SuppCode) ? (object)DBNull.Value : SuppCode);
                        cmd.Parameters.AddWithValue("@ReportType", ReportMode); // DETAILS or SUMMARY
                        cmd.Parameters.AddWithValue("@DateFrom", DateFrom);
                        cmd.Parameters.AddWithValue("@DateTo", DateTo);

                        SqlDataAdapter da = new SqlDataAdapter(cmd);
                        da.Fill(dtMain);
                        if (dtMain.Rows.Count == 0)
                        {
                            return Content(
                                "<h3 style='color:red;text-align:center'>Record Not Found</h3>",
                                "text/html"
                            );
                        }



                        rdlcPath = lang == "arb" ? "~/Reports/RptTransferSummaryArb.rdlc" : "~/Reports/RptTransferSummary.rdlc";
                        dataSetName = "DataSet1";
                    }
                }
            }
        }

        LocalReport report = new LocalReport();
        report.ReportPath = Server.MapPath(rdlcPath);
        report.DataSources.Add(new ReportDataSource(dataSetName, dtMain));

        ReportParameter[] parms = {
      new ReportParameter("FromDate", DateFrom.ToString("dd-MM-yyyy",CultureInfo.InvariantCulture)),
      new ReportParameter("ToDate", DateTo.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)),
      new ReportParameter("Suppcode", SuppCode ?? ""),
      new ReportParameter("Suppname", SuppName ?? ""),
      new ReportParameter("StoreCode", StoreCode ?? ""),
      new ReportParameter("StoreName", StoreName ?? ""),
      new ReportParameter("Doctype", DocType)
       };

        report.SetParameters(parms);

        byte[] bytes = report.Render("PDF");
        Response.AddHeader("Content-Disposition", "inline; filename=TransactionReport.pdf");
        return File(bytes, "application/pdf");
    }



    #endregion
    #region Inventory Report

    private bool IsInventoryReportAdmin()
    {
        string userType = Convert.ToString(Session["usertype"] ?? string.Empty).Trim();

        return User.IsInRole("Admin")
            || User.IsInRole("SuperAdmin")
            || userType.Equals("Admin", StringComparison.OrdinalIgnoreCase)
            || userType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsInventoryReportArabic()
    {
        string lang = Convert.ToString(Session["lang"] ?? "en").Trim().ToLowerInvariant();
        return lang == "arb" || lang == "ar" || lang.StartsWith("ar-");
    }

    private string InventoryReportText(string english, string arabic)
    {
        return IsInventoryReportArabic() ? arabic : english;
    }

    private ActionResult InventoryReportError(string message)
    {
        string safeMessage = Server.HtmlEncode(message ?? string.Empty);

        return Content(
            "<!DOCTYPE html><html><head><meta charset='utf-8'/>" +
            "<title>Inventory Report</title></head>" +
            "<body style='font-family:Arial,Tahoma,sans-serif;text-align:center;padding-top:50px;'>" +
            "<h3 style='color:#b00020;'>" + safeMessage + "</h3>" +
            "</body></html>",
            "text/html"
        );
    }

    private bool TryParseInventoryReportDate(string value, out DateTime date)
    {
        return DateTime.TryParseExact(
            Convert.ToString(value ?? string.Empty).Trim(),
            //new[] { "yyyy-MM-dd", "dd/MM/yyyy" },
            new[] { "yyyy-MM-dd", "dd-MM-yyyy", "dd/MM/yyyy" },
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date
        );
    }

    private bool TryResolveInventoryReportStore(string requestedStoreCode, out string storeCode, out string storeName,
     out string errorMessage)
    {
        storeCode = string.Empty;
        storeName = string.Empty;
        errorMessage = string.Empty;

        if (Session["UserName"] == null)
        {
            errorMessage = InventoryReportText(
                "Session expired. Please login again.",
                "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
            );
            return false;
        }

        bool isAdmin = IsInventoryReportAdmin();

        storeCode = isAdmin
            ? Convert.ToString(requestedStoreCode ?? string.Empty).Trim()
            : Convert.ToString(
                Session["StoreCode"]
                ?? Session["Storeno"]
                ?? string.Empty
              ).Trim();

        if (string.IsNullOrWhiteSpace(storeCode))
        {
            errorMessage = isAdmin
                ? InventoryReportText(
                    "Please select Store Code.",
                    "يرجى اختيار كود المخزن."
                  )
                : InventoryReportText(
                    "Login Store Code is missing. Please login again.",
                    "كود مخزن تسجيل الدخول غير موجود. يرجى تسجيل الدخول مرة أخرى."
                  );
            return false;
        }

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(@"
        SELECT TOP 1  CAST(Store_Code AS NVARCHAR(20)) AS StoreCode,
        CAST(ISNULL(Store_Name, '') AS NVARCHAR(150)) AS StoreName
       FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(CAST(Store_Code AS NVARCHAR(20)))) = @StoreCode;", con))
        {
            cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode;
            con.Open();

            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (!reader.Read())
                {
                    errorMessage = InventoryReportText(
                        "Invalid Store Code.",
                        "كود المخزن غير صحيح."
                    );
                    return false;
                }

                storeCode = Convert.ToString(reader["StoreCode"]).Trim();
                storeName = Convert.ToString(reader["StoreName"]).Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(storeName))
        {
            errorMessage = InventoryReportText(
                "Store Name not found for selected Store Code.",
                "لم يتم العثور على اسم المخزن لكود المخزن المحدد."
            );
            return false;
        }

        if (!isAdmin)
        {
            Session["StoreCode"] = storeCode;
            Session["StoreName"] = storeName;
        }

        return true;
    }

    private bool TryResolveInventoryReportGroup(string requestedGroupCode, out string groupCode, out string groupName,
        out string errorMessage)
    {
        groupCode = Convert.ToString(requestedGroupCode ?? string.Empty).Trim();
        groupName = string.Empty;
        errorMessage = string.Empty;

        // Group optional hai. Blank ka matlab all categories.
        if (string.IsNullOrWhiteSpace(groupCode))
            return true;

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(@"
     SELECT TOP 1
        CAST(GROUP_CODE AS NVARCHAR(20)) AS GroupCode,
        CAST( CASE WHEN @IsArabic = 1
             THEN COALESCE(NULLIF(LTRIM(RTRIM(GROUP_NAME_Arb)), ''),
                           NULLIF(LTRIM(RTRIM(GROUP_NAME_ENG)), ''), '')
             ELSE COALESCE(NULLIF(LTRIM(RTRIM(GROUP_NAME_ENG)), ''),
                           NULLIF(LTRIM(RTRIM(GROUP_NAME_Arb)), ''), '')
            END AS NVARCHAR(200) ) AS GroupName
             FROM dbo.POS_GROUP
             WHERE LTRIM(RTRIM(CAST(GROUP_CODE AS NVARCHAR(20)))) = @GroupCode
             ORDER BY id;", con))
        {
            cmd.Parameters.Add("@GroupCode", SqlDbType.NVarChar, 20).Value = groupCode;
            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
            con.Open();

            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (!reader.Read())
                {
                    errorMessage = InventoryReportText(
                        "Invalid Group Code.",
                        "كود المجموعة غير صحيح."
                    );
                    return false;
                }

                groupCode = Convert.ToString(reader["GroupCode"]).Trim();
                groupName = Convert.ToString(reader["GroupName"]).Trim();
            }
        }

        return true;
    }


    private bool TryResolveInventoryReportSupplier(string requestedSupplierCode, out string supplierCode, out string supplierName,
                   out string errorMessage)
    {
        supplierCode = Convert.ToString(requestedSupplierCode ?? string.Empty).Trim();
        supplierName = string.Empty;
        errorMessage = string.Empty;

        // Supplier optional hai. Blank ka matlab all suppliers.
        if (string.IsNullOrWhiteSpace(supplierCode))
            return true;

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(@"
     SELECT TOP 1
    CAST(SUPP_CODE AS NVARCHAR(50)) AS SupplierCode,
    CAST( CASE WHEN @IsArabic = 1
             THEN COALESCE(NULLIF(LTRIM(RTRIM(SUPP_NAME)), ''),
                           NULLIF(LTRIM(RTRIM(SUPP_NAME_ENG)), ''), '')
             ELSE COALESCE(NULLIF(LTRIM(RTRIM(SUPP_NAME_ENG)), ''),
                           NULLIF(LTRIM(RTRIM(SUPP_NAME)), ''), '')
        END AS NVARCHAR(250) ) AS SupplierName  FROM dbo.POS_Suppliers
        WHERE LTRIM(RTRIM(CAST(SUPP_CODE AS NVARCHAR(50)))) = @SupplierCode;", con))
        {
            cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar, 50).Value = supplierCode;
            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
            con.Open();

            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (!reader.Read())
                {
                    errorMessage = InventoryReportText(
                        "Invalid Supplier Code.",
                        "كود المورد غير صحيح."
                    );
                    return false;
                }

                supplierCode = Convert.ToString(reader["SupplierCode"]).Trim();
                supplierName = Convert.ToString(reader["SupplierName"]).Trim();
            }
        }

        return true;
    }

    [HttpGet]
    public ActionResult InventoryReport()
    {
        if (Session["UserName"] == null)
            return RedirectToAction("Index", "Home");

        bool isAdmin = IsInventoryReportAdmin();
        string storeCode = string.Empty;
        string storeName = string.Empty;
        string storeError = string.Empty;

        if (!isAdmin)
        {
            TryResolveInventoryReportStore(
                Convert.ToString(Session["StoreCode"] ?? Session["Storeno"] ?? string.Empty),
                out storeCode,
                out storeName,
                out storeError
            );
        }

        ViewBag.lang = GetSessionValue();
        ViewBag.IsAdmin = isAdmin;
        ViewBag.StoreCode = storeCode;
        ViewBag.StoreName = storeName;
        ViewBag.Today = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        ViewBag.InitialError = storeError;

        return View();
    }

    [HttpGet]
    public JsonResult ResolveInventoryReportStore(string storeCode)
    {
        string resolvedCode;
        string resolvedName;
        string error;

        bool success = TryResolveInventoryReportStore(
            storeCode,
            out resolvedCode,
            out resolvedName,
            out error
        );

        return Json(new
        {
            success = success,
            message = error,
            storeCode = resolvedCode,
            storeName = resolvedName
        }, JsonRequestBehavior.AllowGet);
    }

    [HttpGet]
    public JsonResult GetStoreByCode(string storeCode)
    {
        string resolvedCode;
        string resolvedName;
        string error;

        bool success = TryResolveInventoryReportStore(
            storeCode,
            out resolvedCode,
            out resolvedName,
            out error
        );

        return Json(new
        {
            success = success,
            message = error,
            storeCode = resolvedCode,
            storeName = resolvedName
        }, JsonRequestBehavior.AllowGet);
    }

    [HttpGet]
    public JsonResult SearchInventoryReportStores(string code, string name)
    {
        if (Session["UserName"] == null)
        {
            return Json(new
            {
                success = false,
                message = InventoryReportText(
                    "Session expired. Please login again.",
                    "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
                )
            }, JsonRequestBehavior.AllowGet);
        }

        bool isAdmin = IsInventoryReportAdmin();
        string loginStoreCode = Convert.ToString(
            Session["StoreCode"]
            ?? Session["Storeno"]
            ?? string.Empty
        ).Trim();

        code = Convert.ToString(code ?? string.Empty).Trim();
        name = Convert.ToString(name ?? string.Empty).Trim();

        var data = new System.Collections.Generic.List<object>();

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(@"
      SELECT TOP 100 CAST(Store_Code AS NVARCHAR(20)) AS StoreCode,
       CAST(ISNULL(Store_Name, '') AS NVARCHAR(150)) AS StoreName
       FROM dbo.POS_Stores_definition  WHERE
      (@IsAdmin = 1 OR LTRIM(RTRIM(CAST(Store_Code AS NVARCHAR(20)))) = @LoginStoreCode)
       AND
       (
        (@Code = '' AND @Name = '')
        OR (@Code <> '' AND CAST(Store_Code AS NVARCHAR(20)) LIKE '%' + @Code + '%')
        OR (@Name <> '' AND ISNULL(Store_Name, '') LIKE '%' + @Name + '%')
        )
        ORDER BY TRY_CONVERT(INT, Store_Code), Store_Code;", con))
        {
            cmd.Parameters.Add("@IsAdmin", SqlDbType.Bit).Value = isAdmin;
            cmd.Parameters.Add("@LoginStoreCode", SqlDbType.NVarChar, 20).Value = loginStoreCode;
            cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = name;

            con.Open();
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    data.Add(new
                    {
                        storeCode = Convert.ToString(reader["StoreCode"]).Trim(),
                        storeName = Convert.ToString(reader["StoreName"]).Trim()
                    });
                }
            }
        }

        return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
    }

    [HttpGet]
    public JsonResult ResolveInventoryReportGroup(string groupCode)
    {
        string resolvedCode;
        string resolvedName;
        string error;

        bool success = TryResolveInventoryReportGroup(
            groupCode,
            out resolvedCode,
            out resolvedName,
            out error
        );

        return Json(new
        {
            success = success,
            message = error,
            groupCode = resolvedCode,
            groupName = resolvedName
        }, JsonRequestBehavior.AllowGet);
    }

    [HttpGet]
    public JsonResult SearchInventoryReportGroups(string code, string name)
    {
        if (Session["UserName"] == null)
        {
            return Json(new
            {
                success = false,
                message = InventoryReportText(
                    "Session expired. Please login again.",
                    "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
                )
            }, JsonRequestBehavior.AllowGet);
        }

        code = Convert.ToString(code ?? string.Empty).Trim();
        name = Convert.ToString(name ?? string.Empty).Trim();

        var data = new System.Collections.Generic.List<object>();

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(@"
    SELECT TOP 100
    CAST(GROUP_CODE AS NVARCHAR(20)) AS GroupCode,
    CAST(
        CASE WHEN @IsArabic = 1
             THEN COALESCE(NULLIF(LTRIM(RTRIM(GROUP_NAME_Arb)), ''),
                           NULLIF(LTRIM(RTRIM(GROUP_NAME_ENG)), ''), '')
             ELSE COALESCE(NULLIF(LTRIM(RTRIM(GROUP_NAME_ENG)), ''),
                           NULLIF(LTRIM(RTRIM(GROUP_NAME_Arb)), ''), '')
          END AS NVARCHAR(200)
          ) AS GroupName FROM dbo.POS_GROUP WHERE
    (
        (@Code = '' AND @Name = '')
        OR (@Code <> '' AND CAST(GROUP_CODE AS NVARCHAR(20)) LIKE '%' + @Code + '%')
        OR
        (
            @Name <> ''
            AND
            (
                ISNULL(GROUP_NAME_ENG, '') LIKE '%' + @Name + '%'
                OR ISNULL(GROUP_NAME_Arb, '') LIKE N'%' + @Name + N'%'
            )
        )
    )
          ORDER BY GROUP_CODE;", con))
        {
            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
            cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = name;

            con.Open();
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    data.Add(new
                    {
                        groupCode = Convert.ToString(reader["GroupCode"]).Trim(),
                        groupName = Convert.ToString(reader["GroupName"]).Trim()
                    });
                }
            }
        }

        return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public ActionResult InventoryReport(string StoreCode, string SuppCode, string GroupCode, string DocType,
        string ReportMode, string DateFrom, string DateTo)
    {
        if (Session["UserName"] == null)
        {
            return InventoryReportError(
                InventoryReportText(
                    "Session expired. Please login again.",
                    "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
                )
            );
        }

        string storeCode;
        string storeName;
        string storeError;

        if (!TryResolveInventoryReportStore(StoreCode, out storeCode, out storeName, out storeError))
        {
            return InventoryReportError(storeError);
        }

        string groupCode;
        string groupName;
        string groupError;

        if (!TryResolveInventoryReportGroup(GroupCode, out groupCode, out groupName, out groupError))
        {
            return InventoryReportError(groupError);
        }

        string supplierCode;
        string supplierName;
        string supplierError;

        if (!TryResolveInventoryReportSupplier(SuppCode, out supplierCode, out supplierName, out supplierError))
        {
            return InventoryReportError(supplierError);
        }

        string docType = Convert.ToString(DocType ?? string.Empty)
            .Trim()
            .ToUpperInvariant()
            .Replace(" ", "_");

        if (docType != "PURCHASE" && docType != "PURCHASE_RETURN"
            && docType != "TRANSFER"
            && docType != "DAMAGE")
        {
            return InventoryReportError(
                InventoryReportText(
                    "Please select a valid Document Type.",
                    "يرجى اختيار نوع مستند صحيح."
                )
            );
        }

        string reportMode = Convert.ToString(ReportMode ?? string.Empty)
            .Trim()
            .ToUpperInvariant();

        if (reportMode != "SUMMARY" && reportMode != "DETAILS")
        {
            return InventoryReportError(
                InventoryReportText(
                    "Please select Summary or Details.",
                    "يرجى اختيار الملخص أو التفاصيل."
                )
            );
        }

        DateTime dateFrom;
        DateTime dateTo;

        if (!TryParseInventoryReportDate(DateFrom, out dateFrom))
        {
            return InventoryReportError(
                InventoryReportText(
                    "Enter Date From in dd/MM/yyyy format.",
                    "أدخل تاريخ البداية بصيغة dd/MM/yyyy."
                )
            );
        }

        if (!TryParseInventoryReportDate(DateTo, out dateTo))
        {
            return InventoryReportError(
                InventoryReportText(
                    "Enter Date To in dd/MM/yyyy format.",
                    "أدخل تاريخ النهاية بصيغة dd/MM/yyyy."
                )
            );
        }

        dateFrom = dateFrom.Date;
        dateTo = dateTo.Date;

        if (dateFrom > dateTo)
        {
            return InventoryReportError(
                InventoryReportText(
                    "Date From cannot be greater than Date To.",
                    "لا يمكن أن يكون تاريخ البداية أكبر من تاريخ النهاية."
                )
            );
        }

        try
        {
            DataTable reportData = LoadInventoryReportData(storeCode, storeName, supplierCode, groupCode,
                                              docType, reportMode, dateFrom, dateTo
            );

            if (reportData.Rows.Count == 0)
            {
                return InventoryReportError(
                    InventoryReportText(
                        "Record Not Found.",
                        "السجل غير موجود."
                    )
                );
            }

            LoadInventoryReportCompany(storeCode);

            bool isArabic = IsInventoryReportArabic();
            string language = isArabic ? "arb" : "en";

            string docTypeText;
            switch (docType)
            {
                case "PURCHASE":
                    docTypeText = isArabic ? "مشتريات" : "Purchase";
                    break;

                case "PURCHASE_RETURN":
                    docTypeText = isArabic ? "مرتجع مشتريات" : "Purchase Return";
                    break;

                case "TRANSFER":
                    docTypeText = isArabic ? "تحويل" : "Transfer";
                    break;

                default:
                    docTypeText = isArabic ? "تالف" : "Damage";
                    break;
            }

            string supplierText = string.IsNullOrWhiteSpace(supplierCode)
                ? (isArabic ? "كل الموردين" : "All Suppliers")
                : supplierCode + " - " + supplierName;

            string groupText = string.IsNullOrWhiteSpace(groupCode)
                ? (isArabic ? "كل المجموعات" : "All Groups")
                : groupCode + " - " + groupName;

            string reportTitle = reportMode == "DETAILS"
                ? (isArabic
                    ? "تقرير المخزون - تفاصيل"
                    : "Inventory Report - Details")
                : (isArabic
                    ? "تقرير المخزون - ملخص"
                    : "Inventory Report - Summary");

            //string rdlcPath = reportMode == "DETAILS"
            //    ? "~/Reports/InventoryReportDetails.rdlc"
            //    : "~/Reports/InventoryReportSummary.rdlc";


            string rdlcPath = reportMode == "DETAILS"
                ? "~/Reports/RptPurchaseDetails.rdlc"
                : "~/Reports/RptPurchaseSummary.rdlc";

            string physicalRdlcPath = Server.MapPath(rdlcPath);

            if (!System.IO.File.Exists(physicalRdlcPath))
            {
                return InventoryReportError(
                    InventoryReportText(
                        "RDLC report file was not found: " + rdlcPath,
                        "لم يتم العثور على ملف تقرير RDLC: " + rdlcPath
                    )
                );
            }

            string companyName = isArabic
                ? Convert.ToString(
                    ViewBag.CompanyNameArb
                    ?? ViewBag.CompanyName
                    ?? string.Empty)
                : Convert.ToString(
                    ViewBag.CompanyName
                    ?? ViewBag.CompanyNameArb
                    ?? string.Empty);

            string companyAddress = isArabic
                ? Convert.ToString(
                    ViewBag.AddressArb
                    ?? ViewBag.Address
                    ?? string.Empty)
                : Convert.ToString(
                    ViewBag.Address
                    ?? ViewBag.AddressArb
                    ?? string.Empty);

            LocalReport report = new LocalReport();
            report.ReportPath = physicalRdlcPath;
            report.DataSources.Clear();
            report.DataSources.Add(
                new ReportDataSource(
                    "InventoryReportData",
                    reportData
                )
            );

            ReportParameter[] parameters =
            {
                new ReportParameter("Language", language),
                new ReportParameter("CompanyName", companyName ?? string.Empty),
                new ReportParameter("CompanyAddress", companyAddress ?? string.Empty),
                new ReportParameter("StoreCode", storeCode ?? string.Empty),
                new ReportParameter("StoreName", storeName ?? string.Empty),
                new ReportParameter("DocTypeText", docTypeText ?? string.Empty),
                new ReportParameter("SupplierText", supplierText ?? string.Empty),
                new ReportParameter("GroupText", groupText ?? string.Empty),
                new ReportParameter(
                    "DateFrom",
                    dateFrom.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                ),
                new ReportParameter(
                    "DateTo",
                    dateTo.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                ),
                new ReportParameter(
                    "UserName",
                    Convert.ToString(Session["UserName"] ?? string.Empty)
                ),
                new ReportParameter("ReportTitle", reportTitle)
            };

            report.SetParameters(parameters);

            byte[] bytes = report.Render("PDF");

            Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.AddHeader(
                "Content-Disposition",
                "inline; filename=InventoryReport_"
                + docType
                + "_"
                + reportMode
                + "_"
                + storeCode
                + ".pdf"
            );

            return File(bytes, "application/pdf");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError(
                "Inventory Report failed. Store={0}, DocType={1}, Mode={2}. {3}",
                storeCode,
                docType,
                reportMode,
                ex
            );

            return InventoryReportError(
                InventoryReportText(
                    "Unable to generate Inventory Report. Please check the report setup and data.",
                    "تعذر إنشاء تقرير المخزون. يرجى التحقق من إعداد التقرير والبيانات."
                )
            );
        }
    }

    private DataTable LoadInventoryReportData(string storeCode, string storeName, string supplierCode, string groupCode,
        string docType, string reportMode, DateTime dateFrom, DateTime dateTo)
    {
        bool isPurchaseReturn = docType == "PURCHASE_RETURN";
        bool isDamage = docType == "DAMAGE";

        string baseSql;

        if (docType == "PURCHASE" || docType == "PURCHASE_RETURN")
        {
            baseSql = GetInventoryPurchaseBaseSql();
        }
        else
        {
            baseSql = GetInventoryVoucherBaseSql();
        }

        string finalSql = reportMode == "DETAILS"
            ? GetInventoryDetailsSelectSql()
            : GetInventorySummarySelectSql();

        DataTable dt = new DataTable();

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(baseSql + finalSql, con))
        {
            cmd.CommandTimeout = 180;

            cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value =
                storeCode ?? string.Empty;

            cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar, 150).Value =
                storeName ?? string.Empty;

            cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar, 64).Value =
                supplierCode ?? string.Empty;

            cmd.Parameters.Add("@GroupCode", SqlDbType.NVarChar, 20).Value =
                groupCode ?? string.Empty;

            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit).Value =
                IsInventoryReportArabic();

            cmd.Parameters.Add("@DateFrom", SqlDbType.Date).Value = dateFrom.Date;
            cmd.Parameters.Add("@DateTo", SqlDbType.Date).Value = dateTo.Date;

            cmd.Parameters.Add("@DocTypeCode", SqlDbType.NVarChar, 30).Value = docType;
            cmd.Parameters.Add("@IsReturn", SqlDbType.Bit).Value = isPurchaseReturn;
            cmd.Parameters.Add("@IsDamage", SqlDbType.Bit).Value = isDamage;

            cmd.Parameters.Add("@DbDocType", SqlDbType.NVarChar, 60).Value =
                isPurchaseReturn ? "Purchase Return" : "Purchase";

            cmd.Parameters.Add("@VoucherType", SqlDbType.NVarChar, 20).Value =
                isDamage ? "DAMAGE" : "TRANSFER";

            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
            {
                adapter.Fill(dt);
            }
        }

        return dt;
    }

    private string GetInventoryPurchaseBaseSql()
    {
        return @"
;WITH BaseData AS
(
    SELECT
        CAST(hd.ID AS INT) AS SourceID,
        CAST(@DocTypeCode AS NVARCHAR(30)) AS DocType,
        CAST(hd.Ds_TransNo AS NVARCHAR(30)) AS TranNo,
        CAST(tx.TranDate AS DATE) AS TranDate,
        CAST(ISNULL(hd.Ds_InvoiceNo, N'') AS NVARCHAR(50)) AS InvoiceNo,
        CAST(tx.TranDate AS DATE) AS InvoiceDate,
        CAST(
            CASE
                WHEN @IsReturn = 1 AND ISNULL(p.Ds_PreInvoiceNo, 0) <> 0
                    THEN CONVERT(NVARCHAR(30), p.Ds_PreInvoiceNo)
                ELSE N''
            END AS NVARCHAR(30)
        ) AS SourceTransNo,

        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
        CAST(@StoreCode AS NVARCHAR(20)) AS FromStoreCode,
        CAST(@StoreName AS NVARCHAR(150)) AS FromStoreName,
        CAST(N'' AS NVARCHAR(20)) AS ToStoreCode,
        CAST(N'' AS NVARCHAR(150)) AS ToStoreName,
        CAST(CASE WHEN @IsReturn = 1 THEN N'OUT' ELSE N'IN' END AS NVARCHAR(10)) AS Movement,

        CAST(ISNULL(hd.SUPP_CODE, N'') AS NVARCHAR(64)) AS SupplierCode,
        CAST(
            CASE WHEN @IsArabic = 1
                 THEN COALESCE(
                        NULLIF(LTRIM(RTRIM(supp.SupplierNameArb)), N''),
                        NULLIF(LTRIM(RTRIM(hd.SUPP_NAME)), N''),
                        NULLIF(LTRIM(RTRIM(supp.SupplierNameEng)), N''),
                        N'')
                 ELSE COALESCE(
                        NULLIF(LTRIM(RTRIM(supp.SupplierNameEng)), N''),
                        NULLIF(LTRIM(RTRIM(hd.SUPP_NAME)), N''),
                        NULLIF(LTRIM(RTRIM(supp.SupplierNameArb)), N''),
                        N'')
            END AS NVARCHAR(250)
        ) AS SupplierName,

        CAST(N'' AS NVARCHAR(500)) AS Description,
        CAST(CASE WHEN @IsReturn = 1 THEN N'' ELSE ISNULL(hd.InvType, N'') END AS NVARCHAR(50)) AS InvoiceType,
        CAST(N'' AS NVARCHAR(500)) AS Remarks,
        CAST(N'POSTED' AS NVARCHAR(20)) AS Status,
        CAST(ISNULL(hd.Ds_Cashier, N'') AS NVARCHAR(100)) AS CreatedBy,

        ISNULL(p.Sno, 0) AS SNo,
        CAST(COALESCE(NULLIF(LTRIM(RTRIM(p.group_code)), N''), item.ProductGroup, N'') AS NVARCHAR(20)) AS GroupCode,
        CAST(ISNULL(grp.GroupName, N'') AS NVARCHAR(200)) AS GroupName,
        CAST(ISNULL(p.Ds_ProdID, N'') AS NVARCHAR(50)) AS ProductNo,
        CAST(ISNULL(p.Ds_BarCode, N'') AS NVARCHAR(80)) AS Barcode,
        CAST(
            CASE WHEN @IsArabic = 1
                 THEN COALESCE(
                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
                        NULLIF(LTRIM(RTRIM(p.Ds_PName)), N''),
                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
                        N'')
                 ELSE COALESCE(
                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
                        NULLIF(LTRIM(RTRIM(p.Ds_PName)), N''),
                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
                        N'')
            END AS NVARCHAR(250)
        ) AS ItemName,
        CAST(ISNULL(TRY_CONVERT(DECIMAL(18,3), p.Packing), 1) AS DECIMAL(18,3)) AS Packing,
        ISNULL(p.UOM_ID, 0) AS UomId,
        CAST(ISNULL(uom.UomName, N'') AS NVARCHAR(100)) AS UomName,

        CAST(CASE WHEN @IsReturn = 1 THEN 0 ELSE ISNULL(p.Ds_Qty, 0) END AS DECIMAL(18,3)) AS Qty,
        CAST(CASE WHEN @IsReturn = 1 THEN ISNULL(p.Ds_RetQty, 0) ELSE 0 END AS DECIMAL(18,3)) AS ReturnQty,
        CAST(CASE WHEN @IsReturn = 1 THEN 0 ELSE ISNULL(p.freeqty, 0) END AS DECIMAL(18,3)) AS FreeQty,
        CAST(ISNULL(p.Product_CostPrice, ISNULL(TRY_CONVERT(DECIMAL(18,3), p.Ds_Cost), 0)) AS DECIMAL(18,3)) AS UnitCost,
        CAST(ISNULL(p.Ds_Rate, 0) AS DECIMAL(18,3)) AS UnitPrice,

        CAST(
            COALESCE(
                p.Ds_Total,
                CASE WHEN @IsReturn = 1
                     THEN ISNULL(p.Ds_RetQty, 0)
                     ELSE ISNULL(p.Ds_Qty, 0)
                END * ISNULL(p.Product_CostPrice, 0)
            ) AS DECIMAL(18,3)
        ) AS TotalCost,

        CAST(
            COALESCE(
                p.TotalSale,
                CASE WHEN @IsReturn = 1
                     THEN ISNULL(p.Ds_RetQty, 0)
                     ELSE ISNULL(p.Ds_Qty, 0)
                END * ISNULL(p.Ds_Rate, 0)
            ) AS DECIMAL(18,3)
        ) AS TotalSale,

        CAST(ISNULL(p.DiscountAmt, 0) AS DECIMAL(18,3)) AS LineDiscAmt,
        CAST(
            COALESCE(
                p.Ds_Total,
                CASE WHEN @IsReturn = 1
                     THEN ISNULL(p.Ds_RetQty, 0)
                     ELSE ISNULL(p.Ds_Qty, 0)
                END * ISNULL(p.Product_CostPrice, 0)
            ) - ISNULL(p.DiscountAmt, 0)
            AS DECIMAL(18,3)
        ) AS LineNetAmount,
        CAST(N'' AS NVARCHAR(500)) AS LineRemarks,

        CAST(CASE WHEN @IsReturn = 1 THEN 0 ELSE ISNULL(hd.FreePer, 0) END AS DECIMAL(18,3)) AS HeaderFreePer,
        CAST(CASE WHEN @IsReturn = 1 THEN 0 ELSE ISNULL(hd.FreeAmt, 0) END AS DECIMAL(18,3)) AS HeaderFreeAmt,
        CAST(ISNULL(hd.DiscPer, 0) AS DECIMAL(18,3)) AS HeaderDiscPer,
        CAST(ISNULL(hd.DiscAmt, 0) AS DECIMAL(18,3)) AS HeaderDiscAmt,
        CAST(ISNULL(allTotals.InvoiceCost, 0) AS DECIMAL(18,3)) AS HeaderInvoiceCost,
        CAST(ISNULL(hd.NetTotal, ISNULL(allTotals.InvoiceCost, 0) - ISNULL(hd.DiscAmt, 0)) AS DECIMAL(18,3)) AS HeaderNetAmount,
        CAST(ISNULL(hd.NetTotalSale, ISNULL(allTotals.NetSales, 0)) AS DECIMAL(18,3)) AS HeaderNetSales,

        CAST(CASE WHEN @IsReturn = 1
                  THEN 0
                  ELSE ISNULL(p.Ds_Qty, 0) + ISNULL(p.freeqty, 0)
             END AS DECIMAL(18,3)) AS QtyIn,
        CAST(CASE WHEN @IsReturn = 1
                  THEN ISNULL(p.Ds_RetQty, 0)
                  ELSE 0
             END AS DECIMAL(18,3)) AS QtyOut

    FROM dbo.POS_PurchaseHD hd
    INNER JOIN dbo.POS_Purchase p
        ON p.Ds_TransNo = hd.Ds_TransNo
       AND LTRIM(RTRIM(ISNULL(p.Doc_Type, N''))) = LTRIM(RTRIM(ISNULL(hd.Doc_Type, N'')))
       AND LTRIM(RTRIM(ISNULL(p.Store_Code, N''))) = LTRIM(RTRIM(ISNULL(hd.Store_Code, N'')))

    CROSS APPLY
    (
        SELECT COALESCE
        (
            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 23),
            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 105),
            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 103),
            TRY_CONVERT(DATE, CONVERT(VARCHAR(8), hd.Ds_DateNo), 112),
            CAST(hd.CreatedAt AS DATE)
        ) AS TranDate
    ) tx

    OUTER APPLY
    (
        SELECT TOP 1
            CAST(ISNULL(i.Product_Group, N'') AS NVARCHAR(20)) AS ProductGroup,
            CAST(ISNULL(i.Product_NameEng, N'') AS NVARCHAR(250)) AS ProductNameEng,
            CAST(ISNULL(i.Product_NameArb, N'') AS NVARCHAR(250)) AS ProductNameArb
        FROM dbo.POS_ITEM i
        WHERE
            LTRIM(RTRIM(ISNULL(i.Product_No, N''))) = LTRIM(RTRIM(ISNULL(p.Ds_ProdID, N'')))
            OR
            (
                NULLIF(LTRIM(RTRIM(ISNULL(p.Ds_BarCode, N''))), N'') IS NOT NULL
                AND LTRIM(RTRIM(ISNULL(i.BarCode, N''))) = LTRIM(RTRIM(p.Ds_BarCode))
            )
        ORDER BY
            CASE WHEN LTRIM(RTRIM(ISNULL(i.Product_No, N''))) = LTRIM(RTRIM(ISNULL(p.Ds_ProdID, N'')))
                 THEN 0 ELSE 1 END
    ) item

    OUTER APPLY
    (
        SELECT TOP 1
            CAST(
                CASE WHEN @IsArabic = 1
                     THEN COALESCE(
                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
                            N'')
                     ELSE COALESCE(
                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
                            N'')
                END AS NVARCHAR(200)
            ) AS GroupName
        FROM dbo.POS_GROUP g
        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20)))) =
              LTRIM(RTRIM(COALESCE(NULLIF(p.group_code, N''), item.ProductGroup, N'')))
    ) grp

    OUTER APPLY
    (
        SELECT TOP 1
            CAST(
                CASE WHEN @IsArabic = 1
                     THEN COALESCE(
                            NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
                            NULLIF(LTRIM(RTRIM(u.UOM)), N''),
                            N'')
                     ELSE COALESCE(
                            NULLIF(LTRIM(RTRIM(u.UOM)), N''),
                            NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
                            N'')
                END AS NVARCHAR(100)
            ) AS UomName
        FROM dbo.POS_UOM u
        WHERE TRY_CONVERT(INT, u.UOM_ID) = ISNULL(p.UOM_ID, 0)
    ) uom

    OUTER APPLY
    (
        SELECT TOP 1
            CAST(ISNULL(s.SUPP_NAME_ENG, N'') AS NVARCHAR(250)) AS SupplierNameEng,
            CAST(ISNULL(s.SUPP_NAME, N'') AS NVARCHAR(250)) AS SupplierNameArb
        FROM dbo.POS_Suppliers s
        WHERE LTRIM(RTRIM(CAST(s.SUPP_CODE AS NVARCHAR(64)))) =
              LTRIM(RTRIM(ISNULL(hd.SUPP_CODE, N'')))
    ) supp

    OUTER APPLY
    (
        SELECT
            SUM(
                COALESCE(
                    px.Ds_Total,
                    CASE WHEN @IsReturn = 1
                         THEN ISNULL(px.Ds_RetQty, 0)
                         ELSE ISNULL(px.Ds_Qty, 0)
                    END * ISNULL(px.Product_CostPrice, 0)
                )
            ) AS InvoiceCost,
            SUM(
                COALESCE(
                    px.TotalSale,
                    CASE WHEN @IsReturn = 1
                         THEN ISNULL(px.Ds_RetQty, 0)
                         ELSE ISNULL(px.Ds_Qty, 0)
                    END * ISNULL(px.Ds_Rate, 0)
                )
            ) AS NetSales
        FROM dbo.POS_Purchase px
        WHERE px.Ds_TransNo = hd.Ds_TransNo
          AND LTRIM(RTRIM(ISNULL(px.Doc_Type, N''))) = LTRIM(RTRIM(ISNULL(hd.Doc_Type, N'')))
          AND LTRIM(RTRIM(ISNULL(px.Store_Code, N''))) = LTRIM(RTRIM(ISNULL(hd.Store_Code, N'')))
    ) allTotals

    WHERE UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, N'')))) = UPPER(@DbDocType)
      AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, N'')))) = UPPER(@DbDocType)
      AND LTRIM(RTRIM(ISNULL(hd.Store_Code, N''))) = @StoreCode
      AND LTRIM(RTRIM(ISNULL(p.Store_Code, N''))) = @StoreCode
      AND tx.TranDate BETWEEN @DateFrom AND @DateTo
      AND
      (
          @SupplierCode = N''
          OR LTRIM(RTRIM(ISNULL(hd.SUPP_CODE, N''))) = @SupplierCode
      )
      AND
      (
          @GroupCode = N''
          OR LTRIM(RTRIM(COALESCE(NULLIF(p.group_code, N''), item.ProductGroup, N''))) = @GroupCode
      )
)
";
    }

    private string GetInventoryVoucherBaseSql()
    {
        return @"
;WITH BaseData AS
(
    SELECT
        CAST(h.VoucherID AS INT) AS SourceID,
        CAST(@DocTypeCode AS NVARCHAR(30)) AS DocType,
        CAST(h.VoucherNo AS NVARCHAR(30)) AS TranNo,
        CAST(h.VoucherDate AS DATE) AS TranDate,
        CAST(
            CASE WHEN @IsDamage = 1
                 THEN COALESCE(NULLIF(LTRIM(RTRIM(h.ReferenceNo)), N''), CONVERT(NVARCHAR(30), h.VoucherNo))
                 ELSE N''
            END AS NVARCHAR(50)
        ) AS InvoiceNo,
        CAST(
            CASE WHEN @IsDamage = 1
                 THEN COALESCE(CAST(h.ReferenceDate AS DATE), CAST(h.VoucherDate AS DATE))
                 ELSE NULL
            END AS DATE
        ) AS InvoiceDate,
        CAST(N'' AS NVARCHAR(30)) AS SourceTransNo,

        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
        CAST(ISNULL(h.FromStoreCode, N'') AS NVARCHAR(20)) AS FromStoreCode,
        CAST(ISNULL(h.FromStoreName, N'') AS NVARCHAR(150)) AS FromStoreName,
        CAST(ISNULL(h.ToStoreCode, N'') AS NVARCHAR(20)) AS ToStoreCode,
        CAST(ISNULL(h.ToStoreName, N'') AS NVARCHAR(150)) AS ToStoreName,
        CAST(
            CASE
                WHEN @IsDamage = 1 THEN N'OUT'
                WHEN LTRIM(RTRIM(ISNULL(h.FromStoreCode, N''))) = @StoreCode THEN N'OUT'
                ELSE N'IN'
            END AS NVARCHAR(10)
        ) AS Movement,

        CAST(COALESCE(NULLIF(LTRIM(RTRIM(d.SupplierCode)), N''), NULLIF(LTRIM(RTRIM(h.SupplierCode)), N''), N'') AS NVARCHAR(64)) AS SupplierCode,
        CAST(
            CASE WHEN @IsArabic = 1
                 THEN COALESCE(
                        NULLIF(LTRIM(RTRIM(supp.SupplierNameArb)), N''),
                        NULLIF(LTRIM(RTRIM(d.SupplierName)), N''),
                        NULLIF(LTRIM(RTRIM(h.SupplierName)), N''),
                        NULLIF(LTRIM(RTRIM(supp.SupplierNameEng)), N''),
                        N'')
                 ELSE COALESCE(
                        NULLIF(LTRIM(RTRIM(supp.SupplierNameEng)), N''),
                        NULLIF(LTRIM(RTRIM(d.SupplierName)), N''),
                        NULLIF(LTRIM(RTRIM(h.SupplierName)), N''),
                        NULLIF(LTRIM(RTRIM(supp.SupplierNameArb)), N''),
                        N'')
            END AS NVARCHAR(250)
        ) AS SupplierName,

        CAST(CASE WHEN @IsDamage = 1 THEN ISNULL(h.Description, N'') ELSE N'' END AS NVARCHAR(500)) AS Description,
        CAST(CASE WHEN @IsDamage = 1 THEN ISNULL(h.InvoiceType, N'') ELSE N'' END AS NVARCHAR(50)) AS InvoiceType,
        CAST(ISNULL(h.Remarks, N'') AS NVARCHAR(500)) AS Remarks,
        CAST(ISNULL(h.Status, N'') AS NVARCHAR(20)) AS Status,
        CAST(ISNULL(h.CreatedBy, N'') AS NVARCHAR(100)) AS CreatedBy,

        ISNULL(d.SNo, 0) AS SNo,
        CAST(ISNULL(item.ProductGroup, N'') AS NVARCHAR(20)) AS GroupCode,
        CAST(ISNULL(grp.GroupName, N'') AS NVARCHAR(200)) AS GroupName,
        CAST(ISNULL(d.ProductNo, N'') AS NVARCHAR(50)) AS ProductNo,
        CAST(ISNULL(d.Barcode, N'') AS NVARCHAR(80)) AS Barcode,
        CAST(
            CASE WHEN @IsArabic = 1
                 THEN COALESCE(
                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
                        NULLIF(LTRIM(RTRIM(d.ItemName)), N''),
                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
                        N'')
                 ELSE COALESCE(
                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
                        NULLIF(LTRIM(RTRIM(d.ItemName)), N''),
                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
                        N'')
            END AS NVARCHAR(250)
        ) AS ItemName,
        CAST(ISNULL(d.Packing, 1) AS DECIMAL(18,3)) AS Packing,
        ISNULL(d.Uomid, 0) AS UomId,
        CAST(COALESCE(NULLIF(LTRIM(RTRIM(d.UomName)), N''), uom.UomName, N'') AS NVARCHAR(100)) AS UomName,

        CAST(ISNULL(d.Qty, 0) AS DECIMAL(18,3)) AS Qty,
        CAST(0 AS DECIMAL(18,3)) AS ReturnQty,
        CAST(0 AS DECIMAL(18,3)) AS FreeQty,
        CAST(ISNULL(d.UnitCost, 0) AS DECIMAL(18,3)) AS UnitCost,
        CAST(ISNULL(d.UnitPrice, 0) AS DECIMAL(18,3)) AS UnitPrice,
        CAST(COALESCE(d.TotalCost, ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0)) AS DECIMAL(18,3)) AS TotalCost,
        CAST(COALESCE(d.TotalSale, ISNULL(d.Qty, 0) * ISNULL(d.UnitPrice, 0)) AS DECIMAL(18,3)) AS TotalSale,
        CAST(0 AS DECIMAL(18,3)) AS LineDiscAmt,
        CAST(COALESCE(d.TotalCost, ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0)) AS DECIMAL(18,3)) AS LineNetAmount,
        CAST(ISNULL(d.LineRemarks, N'') AS NVARCHAR(500)) AS LineRemarks,

        CAST(0 AS DECIMAL(18,3)) AS HeaderFreePer,
        CAST(0 AS DECIMAL(18,3)) AS HeaderFreeAmt,
        CAST(0 AS DECIMAL(18,3)) AS HeaderDiscPer,
        CAST(0 AS DECIMAL(18,3)) AS HeaderDiscAmt,
        CAST(ISNULL(allTotals.InvoiceCost, 0) AS DECIMAL(18,3)) AS HeaderInvoiceCost,
        CAST(ISNULL(h.NetCost, ISNULL(allTotals.InvoiceCost, 0)) AS DECIMAL(18,3)) AS HeaderNetAmount,
        CAST(ISNULL(h.NetSale, ISNULL(allTotals.NetSales, 0)) AS DECIMAL(18,3)) AS HeaderNetSales,

        CAST(
            CASE
                WHEN @IsDamage = 0
                 AND LTRIM(RTRIM(ISNULL(h.ToStoreCode, N''))) = @StoreCode
                    THEN ISNULL(d.Qty, 0)
                ELSE 0
            END AS DECIMAL(18,3)
        ) AS QtyIn,
        CAST(
            CASE
                WHEN @IsDamage = 1
                  OR LTRIM(RTRIM(ISNULL(h.FromStoreCode, N''))) = @StoreCode
                    THEN ISNULL(d.Qty, 0)
                ELSE 0
            END AS DECIMAL(18,3)
        ) AS QtyOut

    FROM dbo.POS_InventoryVoucherHD h
    INNER JOIN dbo.POS_InventoryVoucherDTL d
        ON d.VoucherID = h.VoucherID

    OUTER APPLY
    (
        SELECT TOP 1
            CAST(ISNULL(i.Product_Group, N'') AS NVARCHAR(20)) AS ProductGroup,
            CAST(ISNULL(i.Product_NameEng, N'') AS NVARCHAR(250)) AS ProductNameEng,
            CAST(ISNULL(i.Product_NameArb, N'') AS NVARCHAR(250)) AS ProductNameArb
        FROM dbo.POS_ITEM i
        WHERE
            LTRIM(RTRIM(ISNULL(i.Product_No, N''))) = LTRIM(RTRIM(ISNULL(d.ProductNo, N'')))
            OR
            (
                NULLIF(LTRIM(RTRIM(ISNULL(d.Barcode, N''))), N'') IS NOT NULL
                AND LTRIM(RTRIM(ISNULL(i.BarCode, N''))) = LTRIM(RTRIM(d.Barcode))
            )
        ORDER BY
            CASE WHEN LTRIM(RTRIM(ISNULL(i.Product_No, N''))) = LTRIM(RTRIM(ISNULL(d.ProductNo, N'')))
                 THEN 0 ELSE 1 END
    ) item

    OUTER APPLY
    (
        SELECT TOP 1
            CAST(
                CASE WHEN @IsArabic = 1
                     THEN COALESCE(
                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
                            N'')
                     ELSE COALESCE(
                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
                            N'')
                END AS NVARCHAR(200)
            ) AS GroupName
        FROM dbo.POS_GROUP g
        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20)))) =
              LTRIM(RTRIM(ISNULL(item.ProductGroup, N'')))
    ) grp

    OUTER APPLY
    (
        SELECT TOP 1
            CAST(
                CASE WHEN @IsArabic = 1
                     THEN COALESCE(
                            NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
                            NULLIF(LTRIM(RTRIM(u.UOM)), N''),
                            N'')
                     ELSE COALESCE(
                            NULLIF(LTRIM(RTRIM(u.UOM)), N''),
                            NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
                            N'')
                END AS NVARCHAR(100)
            ) AS UomName
        FROM dbo.POS_UOM u
        WHERE TRY_CONVERT(INT, u.UOM_ID) = ISNULL(d.Uomid, 0)
    ) uom

    OUTER APPLY
    (
        SELECT TOP 1
            CAST(ISNULL(s.SUPP_NAME_ENG, N'') AS NVARCHAR(250)) AS SupplierNameEng,
            CAST(ISNULL(s.SUPP_NAME, N'') AS NVARCHAR(250)) AS SupplierNameArb
        FROM dbo.POS_Suppliers s
        WHERE LTRIM(RTRIM(CAST(s.SUPP_CODE AS NVARCHAR(64)))) =
              LTRIM(RTRIM(COALESCE(NULLIF(d.SupplierCode, N''), NULLIF(h.SupplierCode, N''), N'')))
    ) supp

    OUTER APPLY
    (
        SELECT
            SUM(COALESCE(dx.TotalCost, ISNULL(dx.Qty, 0) * ISNULL(dx.UnitCost, 0))) AS InvoiceCost,
            SUM(COALESCE(dx.TotalSale, ISNULL(dx.Qty, 0) * ISNULL(dx.UnitPrice, 0))) AS NetSales
        FROM dbo.POS_InventoryVoucherDTL dx
        WHERE dx.VoucherID = h.VoucherID
    ) allTotals

    WHERE UPPER(LTRIM(RTRIM(ISNULL(h.VoucherType, N'')))) = @VoucherType
      AND UPPER(LTRIM(RTRIM(ISNULL(h.Status, N'')))) = N'POSTED'
      AND CAST(h.VoucherDate AS DATE) BETWEEN @DateFrom AND @DateTo
      AND
      (
          (@IsDamage = 1 AND LTRIM(RTRIM(ISNULL(h.FromStoreCode, N''))) = @StoreCode)
          OR
          (@IsDamage = 0 AND
              (
                  LTRIM(RTRIM(ISNULL(h.FromStoreCode, N''))) = @StoreCode
                  OR LTRIM(RTRIM(ISNULL(h.ToStoreCode, N''))) = @StoreCode
              )
          )
      )
      AND
      (
          @SupplierCode = N''
          OR LTRIM(RTRIM(COALESCE(NULLIF(d.SupplierCode, N''), NULLIF(h.SupplierCode, N''), N''))) = @SupplierCode
      )
      AND
      (
          @GroupCode = N''
          OR LTRIM(RTRIM(ISNULL(item.ProductGroup, N''))) = @GroupCode
      )
)
";
    }

    private string GetInventorySummarySelectSql()
    {
        return @"
, SummaryData AS
(
    SELECT
        SourceID,
        DocType,
        TranNo,
        TranDate,
        InvoiceNo,
        InvoiceDate,
        CAST(
            CASE
                WHEN MIN(NULLIF(LTRIM(RTRIM(SourceTransNo)), N'')) =
                     MAX(NULLIF(LTRIM(RTRIM(SourceTransNo)), N''))
                    THEN MAX(NULLIF(LTRIM(RTRIM(SourceTransNo)), N''))
                ELSE N''
            END AS NVARCHAR(30)
        ) AS SourceTransNo,
        StoreCode,
        StoreName,
        FromStoreCode,
        FromStoreName,
        ToStoreCode,
        ToStoreName,
        Movement,

        CAST(
            CASE
                WHEN MIN(NULLIF(LTRIM(RTRIM(SupplierCode)), N'')) =
                     MAX(NULLIF(LTRIM(RTRIM(SupplierCode)), N''))
                    THEN ISNULL(MAX(NULLIF(LTRIM(RTRIM(SupplierCode)), N'')), N'')
                ELSE N''
            END AS NVARCHAR(64)
        ) AS SupplierCode,

        CAST(
            CASE
                WHEN MAX(NULLIF(LTRIM(RTRIM(SupplierName)), N'')) IS NULL
                    THEN N''
                WHEN MIN(NULLIF(LTRIM(RTRIM(SupplierName)), N'')) =
                     MAX(NULLIF(LTRIM(RTRIM(SupplierName)), N''))
                    THEN MAX(NULLIF(LTRIM(RTRIM(SupplierName)), N''))
                ELSE CASE WHEN @IsArabic = 1 THEN N'متعدد' ELSE N'Multiple' END
            END AS NVARCHAR(250)
        ) AS SupplierName,

        Description,
        InvoiceType,
        Remarks,
        Status,
        CreatedBy,
        COUNT(1) AS ItemCount,
        CAST(SUM(Qty) AS DECIMAL(18,3)) AS Qty,
        CAST(SUM(ReturnQty) AS DECIMAL(18,3)) AS ReturnQty,
        CAST(SUM(FreeQty) AS DECIMAL(18,3)) AS FreeQty,
        CAST(SUM(QtyIn) AS DECIMAL(18,3)) AS QtyIn,
        CAST(SUM(QtyOut) AS DECIMAL(18,3)) AS QtyOut,

        CAST(
            CASE WHEN @GroupCode = N''
                 THEN MAX(HeaderInvoiceCost)
                 ELSE SUM(TotalCost)
            END AS DECIMAL(18,3)
        ) AS HeaderInvoiceCost,

        CAST(MAX(HeaderFreePer) AS DECIMAL(18,3)) AS HeaderFreePer,

        CAST(
            CASE WHEN @GroupCode = N''
                 THEN MAX(HeaderFreeAmt)
                 ELSE SUM(CASE WHEN DocType = N'PURCHASE' THEN FreeQty * UnitCost ELSE 0 END)
            END AS DECIMAL(18,3)
        ) AS HeaderFreeAmt,

        CAST(MAX(HeaderDiscPer) AS DECIMAL(18,3)) AS HeaderDiscPer,

        CAST(
            CASE WHEN @GroupCode = N''
                 THEN MAX(HeaderDiscAmt)
                 ELSE SUM(LineDiscAmt)
            END AS DECIMAL(18,3)
        ) AS HeaderDiscAmt,

        CAST(
            CASE WHEN @GroupCode = N''
                 THEN MAX(HeaderNetAmount)
                 ELSE SUM(LineNetAmount)
            END AS DECIMAL(18,3)
        ) AS HeaderNetAmount,

        CAST(
            CASE WHEN @GroupCode = N''
                 THEN MAX(HeaderNetSales)
                 ELSE SUM(TotalSale)
            END AS DECIMAL(18,3)
        ) AS HeaderNetSales

    FROM BaseData
    GROUP BY
        SourceID,
        DocType,
        TranNo,
        TranDate,
        InvoiceNo,
        InvoiceDate,
        StoreCode,
        StoreName,
        FromStoreCode,
        FromStoreName,
        ToStoreCode,
        ToStoreName,
        Movement,
        Description,
        InvoiceType,
        Remarks,
        Status,
        CreatedBy
)
SELECT
    SourceID,
    DocType,
    TranNo,
    TranDate,
    InvoiceNo,
    InvoiceDate,
    ISNULL(SourceTransNo, N'') AS SourceTransNo,
    StoreCode,
    StoreName,
    FromStoreCode,
    FromStoreName,
    ToStoreCode,
    ToStoreName,
    Movement,
    SupplierCode,
    SupplierName,
    Description,
    InvoiceType,
    Remarks,
    Status,
    CreatedBy,
    ItemCount,
    Qty,
    ReturnQty,
    FreeQty,
    QtyIn,
    QtyOut,
    HeaderInvoiceCost,
    HeaderFreePer,
    HeaderFreeAmt,
    HeaderDiscPer,
    HeaderDiscAmt,
    HeaderNetAmount,
    HeaderNetSales
FROM SummaryData
ORDER BY
    TranDate,
    TRY_CONVERT(INT, TranNo),
    TranNo;
";
    }

    private string GetInventoryDetailsSelectSql()
    {
        return @"
SELECT
    SourceID,
    DocType,
    TranNo,
    TranDate,
    InvoiceNo,
    InvoiceDate,
    SourceTransNo,
    StoreCode,
    StoreName,
    FromStoreCode,
    FromStoreName,
    ToStoreCode,
    ToStoreName,
    Movement,
    SupplierCode,
    SupplierName,
    Description,
    InvoiceType,
    Remarks,
    Status,
    CreatedBy,
    SNo,
    GroupCode,
    GroupName,
    ProductNo,
    Barcode,
    ItemName,
    Packing,
    UomId,
    UomName,
    Qty,
    ReturnQty,
    FreeQty,
    UnitCost,
    UnitPrice,
    TotalCost,
    TotalSale,
    LineDiscAmt,
    LineNetAmount,
    LineRemarks,

    CAST(MAX(HeaderFreePer) OVER (PARTITION BY DocType, SourceID) AS DECIMAL(18,3)) AS HeaderFreePer,

    CAST(
        CASE WHEN @GroupCode = N''
             THEN MAX(HeaderFreeAmt) OVER (PARTITION BY DocType, SourceID)
             ELSE SUM(CASE WHEN DocType = N'PURCHASE' THEN FreeQty * UnitCost ELSE 0 END)
                  OVER (PARTITION BY DocType, SourceID)
        END AS DECIMAL(18,3)
    ) AS HeaderFreeAmt,

    CAST(MAX(HeaderDiscPer) OVER (PARTITION BY DocType, SourceID) AS DECIMAL(18,3)) AS HeaderDiscPer,

    CAST(
        CASE WHEN @GroupCode = N''
             THEN MAX(HeaderDiscAmt) OVER (PARTITION BY DocType, SourceID)
             ELSE SUM(LineDiscAmt) OVER (PARTITION BY DocType, SourceID)
        END AS DECIMAL(18,3)
    ) AS HeaderDiscAmt,

    CAST(
        CASE WHEN @GroupCode = N''
             THEN MAX(HeaderInvoiceCost) OVER (PARTITION BY DocType, SourceID)
             ELSE SUM(TotalCost) OVER (PARTITION BY DocType, SourceID)
        END AS DECIMAL(18,3)
    ) AS HeaderInvoiceCost,

    CAST(
        CASE WHEN @GroupCode = N''
             THEN MAX(HeaderNetAmount) OVER (PARTITION BY DocType, SourceID)
             ELSE SUM(LineNetAmount) OVER (PARTITION BY DocType, SourceID)
        END AS DECIMAL(18,3)
    ) AS HeaderNetAmount,

    CAST(
        CASE WHEN @GroupCode = N''
             THEN MAX(HeaderNetSales) OVER (PARTITION BY DocType, SourceID)
             ELSE SUM(TotalSale) OVER (PARTITION BY DocType, SourceID)
        END AS DECIMAL(18,3)
    ) AS HeaderNetSales,

    CAST(SUM(QtyIn) OVER (PARTITION BY DocType, SourceID) AS DECIMAL(18,3)) AS QtyIn,
    CAST(SUM(QtyOut) OVER (PARTITION BY DocType, SourceID) AS DECIMAL(18,3)) AS QtyOut,
    COUNT(1) OVER (PARTITION BY DocType, SourceID) AS ItemCount

FROM BaseData
ORDER BY
    TranDate,
    TRY_CONVERT(INT, TranNo),
    TranNo,
    SNo,
    ProductNo;
";
    }


    private void LoadInventoryReportCompany(string storeCode)
    {
        ViewBag.CompanyName = string.Empty;
        ViewBag.CompanyNameArb = string.Empty;
        ViewBag.Address = string.Empty;
        ViewBag.AddressArb = string.Empty;
        ViewBag.Phone = string.Empty;
        ViewBag.Whatsapp = string.Empty;
        ViewBag.Email = string.Empty;

        using (SqlConnection con = new SqlConnection(strcon))
        using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 1
    CAST(ISNULL(CompanyName, '') AS NVARCHAR(250)) AS CompanyName,
    CAST(ISNULL(CompanyNameArb, '') AS NVARCHAR(250)) AS CompanyNameArb,
    CAST(ISNULL(Address1, '') AS NVARCHAR(500)) AS Address1,
    CAST(ISNULL(AddressArb1, '') AS NVARCHAR(500)) AS AddressArb1,
    CAST(ISNULL(Phone, '') AS NVARCHAR(100)) AS Phone,
    CAST(ISNULL(Whatsapp_no, '') AS NVARCHAR(100)) AS WhatsappNo,
    CAST(ISNULL(Email, '') AS NVARCHAR(150)) AS Email
FROM dbo.POS_AppCompany
WHERE LTRIM(RTRIM(ISNULL(Store_Code, ''))) = @StoreCode
ORDER BY PosNo;", con))
        {
            cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode;
            con.Open();

            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (!reader.Read())
                    return;

                ViewBag.CompanyName = Convert.ToString(reader["CompanyName"]).Trim();
                ViewBag.CompanyNameArb = Convert.ToString(reader["CompanyNameArb"]).Trim();
                ViewBag.Address = Convert.ToString(reader["Address1"]).Trim();
                ViewBag.AddressArb = Convert.ToString(reader["AddressArb1"]).Trim();
                ViewBag.Phone = Convert.ToString(reader["Phone"]).Trim();
                ViewBag.Whatsapp = Convert.ToString(reader["WhatsappNo"]).Trim();
                ViewBag.Email = Convert.ToString(reader["Email"]).Trim();
            }
        }
    }


    #endregion




    // ======================== INVENTORY REPORT START   cshtml ========================

    //    #region Inventory Report

    //    private bool IsInventoryReportAdmin()
    //    {
    //        string userType = Convert.ToString(Session["usertype"] ?? string.Empty).Trim();

    //        return User.IsInRole("Admin")
    //            || User.IsInRole("SuperAdmin")
    //            || userType.Equals("Admin", StringComparison.OrdinalIgnoreCase)
    //            || userType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
    //    }

    //    private bool IsInventoryReportArabic()
    //    {
    //        string lang = Convert.ToString(Session["lang"] ?? "en").Trim().ToLowerInvariant();
    //        return lang == "arb" || lang == "ar" || lang.StartsWith("ar-");
    //    }

    //    private string InventoryReportText(string english, string arabic)
    //    {
    //        return IsInventoryReportArabic() ? arabic : english;
    //    }

    //    private ActionResult InventoryReportError(string message)
    //    {
    //        string safeMessage = Server.HtmlEncode(message ?? string.Empty);

    //        return Content(
    //            "<!DOCTYPE html><html><head><meta charset='utf-8'/>" +
    //            "<title>Inventory Report</title></head>" +
    //            "<body style='font-family:Arial,Tahoma,sans-serif;text-align:center;padding-top:50px;'>" +
    //            "<h3 style='color:#b00020;'>" + safeMessage + "</h3>" +
    //            "</body></html>",
    //            "text/html"
    //        );
    //    }

    //    private bool TryParseInventoryReportDate(string value, out DateTime date)
    //    {
    //        return DateTime.TryParseExact(
    //            Convert.ToString(value ?? string.Empty).Trim(),
    //            new[] { "yyyy-MM-dd", "dd/MM/yyyy" },
    //            CultureInfo.InvariantCulture,
    //            DateTimeStyles.None,
    //            out date
    //        );
    //    }

    //    private bool TryResolveInventoryReportStore(string requestedStoreCode, out string storeCode, out string storeName,
    //     out string errorMessage)
    //    {
    //        storeCode = string.Empty;
    //        storeName = string.Empty;
    //        errorMessage = string.Empty;

    //        if (Session["UserName"] == null)
    //        {
    //            errorMessage = InventoryReportText(
    //                "Session expired. Please login again.",
    //                "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
    //            );
    //            return false;
    //        }

    //        bool isAdmin = IsInventoryReportAdmin();

    //        storeCode = isAdmin
    //            ? Convert.ToString(requestedStoreCode ?? string.Empty).Trim()
    //            : Convert.ToString(
    //                Session["StoreCode"]
    //                ?? Session["Storeno"]
    //                ?? string.Empty
    //              ).Trim();

    //        if (string.IsNullOrWhiteSpace(storeCode))
    //        {
    //            errorMessage = isAdmin
    //                ? InventoryReportText(
    //                    "Please select Store Code.",
    //                    "يرجى اختيار كود المخزن."
    //                  )
    //                : InventoryReportText(
    //                    "Login Store Code is missing. Please login again.",
    //                    "كود مخزن تسجيل الدخول غير موجود. يرجى تسجيل الدخول مرة أخرى."
    //                  );
    //            return false;
    //        }

    //        using (SqlConnection con = new SqlConnection(strcon))
    //        using (SqlCommand cmd = new SqlCommand(@"
    //        SELECT TOP 1  CAST(Store_Code AS NVARCHAR(20)) AS StoreCode,
    //        CAST(ISNULL(Store_Name, '') AS NVARCHAR(150)) AS StoreName
    //       FROM dbo.POS_Stores_definition
    //        WHERE LTRIM(RTRIM(CAST(Store_Code AS NVARCHAR(20)))) = @StoreCode;", con))
    //        {
    //            cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode;
    //            con.Open();

    //            using (SqlDataReader reader = cmd.ExecuteReader())
    //            {
    //                if (!reader.Read())
    //                {
    //                    errorMessage = InventoryReportText(
    //                        "Invalid Store Code.",
    //                        "كود المخزن غير صحيح."
    //                    );
    //                    return false;
    //                }

    //                storeCode = Convert.ToString(reader["StoreCode"]).Trim();
    //                storeName = Convert.ToString(reader["StoreName"]).Trim();
    //            }
    //        }

    //        if (string.IsNullOrWhiteSpace(storeName))
    //        {
    //            errorMessage = InventoryReportText(
    //                "Store Name not found for selected Store Code.",
    //                "لم يتم العثور على اسم المخزن لكود المخزن المحدد."
    //            );
    //            return false;
    //        }

    //        if (!isAdmin)
    //        {
    //            Session["StoreCode"] = storeCode;
    //            Session["StoreName"] = storeName;
    //        }

    //        return true;
    //    }

    //    private bool TryResolveInventoryReportGroup(string requestedGroupCode, out string groupCode, out string groupName,
    //        out string errorMessage)
    //    {
    //        groupCode = Convert.ToString(requestedGroupCode ?? string.Empty).Trim();
    //        groupName = string.Empty;
    //        errorMessage = string.Empty;

    //        // Group optional hai. Blank ka matlab all categories.
    //        if (string.IsNullOrWhiteSpace(groupCode))
    //            return true;

    //        using (SqlConnection con = new SqlConnection(strcon))
    //        using (SqlCommand cmd = new SqlCommand(@"
    //     SELECT TOP 1
    //    CAST(GROUP_CODE AS NVARCHAR(20)) AS GroupCode,
    //    CAST( CASE WHEN @IsArabic = 1
    //             THEN COALESCE(NULLIF(LTRIM(RTRIM(GROUP_NAME_Arb)), ''),
    //                           NULLIF(LTRIM(RTRIM(GROUP_NAME_ENG)), ''), '')
    //             ELSE COALESCE(NULLIF(LTRIM(RTRIM(GROUP_NAME_ENG)), ''),
    //                           NULLIF(LTRIM(RTRIM(GROUP_NAME_Arb)), ''), '')
    //            END AS NVARCHAR(200) ) AS GroupName
    //             FROM dbo.POS_GROUP
    //             WHERE LTRIM(RTRIM(CAST(GROUP_CODE AS NVARCHAR(20)))) = @GroupCode
    //             ORDER BY id;", con))
    //           {
    //            cmd.Parameters.Add("@GroupCode", SqlDbType.NVarChar, 20).Value = groupCode;
    //            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
    //            con.Open();

    //            using (SqlDataReader reader = cmd.ExecuteReader())
    //            {
    //                if (!reader.Read())
    //                {
    //                    errorMessage = InventoryReportText(
    //                        "Invalid Group Code.",
    //                        "كود المجموعة غير صحيح."
    //                    );
    //                    return false;
    //                }

    //                groupCode = Convert.ToString(reader["GroupCode"]).Trim();
    //                groupName = Convert.ToString(reader["GroupName"]).Trim();
    //            }
    //        }

    //        return true;
    //    }


    //    private bool TryResolveInventoryReportSupplier(string requestedSupplierCode, out string supplierCode, out string supplierName,
    //                   out string errorMessage)
    //    {
    //        supplierCode = Convert.ToString(requestedSupplierCode ?? string.Empty).Trim();
    //        supplierName = string.Empty;
    //        errorMessage = string.Empty;

    //        // Supplier optional hai. Blank ka matlab all suppliers.
    //        if (string.IsNullOrWhiteSpace(supplierCode))
    //            return true;

    //        using (SqlConnection con = new SqlConnection(strcon))
    //        using (SqlCommand cmd = new SqlCommand(@"
    //     SELECT TOP 1
    //    CAST(SUPP_CODE AS NVARCHAR(50)) AS SupplierCode,
    //    CAST( CASE WHEN @IsArabic = 1
    //             THEN COALESCE(NULLIF(LTRIM(RTRIM(SUPP_NAME)), ''),
    //                           NULLIF(LTRIM(RTRIM(SUPP_NAME_ENG)), ''), '')
    //             ELSE COALESCE(NULLIF(LTRIM(RTRIM(SUPP_NAME_ENG)), ''),
    //                           NULLIF(LTRIM(RTRIM(SUPP_NAME)), ''), '')
    //        END AS NVARCHAR(250) ) AS SupplierName  FROM dbo.POS_Suppliers
    //        WHERE LTRIM(RTRIM(CAST(SUPP_CODE AS NVARCHAR(50)))) = @SupplierCode;", con))
    //        {
    //            cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar, 50).Value = supplierCode;
    //            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
    //            con.Open();

    //            using (SqlDataReader reader = cmd.ExecuteReader())
    //            {
    //                if (!reader.Read())
    //                {
    //                    errorMessage = InventoryReportText(
    //                        "Invalid Supplier Code.",
    //                        "كود المورد غير صحيح."
    //                    );
    //                    return false;
    //                }

    //                supplierCode = Convert.ToString(reader["SupplierCode"]).Trim();
    //                supplierName = Convert.ToString(reader["SupplierName"]).Trim();
    //            }
    //        }

    //        return true;
    //    }

    //    [HttpGet]
    //    public ActionResult InventoryReport()
    //    {
    //        if (Session["UserName"] == null)
    //            return RedirectToAction("Index", "Home");

    //        bool isAdmin = IsInventoryReportAdmin();
    //        string storeCode = string.Empty;
    //        string storeName = string.Empty;
    //        string storeError = string.Empty;

    //        if (!isAdmin)
    //        {
    //            TryResolveInventoryReportStore(
    //                Convert.ToString(Session["StoreCode"] ?? Session["Storeno"] ?? string.Empty),
    //                out storeCode,
    //                out storeName,
    //                out storeError
    //            );
    //        }

    //        ViewBag.lang = GetSessionValue();
    //        ViewBag.IsAdmin = isAdmin;
    //        ViewBag.StoreCode = storeCode;
    //        ViewBag.StoreName = storeName;
    //        ViewBag.Today = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    //        ViewBag.InitialError = storeError;

    //        return View();
    //    }

    //    [HttpGet]
    //    public JsonResult ResolveInventoryReportStore(string storeCode)
    //    {
    //        string resolvedCode;
    //        string resolvedName;
    //        string error;

    //        bool success = TryResolveInventoryReportStore(
    //            storeCode,
    //            out resolvedCode,
    //            out resolvedName,
    //            out error
    //        );

    //        return Json(new
    //        {
    //            success = success,
    //            message = error,
    //            storeCode = resolvedCode,
    //            storeName = resolvedName
    //        }, JsonRequestBehavior.AllowGet);
    //    }

    //    [HttpGet]
    //    public JsonResult GetStoreByCode(string storeCode)
    //    {
    //        string resolvedCode;
    //        string resolvedName;
    //        string error;

    //        bool success = TryResolveInventoryReportStore(
    //            storeCode,
    //            out resolvedCode,
    //            out resolvedName,
    //            out error
    //        );

    //        return Json(new
    //        {
    //            success = success,
    //            message = error,
    //            storeCode = resolvedCode,
    //            storeName = resolvedName
    //        }, JsonRequestBehavior.AllowGet);
    //    }

    //    [HttpGet]
    //    public JsonResult SearchInventoryReportStores(string code, string name)
    //    {
    //        if (Session["UserName"] == null)
    //        {
    //            return Json(new
    //            {
    //                success = false,
    //                message = InventoryReportText(
    //                    "Session expired. Please login again.",
    //                    "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
    //                )
    //            }, JsonRequestBehavior.AllowGet);
    //        }

    //        bool isAdmin = IsInventoryReportAdmin();
    //        string loginStoreCode = Convert.ToString(
    //            Session["StoreCode"]
    //            ?? Session["Storeno"]
    //            ?? string.Empty
    //        ).Trim();

    //        code = Convert.ToString(code ?? string.Empty).Trim();
    //        name = Convert.ToString(name ?? string.Empty).Trim();

    //        var data = new System.Collections.Generic.List<object>();

    //        using (SqlConnection con = new SqlConnection(strcon))
    //        using (SqlCommand cmd = new SqlCommand(@"
    //      SELECT TOP 100 CAST(Store_Code AS NVARCHAR(20)) AS StoreCode,
    //       CAST(ISNULL(Store_Name, '') AS NVARCHAR(150)) AS StoreName
    //       FROM dbo.POS_Stores_definition  WHERE
    //      (@IsAdmin = 1 OR LTRIM(RTRIM(CAST(Store_Code AS NVARCHAR(20)))) = @LoginStoreCode)
    //       AND
    //       (
    //        (@Code = '' AND @Name = '')
    //        OR (@Code <> '' AND CAST(Store_Code AS NVARCHAR(20)) LIKE '%' + @Code + '%')
    //        OR (@Name <> '' AND ISNULL(Store_Name, '') LIKE '%' + @Name + '%')
    //        )
    //        ORDER BY TRY_CONVERT(INT, Store_Code), Store_Code;", con))
    //        {
    //            cmd.Parameters.Add("@IsAdmin", SqlDbType.Bit).Value = isAdmin;
    //            cmd.Parameters.Add("@LoginStoreCode", SqlDbType.NVarChar, 20).Value = loginStoreCode;
    //            cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
    //            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = name;

    //            con.Open();
    //            using (SqlDataReader reader = cmd.ExecuteReader())
    //            {
    //                while (reader.Read())
    //                {
    //                    data.Add(new
    //                    {
    //                        storeCode = Convert.ToString(reader["StoreCode"]).Trim(),
    //                        storeName = Convert.ToString(reader["StoreName"]).Trim()
    //                    });
    //                }
    //            }
    //        }

    //        return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
    //    }

    //    [HttpGet]
    //    public JsonResult ResolveInventoryReportGroup(string groupCode)
    //    {
    //        string resolvedCode;
    //        string resolvedName;
    //        string error;

    //        bool success = TryResolveInventoryReportGroup(
    //            groupCode,
    //            out resolvedCode,
    //            out resolvedName,
    //            out error
    //        );

    //        return Json(new
    //        {
    //            success = success,
    //            message = error,
    //            groupCode = resolvedCode,
    //            groupName = resolvedName
    //        }, JsonRequestBehavior.AllowGet);
    //    }

    //    [HttpGet]
    //    public JsonResult SearchInventoryReportGroups(string code, string name)
    //    {
    //        if (Session["UserName"] == null)
    //        {
    //            return Json(new
    //            {
    //                success = false,
    //                message = InventoryReportText(
    //                    "Session expired. Please login again.",
    //                    "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
    //                )
    //            }, JsonRequestBehavior.AllowGet);
    //        }

    //        code = Convert.ToString(code ?? string.Empty).Trim();
    //        name = Convert.ToString(name ?? string.Empty).Trim();

    //        var data = new System.Collections.Generic.List<object>();

    //        using (SqlConnection con = new SqlConnection(strcon))
    //        using (SqlCommand cmd = new SqlCommand(@"
    //    SELECT TOP 100
    //    CAST(GROUP_CODE AS NVARCHAR(20)) AS GroupCode,
    //    CAST(
    //        CASE WHEN @IsArabic = 1
    //             THEN COALESCE(NULLIF(LTRIM(RTRIM(GROUP_NAME_Arb)), ''),
    //                           NULLIF(LTRIM(RTRIM(GROUP_NAME_ENG)), ''), '')
    //             ELSE COALESCE(NULLIF(LTRIM(RTRIM(GROUP_NAME_ENG)), ''),
    //                           NULLIF(LTRIM(RTRIM(GROUP_NAME_Arb)), ''), '')
    //          END AS NVARCHAR(200)
    //          ) AS GroupName FROM dbo.POS_GROUP WHERE
    //    (
    //        (@Code = '' AND @Name = '')
    //        OR (@Code <> '' AND CAST(GROUP_CODE AS NVARCHAR(20)) LIKE '%' + @Code + '%')
    //        OR
    //        (
    //            @Name <> ''
    //            AND
    //            (
    //                ISNULL(GROUP_NAME_ENG, '') LIKE '%' + @Name + '%'
    //                OR ISNULL(GROUP_NAME_Arb, '') LIKE N'%' + @Name + N'%'
    //            )
    //        )
    //    )
    //          ORDER BY GROUP_CODE;", con))
    //        {
    //            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
    //            cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
    //            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = name;

    //            con.Open();
    //            using (SqlDataReader reader = cmd.ExecuteReader())
    //            {
    //                while (reader.Read())
    //                {
    //                    data.Add(new
    //                    {
    //                        groupCode = Convert.ToString(reader["GroupCode"]).Trim(),
    //                        groupName = Convert.ToString(reader["GroupName"]).Trim()
    //                    });
    //                }
    //            }
    //        }

    //        return Json(new { success = true, data = data }, JsonRequestBehavior.AllowGet);
    //    }

    //    [HttpPost]
    //    [ValidateAntiForgeryToken]
    //    public ActionResult InventoryReport(string StoreCode, string SuppCode, string GroupCode, string DocType,
    //         string ReportMode, string DateFrom, string DateTo)
    //    {
    //        if (Session["UserName"] == null)
    //        {
    //            return InventoryReportError(
    //                InventoryReportText(
    //                    "Session expired. Please login again.",
    //                    "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
    //                )
    //            );
    //        }

    //        string storeCode;
    //        string storeName;
    //        string storeError;

    //        if (!TryResolveInventoryReportStore(
    //            StoreCode,
    //            out storeCode,
    //            out storeName,
    //            out storeError))
    //        {
    //            return InventoryReportError(storeError);
    //        }

    //        string groupCode;
    //        string groupName;
    //        string groupError;

    //        if (!TryResolveInventoryReportGroup(GroupCode, out groupCode, out groupName, out groupError))
    //        {
    //            return InventoryReportError(groupError);
    //        }

    //        string supplierCode;
    //        string supplierName;
    //        string supplierError;

    //        if (!TryResolveInventoryReportSupplier(SuppCode, out supplierCode, out supplierName, out supplierError))
    //        {
    //            return InventoryReportError(supplierError);
    //        }

    //        string docType = Convert.ToString(DocType ?? "ALL")
    //            .Trim()
    //            .ToUpperInvariant()
    //            .Replace(" ", "_");

    //        if (docType != "ALL" && docType != "TRANSFER" && docType != "DAMAGE"
    //             && docType != "PURCHASE" && docType != "PURCHASE_RETURN")
    //        {
    //            return InventoryReportError(
    //                InventoryReportText(
    //                    "Invalid Document Type.",
    //                    "نوع المستند غير صحيح."
    //                )
    //            );
    //        }

    //        string reportMode = Convert.ToString(ReportMode ?? "SUMMARY")
    //            .Trim()
    //            .ToUpperInvariant();

    //        if (reportMode != "SUMMARY" && reportMode != "DETAILS")
    //        {
    //            return InventoryReportError(
    //                InventoryReportText(
    //                    "Invalid Report Type.",
    //                    "نوع التقرير غير صحيح."
    //                )
    //            );
    //        }

    //        DateTime dateFrom;
    //        DateTime dateTo;

    //        if (!TryParseInventoryReportDate(DateFrom, out dateFrom))
    //        {
    //            return InventoryReportError(
    //                InventoryReportText(
    //                    "Enter Date From in dd/MM/yyyy format.",
    //                    "أدخل تاريخ البداية بصيغة dd/MM/yyyy."
    //                )
    //            );
    //        }

    //        if (!TryParseInventoryReportDate(DateTo, out dateTo))
    //        {
    //            return InventoryReportError(
    //                InventoryReportText(
    //                    "Enter Date To in dd/MM/yyyy format.",
    //                    "أدخل تاريخ النهاية بصيغة dd/MM/yyyy."
    //                )
    //            );
    //        }

    //        if (dateFrom.Date > dateTo.Date)
    //        {
    //            return InventoryReportError(
    //                InventoryReportText(
    //                    "Date From cannot be greater than Date To.",
    //                    "لا يمكن أن يكون تاريخ البداية أكبر من تاريخ النهاية."
    //                )
    //            );
    //        }

    //        DataTable reportData = LoadInventoryReportData(storeCode, storeName, supplierCode, groupCode,
    //                                               docType, reportMode, dateFrom.Date, dateTo.Date
    //         );









    //        if (reportData.Rows.Count == 0)
    //        {
    //            return InventoryReportError(
    //                InventoryReportText(
    //                    "Record Not Found.",
    //                    "السجل غير موجود."
    //                )
    //            );
    //        }

    //        LoadInventoryReportCompany(storeCode);

    //        ViewBag.lang = GetSessionValue();
    //        ViewBag.ReportMode = reportMode;
    //        ViewBag.DocType = docType;
    //        ViewBag.StoreCode = storeCode;
    //        ViewBag.StoreName = storeName;
    //        ViewBag.SupplierCode = supplierCode;
    //        ViewBag.SupplierName = supplierName;
    //        ViewBag.GroupCode = groupCode;
    //        ViewBag.GroupName = groupName;
    //        ViewBag.DateFrom = dateFrom.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    //        ViewBag.DateTo = dateTo.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    //        return View("InventoryReportPrint", reportData);
    //    }


    //    private DataTable LoadInventoryReportData(string storeCode, string storeName, string supplierCode, string groupCode,
    //         string docType, string reportMode, DateTime dateFrom, DateTime dateTo)
    //    {
    //        const string rawSql = @";WITH RawData AS
    //(
    //    /* =========================================================
    //       TRANSFER
    //       ========================================================= */
    //    SELECT
    //        CAST(h.VoucherID AS INT) AS SourceID,
    //        CAST(N'TRANSFER' AS NVARCHAR(30)) AS DocType,
    //        CAST(h.VoucherNo AS NVARCHAR(30)) AS TranNo,
    //        CAST(h.VoucherDate AS DATE) AS TranDate,
    //        CAST(h.VoucherNo AS NVARCHAR(50)) AS InvoiceNo,
    //        CAST(h.VoucherDate AS DATE) AS InvoiceDate,
    //        CAST(N'' AS NVARCHAR(30)) AS SourceTransNo,

    //        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
    //        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
    //        CAST(ISNULL(h.FromStoreCode, N'') AS NVARCHAR(20)) AS FromStoreCode,
    //        CAST(ISNULL(h.FromStoreName, N'') AS NVARCHAR(150)) AS FromStoreName,
    //        CAST(ISNULL(h.ToStoreCode, N'') AS NVARCHAR(20)) AS ToStoreCode,
    //        CAST(ISNULL(h.ToStoreName, N'') AS NVARCHAR(150)) AS ToStoreName,
    //        CAST(
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(h.FromStoreCode, N''))) = @StoreCode
    //                    THEN N'OUT'
    //                ELSE N'IN'
    //            END
    //            AS NVARCHAR(10)
    //        ) AS Movement,

    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(d.SupplierCode)), N''),
    //                NULLIF(LTRIM(RTRIM(h.SupplierCode)), N''),
    //                N''
    //            )
    //            AS NVARCHAR(50)
    //        ) AS SupplierCode,
    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(d.SupplierName)), N''),
    //                NULLIF(LTRIM(RTRIM(h.SupplierName)), N''),
    //                NULLIF(LTRIM(RTRIM(sup.SupplierName)), N''),
    //                N''
    //            )
    //            AS NVARCHAR(250)
    //        ) AS SupplierName,

    //        CAST(N'' AS NVARCHAR(500)) AS Description,
    //        CAST(N'' AS NVARCHAR(50)) AS InvoiceType,
    //        CAST(ISNULL(h.Remarks, N'') AS NVARCHAR(500)) AS Remarks,

    //        CAST(0 AS DECIMAL(18,6)) AS StoredFreePer,
    //        CAST(0 AS DECIMAL(18,6)) AS StoredFreeAmt,
    //        CAST(0 AS DECIMAL(18,6)) AS StoredDiscPer,
    //        CAST(0 AS DECIMAL(18,6)) AS StoredDiscAmt,
    //        CAST(ISNULL(h.NetCost, 0) AS DECIMAL(18,6)) AS StoredNetAmount,
    //        CAST(ISNULL(h.NetSale, 0) AS DECIMAL(18,6)) AS StoredNetSales,

    //        CAST(ISNULL(h.Status, N'') AS NVARCHAR(20)) AS Status,
    //        CAST(ISNULL(h.CreatedBy, N'') AS NVARCHAR(100)) AS CreatedBy,

    //        CAST(ISNULL(d.SNo, 0) AS INT) AS SNo,
    //        CAST(ISNULL(item.ProductGroup, N'') AS NVARCHAR(20)) AS GroupCode,
    //        CAST(ISNULL(grp.GroupName, N'') AS NVARCHAR(250)) AS GroupName,
    //        CAST(ISNULL(d.ProductNo, N'') AS NVARCHAR(50)) AS ProductNo,
    //        CAST(ISNULL(d.Barcode, N'') AS NVARCHAR(80)) AS Barcode,
    //        CAST(
    //            CASE
    //                WHEN @IsArabic = 1 THEN
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
    //                        NULLIF(LTRIM(RTRIM(d.ItemName)), N''),
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
    //                        ISNULL(d.ProductNo, N'')
    //                    )
    //                ELSE
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
    //                        NULLIF(LTRIM(RTRIM(d.ItemName)), N''),
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
    //                        ISNULL(d.ProductNo, N'')
    //                    )
    //            END
    //            AS NVARCHAR(300)
    //        ) AS ItemName,
    //        CAST(COALESCE(NULLIF(d.Packing, 0), 1) AS DECIMAL(18,3)) AS Packing,
    //        CAST(ISNULL(d.Uomid, 0) AS INT) AS UomId,
    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(d.UomName)), N''),
    //                NULLIF(LTRIM(RTRIM(uom.UomName)), N''),
    //                N''
    //            )
    //            AS NVARCHAR(100)
    //        ) AS UomName,

    //        CAST(ISNULL(d.Qty, 0) AS DECIMAL(18,3)) AS Qty,
    //        CAST(0 AS DECIMAL(18,3)) AS ReturnQty,
    //        CAST(0 AS DECIMAL(18,3)) AS FreeQty,
    //        CAST(ISNULL(d.UnitCost, 0) AS DECIMAL(18,3)) AS UnitCost,
    //        CAST(ISNULL(d.UnitPrice, 0) AS DECIMAL(18,3)) AS UnitPrice,
    //        CAST(ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0) AS DECIMAL(18,6)) AS TotalCost,
    //        CAST(ISNULL(d.Qty, 0) * ISNULL(d.UnitPrice, 0) AS DECIMAL(18,6)) AS TotalSale,
    //        CAST(0 AS DECIMAL(18,6)) AS LineFreeBase,
    //        CAST(0 AS DECIMAL(18,6)) AS LineFreeAmt,
    //        CAST(0 AS DECIMAL(18,6)) AS LineDiscAmt,
    //        CAST(ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0) AS DECIMAL(18,6)) AS LineNetAmount,
    //        CAST(ISNULL(d.LineRemarks, N'') AS NVARCHAR(500)) AS LineRemarks

    //    FROM dbo.POS_InventoryVoucherHD h
    //    INNER JOIN dbo.POS_InventoryVoucherDTL d
    //        ON d.VoucherID = h.VoucherID

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(ISNULL(i.Product_Group, N'') AS NVARCHAR(20)) AS ProductGroup,
    //            CAST(ISNULL(i.Product_NameEng, N'') AS NVARCHAR(300)) AS ProductNameEng,
    //            CAST(ISNULL(i.Product_NameArb, N'') AS NVARCHAR(300)) AS ProductNameArb
    //        FROM dbo.POS_ITEM i
    //        WHERE
    //            LTRIM(RTRIM(ISNULL(i.Product_No, N'')))
    //                = LTRIM(RTRIM(ISNULL(d.ProductNo, N'')))
    //            OR
    //            (
    //                NULLIF(LTRIM(RTRIM(ISNULL(d.Barcode, N''))), N'') IS NOT NULL
    //                AND LTRIM(RTRIM(ISNULL(i.BarCode, N'')))
    //                    = LTRIM(RTRIM(ISNULL(d.Barcode, N'')))
    //            )
    //        ORDER BY
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(i.Product_No, N'')))
    //                     = LTRIM(RTRIM(ISNULL(d.ProductNo, N'')))
    //                    THEN 0
    //                ELSE 1
    //            END,
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(i.Store_No, N''))) = @StoreCode
    //                    THEN 0
    //                ELSE 1
    //            END,
    //            i.id
    //    ) item

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(
    //                CASE
    //                    WHEN @IsArabic = 1 THEN
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
    //                            LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //                        )
    //                    ELSE
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
    //                            LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //                        )
    //                END
    //                AS NVARCHAR(250)
    //            ) AS GroupName
    //        FROM dbo.POS_GROUP g
    //        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //            = LTRIM(RTRIM(ISNULL(item.ProductGroup, N'')))
    //        ORDER BY g.id
    //    ) grp

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(
    //                CASE
    //                    WHEN @IsArabic = 1 THEN
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
    //                            NULLIF(LTRIM(RTRIM(u.UOM)), N''),
    //                            N''
    //                        )
    //                    ELSE
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(u.UOM)), N''),
    //                            NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
    //                            N''
    //                        )
    //                END
    //                AS NVARCHAR(100)
    //            ) AS UomName
    //        FROM dbo.POS_UOM u
    //        WHERE u.UOM_ID = d.Uomid
    //    ) uom

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(
    //                CASE
    //                    WHEN @IsArabic = 1 THEN
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(ps.SUPP_NAME)), N''),
    //                            NULLIF(LTRIM(RTRIM(ps.SUPP_NAME_ENG)), N''),
    //                            N''
    //                        )
    //                    ELSE
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(ps.SUPP_NAME_ENG)), N''),
    //                            NULLIF(LTRIM(RTRIM(ps.SUPP_NAME)), N''),
    //                            N''
    //                        )
    //                END
    //                AS NVARCHAR(250)
    //            ) AS SupplierName
    //        FROM dbo.POS_Suppliers ps
    //        WHERE LTRIM(RTRIM(ISNULL(ps.SUPP_CODE, N'')))
    //            = COALESCE(
    //                NULLIF(LTRIM(RTRIM(d.SupplierCode)), N''),
    //                NULLIF(LTRIM(RTRIM(h.SupplierCode)), N''),
    //                N''
    //            )
    //    ) sup

    //    WHERE UPPER(LTRIM(RTRIM(ISNULL(h.VoucherType, N'')))) = N'TRANSFER'
    //      AND UPPER(LTRIM(RTRIM(ISNULL(h.Status, N'')))) = N'POSTED'
    //      AND CAST(h.VoucherDate AS DATE) BETWEEN @DateFrom AND @DateTo
    //      AND
    //      (
    //          LTRIM(RTRIM(ISNULL(h.FromStoreCode, N''))) = @StoreCode
    //          OR LTRIM(RTRIM(ISNULL(h.ToStoreCode, N''))) = @StoreCode
    //      )
    //      AND (@DocType = N'ALL' OR @DocType = N'TRANSFER')

    //    UNION ALL

    //    /* =========================================================
    //       DAMAGE
    //       ========================================================= */
    //    SELECT
    //        CAST(h.VoucherID AS INT) AS SourceID,
    //        CAST(N'DAMAGE' AS NVARCHAR(30)) AS DocType,
    //        CAST(h.VoucherNo AS NVARCHAR(30)) AS TranNo,
    //        CAST(h.VoucherDate AS DATE) AS TranDate,
    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(h.ReferenceNo)), N''),
    //                CONVERT(NVARCHAR(50), h.VoucherNo)
    //            )
    //            AS NVARCHAR(50)
    //        ) AS InvoiceNo,
    //        CAST(COALESCE(h.ReferenceDate, CAST(h.VoucherDate AS DATE)) AS DATE) AS InvoiceDate,
    //        CAST(N'' AS NVARCHAR(30)) AS SourceTransNo,

    //        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
    //        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
    //        CAST(ISNULL(h.FromStoreCode, N'') AS NVARCHAR(20)) AS FromStoreCode,
    //        CAST(ISNULL(h.FromStoreName, N'') AS NVARCHAR(150)) AS FromStoreName,
    //        CAST(N'' AS NVARCHAR(20)) AS ToStoreCode,
    //        CAST(N'' AS NVARCHAR(150)) AS ToStoreName,
    //        CAST(N'OUT' AS NVARCHAR(10)) AS Movement,

    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(d.SupplierCode)), N''),
    //                NULLIF(LTRIM(RTRIM(h.SupplierCode)), N''),
    //                N''
    //            )
    //            AS NVARCHAR(50)
    //        ) AS SupplierCode,
    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(d.SupplierName)), N''),
    //                NULLIF(LTRIM(RTRIM(h.SupplierName)), N''),
    //                NULLIF(LTRIM(RTRIM(sup.SupplierName)), N''),
    //                N''
    //            )
    //            AS NVARCHAR(250)
    //        ) AS SupplierName,

    //        CAST(ISNULL(h.Description, N'') AS NVARCHAR(500)) AS Description,
    //        CAST(ISNULL(h.InvoiceType, N'') AS NVARCHAR(50)) AS InvoiceType,
    //        CAST(ISNULL(h.Remarks, N'') AS NVARCHAR(500)) AS Remarks,

    //        CAST(0 AS DECIMAL(18,6)) AS StoredFreePer,
    //        CAST(0 AS DECIMAL(18,6)) AS StoredFreeAmt,
    //        CAST(0 AS DECIMAL(18,6)) AS StoredDiscPer,
    //        CAST(0 AS DECIMAL(18,6)) AS StoredDiscAmt,
    //        CAST(ISNULL(h.NetCost, 0) AS DECIMAL(18,6)) AS StoredNetAmount,
    //        CAST(ISNULL(h.NetSale, 0) AS DECIMAL(18,6)) AS StoredNetSales,

    //        CAST(ISNULL(h.Status, N'') AS NVARCHAR(20)) AS Status,
    //        CAST(ISNULL(h.CreatedBy, N'') AS NVARCHAR(100)) AS CreatedBy,

    //        CAST(ISNULL(d.SNo, 0) AS INT) AS SNo,
    //        CAST(ISNULL(item.ProductGroup, N'') AS NVARCHAR(20)) AS GroupCode,
    //        CAST(ISNULL(grp.GroupName, N'') AS NVARCHAR(250)) AS GroupName,
    //        CAST(ISNULL(d.ProductNo, N'') AS NVARCHAR(50)) AS ProductNo,
    //        CAST(ISNULL(d.Barcode, N'') AS NVARCHAR(80)) AS Barcode,
    //        CAST(
    //            CASE
    //                WHEN @IsArabic = 1 THEN
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
    //                        NULLIF(LTRIM(RTRIM(d.ItemName)), N''),
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
    //                        ISNULL(d.ProductNo, N'')
    //                    )
    //                ELSE
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
    //                        NULLIF(LTRIM(RTRIM(d.ItemName)), N''),
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
    //                        ISNULL(d.ProductNo, N'')
    //                    )
    //            END
    //            AS NVARCHAR(300)
    //        ) AS ItemName,
    //        CAST(COALESCE(NULLIF(d.Packing, 0), 1) AS DECIMAL(18,3)) AS Packing,
    //        CAST(ISNULL(d.Uomid, 0) AS INT) AS UomId,
    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(d.UomName)), N''),
    //                NULLIF(LTRIM(RTRIM(uom.UomName)), N''),
    //                N''
    //            )
    //            AS NVARCHAR(100)
    //        ) AS UomName,

    //        CAST(ISNULL(d.Qty, 0) AS DECIMAL(18,3)) AS Qty,
    //        CAST(0 AS DECIMAL(18,3)) AS ReturnQty,
    //        CAST(0 AS DECIMAL(18,3)) AS FreeQty,
    //        CAST(ISNULL(d.UnitCost, 0) AS DECIMAL(18,3)) AS UnitCost,
    //        CAST(ISNULL(d.UnitPrice, 0) AS DECIMAL(18,3)) AS UnitPrice,
    //        CAST(ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0) AS DECIMAL(18,6)) AS TotalCost,
    //        CAST(ISNULL(d.Qty, 0) * ISNULL(d.UnitPrice, 0) AS DECIMAL(18,6)) AS TotalSale,
    //        CAST(0 AS DECIMAL(18,6)) AS LineFreeBase,
    //        CAST(0 AS DECIMAL(18,6)) AS LineFreeAmt,
    //        CAST(0 AS DECIMAL(18,6)) AS LineDiscAmt,
    //        CAST(ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0) AS DECIMAL(18,6)) AS LineNetAmount,
    //        CAST(ISNULL(d.LineRemarks, N'') AS NVARCHAR(500)) AS LineRemarks

    //    FROM dbo.POS_InventoryVoucherHD h
    //    INNER JOIN dbo.POS_InventoryVoucherDTL d
    //        ON d.VoucherID = h.VoucherID

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(ISNULL(i.Product_Group, N'') AS NVARCHAR(20)) AS ProductGroup,
    //            CAST(ISNULL(i.Product_NameEng, N'') AS NVARCHAR(300)) AS ProductNameEng,
    //            CAST(ISNULL(i.Product_NameArb, N'') AS NVARCHAR(300)) AS ProductNameArb
    //        FROM dbo.POS_ITEM i
    //        WHERE
    //            LTRIM(RTRIM(ISNULL(i.Product_No, N'')))
    //                = LTRIM(RTRIM(ISNULL(d.ProductNo, N'')))
    //            OR
    //            (
    //                NULLIF(LTRIM(RTRIM(ISNULL(d.Barcode, N''))), N'') IS NOT NULL
    //                AND LTRIM(RTRIM(ISNULL(i.BarCode, N'')))
    //                    = LTRIM(RTRIM(ISNULL(d.Barcode, N'')))
    //            )
    //        ORDER BY
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(i.Product_No, N'')))
    //                     = LTRIM(RTRIM(ISNULL(d.ProductNo, N'')))
    //                    THEN 0
    //                ELSE 1
    //            END,
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(i.Store_No, N''))) = @StoreCode
    //                    THEN 0
    //                ELSE 1
    //            END,
    //            i.id
    //    ) item

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(
    //                CASE
    //                    WHEN @IsArabic = 1 THEN
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
    //                            LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //                        )
    //                    ELSE
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
    //                            LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //                        )
    //                END
    //                AS NVARCHAR(250)
    //            ) AS GroupName
    //        FROM dbo.POS_GROUP g
    //        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //            = LTRIM(RTRIM(ISNULL(item.ProductGroup, N'')))
    //        ORDER BY g.id
    //    ) grp

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(
    //                CASE
    //                    WHEN @IsArabic = 1 THEN
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
    //                            NULLIF(LTRIM(RTRIM(u.UOM)), N''),
    //                            N''
    //                        )
    //                    ELSE
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(u.UOM)), N''),
    //                            NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
    //                            N''
    //                        )
    //                END
    //                AS NVARCHAR(100)
    //            ) AS UomName
    //        FROM dbo.POS_UOM u
    //        WHERE u.UOM_ID = d.Uomid
    //    ) uom

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(
    //                CASE
    //                    WHEN @IsArabic = 1 THEN
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(ps.SUPP_NAME)), N''),
    //                            NULLIF(LTRIM(RTRIM(ps.SUPP_NAME_ENG)), N''),
    //                            N''
    //                        )
    //                    ELSE
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(ps.SUPP_NAME_ENG)), N''),
    //                            NULLIF(LTRIM(RTRIM(ps.SUPP_NAME)), N''),
    //                            N''
    //                        )
    //                END
    //                AS NVARCHAR(250)
    //            ) AS SupplierName
    //        FROM dbo.POS_Suppliers ps
    //        WHERE LTRIM(RTRIM(ISNULL(ps.SUPP_CODE, N'')))
    //            = COALESCE(
    //                NULLIF(LTRIM(RTRIM(d.SupplierCode)), N''),
    //                NULLIF(LTRIM(RTRIM(h.SupplierCode)), N''),
    //                N''
    //            )
    //    ) sup

    //    WHERE UPPER(LTRIM(RTRIM(ISNULL(h.VoucherType, N'')))) = N'DAMAGE'
    //      AND UPPER(LTRIM(RTRIM(ISNULL(h.Status, N'')))) = N'POSTED'
    //      AND CAST(h.VoucherDate AS DATE) BETWEEN @DateFrom AND @DateTo
    //      AND LTRIM(RTRIM(ISNULL(h.FromStoreCode, N''))) = @StoreCode
    //      AND (@DocType = N'ALL' OR @DocType = N'DAMAGE')

    //    UNION ALL

    //    /* =========================================================
    //       PURCHASE
    //       ========================================================= */
    //    SELECT
    //        CAST(hd.ID AS INT) AS SourceID,
    //        CAST(N'PURCHASE' AS NVARCHAR(30)) AS DocType,
    //        CAST(ISNULL(hd.Ds_TransNo, 0) AS NVARCHAR(30)) AS TranNo,
    //        CAST(hd.CreatedAt AS DATE) AS TranDate,
    //        CAST(ISNULL(hd.Ds_InvoiceNo, N'') AS NVARCHAR(50)) AS InvoiceNo,
    //        CAST(
    //            COALESCE(
    //                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 23),
    //                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 105),
    //                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 103),
    //                TRY_CONVERT(DATE, CONVERT(VARCHAR(8), hd.Ds_DateNo), 112),
    //                CAST(hd.CreatedAt AS DATE)
    //            )
    //            AS DATE
    //        ) AS InvoiceDate,
    //        CAST(N'' AS NVARCHAR(30)) AS SourceTransNo,

    //        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
    //        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
    //        CAST(@StoreCode AS NVARCHAR(20)) AS FromStoreCode,
    //        CAST(@StoreName AS NVARCHAR(150)) AS FromStoreName,
    //        CAST(N'' AS NVARCHAR(20)) AS ToStoreCode,
    //        CAST(N'' AS NVARCHAR(150)) AS ToStoreName,
    //        CAST(N'IN' AS NVARCHAR(10)) AS Movement,

    //        CAST(ISNULL(hd.SUPP_CODE, N'') AS NVARCHAR(50)) AS SupplierCode,
    //        CAST(
    //            CASE
    //                WHEN @IsArabic = 1 THEN
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(ps.SUPP_NAME)), N''),
    //                        NULLIF(LTRIM(RTRIM(hd.SUPP_NAME)), N''),
    //                        NULLIF(LTRIM(RTRIM(ps.SUPP_NAME_ENG)), N''),
    //                        N''
    //                    )
    //                ELSE
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(ps.SUPP_NAME_ENG)), N''),
    //                        NULLIF(LTRIM(RTRIM(hd.SUPP_NAME)), N''),
    //                        NULLIF(LTRIM(RTRIM(ps.SUPP_NAME)), N''),
    //                        N''
    //                    )
    //            END
    //            AS NVARCHAR(250)
    //        ) AS SupplierName,

    //        CAST(N'' AS NVARCHAR(500)) AS Description,
    //        CAST(ISNULL(hd.InvType, N'') AS NVARCHAR(50)) AS InvoiceType,
    //        CAST(N'' AS NVARCHAR(500)) AS Remarks,

    //        CAST(ISNULL(hd.FreePer, 0) AS DECIMAL(18,6)) AS StoredFreePer,
    //        CAST(ISNULL(hd.FreeAmt, 0) AS DECIMAL(18,6)) AS StoredFreeAmt,
    //        CAST(ISNULL(hd.DiscPer, 0) AS DECIMAL(18,6)) AS StoredDiscPer,
    //        CAST(ISNULL(hd.DiscAmt, 0) AS DECIMAL(18,6)) AS StoredDiscAmt,
    //        CAST(ISNULL(hd.NetTotal, 0) AS DECIMAL(18,6)) AS StoredNetAmount,
    //        CAST(ISNULL(hd.NetTotalSale, 0) AS DECIMAL(18,6)) AS StoredNetSales,

    //        CAST(N'POSTED' AS NVARCHAR(20)) AS Status,
    //        CAST(ISNULL(hd.Ds_Cashier, N'') AS NVARCHAR(100)) AS CreatedBy,

    //        CAST(ISNULL(p.Sno, 0) AS INT) AS SNo,
    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(p.group_code)), N''),
    //                NULLIF(LTRIM(RTRIM(item.ProductGroup)), N''),
    //                N''
    //            )
    //            AS NVARCHAR(20)
    //        ) AS GroupCode,
    //        CAST(ISNULL(grp.GroupName, N'') AS NVARCHAR(250)) AS GroupName,
    //        CAST(ISNULL(p.Ds_ProdID, N'') AS NVARCHAR(50)) AS ProductNo,
    //        CAST(ISNULL(p.Ds_BarCode, N'') AS NVARCHAR(80)) AS Barcode,
    //        CAST(
    //            CASE
    //                WHEN @IsArabic = 1 THEN
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
    //                        NULLIF(LTRIM(RTRIM(p.Ds_PName)), N''),
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
    //                        ISNULL(p.Ds_ProdID, N'')
    //                    )
    //                ELSE
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
    //                        NULLIF(LTRIM(RTRIM(p.Ds_PName)), N''),
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
    //                        ISNULL(p.Ds_ProdID, N'')
    //                    )
    //            END
    //            AS NVARCHAR(300)
    //        ) AS ItemName,
    //        CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Packing), 0), 1) AS DECIMAL(18,3)) AS Packing,
    //        CAST(ISNULL(p.UOM_ID, 0) AS INT) AS UomId,
    //        CAST(
    //            CASE
    //                WHEN @IsArabic = 1 THEN
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
    //                        NULLIF(LTRIM(RTRIM(u.UOM)), N''),
    //                        N''
    //                    )
    //                ELSE
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(u.UOM)), N''),
    //                        NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
    //                        N''
    //                    )
    //            END
    //            AS NVARCHAR(100)
    //        ) AS UomName,

    //        CAST(ISNULL(p.Ds_Qty, 0) AS DECIMAL(18,3)) AS Qty,
    //        CAST(0 AS DECIMAL(18,3)) AS ReturnQty,
    //        CAST(ISNULL(p.freeqty, 0) AS DECIMAL(18,3)) AS FreeQty,
    //        CAST(ISNULL(p.Product_CostPrice, 0) AS DECIMAL(18,3)) AS UnitCost,
    //        CAST(ISNULL(p.Ds_Rate, 0) AS DECIMAL(18,3)) AS UnitPrice,
    //        CAST(calc.TotalCost AS DECIMAL(18,6)) AS TotalCost,
    //        CAST(calc.TotalSale AS DECIMAL(18,6)) AS TotalSale,
    //        CAST(calc.FreeBase AS DECIMAL(18,6)) AS LineFreeBase,
    //        CAST(calc.FreeAmount AS DECIMAL(18,6)) AS LineFreeAmt,
    //        CAST(disc.LineDiscAmt AS DECIMAL(18,6)) AS LineDiscAmt,
    //        CAST(calc.TotalCost - disc.LineDiscAmt AS DECIMAL(18,6)) AS LineNetAmount,
    //        CAST(N'' AS NVARCHAR(500)) AS LineRemarks

    //    FROM dbo.POS_PurchaseHD hd
    //    INNER JOIN dbo.POS_Purchase p
    //        ON p.Ds_TransNo = hd.Ds_TransNo
    //       AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, N''))))
    //            = UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, N''))))
    //       AND LTRIM(RTRIM(ISNULL(p.Store_Code, N'')))
    //            = LTRIM(RTRIM(ISNULL(hd.Store_Code, N'')))
    //    LEFT JOIN dbo.POS_Suppliers ps
    //        ON LTRIM(RTRIM(ISNULL(ps.SUPP_CODE, N'')))
    //            = LTRIM(RTRIM(ISNULL(hd.SUPP_CODE, N'')))
    //    LEFT JOIN dbo.POS_UOM u
    //        ON u.UOM_ID = p.UOM_ID

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(ISNULL(i.Product_Group, N'') AS NVARCHAR(20)) AS ProductGroup,
    //            CAST(ISNULL(i.Product_NameEng, N'') AS NVARCHAR(300)) AS ProductNameEng,
    //            CAST(ISNULL(i.Product_NameArb, N'') AS NVARCHAR(300)) AS ProductNameArb
    //        FROM dbo.POS_ITEM i
    //        WHERE
    //            LTRIM(RTRIM(ISNULL(i.Product_No, N'')))
    //                = LTRIM(RTRIM(ISNULL(p.Ds_ProdID, N'')))
    //            OR
    //            (
    //                NULLIF(LTRIM(RTRIM(ISNULL(p.Ds_BarCode, N''))), N'') IS NOT NULL
    //                AND LTRIM(RTRIM(ISNULL(i.BarCode, N'')))
    //                    = LTRIM(RTRIM(ISNULL(p.Ds_BarCode, N'')))
    //            )
    //        ORDER BY
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(i.Product_No, N'')))
    //                     = LTRIM(RTRIM(ISNULL(p.Ds_ProdID, N'')))
    //                    THEN 0
    //                ELSE 1
    //            END,
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(i.Store_No, N''))) = @StoreCode
    //                    THEN 0
    //                ELSE 1
    //            END,
    //            i.id
    //    ) item

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(
    //                CASE
    //                    WHEN @IsArabic = 1 THEN
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
    //                            LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //                        )
    //                    ELSE
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
    //                            LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //                        )
    //                END
    //                AS NVARCHAR(250)
    //            ) AS GroupName
    //        FROM dbo.POS_GROUP g
    //        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //            = LTRIM(RTRIM(COALESCE(
    //                NULLIF(LTRIM(RTRIM(p.group_code)), N''),
    //                NULLIF(LTRIM(RTRIM(item.ProductGroup)), N''),
    //                N''
    //              )))
    //        ORDER BY g.id
    //    ) grp

    //    OUTER APPLY
    //    (
    //        SELECT
    //            CAST(SUM(ISNULL(px.Ds_Total, 0)) AS DECIMAL(18,6)) AS InvoiceCost
    //        FROM dbo.POS_Purchase px
    //        WHERE px.Ds_TransNo = hd.Ds_TransNo
    //          AND UPPER(LTRIM(RTRIM(ISNULL(px.Doc_Type, N'')))) = N'PURCHASE'
    //          AND LTRIM(RTRIM(ISNULL(px.Store_Code, N''))) = @StoreCode
    //    ) inv

    //    OUTER APPLY
    //    (
    //        SELECT
    //            CAST(
    //                COALESCE(
    //                    NULLIF(TRY_CONVERT(DECIMAL(18,6), p.Ds_Total), 0),
    //                    ISNULL(p.Ds_Qty, 0) * ISNULL(p.Product_CostPrice, 0),
    //                    0
    //                )
    //                AS DECIMAL(18,6)
    //            ) AS TotalCost,
    //            CAST(
    //                COALESCE(
    //                    NULLIF(TRY_CONVERT(DECIMAL(18,6), p.TotalSale), 0),
    //                    ISNULL(p.Ds_Qty, 0) * ISNULL(p.Ds_Rate, 0),
    //                    0
    //                )
    //                AS DECIMAL(18,6)
    //            ) AS TotalSale,
    //            CAST(
    //                COALESCE(
    //                    NULLIF(TRY_CONVERT(DECIMAL(18,6), p.costforCal), 0),
    //                    TRY_CONVERT(DECIMAL(18,6), p.Product_CostPrice),
    //                    0
    //                )
    //                * (ISNULL(p.Ds_Qty, 0) + ISNULL(p.freeqty, 0))
    //                AS DECIMAL(18,6)
    //            ) AS FreeBase,
    //            CAST(
    //                CASE
    //                    WHEN COALESCE(
    //                            NULLIF(TRY_CONVERT(DECIMAL(18,6), p.costforCal), 0),
    //                            TRY_CONVERT(DECIMAL(18,6), p.Product_CostPrice),
    //                            0
    //                         ) > ISNULL(p.Product_CostPrice, 0)
    //                    THEN
    //                        (
    //                            COALESCE(
    //                                NULLIF(TRY_CONVERT(DECIMAL(18,6), p.costforCal), 0),
    //                                TRY_CONVERT(DECIMAL(18,6), p.Product_CostPrice),
    //                                0
    //                            ) - ISNULL(p.Product_CostPrice, 0)
    //                        )
    //                        * (ISNULL(p.Ds_Qty, 0) + ISNULL(p.freeqty, 0))
    //                    ELSE 0
    //                END
    //                AS DECIMAL(18,6)
    //            ) AS FreeAmount
    //    ) calc

    //    OUTER APPLY
    //    (
    //        SELECT
    //            CAST(
    //                CASE
    //                    WHEN ISNULL(inv.InvoiceCost, 0) > 0
    //                    THEN ISNULL(hd.DiscAmt, 0) * calc.TotalCost / inv.InvoiceCost
    //                    ELSE 0
    //                END
    //                AS DECIMAL(18,6)
    //            ) AS LineDiscAmt
    //    ) disc

    //    WHERE UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, N'')))) = N'PURCHASE'
    //      AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, N'')))) = N'PURCHASE'
    //      AND LTRIM(RTRIM(ISNULL(hd.Store_Code, N''))) = @StoreCode
    //      AND LTRIM(RTRIM(ISNULL(p.Store_Code, N''))) = @StoreCode
    //      AND CAST(hd.CreatedAt AS DATE) BETWEEN @DateFrom AND @DateTo
    //      AND (@DocType = N'ALL' OR @DocType = N'PURCHASE')

    //    UNION ALL

    //    /* =========================================================
    //       PURCHASE RETURN
    //       Current Purchase Return page does not contain Description,
    //       Invoice Type or Free fields, so those are intentionally blank/zero.
    //       ========================================================= */
    //    SELECT
    //        CAST(hd.ID AS INT) AS SourceID,
    //        CAST(N'PURCHASE_RETURN' AS NVARCHAR(30)) AS DocType,
    //        CAST(ISNULL(hd.Ds_TransNo, 0) AS NVARCHAR(30)) AS TranNo,
    //        CAST(hd.CreatedAt AS DATE) AS TranDate,
    //        CAST(ISNULL(hd.Ds_InvoiceNo, N'') AS NVARCHAR(50)) AS InvoiceNo,
    //        CAST(
    //            COALESCE(
    //                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 23),
    //                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 105),
    //                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), N''), 103),
    //                TRY_CONVERT(DATE, CONVERT(VARCHAR(8), hd.Ds_DateNo), 112),
    //                CAST(hd.CreatedAt AS DATE)
    //            )
    //            AS DATE
    //        ) AS InvoiceDate,
    //        CAST(ISNULL(p.Ds_PreInvoiceNo, 0) AS NVARCHAR(30)) AS SourceTransNo,

    //        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
    //        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
    //        CAST(@StoreCode AS NVARCHAR(20)) AS FromStoreCode,
    //        CAST(@StoreName AS NVARCHAR(150)) AS FromStoreName,
    //        CAST(N'' AS NVARCHAR(20)) AS ToStoreCode,
    //        CAST(N'' AS NVARCHAR(150)) AS ToStoreName,
    //        CAST(N'OUT' AS NVARCHAR(10)) AS Movement,

    //        CAST(ISNULL(hd.SUPP_CODE, N'') AS NVARCHAR(50)) AS SupplierCode,
    //        CAST(
    //            CASE
    //                WHEN @IsArabic = 1 THEN
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(ps.SUPP_NAME)), N''),
    //                        NULLIF(LTRIM(RTRIM(hd.SUPP_NAME)), N''),
    //                        NULLIF(LTRIM(RTRIM(ps.SUPP_NAME_ENG)), N''),
    //                        N''
    //                    )
    //                ELSE
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(ps.SUPP_NAME_ENG)), N''),
    //                        NULLIF(LTRIM(RTRIM(hd.SUPP_NAME)), N''),
    //                        NULLIF(LTRIM(RTRIM(ps.SUPP_NAME)), N''),
    //                        N''
    //                    )
    //            END
    //            AS NVARCHAR(250)
    //        ) AS SupplierName,

    //        CAST(N'' AS NVARCHAR(500)) AS Description,
    //        CAST(N'' AS NVARCHAR(50)) AS InvoiceType,
    //        CAST(N'' AS NVARCHAR(500)) AS Remarks,

    //        CAST(0 AS DECIMAL(18,6)) AS StoredFreePer,
    //        CAST(0 AS DECIMAL(18,6)) AS StoredFreeAmt,
    //        CAST(ISNULL(hd.DiscPer, 0) AS DECIMAL(18,6)) AS StoredDiscPer,
    //        CAST(ISNULL(hd.DiscAmt, 0) AS DECIMAL(18,6)) AS StoredDiscAmt,
    //        CAST(ISNULL(hd.NetTotal, 0) AS DECIMAL(18,6)) AS StoredNetAmount,
    //        CAST(ISNULL(hd.NetTotalSale, 0) AS DECIMAL(18,6)) AS StoredNetSales,

    //        CAST(N'POSTED' AS NVARCHAR(20)) AS Status,
    //        CAST(ISNULL(hd.Ds_Cashier, N'') AS NVARCHAR(100)) AS CreatedBy,

    //        CAST(ISNULL(p.Sno, 0) AS INT) AS SNo,
    //        CAST(
    //            COALESCE(
    //                NULLIF(LTRIM(RTRIM(p.group_code)), N''),
    //                NULLIF(LTRIM(RTRIM(item.ProductGroup)), N''),
    //                N''
    //            )
    //            AS NVARCHAR(20)
    //        ) AS GroupCode,
    //        CAST(ISNULL(grp.GroupName, N'') AS NVARCHAR(250)) AS GroupName,
    //        CAST(ISNULL(p.Ds_ProdID, N'') AS NVARCHAR(50)) AS ProductNo,
    //        CAST(ISNULL(p.Ds_BarCode, N'') AS NVARCHAR(80)) AS Barcode,
    //        CAST(
    //            CASE
    //                WHEN @IsArabic = 1 THEN
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
    //                        NULLIF(LTRIM(RTRIM(p.Ds_PName)), N''),
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
    //                        ISNULL(p.Ds_ProdID, N'')
    //                    )
    //                ELSE
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameEng)), N''),
    //                        NULLIF(LTRIM(RTRIM(p.Ds_PName)), N''),
    //                        NULLIF(LTRIM(RTRIM(item.ProductNameArb)), N''),
    //                        ISNULL(p.Ds_ProdID, N'')
    //                    )
    //            END
    //            AS NVARCHAR(300)
    //        ) AS ItemName,
    //        CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Packing), 0), 1) AS DECIMAL(18,3)) AS Packing,
    //        CAST(ISNULL(p.UOM_ID, 0) AS INT) AS UomId,
    //        CAST(
    //            CASE
    //                WHEN @IsArabic = 1 THEN
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
    //                        NULLIF(LTRIM(RTRIM(u.UOM)), N''),
    //                        N''
    //                    )
    //                ELSE
    //                    COALESCE(
    //                        NULLIF(LTRIM(RTRIM(u.UOM)), N''),
    //                        NULLIF(LTRIM(RTRIM(u.UOM_AR)), N''),
    //                        N''
    //                    )
    //            END
    //            AS NVARCHAR(100)
    //        ) AS UomName,

    //        CAST(ISNULL(p.Ds_Qty, 0) AS DECIMAL(18,3)) AS Qty,
    //        CAST(ISNULL(p.Ds_RetQty, 0) AS DECIMAL(18,3)) AS ReturnQty,
    //        CAST(0 AS DECIMAL(18,3)) AS FreeQty,
    //        CAST(ISNULL(p.Product_CostPrice, 0) AS DECIMAL(18,3)) AS UnitCost,
    //        CAST(ISNULL(p.Ds_Rate, 0) AS DECIMAL(18,3)) AS UnitPrice,
    //        CAST(calc.TotalCost AS DECIMAL(18,6)) AS TotalCost,
    //        CAST(calc.TotalSale AS DECIMAL(18,6)) AS TotalSale,
    //        CAST(0 AS DECIMAL(18,6)) AS LineFreeBase,
    //        CAST(0 AS DECIMAL(18,6)) AS LineFreeAmt,
    //        CAST(disc.LineDiscAmt AS DECIMAL(18,6)) AS LineDiscAmt,
    //        CAST(calc.TotalCost - disc.LineDiscAmt AS DECIMAL(18,6)) AS LineNetAmount,
    //        CAST(N'' AS NVARCHAR(500)) AS LineRemarks

    //    FROM dbo.POS_PurchaseHD hd
    //    INNER JOIN dbo.POS_Purchase p
    //        ON p.Ds_TransNo = hd.Ds_TransNo
    //       AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, N''))))
    //            = UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, N''))))
    //       AND LTRIM(RTRIM(ISNULL(p.Store_Code, N'')))
    //            = LTRIM(RTRIM(ISNULL(hd.Store_Code, N'')))
    //    LEFT JOIN dbo.POS_Suppliers ps
    //        ON LTRIM(RTRIM(ISNULL(ps.SUPP_CODE, N'')))
    //            = LTRIM(RTRIM(ISNULL(hd.SUPP_CODE, N'')))
    //    LEFT JOIN dbo.POS_UOM u
    //        ON u.UOM_ID = p.UOM_ID

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(ISNULL(i.Product_Group, N'') AS NVARCHAR(20)) AS ProductGroup,
    //            CAST(ISNULL(i.Product_NameEng, N'') AS NVARCHAR(300)) AS ProductNameEng,
    //            CAST(ISNULL(i.Product_NameArb, N'') AS NVARCHAR(300)) AS ProductNameArb
    //        FROM dbo.POS_ITEM i
    //        WHERE
    //            LTRIM(RTRIM(ISNULL(i.Product_No, N'')))
    //                = LTRIM(RTRIM(ISNULL(p.Ds_ProdID, N'')))
    //            OR
    //            (
    //                NULLIF(LTRIM(RTRIM(ISNULL(p.Ds_BarCode, N''))), N'') IS NOT NULL
    //                AND LTRIM(RTRIM(ISNULL(i.BarCode, N'')))
    //                    = LTRIM(RTRIM(ISNULL(p.Ds_BarCode, N'')))
    //            )
    //        ORDER BY
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(i.Product_No, N'')))
    //                     = LTRIM(RTRIM(ISNULL(p.Ds_ProdID, N'')))
    //                    THEN 0
    //                ELSE 1
    //            END,
    //            CASE
    //                WHEN LTRIM(RTRIM(ISNULL(i.Store_No, N''))) = @StoreCode
    //                    THEN 0
    //                ELSE 1
    //            END,
    //            i.id
    //    ) item

    //    OUTER APPLY
    //    (
    //        SELECT TOP (1)
    //            CAST(
    //                CASE
    //                    WHEN @IsArabic = 1 THEN
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
    //                            LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //                        )
    //                    ELSE
    //                        COALESCE(
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), N''),
    //                            NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), N''),
    //                            LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //                        )
    //                END
    //                AS NVARCHAR(250)
    //            ) AS GroupName
    //        FROM dbo.POS_GROUP g
    //        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20))))
    //            = LTRIM(RTRIM(COALESCE(
    //                NULLIF(LTRIM(RTRIM(p.group_code)), N''),
    //                NULLIF(LTRIM(RTRIM(item.ProductGroup)), N''),
    //                N''
    //              )))
    //        ORDER BY g.id
    //    ) grp

    //    OUTER APPLY
    //    (
    //        SELECT
    //            CAST(SUM(ISNULL(px.Ds_Total, 0)) AS DECIMAL(18,6)) AS InvoiceCost
    //        FROM dbo.POS_Purchase px
    //        WHERE px.Ds_TransNo = hd.Ds_TransNo
    //          AND UPPER(LTRIM(RTRIM(ISNULL(px.Doc_Type, N'')))) = N'PURCHASE RETURN'
    //          AND LTRIM(RTRIM(ISNULL(px.Store_Code, N''))) = @StoreCode
    //    ) inv

    //    OUTER APPLY
    //    (
    //        SELECT
    //            CAST(
    //                COALESCE(
    //                    NULLIF(TRY_CONVERT(DECIMAL(18,6), p.Ds_Total), 0),
    //                    ISNULL(p.Ds_RetQty, 0) * ISNULL(p.Product_CostPrice, 0),
    //                    0
    //                )
    //                AS DECIMAL(18,6)
    //            ) AS TotalCost,
    //            CAST(
    //                COALESCE(
    //                    NULLIF(TRY_CONVERT(DECIMAL(18,6), p.TotalSale), 0),
    //                    ISNULL(p.Ds_RetQty, 0) * ISNULL(p.Ds_Rate, 0),
    //                    0
    //                )
    //                AS DECIMAL(18,6)
    //            ) AS TotalSale
    //    ) calc

    //    OUTER APPLY
    //    (
    //        SELECT
    //            CAST(
    //                CASE
    //                    WHEN ISNULL(inv.InvoiceCost, 0) > 0
    //                    THEN ISNULL(hd.DiscAmt, 0) * calc.TotalCost / inv.InvoiceCost
    //                    ELSE 0
    //                END
    //                AS DECIMAL(18,6)
    //            ) AS LineDiscAmt
    //    ) disc

    //    WHERE UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, N'')))) = N'PURCHASE RETURN'
    //      AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, N'')))) = N'PURCHASE RETURN'
    //      AND LTRIM(RTRIM(ISNULL(hd.Store_Code, N''))) = @StoreCode
    //      AND LTRIM(RTRIM(ISNULL(p.Store_Code, N''))) = @StoreCode
    //      AND CAST(hd.CreatedAt AS DATE) BETWEEN @DateFrom AND @DateTo
    //      AND (@DocType = N'ALL' OR @DocType = N'PURCHASE_RETURN')
    //),
    //FilteredData AS
    //(
    //    SELECT *
    //    FROM RawData
    //    WHERE
    //        (@GroupCode = N'' OR LTRIM(RTRIM(GroupCode)) = @GroupCode)
    //        AND
    //        (@SupplierCode = N'' OR LTRIM(RTRIM(SupplierCode)) = @SupplierCode)
    //)
    //";

    //        string finalSql;

    //        if (string.Equals(reportMode, "DETAILS", StringComparison.OrdinalIgnoreCase))
    //        {
    //            finalSql = @"
    //SELECT
    //    f.SourceID,
    //    f.DocType,
    //    f.TranNo,
    //    f.TranDate,
    //    f.InvoiceNo,
    //    f.InvoiceDate,
    //    f.SourceTransNo,
    //    f.StoreCode,
    //    f.StoreName,
    //    f.FromStoreCode,
    //    f.FromStoreName,
    //    f.ToStoreCode,
    //    f.ToStoreName,
    //    f.Movement,
    //    f.SupplierCode,
    //    f.SupplierName,
    //    f.Description,
    //    f.InvoiceType,
    //    f.Remarks,
    //    f.Status,
    //    f.CreatedBy,
    //    f.SNo,
    //    f.GroupCode,
    //    f.GroupName,
    //    f.ProductNo,
    //    f.Barcode,
    //    f.ItemName,
    //    f.Packing,
    //    f.UomId,
    //    f.UomName,
    //    f.Qty,
    //    f.ReturnQty,
    //    f.FreeQty,
    //    f.UnitCost,
    //    f.UnitPrice,
    //    CAST(f.TotalCost AS DECIMAL(18,3)) AS TotalCost,
    //    CAST(f.TotalSale AS DECIMAL(18,3)) AS TotalSale,
    //    CAST(f.LineDiscAmt AS DECIMAL(18,3)) AS LineDiscAmt,
    //    CAST(f.LineNetAmount AS DECIMAL(18,3)) AS LineNetAmount,
    //    f.LineRemarks,

    //    CAST(
    //        CASE
    //            WHEN f.DocType = N'PURCHASE'
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredFreePer)
    //                     OVER (PARTITION BY f.DocType, f.SourceID)
    //            ELSE
    //                CASE
    //                    WHEN SUM(f.LineFreeBase)
    //                         OVER (PARTITION BY f.DocType, f.SourceID) > 0
    //                    THEN
    //                        SUM(f.LineFreeAmt)
    //                            OVER (PARTITION BY f.DocType, f.SourceID)
    //                        * 100.0
    //                        /
    //                        SUM(f.LineFreeBase)
    //                            OVER (PARTITION BY f.DocType, f.SourceID)
    //                    ELSE 0
    //                END
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderFreePer,

    //    CAST(
    //        CASE
    //            WHEN f.DocType = N'PURCHASE'
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredFreeAmt)
    //                     OVER (PARTITION BY f.DocType, f.SourceID)
    //            ELSE SUM(f.LineFreeAmt)
    //                 OVER (PARTITION BY f.DocType, f.SourceID)
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderFreeAmt,

    //    CAST(
    //        CASE
    //            WHEN (f.DocType = N'PURCHASE'
    //                  OR f.DocType = N'PURCHASE_RETURN')
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredDiscPer)
    //                     OVER (PARTITION BY f.DocType, f.SourceID)
    //            ELSE
    //                CASE
    //                    WHEN SUM(f.TotalCost)
    //                         OVER (PARTITION BY f.DocType, f.SourceID) > 0
    //                    THEN
    //                        SUM(f.LineDiscAmt)
    //                            OVER (PARTITION BY f.DocType, f.SourceID)
    //                        * 100.0
    //                        /
    //                        SUM(f.TotalCost)
    //                            OVER (PARTITION BY f.DocType, f.SourceID)
    //                    ELSE 0
    //                END
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderDiscPer,

    //    CAST(
    //        CASE
    //            WHEN (f.DocType = N'PURCHASE'
    //                  OR f.DocType = N'PURCHASE_RETURN')
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredDiscAmt)
    //                     OVER (PARTITION BY f.DocType, f.SourceID)
    //            ELSE SUM(f.LineDiscAmt)
    //                 OVER (PARTITION BY f.DocType, f.SourceID)
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderDiscAmt,

    //    CAST(
    //        SUM(f.TotalCost)
    //        OVER (PARTITION BY f.DocType, f.SourceID)
    //        AS DECIMAL(18,3)
    //    ) AS HeaderInvoiceCost,

    //    CAST(
    //        CASE
    //            WHEN (f.DocType = N'PURCHASE'
    //                  OR f.DocType = N'PURCHASE_RETURN')
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredNetAmount)
    //                     OVER (PARTITION BY f.DocType, f.SourceID)
    //            ELSE SUM(f.LineNetAmount)
    //                 OVER (PARTITION BY f.DocType, f.SourceID)
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderNetAmount,

    //    CAST(
    //        CASE
    //            WHEN (f.DocType = N'PURCHASE'
    //                  OR f.DocType = N'PURCHASE_RETURN')
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredNetSales)
    //                     OVER (PARTITION BY f.DocType, f.SourceID)
    //            ELSE SUM(f.TotalSale)
    //                 OVER (PARTITION BY f.DocType, f.SourceID)
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderNetSales,

    //    CAST(
    //        CASE
    //            WHEN f.DocType = N'PURCHASE' THEN f.Qty + f.FreeQty
    //            WHEN f.DocType = N'TRANSFER' AND f.Movement = N'IN' THEN f.Qty
    //            ELSE 0
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS QtyIn,

    //    CAST(
    //        CASE
    //            WHEN f.DocType = N'PURCHASE_RETURN' THEN f.ReturnQty
    //            WHEN f.DocType = N'DAMAGE' THEN f.Qty
    //            WHEN f.DocType = N'TRANSFER' AND f.Movement = N'OUT' THEN f.Qty
    //            ELSE 0
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS QtyOut,

    //    COUNT(*) OVER (PARTITION BY f.DocType, f.SourceID) AS ItemCount

    //FROM FilteredData f
    //ORDER BY
    //    f.TranDate,
    //    CASE f.DocType
    //        WHEN N'PURCHASE' THEN 1
    //        WHEN N'PURCHASE_RETURN' THEN 2
    //        WHEN N'TRANSFER' THEN 3
    //        WHEN N'DAMAGE' THEN 4
    //        ELSE 5
    //    END,
    //    f.TranNo,
    //    f.SNo;";
    //        }
    //        else
    //        {
    //            finalSql = @"
    //SELECT
    //    f.SourceID,
    //    f.DocType,
    //    MAX(f.TranNo) AS TranNo,
    //    MAX(f.TranDate) AS TranDate,
    //    MAX(f.InvoiceNo) AS InvoiceNo,
    //    MAX(f.InvoiceDate) AS InvoiceDate,
    //    MAX(f.SourceTransNo) AS SourceTransNo,
    //    MAX(f.StoreCode) AS StoreCode,
    //    MAX(f.StoreName) AS StoreName,
    //    MAX(f.FromStoreCode) AS FromStoreCode,
    //    MAX(f.FromStoreName) AS FromStoreName,
    //    MAX(f.ToStoreCode) AS ToStoreCode,
    //    MAX(f.ToStoreName) AS ToStoreName,
    //    MAX(f.Movement) AS Movement,
    //    CAST(
    //        CASE
    //            WHEN COUNT(DISTINCT NULLIF(LTRIM(RTRIM(f.SupplierCode)), N'')) > 1
    //                THEN N'MULTIPLE'
    //            ELSE MAX(f.SupplierCode)
    //        END
    //        AS NVARCHAR(50)
    //    ) AS SupplierCode,
    //    CAST(
    //        CASE
    //            WHEN COUNT(DISTINCT NULLIF(LTRIM(RTRIM(f.SupplierCode)), N'')) > 1
    //                THEN CASE WHEN @IsArabic = 1 THEN N'متعدد' ELSE N'Multiple' END
    //            ELSE MAX(f.SupplierName)
    //        END
    //        AS NVARCHAR(250)
    //    ) AS SupplierName,
    //    MAX(f.Description) AS Description,
    //    MAX(f.InvoiceType) AS InvoiceType,
    //    MAX(f.Remarks) AS Remarks,
    //    MAX(f.Status) AS Status,
    //    MAX(f.CreatedBy) AS CreatedBy,
    //    COUNT(*) AS ItemCount,

    //    CAST(SUM(f.Qty) AS DECIMAL(18,3)) AS Qty,
    //    CAST(SUM(f.ReturnQty) AS DECIMAL(18,3)) AS ReturnQty,
    //    CAST(SUM(f.FreeQty) AS DECIMAL(18,3)) AS FreeQty,

    //    CAST(
    //        SUM(
    //            CASE
    //                WHEN f.DocType = N'PURCHASE' THEN f.Qty + f.FreeQty
    //                WHEN f.DocType = N'TRANSFER' AND f.Movement = N'IN' THEN f.Qty
    //                ELSE 0
    //            END
    //        )
    //        AS DECIMAL(18,3)
    //    ) AS QtyIn,

    //    CAST(
    //        SUM(
    //            CASE
    //                WHEN f.DocType = N'PURCHASE_RETURN' THEN f.ReturnQty
    //                WHEN f.DocType = N'DAMAGE' THEN f.Qty
    //                WHEN f.DocType = N'TRANSFER' AND f.Movement = N'OUT' THEN f.Qty
    //                ELSE 0
    //            END
    //        )
    //        AS DECIMAL(18,3)
    //    ) AS QtyOut,

    //    CAST(SUM(f.TotalCost) AS DECIMAL(18,3)) AS HeaderInvoiceCost,

    //    CAST(
    //        CASE
    //            WHEN MAX(f.DocType) = N'PURCHASE'
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredFreePer)
    //            ELSE
    //                CASE
    //                    WHEN SUM(f.LineFreeBase) > 0
    //                    THEN SUM(f.LineFreeAmt) * 100.0 / SUM(f.LineFreeBase)
    //                    ELSE 0
    //                END
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderFreePer,

    //    CAST(
    //        CASE
    //            WHEN MAX(f.DocType) = N'PURCHASE'
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredFreeAmt)
    //            ELSE SUM(f.LineFreeAmt)
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderFreeAmt,

    //    CAST(
    //        CASE
    //            WHEN (MAX(f.DocType) = N'PURCHASE'
    //                  OR MAX(f.DocType) = N'PURCHASE_RETURN')
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredDiscPer)
    //            ELSE
    //                CASE
    //                    WHEN SUM(f.TotalCost) > 0
    //                    THEN SUM(f.LineDiscAmt) * 100.0 / SUM(f.TotalCost)
    //                    ELSE 0
    //                END
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderDiscPer,

    //    CAST(
    //        CASE
    //            WHEN (MAX(f.DocType) = N'PURCHASE'
    //                  OR MAX(f.DocType) = N'PURCHASE_RETURN')
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredDiscAmt)
    //            ELSE SUM(f.LineDiscAmt)
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderDiscAmt,

    //    CAST(
    //        CASE
    //            WHEN (MAX(f.DocType) = N'PURCHASE'
    //                  OR MAX(f.DocType) = N'PURCHASE_RETURN')
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredNetAmount)
    //            ELSE SUM(f.LineNetAmount)
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderNetAmount,

    //    CAST(
    //        CASE
    //            WHEN (MAX(f.DocType) = N'PURCHASE'
    //                  OR MAX(f.DocType) = N'PURCHASE_RETURN')
    //             AND @GroupCode = N''
    //                THEN MAX(f.StoredNetSales)
    //            ELSE SUM(f.TotalSale)
    //        END
    //        AS DECIMAL(18,3)
    //    ) AS HeaderNetSales

    //FROM FilteredData f
    //GROUP BY
    //    f.SourceID,
    //    f.DocType
    //ORDER BY
    //    MAX(f.TranDate),
    //    CASE f.DocType
    //        WHEN N'PURCHASE' THEN 1
    //        WHEN N'PURCHASE_RETURN' THEN 2
    //        WHEN N'TRANSFER' THEN 3
    //        WHEN N'DAMAGE' THEN 4
    //        ELSE 5
    //    END,
    //    MAX(f.TranNo);";
    //        }

    //        DataTable data = new DataTable();

    //        using (SqlConnection con = new SqlConnection(strcon))
    //        using (SqlCommand cmd = new SqlCommand(rawSql + finalSql, con))
    //        {
    //            cmd.CommandTimeout = 180;

    //            cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20)
    //                .Value = storeCode;

    //            cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar, 150)
    //                .Value = storeName;

    //            cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar, 50)
    //                .Value = supplierCode ?? string.Empty;

    //            cmd.Parameters.Add("@GroupCode", SqlDbType.NVarChar, 20)
    //                .Value = groupCode ?? string.Empty;

    //            cmd.Parameters.Add("@DocType", SqlDbType.NVarChar, 30)
    //                .Value = docType;

    //            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit)
    //                .Value = IsInventoryReportArabic();

    //            cmd.Parameters.Add("@DateFrom", SqlDbType.Date)
    //                .Value = dateFrom.Date;

    //            cmd.Parameters.Add("@DateTo", SqlDbType.Date)
    //                .Value = dateTo.Date;

    //            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
    //            {
    //                adapter.Fill(data);
    //            }
    //        }

    //        return data;
    //    }



    //    /// <summary>
    //    /// cstml code 
    //    /// </summary>
    //    /// <param name="storeCode"></param>
    //    //    private DataTable LoadInventoryReportData(string storeCode, string storeName, string supplierCode,
    //    //                      string groupCode, string docType, string reportMode, DateTime dateFrom, DateTime dateTo)
    //    //    {
    //    //        string inventoryCte = @"  ;WITH InventoryData AS
    //    //            (
    //    //    /* ================= TRANSFER ================= */
    //    //    SELECT
    //    //        CAST(h.VoucherDate AS DATE) AS TranDate,

    //    //        CAST(h.VoucherID AS INT) AS SourceID,
    //    //        CAST('TRANSFER' AS NVARCHAR(30)) AS DocType,
    //    //        CAST(h.VoucherNo AS NVARCHAR(30)) AS DocumentNo,
    //    //        CAST('' AS NVARCHAR(50)) AS InvoiceNo,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.FromStoreCode)) = @StoreCode
    //    //                  THEN 'OUT' ELSE 'IN' END AS NVARCHAR(10)) AS Movement,
    //    //        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
    //    //        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.FromStoreCode)) = @StoreCode
    //    //                  THEN ISNULL(h.ToStoreCode, '') ELSE ISNULL(h.FromStoreCode, '') END AS NVARCHAR(20)) AS OtherStoreCode,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.FromStoreCode)) = @StoreCode
    //    //                  THEN ISNULL(h.ToStoreName, '') ELSE ISNULL(h.FromStoreName, '') END AS NVARCHAR(150)) AS OtherStoreName,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(d.SupplierCode)), ''), '') AS NVARCHAR(50)) AS SupplierCode,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(d.SupplierName)), ''), '') AS NVARCHAR(200)) AS SupplierName,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(item.ProductGroup)), ''), '') AS NVARCHAR(20)) AS GroupCode,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(grp.GroupName)), ''), '') AS NVARCHAR(200)) AS GroupName,
    //    //        CAST(ISNULL(d.ProductNo, '') AS NVARCHAR(50)) AS ProductNo,
    //    //        CAST(ISNULL(d.Barcode, '') AS NVARCHAR(80)) AS Barcode,
    //    //        CAST(
    //    //            CASE WHEN @IsArabic = 1
    //    //                 THEN COALESCE(NULLIF(LTRIM(RTRIM(item.ProductNameArb)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(d.ItemName)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(item.ProductNameEng)), ''), '')
    //    //                 ELSE COALESCE(NULLIF(LTRIM(RTRIM(item.ProductNameEng)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(d.ItemName)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(item.ProductNameArb)), ''), '')
    //    //            END AS NVARCHAR(250)
    //    //        ) AS ItemName,
    //    //        ISNULL(d.Uomid, 0) AS UomId,
    //    //        CAST(ISNULL(d.UomName, '') AS NVARCHAR(100)) AS UomName,
    //    //        CAST(ISNULL(d.Packing, 1) AS DECIMAL(18,3)) AS Packing,
    //    //        CAST(0 AS DECIMAL(18,3)) AS PurchaseQty,
    //    //        CAST(0 AS DECIMAL(18,3)) AS FreeQty,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.ToStoreCode)) = @StoreCode
    //    //                  THEN ISNULL(d.Qty, 0) ELSE 0 END AS DECIMAL(18,3)) AS QtyIn,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.FromStoreCode)) = @StoreCode
    //    //                  THEN ISNULL(d.Qty, 0) ELSE 0 END AS DECIMAL(18,3)) AS QtyOut,
    //    //        CAST(ISNULL(d.UnitCost, 0) AS DECIMAL(18,3)) AS UnitCost,
    //    //        CAST(ISNULL(d.UnitPrice, 0) AS DECIMAL(18,3)) AS UnitPrice,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.ToStoreCode)) = @StoreCode
    //    //                  THEN ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0) ELSE 0 END AS DECIMAL(18,3)) AS CostIn,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.FromStoreCode)) = @StoreCode
    //    //                  THEN ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0) ELSE 0 END AS DECIMAL(18,3)) AS CostOut,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.ToStoreCode)) = @StoreCode
    //    //                  THEN ISNULL(d.Qty, 0) * ISNULL(d.UnitPrice, 0) ELSE 0 END AS DECIMAL(18,3)) AS SaleIn,
    //    //        CAST(CASE WHEN LTRIM(RTRIM(h.FromStoreCode)) = @StoreCode
    //    //                  THEN ISNULL(d.Qty, 0) * ISNULL(d.UnitPrice, 0) ELSE 0 END AS DECIMAL(18,3)) AS SaleOut,
    //    //        CAST(ISNULL(h.Status, '') AS NVARCHAR(20)) AS Status,
    //    //        ISNULL(d.SNo, 0) AS SortNo
    //    //    FROM dbo.POS_InventoryVoucherHD h
    //    //    INNER JOIN dbo.POS_InventoryVoucherDTL d ON d.VoucherID = h.VoucherID
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(ISNULL(i.Product_Group, '') AS NVARCHAR(20)) AS ProductGroup,
    //    //            CAST(ISNULL(i.Product_NameEng, '') AS NVARCHAR(250)) AS ProductNameEng,
    //    //            CAST(ISNULL(i.Product_NameArb, '') AS NVARCHAR(250)) AS ProductNameArb
    //    //        FROM dbo.POS_ITEM i
    //    //        WHERE
    //    //            LTRIM(RTRIM(ISNULL(i.Product_No, ''))) = LTRIM(RTRIM(ISNULL(d.ProductNo, '')))
    //    //            OR
    //    //            (
    //    //                NULLIF(LTRIM(RTRIM(ISNULL(d.Barcode, ''))), '') IS NOT NULL
    //    //                AND LTRIM(RTRIM(ISNULL(i.BarCode, ''))) = LTRIM(RTRIM(d.Barcode))
    //    //            )
    //    //    ) item
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(
    //    //                CASE WHEN @IsArabic = 1
    //    //                     THEN COALESCE(NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), ''), '')
    //    //                     ELSE COALESCE(NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), ''), '')
    //    //                END AS NVARCHAR(200)
    //    //            ) AS GroupName
    //    //        FROM dbo.POS_GROUP g
    //    //        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20)))) = LTRIM(RTRIM(ISNULL(item.ProductGroup, '')))
    //    //    ) grp
    //    //    WHERE h.VoucherType = 'TRANSFER'
    //    //      AND UPPER(LTRIM(RTRIM(ISNULL(h.Status, '')))) = 'POSTED'
    //    //      AND CAST(h.VoucherDate AS DATE) BETWEEN @DateFrom AND @DateTo
    //    //      AND
    //    //      (
    //    //          LTRIM(RTRIM(ISNULL(h.FromStoreCode, ''))) = @StoreCode
    //    //          OR LTRIM(RTRIM(ISNULL(h.ToStoreCode, ''))) = @StoreCode
    //    //      )
    //    //      AND (@DocType = 'ALL' OR @DocType = 'TRANSFER')

    //    //    UNION ALL

    //    //    /* ================= DAMAGE ================= */
    //    //    SELECT
    //    //        CAST(h.VoucherDate AS DATE) AS TranDate,

    //    //        CAST(h.VoucherID AS INT) AS SourceID,
    //    //        CAST('DAMAGE' AS NVARCHAR(30)) AS DocType,
    //    //        CAST(h.VoucherNo AS NVARCHAR(30)) AS DocumentNo,
    //    //        CAST(ISNULL(h.ReferenceNo, '') AS NVARCHAR(50)) AS InvoiceNo,
    //    //        CAST('OUT' AS NVARCHAR(10)) AS Movement,
    //    //        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
    //    //        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
    //    //        CAST('' AS NVARCHAR(20)) AS OtherStoreCode,
    //    //        CAST('' AS NVARCHAR(150)) AS OtherStoreName,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(d.SupplierCode)), ''),
    //    //                      NULLIF(LTRIM(RTRIM(h.SupplierCode)), ''), '') AS NVARCHAR(50)) AS SupplierCode,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(d.SupplierName)), ''),
    //    //                      NULLIF(LTRIM(RTRIM(h.SupplierName)), ''), '') AS NVARCHAR(200)) AS SupplierName,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(item.ProductGroup)), ''), '') AS NVARCHAR(20)) AS GroupCode,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(grp.GroupName)), ''), '') AS NVARCHAR(200)) AS GroupName,
    //    //        CAST(ISNULL(d.ProductNo, '') AS NVARCHAR(50)) AS ProductNo,
    //    //        CAST(ISNULL(d.Barcode, '') AS NVARCHAR(80)) AS Barcode,
    //    //        CAST(
    //    //            CASE WHEN @IsArabic = 1
    //    //                 THEN COALESCE(NULLIF(LTRIM(RTRIM(item.ProductNameArb)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(d.ItemName)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(item.ProductNameEng)), ''), '')
    //    //                 ELSE COALESCE(NULLIF(LTRIM(RTRIM(item.ProductNameEng)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(d.ItemName)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(item.ProductNameArb)), ''), '')
    //    //            END AS NVARCHAR(250)
    //    //        ) AS ItemName,
    //    //        ISNULL(d.Uomid, 0) AS UomId,
    //    //        CAST(ISNULL(d.UomName, '') AS NVARCHAR(100)) AS UomName,
    //    //        CAST(ISNULL(d.Packing, 1) AS DECIMAL(18,3)) AS Packing,
    //    //        CAST(0 AS DECIMAL(18,3)) AS PurchaseQty,
    //    //        CAST(0 AS DECIMAL(18,3)) AS FreeQty,
    //    //        CAST(0 AS DECIMAL(18,3)) AS QtyIn,
    //    //        CAST(ISNULL(d.Qty, 0) AS DECIMAL(18,3)) AS QtyOut,
    //    //        CAST(ISNULL(d.UnitCost, 0) AS DECIMAL(18,3)) AS UnitCost,
    //    //        CAST(ISNULL(d.UnitPrice, 0) AS DECIMAL(18,3)) AS UnitPrice,
    //    //        CAST(0 AS DECIMAL(18,3)) AS CostIn,
    //    //        CAST(ISNULL(d.Qty, 0) * ISNULL(d.UnitCost, 0) AS DECIMAL(18,3)) AS CostOut,
    //    //        CAST(0 AS DECIMAL(18,3)) AS SaleIn,
    //    //        CAST(ISNULL(d.Qty, 0) * ISNULL(d.UnitPrice, 0) AS DECIMAL(18,3)) AS SaleOut,
    //    //        CAST(ISNULL(h.Status, '') AS NVARCHAR(20)) AS Status,
    //    //        ISNULL(d.SNo, 0) AS SortNo
    //    //    FROM dbo.POS_InventoryVoucherHD h
    //    //    INNER JOIN dbo.POS_InventoryVoucherDTL d ON d.VoucherID = h.VoucherID
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(ISNULL(i.Product_Group, '') AS NVARCHAR(20)) AS ProductGroup,
    //    //            CAST(ISNULL(i.Product_NameEng, '') AS NVARCHAR(250)) AS ProductNameEng,
    //    //            CAST(ISNULL(i.Product_NameArb, '') AS NVARCHAR(250)) AS ProductNameArb
    //    //        FROM dbo.POS_ITEM i
    //    //        WHERE
    //    //            LTRIM(RTRIM(ISNULL(i.Product_No, ''))) = LTRIM(RTRIM(ISNULL(d.ProductNo, '')))
    //    //            OR
    //    //            (
    //    //                NULLIF(LTRIM(RTRIM(ISNULL(d.Barcode, ''))), '') IS NOT NULL
    //    //                AND LTRIM(RTRIM(ISNULL(i.BarCode, ''))) = LTRIM(RTRIM(d.Barcode))
    //    //            )
    //    //    ) item
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(
    //    //                CASE WHEN @IsArabic = 1
    //    //                     THEN COALESCE(NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), ''), '')
    //    //                     ELSE COALESCE(NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), ''), '')
    //    //                END AS NVARCHAR(200)
    //    //            ) AS GroupName
    //    //        FROM dbo.POS_GROUP g
    //    //        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20)))) = LTRIM(RTRIM(ISNULL(item.ProductGroup, '')))
    //    //    ) grp
    //    //    WHERE h.VoucherType = 'DAMAGE'
    //    //      AND UPPER(LTRIM(RTRIM(ISNULL(h.Status, '')))) = 'POSTED'
    //    //      AND CAST(h.VoucherDate AS DATE) BETWEEN @DateFrom AND @DateTo
    //    //      AND LTRIM(RTRIM(ISNULL(h.FromStoreCode, ''))) = @StoreCode
    //    //      AND (@DocType = 'ALL' OR @DocType = 'DAMAGE')

    //    //    UNION ALL

    //    //    /* ================= PURCHASE ================= */
    //    //    SELECT
    //    //        tx.TranDate,

    //    //        CAST(hd.ID AS INT) AS SourceID,
    //    //        CAST('PURCHASE' AS NVARCHAR(30)) AS DocType,
    //    //        CAST(ISNULL(hd.Ds_TransNo, 0) AS NVARCHAR(30)) AS DocumentNo,
    //    //        CAST(ISNULL(hd.Ds_InvoiceNo, '') AS NVARCHAR(50)) AS InvoiceNo,
    //    //        CAST('IN' AS NVARCHAR(10)) AS Movement,
    //    //        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
    //    //        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
    //    //        CAST('' AS NVARCHAR(20)) AS OtherStoreCode,
    //    //        CAST('' AS NVARCHAR(150)) AS OtherStoreName,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(p.SUPP_CODE)), ''),
    //    //                      NULLIF(LTRIM(RTRIM(hd.SUPP_CODE)), ''), '') AS NVARCHAR(50)) AS SupplierCode,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(p.SUPP_NAME)), ''),
    //    //                      NULLIF(LTRIM(RTRIM(hd.SUPP_NAME)), ''), '') AS NVARCHAR(200)) AS SupplierName,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(p.group_code)), ''),
    //    //                      NULLIF(LTRIM(RTRIM(item.ProductGroup)), ''), '') AS NVARCHAR(20)) AS GroupCode,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(grp.GroupName)), ''), '') AS NVARCHAR(200)) AS GroupName,
    //    //        CAST(ISNULL(p.Ds_ProdID, '') AS NVARCHAR(50)) AS ProductNo,
    //    //        CAST(ISNULL(p.Ds_BarCode, '') AS NVARCHAR(80)) AS Barcode,
    //    //        CAST(
    //    //            CASE WHEN @IsArabic = 1
    //    //                 THEN COALESCE(NULLIF(LTRIM(RTRIM(item.ProductNameArb)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(p.Ds_PName)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(item.ProductNameEng)), ''), '')
    //    //                 ELSE COALESCE(NULLIF(LTRIM(RTRIM(item.ProductNameEng)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(p.Ds_PName)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(item.ProductNameArb)), ''), '')
    //    //            END AS NVARCHAR(250)
    //    //        ) AS ItemName,
    //    //        ISNULL(p.UOM_ID, 0) AS UomId,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(uom.UomName)), ''), '') AS NVARCHAR(100)) AS UomName,
    //    //        CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Packing), 0), 1) AS DECIMAL(18,3)) AS Packing,
    //    //        CAST(ISNULL(p.Ds_Qty, 0) AS DECIMAL(18,3)) AS PurchaseQty,
    //    //        CAST(ISNULL(p.freeqty, 0) AS DECIMAL(18,3)) AS FreeQty,
    //    //        CAST(ISNULL(p.Ds_Qty, 0) + ISNULL(p.freeqty, 0) AS DECIMAL(18,3)) AS QtyIn,
    //    //        CAST(0 AS DECIMAL(18,3)) AS QtyOut,
    //    //        CAST(ISNULL(p.Product_CostPrice, 0) AS DECIMAL(18,3)) AS UnitCost,
    //    //        CAST(ISNULL(p.Ds_Rate, 0) AS DECIMAL(18,3)) AS UnitPrice,
    //    //        CAST(COALESCE(p.Ds_Total,
    //    //                      ISNULL(p.Ds_Qty, 0) * ISNULL(p.Product_CostPrice, 0), 0) AS DECIMAL(18,3)) AS CostIn,
    //    //        CAST(0 AS DECIMAL(18,3)) AS CostOut,
    //    //        CAST(COALESCE(p.TotalSale,
    //    //                      ISNULL(p.Ds_Qty, 0) * ISNULL(p.Ds_Rate, 0), 0) AS DECIMAL(18,3)) AS SaleIn,
    //    //        CAST(0 AS DECIMAL(18,3)) AS SaleOut,
    //    //        CAST('POSTED' AS NVARCHAR(20)) AS Status,
    //    //        ISNULL(p.Sno, 0) AS SortNo
    //    //    FROM dbo.POS_PurchaseHD hd
    //    //    INNER JOIN dbo.POS_Purchase p
    //    //        ON p.Ds_TransNo = hd.Ds_TransNo
    //    //       AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, '')))) = UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, ''))))
    //    //       AND LTRIM(RTRIM(ISNULL(p.Store_Code, ''))) = LTRIM(RTRIM(ISNULL(hd.Store_Code, '')))
    //    //    CROSS APPLY
    //    //    (
    //    //        SELECT COALESCE(
    //    //            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), ''), 23),
    //    //            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), ''), 105),
    //    //            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), ''), 103),
    //    //            TRY_CONVERT(DATE, CONVERT(VARCHAR(8), hd.Ds_DateNo), 112),
    //    //            CAST(hd.CreatedAt AS DATE)
    //    //        ) AS TranDate
    //    //    ) tx
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(ISNULL(i.Product_Group, '') AS NVARCHAR(20)) AS ProductGroup,
    //    //            CAST(ISNULL(i.Product_NameEng, '') AS NVARCHAR(250)) AS ProductNameEng,
    //    //            CAST(ISNULL(i.Product_NameArb, '') AS NVARCHAR(250)) AS ProductNameArb
    //    //        FROM dbo.POS_ITEM i
    //    //        WHERE
    //    //            LTRIM(RTRIM(ISNULL(i.Product_No, ''))) = LTRIM(RTRIM(ISNULL(p.Ds_ProdID, '')))
    //    //            OR
    //    //            (
    //    //                NULLIF(LTRIM(RTRIM(ISNULL(p.Ds_BarCode, ''))), '') IS NOT NULL
    //    //                AND LTRIM(RTRIM(ISNULL(i.BarCode, ''))) = LTRIM(RTRIM(p.Ds_BarCode))
    //    //            )
    //    //    ) item
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(
    //    //                CASE WHEN @IsArabic = 1
    //    //                     THEN COALESCE(NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), ''), '')
    //    //                     ELSE COALESCE(NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), ''), '')
    //    //                END AS NVARCHAR(200)
    //    //            ) AS GroupName
    //    //        FROM dbo.POS_GROUP g
    //    //        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20)))) =
    //    //              LTRIM(RTRIM(COALESCE(NULLIF(LTRIM(RTRIM(p.group_code)), ''), item.ProductGroup, '')))
    //    //    ) grp
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(
    //    //                CASE WHEN @IsArabic = 1
    //    //                     THEN COALESCE(NULLIF(LTRIM(RTRIM(u.UOM_AR)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(u.UOM)), ''), '')
    //    //                     ELSE COALESCE(NULLIF(LTRIM(RTRIM(u.UOM)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(u.UOM_AR)), ''), '')
    //    //                END AS NVARCHAR(100)
    //    //            ) AS UomName
    //    //        FROM dbo.POS_UOM u
    //    //        WHERE TRY_CONVERT(INT, u.UOM_ID) = ISNULL(p.UOM_ID, 0)
    //    //    ) uom
    //    //    WHERE UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, '')))) = 'PURCHASE'
    //    //      AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, '')))) = 'PURCHASE'
    //    //      AND LTRIM(RTRIM(ISNULL(hd.Store_Code, ''))) = @StoreCode
    //    //      AND LTRIM(RTRIM(ISNULL(p.Store_Code, ''))) = @StoreCode
    //    //      AND tx.TranDate BETWEEN @DateFrom AND @DateTo
    //    //      AND (@DocType = 'ALL' OR @DocType = 'PURCHASE')

    //    //    UNION ALL

    //    //    /* ================= PURCHASE RETURN ================= */
    //    //    SELECT
    //    //        tx.TranDate,

    //    //        CAST(hd.ID AS INT) AS SourceID,
    //    //        CAST('PURCHASE_RETURN' AS NVARCHAR(30)) AS DocType,
    //    //        CAST(ISNULL(hd.Ds_TransNo, 0) AS NVARCHAR(30)) AS DocumentNo,
    //    //        CAST(ISNULL(hd.Ds_InvoiceNo, '') AS NVARCHAR(50)) AS InvoiceNo,
    //    //        CAST('OUT' AS NVARCHAR(10)) AS Movement,
    //    //        CAST(@StoreCode AS NVARCHAR(20)) AS StoreCode,
    //    //        CAST(@StoreName AS NVARCHAR(150)) AS StoreName,
    //    //        CAST('' AS NVARCHAR(20)) AS OtherStoreCode,
    //    //        CAST('' AS NVARCHAR(150)) AS OtherStoreName,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(p.SUPP_CODE)), ''),
    //    //                      NULLIF(LTRIM(RTRIM(hd.SUPP_CODE)), ''), '') AS NVARCHAR(50)) AS SupplierCode,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(p.SUPP_NAME)), ''),
    //    //                      NULLIF(LTRIM(RTRIM(hd.SUPP_NAME)), ''), '') AS NVARCHAR(200)) AS SupplierName,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(p.group_code)), ''),
    //    //                      NULLIF(LTRIM(RTRIM(item.ProductGroup)), ''), '') AS NVARCHAR(20)) AS GroupCode,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(grp.GroupName)), ''), '') AS NVARCHAR(200)) AS GroupName,
    //    //        CAST(ISNULL(p.Ds_ProdID, '') AS NVARCHAR(50)) AS ProductNo,
    //    //        CAST(ISNULL(p.Ds_BarCode, '') AS NVARCHAR(80)) AS Barcode,
    //    //        CAST(
    //    //            CASE WHEN @IsArabic = 1
    //    //                 THEN COALESCE(NULLIF(LTRIM(RTRIM(item.ProductNameArb)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(p.Ds_PName)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(item.ProductNameEng)), ''), '')
    //    //                 ELSE COALESCE(NULLIF(LTRIM(RTRIM(item.ProductNameEng)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(p.Ds_PName)), ''),
    //    //                               NULLIF(LTRIM(RTRIM(item.ProductNameArb)), ''), '')
    //    //            END AS NVARCHAR(250)
    //    //        ) AS ItemName,
    //    //        ISNULL(p.UOM_ID, 0) AS UomId,
    //    //        CAST(COALESCE(NULLIF(LTRIM(RTRIM(uom.UomName)), ''), '') AS NVARCHAR(100)) AS UomName,
    //    //        CAST(COALESCE(NULLIF(TRY_CONVERT(DECIMAL(18,3), p.Packing), 0), 1) AS DECIMAL(18,3)) AS Packing,
    //    //        CAST(0 AS DECIMAL(18,3)) AS PurchaseQty,
    //    //        CAST(0 AS DECIMAL(18,3)) AS FreeQty,
    //    //        CAST(0 AS DECIMAL(18,3)) AS QtyIn,
    //    //        CAST(ISNULL(p.Ds_RetQty, 0) AS DECIMAL(18,3)) AS QtyOut,
    //    //        CAST(ISNULL(p.Product_CostPrice, 0) AS DECIMAL(18,3)) AS UnitCost,
    //    //        CAST(ISNULL(p.Ds_Rate, 0) AS DECIMAL(18,3)) AS UnitPrice,
    //    //        CAST(0 AS DECIMAL(18,3)) AS CostIn,
    //    //        CAST(COALESCE(p.Ds_Total,
    //    //                      ISNULL(p.Ds_RetQty, 0) * ISNULL(p.Product_CostPrice, 0), 0) AS DECIMAL(18,3)) AS CostOut,
    //    //        CAST(0 AS DECIMAL(18,3)) AS SaleIn,
    //    //        CAST(COALESCE(p.TotalSale,
    //    //                      ISNULL(p.Ds_RetQty, 0) * ISNULL(p.Ds_Rate, 0), 0) AS DECIMAL(18,3)) AS SaleOut,
    //    //        CAST('POSTED' AS NVARCHAR(20)) AS Status,
    //    //        ISNULL(p.Sno, 0) AS SortNo
    //    //    FROM dbo.POS_PurchaseHD hd
    //    //    INNER JOIN dbo.POS_Purchase p
    //    //        ON p.Ds_TransNo = hd.Ds_TransNo
    //    //       AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, '')))) = UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, ''))))
    //    //       AND LTRIM(RTRIM(ISNULL(p.Store_Code, ''))) = LTRIM(RTRIM(ISNULL(hd.Store_Code, '')))
    //    //    CROSS APPLY
    //    //    (
    //    //        SELECT COALESCE(
    //    //            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), ''), 23),
    //    //            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), ''), 105),
    //    //            TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(hd.Ds_Date)), ''), 103),
    //    //            TRY_CONVERT(DATE, CONVERT(VARCHAR(8), hd.Ds_DateNo), 112),
    //    //            CAST(hd.CreatedAt AS DATE)
    //    //        ) AS TranDate
    //    //    ) tx
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(ISNULL(i.Product_Group, '') AS NVARCHAR(20)) AS ProductGroup,
    //    //            CAST(ISNULL(i.Product_NameEng, '') AS NVARCHAR(250)) AS ProductNameEng,
    //    //            CAST(ISNULL(i.Product_NameArb, '') AS NVARCHAR(250)) AS ProductNameArb
    //    //        FROM dbo.POS_ITEM i
    //    //        WHERE
    //    //            LTRIM(RTRIM(ISNULL(i.Product_No, ''))) = LTRIM(RTRIM(ISNULL(p.Ds_ProdID, '')))
    //    //            OR
    //    //            (
    //    //                NULLIF(LTRIM(RTRIM(ISNULL(p.Ds_BarCode, ''))), '') IS NOT NULL
    //    //                AND LTRIM(RTRIM(ISNULL(i.BarCode, ''))) = LTRIM(RTRIM(p.Ds_BarCode))
    //    //            )
    //    //    ) item
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(
    //    //                CASE WHEN @IsArabic = 1
    //    //                     THEN COALESCE(NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), ''), '')
    //    //                     ELSE COALESCE(NULLIF(LTRIM(RTRIM(g.GROUP_NAME_ENG)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(g.GROUP_NAME_Arb)), ''), '')
    //    //                END AS NVARCHAR(200)
    //    //            ) AS GroupName
    //    //        FROM dbo.POS_GROUP g
    //    //        WHERE LTRIM(RTRIM(CAST(g.GROUP_CODE AS NVARCHAR(20)))) =
    //    //              LTRIM(RTRIM(COALESCE(NULLIF(LTRIM(RTRIM(p.group_code)), ''), item.ProductGroup, '')))
    //    //    ) grp
    //    //    OUTER APPLY
    //    //    (
    //    //        SELECT TOP 1
    //    //            CAST(
    //    //                CASE WHEN @IsArabic = 1
    //    //                     THEN COALESCE(NULLIF(LTRIM(RTRIM(u.UOM_AR)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(u.UOM)), ''), '')
    //    //                     ELSE COALESCE(NULLIF(LTRIM(RTRIM(u.UOM)), ''),
    //    //                                   NULLIF(LTRIM(RTRIM(u.UOM_AR)), ''), '')
    //    //                END AS NVARCHAR(100)
    //    //            ) AS UomName
    //    //        FROM dbo.POS_UOM u
    //    //        WHERE TRY_CONVERT(INT, u.UOM_ID) = ISNULL(p.UOM_ID, 0)
    //    //    ) uom
    //    //    WHERE UPPER(LTRIM(RTRIM(ISNULL(hd.Doc_Type, '')))) = 'PURCHASE RETURN'
    //    //      AND UPPER(LTRIM(RTRIM(ISNULL(p.Doc_Type, '')))) = 'PURCHASE RETURN'
    //    //      AND LTRIM(RTRIM(ISNULL(hd.Store_Code, ''))) = @StoreCode
    //    //      AND LTRIM(RTRIM(ISNULL(p.Store_Code, ''))) = @StoreCode
    //    //      AND tx.TranDate BETWEEN @DateFrom AND @DateTo
    //    //      AND (@DocType = 'ALL' OR @DocType = 'PURCHASE_RETURN')
    //    //)
    //    //";

    //    //        string finalSelect;

    //    //        if (reportMode == "DETAILS")
    //    //        {
    //    //            finalSelect = @"
    //    //SELECT
    //    //    i.SourceID,
    //    //    i.TranDate,
    //    //    i.DocType,
    //    //    i.DocumentNo,
    //    //    i.InvoiceNo,
    //    //    i.Movement,
    //    //    i.StoreCode,
    //    //    i.StoreName,
    //    //    i.OtherStoreCode,
    //    //    i.OtherStoreName,
    //    //    i.SupplierCode,
    //    //    i.SupplierName,
    //    //    i.GroupCode,
    //    //    i.GroupName,
    //    //    i.ProductNo,
    //    //    i.Barcode,
    //    //    i.ItemName,
    //    //    i.UomId,
    //    //    i.UomName,
    //    //    i.Packing,
    //    //    i.PurchaseQty,
    //    //    i.FreeQty,
    //    //    i.QtyIn,
    //    //    i.QtyOut,
    //    //    i.UnitCost,
    //    //    i.UnitPrice,
    //    //    i.CostIn,
    //    //    i.CostOut,
    //    //    i.SaleIn,
    //    //    i.SaleOut,
    //    //    i.Status,
    //    //    i.SortNo,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (i.DocType = N'TRANSFER' OR i.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.Description, N'')
    //    //            WHEN i.DocType = N'PURCHASE_RETURN'
    //    //                THEN N'Purchase Return'
    //    //            ELSE N'Purchase'
    //    //        END AS NVARCHAR(300)
    //    //    ) AS Description,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (i.DocType = N'TRANSFER' OR i.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.InvoiceType, N'')
    //    //            ELSE ISNULL(ph.InvType, N'')
    //    //        END AS NVARCHAR(50)
    //    //    ) AS InvoiceType,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (i.DocType = N'TRANSFER' OR i.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.Remarks, N'')
    //    //            ELSE N''
    //    //        END AS NVARCHAR(500)
    //    //    ) AS Remarks,

    //    //    CAST(
    //    //        SUM(i.CostIn + i.CostOut)
    //    //            OVER (PARTITION BY i.DocType, i.SourceID)
    //    //        AS DECIMAL(18,3)
    //    //    ) AS HeaderGrossCost,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (i.DocType = N'PURCHASE' OR i.DocType = N'PURCHASE_RETURN')
    //    //                THEN ISNULL(ph.FreeAmt, 0)
    //    //            ELSE 0
    //    //        END AS DECIMAL(18,3)
    //    //    ) AS HeaderFreeAmt,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (i.DocType = N'PURCHASE' OR i.DocType = N'PURCHASE_RETURN')
    //    //                THEN ISNULL(ph.DiscAmt, 0)
    //    //            ELSE 0
    //    //        END AS DECIMAL(18,3)
    //    //    ) AS HeaderDiscAmt,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (i.DocType = N'TRANSFER' OR i.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.NetCost,
    //    //                    SUM(i.CostIn + i.CostOut)
    //    //                        OVER (PARTITION BY i.DocType, i.SourceID))
    //    //            ELSE ISNULL(ph.NetTotal,
    //    //                    SUM(i.CostIn + i.CostOut)
    //    //                        OVER (PARTITION BY i.DocType, i.SourceID))
    //    //        END AS DECIMAL(18,3)
    //    //    ) AS HeaderNetCost,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (i.DocType = N'TRANSFER' OR i.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.NetSale,
    //    //                    SUM(i.SaleIn + i.SaleOut)
    //    //                        OVER (PARTITION BY i.DocType, i.SourceID))
    //    //            ELSE ISNULL(ph.NetTotalSale,
    //    //                    SUM(i.SaleIn + i.SaleOut)
    //    //                        OVER (PARTITION BY i.DocType, i.SourceID))
    //    //        END AS DECIMAL(18,3)
    //    //    ) AS HeaderNetSale,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (i.DocType = N'TRANSFER' OR i.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.CreatedBy, N'')
    //    //            ELSE ISNULL(ph.Ds_Cashier, N'')
    //    //        END AS NVARCHAR(100)
    //    //    ) AS CreatedBy

    //    //FROM InventoryData i
    //    //LEFT JOIN dbo.POS_InventoryVoucherHD vh
    //    //    ON (i.DocType = N'TRANSFER' OR i.DocType = N'DAMAGE')
    //    //   AND vh.VoucherID = i.SourceID
    //    //LEFT JOIN dbo.POS_PurchaseHD ph
    //    //    ON (i.DocType = N'PURCHASE' OR i.DocType = N'PURCHASE_RETURN')
    //    //   AND ph.ID = i.SourceID
    //    //WHERE (@GroupCode = N'' OR LTRIM(RTRIM(i.GroupCode)) = @GroupCode)
    //    //  AND (@SupplierCode = N'' OR LTRIM(RTRIM(i.SupplierCode)) = @SupplierCode)
    //    //ORDER BY
    //    //    i.TranDate,
    //    //    CASE i.DocType
    //    //        WHEN N'TRANSFER' THEN 1
    //    //        WHEN N'DAMAGE' THEN 2
    //    //        WHEN N'PURCHASE' THEN 3
    //    //        WHEN N'PURCHASE_RETURN' THEN 4
    //    //        ELSE 5
    //    //    END,
    //    //    i.DocumentNo,
    //    //    i.SortNo;";
    //    //        }
    //    //        else
    //    //        {
    //    //            finalSelect = @"
    //    //, FilteredData AS
    //    //(
    //    //    SELECT *
    //    //    FROM InventoryData
    //    //    WHERE (@GroupCode = N'' OR LTRIM(RTRIM(GroupCode)) = @GroupCode)
    //    //      AND (@SupplierCode = N'' OR LTRIM(RTRIM(SupplierCode)) = @SupplierCode)
    //    //),
    //    //SummaryData AS
    //    //(
    //    //    SELECT
    //    //        SourceID,
    //    //        TranDate,
    //    //        DocType,
    //    //        DocumentNo,
    //    //        InvoiceNo,
    //    //        Movement,
    //    //        StoreCode,
    //    //        StoreName,
    //    //        OtherStoreCode,
    //    //        OtherStoreName,

    //    //        CAST(
    //    //            CASE
    //    //                WHEN MAX(NULLIF(LTRIM(RTRIM(SupplierCode)), N'')) IS NULL
    //    //                    THEN N''
    //    //                WHEN MIN(NULLIF(LTRIM(RTRIM(SupplierCode)), N''))
    //    //                     = MAX(NULLIF(LTRIM(RTRIM(SupplierCode)), N''))
    //    //                    THEN MAX(NULLIF(LTRIM(RTRIM(SupplierCode)), N''))
    //    //                ELSE N'MULTIPLE'
    //    //            END AS NVARCHAR(50)
    //    //        ) AS SupplierCode,

    //    //        CAST(
    //    //            CASE
    //    //                WHEN MAX(NULLIF(LTRIM(RTRIM(SupplierName)), N'')) IS NULL
    //    //                    THEN N''
    //    //                WHEN MIN(NULLIF(LTRIM(RTRIM(SupplierName)), N''))
    //    //                     = MAX(NULLIF(LTRIM(RTRIM(SupplierName)), N''))
    //    //                    THEN MAX(NULLIF(LTRIM(RTRIM(SupplierName)), N''))
    //    //                ELSE CASE WHEN @IsArabic = 1 THEN N'متعدد' ELSE N'Multiple' END
    //    //            END AS NVARCHAR(250)
    //    //        ) AS SupplierName,

    //    //        CAST(
    //    //            CASE
    //    //                WHEN MAX(NULLIF(LTRIM(RTRIM(GroupCode)), N'')) IS NULL
    //    //                    THEN N''
    //    //                WHEN MIN(NULLIF(LTRIM(RTRIM(GroupCode)), N''))
    //    //                     = MAX(NULLIF(LTRIM(RTRIM(GroupCode)), N''))
    //    //                    THEN MAX(NULLIF(LTRIM(RTRIM(GroupCode)), N''))
    //    //                ELSE N'MULTIPLE'
    //    //            END AS NVARCHAR(20)
    //    //        ) AS GroupCode,

    //    //        CAST(
    //    //            CASE
    //    //                WHEN MAX(NULLIF(LTRIM(RTRIM(GroupName)), N'')) IS NULL
    //    //                    THEN N''
    //    //                WHEN MIN(NULLIF(LTRIM(RTRIM(GroupName)), N''))
    //    //                     = MAX(NULLIF(LTRIM(RTRIM(GroupName)), N''))
    //    //                    THEN MAX(NULLIF(LTRIM(RTRIM(GroupName)), N''))
    //    //                ELSE CASE WHEN @IsArabic = 1 THEN N'مجموعات متعددة' ELSE N'Multiple Categories' END
    //    //            END AS NVARCHAR(250)
    //    //        ) AS GroupName,

    //    //        COUNT(*) AS ItemCount,
    //    //        CAST(SUM(PurchaseQty) AS DECIMAL(18,3)) AS PurchaseQty,
    //    //        CAST(SUM(FreeQty) AS DECIMAL(18,3)) AS FreeQty,
    //    //        CAST(SUM(QtyIn) AS DECIMAL(18,3)) AS QtyIn,
    //    //        CAST(SUM(QtyOut) AS DECIMAL(18,3)) AS QtyOut,
    //    //        CAST(SUM(QtyIn - QtyOut) AS DECIMAL(18,3)) AS NetQty,
    //    //        CAST(SUM(CostIn + CostOut) AS DECIMAL(18,3)) AS HeaderGrossCost,
    //    //        CAST(SUM(SaleIn + SaleOut) AS DECIMAL(18,3)) AS GrossSale,
    //    //        MAX(Status) AS Status
    //    //    FROM FilteredData
    //    //    GROUP BY
    //    //        SourceID,
    //    //        TranDate,
    //    //        DocType,
    //    //        DocumentNo,
    //    //        InvoiceNo,
    //    //        Movement,
    //    //        StoreCode,
    //    //        StoreName,
    //    //        OtherStoreCode,
    //    //        OtherStoreName
    //    //)
    //    //SELECT
    //    //    s.SourceID,
    //    //    s.TranDate,
    //    //    s.DocType,
    //    //    s.DocumentNo,
    //    //    s.InvoiceNo,
    //    //    s.Movement,
    //    //    s.StoreCode,
    //    //    s.StoreName,
    //    //    s.OtherStoreCode,
    //    //    s.OtherStoreName,
    //    //    s.SupplierCode,
    //    //    s.SupplierName,
    //    //    s.GroupCode,
    //    //    s.GroupName,
    //    //    s.ItemCount,
    //    //    s.PurchaseQty,
    //    //    s.FreeQty,
    //    //    s.QtyIn,
    //    //    s.QtyOut,
    //    //    s.NetQty,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (s.DocType = N'TRANSFER' OR s.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.Description, N'')
    //    //            WHEN s.DocType = N'PURCHASE_RETURN'
    //    //                THEN N'Purchase Return'
    //    //            ELSE N'Purchase'
    //    //        END AS NVARCHAR(300)
    //    //    ) AS Description,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (s.DocType = N'TRANSFER' OR s.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.InvoiceType, N'')
    //    //            ELSE ISNULL(ph.InvType, N'')
    //    //        END AS NVARCHAR(50)
    //    //    ) AS InvoiceType,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (s.DocType = N'TRANSFER' OR s.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.Remarks, N'')
    //    //            ELSE N''
    //    //        END AS NVARCHAR(500)
    //    //    ) AS Remarks,

    //    //    s.HeaderGrossCost,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (s.DocType = N'PURCHASE' OR s.DocType = N'PURCHASE_RETURN')
    //    //                THEN ISNULL(ph.FreeAmt, 0)
    //    //            ELSE 0
    //    //        END AS DECIMAL(18,3)
    //    //    ) AS HeaderFreeAmt,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (s.DocType = N'PURCHASE' OR s.DocType = N'PURCHASE_RETURN')
    //    //                THEN ISNULL(ph.DiscAmt, 0)
    //    //            ELSE 0
    //    //        END AS DECIMAL(18,3)
    //    //    ) AS HeaderDiscAmt,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (s.DocType = N'TRANSFER' OR s.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.NetCost, s.HeaderGrossCost)
    //    //            ELSE ISNULL(ph.NetTotal, s.HeaderGrossCost)
    //    //        END AS DECIMAL(18,3)
    //    //    ) AS HeaderNetCost,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (s.DocType = N'TRANSFER' OR s.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.NetSale, s.GrossSale)
    //    //            ELSE ISNULL(ph.NetTotalSale, s.GrossSale)
    //    //        END AS DECIMAL(18,3)
    //    //    ) AS HeaderNetSale,

    //    //    s.Status,

    //    //    CAST(
    //    //        CASE
    //    //            WHEN (s.DocType = N'TRANSFER' OR s.DocType = N'DAMAGE')
    //    //                THEN ISNULL(vh.CreatedBy, N'')
    //    //            ELSE ISNULL(ph.Ds_Cashier, N'')
    //    //        END AS NVARCHAR(100)
    //    //    ) AS CreatedBy

    //    //FROM SummaryData s
    //    //LEFT JOIN dbo.POS_InventoryVoucherHD vh
    //    //    ON (s.DocType = N'TRANSFER' OR s.DocType = N'DAMAGE')
    //    //   AND vh.VoucherID = s.SourceID
    //    //LEFT JOIN dbo.POS_PurchaseHD ph
    //    //    ON (s.DocType = N'PURCHASE' OR s.DocType = N'PURCHASE_RETURN')
    //    //   AND ph.ID = s.SourceID
    //    //ORDER BY
    //    //    s.TranDate,
    //    //    CASE s.DocType
    //    //        WHEN N'TRANSFER' THEN 1
    //    //        WHEN N'DAMAGE' THEN 2
    //    //        WHEN N'PURCHASE' THEN 3
    //    //        WHEN N'PURCHASE_RETURN' THEN 4
    //    //        ELSE 5
    //    //    END,
    //    //    s.DocumentNo;";
    //    //        }

    //    //        DataTable dt = new DataTable();

    //    //        using (SqlConnection con = new SqlConnection(strcon))
    //    //        using (SqlCommand cmd = new SqlCommand(inventoryCte + finalSelect, con))
    //    //        {
    //    //            cmd.CommandTimeout = 180;
    //    //            cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode;
    //    //            cmd.Parameters.Add("@StoreName", SqlDbType.NVarChar, 150).Value = storeName;
    //    //            cmd.Parameters.Add("@SupplierCode", SqlDbType.NVarChar, 50).Value = supplierCode ?? string.Empty;
    //    //            cmd.Parameters.Add("@GroupCode", SqlDbType.NVarChar, 20).Value = groupCode ?? string.Empty;
    //    //            cmd.Parameters.Add("@DocType", SqlDbType.NVarChar, 30).Value = docType;
    //    //            cmd.Parameters.Add("@IsArabic", SqlDbType.Bit).Value = IsInventoryReportArabic();
    //    //            cmd.Parameters.Add("@DateFrom", SqlDbType.Date).Value = dateFrom;
    //    //            cmd.Parameters.Add("@DateTo", SqlDbType.Date).Value = dateTo;

    //    //            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
    //    //            {
    //    //                adapter.Fill(dt);
    //    //            }
    //    //        }

    //    //        return dt;
    //    //    }



    //    private void LoadInventoryReportCompany(string storeCode)
    //    {
    //        ViewBag.CompanyName = string.Empty;
    //        ViewBag.CompanyNameArb = string.Empty;
    //        ViewBag.Address = string.Empty;
    //        ViewBag.AddressArb = string.Empty;
    //        ViewBag.Phone = string.Empty;
    //        ViewBag.Whatsapp = string.Empty;
    //        ViewBag.Email = string.Empty;

    //        using (SqlConnection con = new SqlConnection(strcon))
    //        using (SqlCommand cmd = new SqlCommand(@"
    //SELECT TOP 1
    //    CAST(ISNULL(CompanyName, '') AS NVARCHAR(250)) AS CompanyName,
    //    CAST(ISNULL(CompanyNameArb, '') AS NVARCHAR(250)) AS CompanyNameArb,
    //    CAST(ISNULL(Address1, '') AS NVARCHAR(500)) AS Address1,
    //    CAST(ISNULL(AddressArb1, '') AS NVARCHAR(500)) AS AddressArb1,
    //    CAST(ISNULL(Phone, '') AS NVARCHAR(100)) AS Phone,
    //    CAST(ISNULL(Whatsapp_no, '') AS NVARCHAR(100)) AS WhatsappNo,
    //    CAST(ISNULL(Email, '') AS NVARCHAR(150)) AS Email
    //FROM dbo.POS_AppCompany
    //WHERE LTRIM(RTRIM(ISNULL(Store_Code, ''))) = @StoreCode
    //ORDER BY PosNo;", con))
    //        {
    //            cmd.Parameters.Add("@StoreCode", SqlDbType.NVarChar, 20).Value = storeCode;
    //            con.Open();

    //            using (SqlDataReader reader = cmd.ExecuteReader())
    //            {
    //                if (!reader.Read())
    //                    return;

    //                ViewBag.CompanyName = Convert.ToString(reader["CompanyName"]).Trim();
    //                ViewBag.CompanyNameArb = Convert.ToString(reader["CompanyNameArb"]).Trim();
    //                ViewBag.Address = Convert.ToString(reader["Address1"]).Trim();
    //                ViewBag.AddressArb = Convert.ToString(reader["AddressArb1"]).Trim();
    //                ViewBag.Phone = Convert.ToString(reader["Phone"]).Trim();
    //                ViewBag.Whatsapp = Convert.ToString(reader["WhatsappNo"]).Trim();
    //                ViewBag.Email = Convert.ToString(reader["Email"]).Trim();
    //            }
    //        }
    //    }

    //    #endregion
    // ========================= INVENTORY REPORT END =========================

    #region Profit Loss Report

    [HttpGet]
    public ActionResult ProfitLossReport()
    {
        if (Session["UserName"] == null)
        {
            return RedirectToAction("Index", "Home");
        }

        bool isAdmin = IsInventoryReportAdmin();

        string storeCode = string.Empty;
        string storeName = string.Empty;
        string storeError = string.Empty;

        if (!isAdmin)
        {
            if (!TryResolveInventoryReportStore(
                string.Empty,
                out storeCode,
                out storeName,
                out storeError))
            {
                return InventoryReportError(storeError);
            }
        }

        int loginPosNo = 0;

        if (!isAdmin)
        {
            int.TryParse(
                Convert.ToString(
                    Session["Posno"]
                    ?? Session["POS_No"]
                    ?? Session["PosNo"]
                    ?? string.Empty
                ),
                out loginPosNo
            );
        }

        ViewBag.lang = GetSessionValue();

        ViewBag.IsAdmin = isAdmin;

        ViewBag.StoreCode = storeCode;

        ViewBag.StoreName = storeName;

        ViewBag.PosNo = loginPosNo;

        ViewBag.Today =
            DateTime.Today.ToString(
                "dd/MM/yyyy",
                CultureInfo.InvariantCulture
            );

        return View();
    }


    [HttpPost]
    public ActionResult ProfitLossReport(
        [Bind(Prefix = "DateFrom")] string DateFromText,
        [Bind(Prefix = "DateTo")] string DateToText,
        string StoreCode,
        int? PosNo)
    {
        if (Session["UserName"] == null)
        {
            return RedirectToAction(
                "Index",
                "Home"
            );
        }


        // =============================
        // DATE
        // =============================

        DateTime DateFrom;
        DateTime DateTo;


        if (!TryParseInventoryReportDate(
                DateFromText,
                out DateFrom)
            ||
            !TryParseInventoryReportDate(
                DateToText,
                out DateTo))
        {
            return InventoryReportError(
                InventoryReportText(
                    "Invalid date.",
                    "التاريخ غير صحيح."
                )
            );
        }


        DateFrom = DateFrom.Date;
        DateTo = DateTo.Date;


        if (DateFrom > DateTo)
        {
            return InventoryReportError(
                InventoryReportText(
                    "Date From cannot be greater than Date To.",
                    "لا يمكن أن يكون تاريخ البداية أكبر من تاريخ النهاية."
                )
            );
        }


        // =============================
        // STORE
        // =============================

        string resolvedStoreCode;
        string resolvedStoreName;
        string storeError;


        if (!TryResolveInventoryReportStore(
                StoreCode,
                out resolvedStoreCode,
                out resolvedStoreName,
                out storeError))
        {
            return InventoryReportError(
                storeError
            );
        }


        // =============================
        // POS
        // =============================

        int resolvedPosNo = 0;


        if (IsInventoryReportAdmin())
        {
            if (!PosNo.HasValue
                ||
                PosNo.Value <= 0)
            {
                return InventoryReportError(
                    InventoryReportText(
                        "Please select POS No.",
                        "يرجى اختيار رقم نقطة البيع."
                    )
                );
            }

            resolvedPosNo =
                PosNo.Value;
        }
        else
        {
            int.TryParse(
                Convert.ToString(
                    Session["Posno"]
                    ?? Session["POS_No"]
                    ?? Session["PosNo"]
                    ?? string.Empty
                ),
                out resolvedPosNo
            );


            if (resolvedPosNo <= 0)
            {
                return InventoryReportError(
                    InventoryReportText(
                        "Login POS No. is missing. Please login again.",
                        "رقم نقطة البيع غير موجود. يرجى تسجيل الدخول مرة أخرى."
                    )
                );
            }
        }


        // =============================
        // LANGUAGE
        // =============================

        string lang =
            Convert.ToString(
                GetSessionValue() ?? "en"
            )
            .Trim()
            .ToLowerInvariant();


        bool isArabic =
            lang == "arb"
            ||
            lang == "ar"
            ||
            lang.StartsWith("ar-");


        // =============================
        // SP DATA
        // =============================

        DataTable dt =
            new DataTable();


        try
        {
            using (SqlConnection con =
                new SqlConnection(strcon))
            using (SqlCommand cmd =
                new SqlCommand(
                    "dbo.sp_ProfitLossReport",
                    con))
            {
                cmd.CommandType =
                    CommandType.StoredProcedure;

                cmd.CommandTimeout =
                    120;


                cmd.Parameters.Add(
                    "@Language",
                    SqlDbType.NVarChar,
                    10
                ).Value =
                    isArabic
                        ? "arb"
                        : "en";


                cmd.Parameters.Add(
                    "@StoreCode",
                    SqlDbType.NVarChar,
                    20
                ).Value =
                    resolvedStoreCode;


                cmd.Parameters.Add(
                    "@PosNo",
                    SqlDbType.Int
                ).Value =
                    resolvedPosNo;


                cmd.Parameters.Add(
                    "@DateFrom",
                    SqlDbType.Date
                ).Value =
                    DateFrom;


                cmd.Parameters.Add(
                    "@DateTo",
                    SqlDbType.Date
                ).Value =
                    DateTo;


                using (SqlDataAdapter da =
                    new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }


            // =============================
            // NO DATA
            // =============================

            if (dt.Rows.Count == 0)
            {
                return InventoryReportError(
                    InventoryReportText(
                        "Record Not Found.",
                        "السجل غير موجود."
                    )
                );
            }


            // =============================
            // RDLC
            // =============================

            string rdlcPath =
                isArabic
                    ? "~/Reports/ProfitLossReportArb.rdlc"
                    : "~/Reports/ProfitLossReport.rdlc";


            string physicalPath =
                Server.MapPath(
                    rdlcPath
                );


            if (!System.IO.File.Exists(
                    physicalPath))
            {
                return InventoryReportError(
                    InventoryReportText(
                        "RDLC report file was not found.",
                        "لم يتم العثور على ملف التقرير."
                    )
                );
            }


            LocalReport report =
                new LocalReport();


            report.ReportPath =
                physicalPath;


            report.DataSources.Clear();


            report.DataSources.Add(
                new ReportDataSource(
                    "DataSet1",
                    dt
                )
            );


            // =============================
            // RDLC PARAMETERS
            // =============================

            ReportParameter[] parameters =
            {
            new ReportParameter(
                "datefrom",
                DateFrom.ToString(
                    "dd-MM-yyyy",
                    CultureInfo.InvariantCulture
                )
            ),

            new ReportParameter(
                "dateto",
                DateTo.ToString(
                    "dd-MM-yyyy",
                    CultureInfo.InvariantCulture
                )
            ),

            new ReportParameter(
                "StoreCode",
                resolvedStoreCode ?? ""
            ),

            new ReportParameter(
                "StoreName",
                resolvedStoreName ?? ""
            ),

            new ReportParameter(
                "PosNo",
                resolvedPosNo.ToString(
                    CultureInfo.InvariantCulture
                )
            ),

            new ReportParameter(
                "Heading",
                isArabic
                    ? "تقرير الأرباح والخسائر"
                    : "Profit & Loss Report"
            )
        };


            report.SetParameters(
                parameters
            );


            // =============================
            // PDF
            // =============================

            string mimeType;
            string encoding;
            string extension;

            string[] streamIds;

            Warning[] warnings;


            byte[] bytes =
                report.Render(
                    "PDF",
                    null,
                    out mimeType,
                    out encoding,
                    out extension,
                    out streamIds,
                    out warnings
                );


            Response.Cache.SetCacheability(
                System.Web.HttpCacheability.NoCache
            );

            Response.Cache.SetNoStore();


            Response.AddHeader(
                "Content-Disposition",
                "inline; filename=ProfitLoss_"
                + resolvedStoreCode
                + "_POS"
                + resolvedPosNo
                + "_"
                + DateFrom.ToString("yyyyMMdd")
                + "_"
                + DateTo.ToString("yyyyMMdd")
                + ".pdf"
            );


            return File(
                bytes,
                "application/pdf"
            );
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError(
                "Profit Loss Report failed. " +
                "Store={0}, POS={1}, From={2}, To={3}. {4}",
                resolvedStoreCode,
                resolvedPosNo,
                DateFrom,
                DateTo,
                ex
            );


            return InventoryReportError(
                InventoryReportText(
                    "Unable to generate Profit & Loss Report.",
                    "تعذر إنشاء تقرير الأرباح والخسائر."
                )
            );
        }
    }

    #endregion

}


