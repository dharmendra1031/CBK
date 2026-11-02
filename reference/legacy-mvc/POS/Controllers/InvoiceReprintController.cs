using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using POS.Models;
using POS.Services;
using Microsoft.Reporting.WebForms;
using iTextSharp.text.pdf;
namespace POS.Controllers {
 public class InvoiceReprintController : Controller {
  private readonly POSDBMEntities db=new POSDBMEntities();
  private sealed class Scope {public string Store,User,UserId;public short Pos;public bool Admin,Ask;public string Key {get{return User+"|"+Store+"|"+Pos;}}}
  private Scope ResolveScope() {
   if(Session["UserName"]==null)return null;
   short pos;if(!short.TryParse(Convert.ToString(Session["Posno"]),out pos)||pos<=0)return null;
   string store=Convert.ToString(Session["Storeno"]??Session["StoreCode"]??"").Trim();
   var setup=db.POS_AppSetup.AsNoTracking().FirstOrDefault(x=>x.store_code==store&&x.PosNo==pos);
   if(setup==null||!string.Equals((setup.ReprintInv??"").Trim(),"Y",StringComparison.OrdinalIgnoreCase))return null;
   var role=Convert.ToString(Session["usertype"]??"").Trim();
   return new Scope{Store=store,Pos=pos,User=Convert.ToString(Session["UserName"]),UserId=Convert.ToString(Session["userid"]),
    Admin=User.IsInRole("Admin")||User.IsInRole("SuperAdmin")||role.Equals("Admin",StringComparison.OrdinalIgnoreCase)||role.Equals("SuperAdmin",StringComparison.OrdinalIgnoreCase),
    Ask=DashboardController.RequiresInvoiceReprintPassword(setup.AskPwdForInvoiceReprint)};
  }
  // Administrators may select another POS; its password policy must also be respected.
  private short PasswordPos(Scope s,string store,int pos) {
   if(s.Ask)return s.Pos;
   if(!s.Admin)return 0;
   return db.POS_AppSetup.AsNoTracking().Where(x=>x.store_code==store&&(pos==0||x.PosNo==pos)&&
    (x.AskPwdForInvoiceReprint==null||x.AskPwdForInvoiceReprint.Trim().ToUpper()!="N"))
    .Select(x=>x.PosNo).ToList().Where(x=>x>0&&x<=short.MaxValue).Select(x=>(short)x.Value).FirstOrDefault();
  }
  private bool Approved(Scope s,bool requirePassword) {return !requirePassword||(Equals(Session["InvoiceReprintPageScope"],s.Key)&&Session["InvoiceReprintPageUntil"] is DateTime&&(DateTime)Session["InvoiceReprintPageUntil"]>DateTime.UtcNow);}
  private static bool DateValue(string value,out DateTime date) {return DateTime.TryParseExact(value,new[]{"dd-MM-yyyy","yyyy-MM-dd"},CultureInfo.InvariantCulture,DateTimeStyles.None,out date);}
  private static decimal? AmountValue(string value) {decimal number;return string.IsNullOrWhiteSpace(value)?(decimal?)null:decimal.TryParse(value,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out number)?number:(decimal?)null;}
  [HttpGet,OutputCache(NoStore=true,Duration=0,VaryByParam="*")]
  public ActionResult Index(string fromDate,string toDate,string store,int pos=0,string minAmount=null,string maxAmount=null,string paymentMode=null,int page=1) {
   if(Session["UserName"]==null)return RedirectToAction("Index","Home");
   var scope=ResolveScope();if(scope==null)return new HttpStatusCodeResult(403,"Invoice reprint is not allowed for this POS.");
   ViewBag.lang=Convert.ToString(Session["lang"]??"en");
   var model=new InvoiceReprintPage{FromDate=string.IsNullOrWhiteSpace(fromDate)?DateTime.Today.ToString("dd-MM-yyyy"):fromDate.Trim(),
    ToDate=toDate,Store=scope.Admin&&!string.IsNullOrWhiteSpace(store)?store.Trim():scope.Store,Pos=scope.Admin?pos:scope.Pos,
    IsAdmin=scope.Admin,MinAmount=minAmount,MaxAmount=maxAmount,PaymentMode=(paymentMode??"").Trim().ToUpperInvariant(),Page=Math.Max(1,Math.Min(page,100000))};
   if(string.IsNullOrWhiteSpace(model.ToDate))model.ToDate=model.FromDate;
   model.Stores=db.POS_Stores_definition.AsNoTracking().Where(x=>scope.Admin||x.Store_Code==scope.Store).OrderBy(x=>x.Store_Code).ToList()
    .Select(x=>new SelectListItem{Value=x.Store_Code,Text=x.Store_Code+" - "+x.Store_Name}).ToList();
   DateTime start=DateTime.MinValue,end=DateTime.MinValue;decimal? minimum=AmountValue(minAmount),maximum=AmountValue(maxAmount);
   if(!DateValue(model.FromDate,out start)||!DateValue(model.ToDate,out end)||start.Year<1753||end.Year>9998||end<start||end>DateTime.Today)
    model.Error="Select a valid date range up to today (dd-MM-yyyy).";
   else if((!string.IsNullOrWhiteSpace(minAmount)&&!minimum.HasValue)||(!string.IsNullOrWhiteSpace(maxAmount)&&!maximum.HasValue)||
           (minimum.HasValue&&maximum.HasValue&&minimum>maximum)||
           (minimum.HasValue&&Math.Abs(minimum.Value)>999999999999999.999m)||(maximum.HasValue&&Math.Abs(maximum.Value)>999999999999999.999m)||
           (minimum.HasValue&&Math.Round(minimum.Value,3)!=minimum.Value)||(maximum.HasValue&&Math.Round(maximum.Value,3)!=maximum.Value))model.Error="Enter valid amounts with up to 3 decimal places; minimum must not exceed maximum.";
   else if(model.Pos<0||model.Pos>short.MaxValue||!model.Stores.Any(x=>x.Value.Trim()==model.Store))model.Error="Select a valid store/POS.";
   else if(!new[]{"","CASH","KNET","SPLIT","LINK","VISA","MASTERCARD","AMEX","COUPON"}.Contains(model.PaymentMode))model.Error="Select a valid payment mode.";
   model.Approved=Approved(scope,scope.Ask||PasswordPos(scope,model.Store,model.Pos)>0);
   if(model.Approved&&model.Error==null) {
    try {
     object[] parameters=SearchParameters(model,scope,start,end,minimum,maximum);
     model.Total=db.Database.SqlQuery<int>("SELECT COUNT(*) "+SearchSource,parameters).Single();
     model.Page=Math.Min(model.Page,model.PageCount);
     parameters=SearchParameters(model,scope,start,end,minimum,maximum).Concat(new object[]{new SqlParameter("@Offset",(model.Page-1)*50)}).ToArray();
     model.Invoices=db.Database.SqlQuery<InvoiceReprintRow>(@"SELECT M.id Id,M.Ds_InvoiceNo InvoiceNo,M.Store_No Store,M.Ds_PosNo Pos,D.InvoiceDate,
      ISNULL(M.Ds_Time,N'') InvoiceTime,ISNULL(M.Ds_Cashier,N'') Cashier,ISNULL(M.Ds_Amount,0) Amount,P.PaymentMode,CONVERT(bit,ISNULL(M.Ds_Cancel,0)) Cancelled "+SearchSource+
      " ORDER BY D.InvoiceDate DESC,M.Ds_Time DESC,M.id DESC OFFSET @Offset ROWS FETCH NEXT 50 ROWS ONLY",parameters).ToList();
    }catch(Exception ex){System.Diagnostics.Trace.TraceError("Invoice reprint search: {0}",ex);model.Error="Invoices could not be loaded. Please retry or contact your administrator.";}
   }
   return View(model);
  }
  [HttpPost,ValidateAntiForgeryToken]
  public ActionResult AuthorizeReprint(string password,string store,int pos=0) {
   var scope=ResolveScope();if(scope==null)return Json(new{success=false,message="Invoice reprint is not allowed or session expired."});
   string approvalStore=scope.Admin&&!string.IsNullOrWhiteSpace(store)?store.Trim():scope.Store;
   short approvalPos=PasswordPos(scope,approvalStore,pos);
   bool passwordRequired=scope.Ask||approvalPos>0;
   if(scope.Ask){approvalStore=scope.Store;approvalPos=scope.Pos;}
   if(approvalPos==0){approvalStore=scope.Store;approvalPos=scope.Pos;}
   using(var existing=new DashboardController()) {
    existing.ControllerContext=ControllerContext;
    var result=existing.ReprintInvoice(approvalStore,approvalPos,password??"",0,scope.User,0,scope.UserId) as JsonResult;
    if(result==null||!Equals(result.Data,"Success"))return Json(new{success=false,message="Password not accepted or reprint permission denied."});
   }
   if(passwordRequired){Session["InvoiceReprintPageScope"]=scope.Key;Session["InvoiceReprintPageUntil"]=DateTime.UtcNow.AddMinutes(15);}
   return Json(new{success=true});
  }
  [HttpPost,ValidateAntiForgeryToken]
  public ActionResult Print(int id) {
   var scope=ResolveScope();if(scope==null)return new HttpStatusCodeResult(403,"Invoice reprint is not allowed.");
   var header=db.POS_DayMast.AsNoTracking().FirstOrDefault(x=>x.id==id);
   if(header==null||!header.Ds_PosNo.HasValue||header.Ds_PosNo<=0||header.Ds_PosNo>short.MaxValue||!header.Ds_InvoiceNo.HasValue||
    (!scope.Admin&&(header.Store_No!=scope.Store||header.Ds_PosNo!=scope.Pos||header.Ds_Cashier!=scope.User)))return HttpNotFound();
   if(header.Ds_Cancel.GetValueOrDefault()!=0)return new HttpStatusCodeResult(400,"Cancelled invoice cannot be reprinted here.");
   var setup=db.POS_AppSetup.AsNoTracking().FirstOrDefault(x=>x.store_code==header.Store_No&&x.PosNo==header.Ds_PosNo);
   if(setup==null||!string.Equals((setup.ReprintInv??"").Trim(),"Y",StringComparison.OrdinalIgnoreCase))return new HttpStatusCodeResult(403,"Reprint is disabled for the invoice POS.");
   if(!Approved(scope,scope.Ask||DashboardController.RequiresInvoiceReprintPassword(setup.AskPwdForInvoiceReprint)))return new HttpStatusCodeResult(403,"Reprint approval expired. Refresh the invoice reprint page and enter the password.");
   try {
    var rows=db.Database.SqlQuery<PrintInvoice>(ReceiptSql,new SqlParameter("@HeaderId",id),new SqlParameter("@StoreNo",header.Store_No),
      new SqlParameter("@PosNo",header.Ds_PosNo.Value),new SqlParameter("@InvoiceNo",header.Ds_InvoiceNo.Value)).ToList();
    if(rows.Count==0)return HttpNotFound("Invoice details or company setup not found.");
    foreach(var row in rows){DateTime date;if(DateTime.TryParseExact((row.Ds_Date??"").Trim(),new[]{"yyyy-MM-dd","dd-MM-yyyy","dd/MM/yyyy","yyyy-MM-dd HH:mm:ss"},CultureInfo.InvariantCulture,DateTimeStyles.None,out date))row.Ds_Date=date.ToString("dd-MM-yyyy");}
    PrintInvoice.PrepareDiscountPrint(rows);
    byte[] pdf;
    using(var report=new LocalReport()) {
     report.ReportPath=Server.MapPath("~/Reports/InvoiceFashionReceipt80mm.rdlc");report.DataSources.Add(new ReportDataSource("DataSet1",rows));
     report.SetParameters(new ReportParameter("ReportParameter1","RePrint"));pdf=report.Render("PDF");
    }
    using(var output=new MemoryStream()){
     using(var reader=new PdfReader(pdf))using(var stamper=new PdfStamper(reader,output)){
      stamper.Writer.CloseStream=false;stamper.JavaScript="this.print({bUI:true,bSilent:false,bShrinkToFit:true});";
     }
     pdf=output.ToArray();
    }
    InvoiceReprintAudit.Record(header.Ds_InvoiceNo.Value,scope.User,header.Store_No);
    Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);Response.Cache.SetNoStore();
    Response.AddHeader("Content-Disposition","inline; filename=Reprint_"+header.Ds_InvoiceNo.Value+".pdf");
    return File(pdf,"application/pdf");
   }catch(Exception ex){System.Diagnostics.Trace.TraceError("Invoice reprint PDF: {0}",ex);return new HttpStatusCodeResult(500,"Invoice reprint could not be completed. Check the reprint log migration and report deployment.");}
  }
  private static object[] SearchParameters(InvoiceReprintPage m,Scope s,DateTime start,DateTime end,decimal? min,decimal? max) {
   var a=new SqlParameter("@Min",SqlDbType.Decimal){Precision=18,Scale=3,Value=min.HasValue?(object)min.Value:DBNull.Value};
   var b=new SqlParameter("@Max",SqlDbType.Decimal){Precision=18,Scale=3,Value=max.HasValue?(object)max.Value:DBNull.Value};
   return new object[]{new SqlParameter("@Store",m.Store),new SqlParameter("@Pos",m.Pos),new SqlParameter("@Admin",s.Admin),new SqlParameter("@User",s.User),
    new SqlParameter("@From",SqlDbType.Date){Value=start},new SqlParameter("@Until",SqlDbType.Date){Value=end.AddDays(1)},a,b,new SqlParameter("@Mode",m.PaymentMode)};
  }
  private const string SearchSource=@" FROM dbo.POS_DayMast M CROSS APPLY(SELECT COALESCE(TRY_CONVERT(date,M.Ds_Date,23),TRY_CONVERT(date,M.Ds_Date,105),TRY_CONVERT(date,M.Ds_Date,103),TRY_CONVERT(date,CONVERT(varchar(8),M.Ds_DateNo),112)) InvoiceDate) D
   CROSS APPLY(SELECT CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(M.Ds_PayMode,N''))))=N'SPLIT' OR
    (CASE WHEN ISNULL(M.Ds_Cash,0)<>0 THEN 1 ELSE 0 END+CASE WHEN ISNULL(M.Ds_Knet,0)<>0 THEN 1 ELSE 0 END+CASE WHEN ISNULL(M.Ds_Visa,0)<>0 THEN 1 ELSE 0 END+CASE WHEN ISNULL(M.Ds_Master,0)<>0 THEN 1 ELSE 0 END+CASE WHEN ISNULL(M.Ds_AmEx,0)<>0 THEN 1 ELSE 0 END+CASE WHEN ISNULL(M.Ds_Coupon,0)<>0 THEN 1 ELSE 0 END)>1 THEN N'SPLIT'
    WHEN ISNULL(M.Ds_Knet,0)<>0 OR UPPER(LTRIM(RTRIM(ISNULL(M.Ds_PayMode,N'')))) IN(N'KNET',N'CARD') THEN N'KNET'
    WHEN ISNULL(M.Ds_Visa,0)<>0 THEN N'VISA' WHEN ISNULL(M.Ds_Master,0)<>0 THEN N'MASTERCARD' WHEN ISNULL(M.Ds_AmEx,0)<>0 THEN N'AMEX' WHEN ISNULL(M.Ds_Coupon,0)<>0 THEN N'COUPON'
    WHEN ISNULL(M.Ds_Cash,0)<>0 THEN N'CASH' ELSE UPPER(LTRIM(RTRIM(ISNULL(M.Ds_PayMode,N'')))) END PaymentMode) P
   WHERE M.Ds_InvoiceNo IS NOT NULL AND M.Ds_PosNo>0 AND LTRIM(RTRIM(M.Store_No))=@Store AND (@Pos=0 OR M.Ds_PosNo=@Pos) AND (@Admin=1 OR M.Ds_Cashier=@User)
    AND D.InvoiceDate>=@From AND D.InvoiceDate<@Until AND (@Min IS NULL OR M.Ds_Amount>=@Min) AND (@Max IS NULL OR M.Ds_Amount<=@Max) AND (@Mode=N'' OR P.PaymentMode=@Mode)";
  private const string ReceiptSql=@"SELECT DM.Ds_InvoiceNo, DM.Ds_Date, DM.Ds_DateNo, DM.Ds_Time, DM.Ds_CustCode, DM.Ds_Amount, DM.DeliveryCharges, DM.Ds_Cashier, DM.Ds_PayMode, DM.Ds_PayAmt, DM.Ds_Change, DM.Ds_CustBalance, DM.Ds_Shift, DM.Ds_Cancel, DM.Ds_ZFlag, DM.Ds_ZNo, DM.Transfer_State, DM.Store_No, DM.Ds_Cash, DM.Ds_Knet, DM.Ds_Link, DM.Ds_Visa, DM.Ds_Master, DM.Ds_AmEx, DM.Ds_Coupon, DM.Ds_RetAmt,   DM.Ds_CostAmount, AP.CompanyName, AP.CompanyNameArb, AP.BranchNameArb, AP.AddressArb1, DT.Ds_Rate, DT.Ds_Qty, DT.Ds_BarCode, DT.Ds_ProdID, DT.Ds_Pname, COALESCE(NULLIF(LTRIM(RTRIM(DT.Ds_PnameEng)),N''),NULLIF(LTRIM(RTRIM(ReceiptItem.Product_NameEng)),N''),N'') AS Ds_PnameEng, DT.SUPP_CODE, DT.Group_code, DT.Ds_Total, DT.ItemDiscountMode, DT.ItemDiscountValue, DT.ItemDiscountAmount, AP.Image1, AP.Image2, AP.Whatsapp_no, AP.Phone, AP.Email, ASTUP.InvMes1, ASTUP.InvMes2, DM.DiscAmt FROM POS_DayMast DM INNER JOIN POS_DayTran DT ON DM.Ds_PosNo = DT.Ds_PosNo AND DM.Ds_InvoiceNo = DT.Ds_InvoiceNo AND DM.Store_No = DT.Store_No INNER JOIN POS_AppCompany AP ON DM.Store_No = AP.Store_Code AND DM.Ds_PosNo = Ap.PosNo INNER JOIN POS_AppSetup ASTUP ON DM.Store_No = ASTUP.store_code AND DM.Ds_PosNo = ASTUP.PosNo OUTER APPLY (SELECT TOP (1) I.Product_NameEng FROM dbo.POS_ITEM I WHERE I.Product_No=DT.Ds_ProdID ORDER BY I.id) ReceiptItem WHERE DM.id=@HeaderId AND DM.STORE_NO=@StoreNo AND DM.Ds_PosNo=@PosNo AND DM.Ds_InvoiceNo=@InvoiceNo ORDER BY DT.Sno";
  protected override void Dispose(bool disposing){if(disposing)db.Dispose();base.Dispose(disposing);}
 }
}
