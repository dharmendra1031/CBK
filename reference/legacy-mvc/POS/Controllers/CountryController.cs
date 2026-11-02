using POS.Models;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Threading;
using System.Web.Mvc;

namespace POS.Controllers
{
    public class CountryController : Controller
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["POSReportDB"].ConnectionString;
        private bool Arabic { get { return Convert.ToString(Session["lang"] ?? "en").StartsWith("ar",StringComparison.OrdinalIgnoreCase); } }
        private string T(string english,string arabic) { return Arabic ? arabic : english; }

        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            if (Session["UserName"] == null) { context.Result=RedirectToAction("Index","Home"); return; }
            ViewBag.lang=Arabic?"arb":"en";
            Thread.CurrentThread.CurrentUICulture=new CultureInfo(Arabic?"ar":"en");
            base.OnActionExecuting(context);
        }

        private CountryMasterPage LoadPage(string search,int page,CountryMasterRecord form=null)
        {
            var result=new CountryMasterPage {Search=(search??"").Trim(),Page=Math.Max(1,Math.Min(page,100000)),Form=form??new CountryMasterRecord()};
            if(result.Search.Length>100)result.Search=result.Search.Substring(0,100);
            using(var con=new SqlConnection(connectionString))
            using(var cmd=con.CreateCommand())
            {
                con.Open();
                // Preview only: actual IDs are still assigned by SQL Server on INSERT.
                cmd.CommandText="SELECT CONVERT(bigint,CASE WHEN last_value IS NULL THEN seed_value ELSE CONVERT(bigint,last_value)+CONVERT(bigint,increment_value) END) FROM sys.identity_columns WHERE object_id=OBJECT_ID(N'dbo.POS_Country') AND name=N'CountryId'";
                result.NextCountryId=Convert.ToInt64(cmd.ExecuteScalar());
                cmd.Parameters.Add("@Search",SqlDbType.NVarChar,100).Value=result.Search;
                const string filter=" WHERE @Search=N'' OR CountryNameEng LIKE N'%'+@Search+N'%' OR CountryNameArb LIKE N'%'+@Search+N'%' OR CONVERT(nvarchar(20),CountryId)=@Search";
                cmd.CommandText="SELECT COUNT(*) FROM dbo.POS_Country"+filter;
                result.Total=Convert.ToInt32(cmd.ExecuteScalar());result.Page=Math.Min(result.Page,result.PageCount);
                cmd.Parameters.Add("@Offset",SqlDbType.Int).Value=(result.Page-1)*25;
                cmd.CommandText="SELECT CountryId,CountryNameEng,CountryNameArb FROM dbo.POS_Country"+filter+" ORDER BY CountryId OFFSET @Offset ROWS FETCH NEXT 25 ROWS ONLY";
                using(var reader=cmd.ExecuteReader())while(reader.Read())result.Countries.Add(ReadCountry(reader));
            }
            return result;
        }

        private static CountryMasterRecord ReadCountry(SqlDataReader reader)
        {
            return new CountryMasterRecord {CountryId=Convert.ToInt32(reader["CountryId"]),CountryNameEng=Convert.ToString(reader["CountryNameEng"]),CountryNameArb=Convert.ToString(reader["CountryNameArb"])};
        }

        [HttpGet]
        public ActionResult Index(int? id,string search,int page=1)
        {
            CountryMasterRecord form=null;
            if(id.HasValue)
            {
                using(var con=new SqlConnection(connectionString))
                using(var cmd=new SqlCommand("SELECT CountryId,CountryNameEng,CountryNameArb FROM dbo.POS_Country WHERE CountryId=@Id",con))
                {
                    cmd.Parameters.Add("@Id",SqlDbType.Int).Value=id.Value;con.Open();
                    using(var reader=cmd.ExecuteReader())if(reader.Read())form=ReadCountry(reader);
                }
                if(form==null)return HttpNotFound(T("Country not found.","لم يتم العثور على الدولة."));
            }
            return View(LoadPage(search,page,form));
        }

        [HttpPost,ValidateAntiForgeryToken]
        public ActionResult Save([Bind(Prefix="Form",Include="CountryId,CountryNameEng,CountryNameArb")]CountryMasterRecord form,string search,int page=1)
        {
            form=form??new CountryMasterRecord();
            form.CountryNameEng=(form.CountryNameEng??"").Trim();form.CountryNameArb=(form.CountryNameArb??"").Trim();
            if(form.CountryId<0)ModelState.AddModelError("",T("Invalid country ID.","رقم الدولة غير صالح."));
            if(string.IsNullOrWhiteSpace(form.CountryNameEng)||form.CountryNameEng.Length>100)
                ModelState.AddModelError("Form.CountryNameEng",T("Enter an English name, maximum 100 characters.","أدخل الاسم الإنجليزي بحد أقصى ١٠٠ حرف."));
            if(string.IsNullOrWhiteSpace(form.CountryNameArb)||form.CountryNameArb.Length>100)
                ModelState.AddModelError("Form.CountryNameArb",T("Enter an Arabic name, maximum 100 characters.","أدخل الاسم العربي بحد أقصى ١٠٠ حرف."));
            if(!ModelState.IsValid)return View("Index",LoadPage(search,page,form));
            try
            {
                using(var con=new SqlConnection(connectionString))
                using(var cmd=con.CreateCommand())
                {
                    cmd.Parameters.Add("@English",SqlDbType.NVarChar,100).Value=form.CountryNameEng;
                    cmd.Parameters.Add("@Arabic",SqlDbType.NVarChar,100).Value=form.CountryNameArb;
                    if(form.CountryId==0)
                        cmd.CommandText="INSERT dbo.POS_Country(CountryNameEng,CountryNameArb) OUTPUT INSERTED.CountryId VALUES(@English,@Arabic)";
                    else
                    {
                        cmd.Parameters.Add("@Id",SqlDbType.Int).Value=form.CountryId;
                        cmd.CommandText="UPDATE dbo.POS_Country SET CountryNameEng=@English,CountryNameArb=@Arabic OUTPUT INSERTED.CountryId WHERE CountryId=@Id";
                    }
                    con.Open();object saved=cmd.ExecuteScalar();
                    if(saved==null){ModelState.AddModelError("",T("Country no longer exists. Refresh the list.","الدولة لم تعد موجودة. حدّث القائمة."));return View("Index",LoadPage(search,page,form));}
                }
                TempData["CountrySuccess"]=T("Country saved successfully.","تم حفظ الدولة بنجاح.");
                return RedirectToAction("Index",new {search,page});
            }
            catch(SqlException ex)
            {
                if(ex.Number!=2601&&ex.Number!=2627)throw;
                ModelState.AddModelError("",T("A country with this English or Arabic name already exists.","توجد دولة بهذا الاسم الإنجليزي أو العربي بالفعل."));
                return View("Index",LoadPage(search,page,form));
            }
        }

        [HttpPost,ValidateAntiForgeryToken]
        public ActionResult Delete(int id,string search,int page=1)
        {
            try
            {
                using(var con=new SqlConnection(connectionString))
                using(var cmd=new SqlCommand("DELETE dbo.POS_Country WHERE CountryId=@Id",con))
                {
                    cmd.Parameters.Add("@Id",SqlDbType.Int).Value=id;con.Open();
                    TempData["CountrySuccess"]=cmd.ExecuteNonQuery()==1?T("Country deleted.","تم حذف الدولة."):T("Country not found.","لم يتم العثور على الدولة.");
                }
            }
            catch(SqlException ex)
            {
                if(ex.Number!=547)throw;
                TempData["CountryError"]=T("This country is in use and cannot be deleted.","هذه الدولة مستخدمة ولا يمكن حذفها.");
            }
            return RedirectToAction("Index",new {search,page});
        }
    }
}
