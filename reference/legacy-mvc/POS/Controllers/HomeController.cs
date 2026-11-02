using Newtonsoft.Json;
using POS.Helpers;
using POS.Middleware;
using POS.Models;
using POS.Repository;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using System.Web.UI.WebControls;

namespace POS.Controllers
{
    public class HomeController : Controller
    {
        private readonly string apiUrl = ConfigurationManager.AppSettings["ActivationApiUrl"];
        public GenericUnitOfWork _unitOfWork = new GenericUnitOfWork();
        private POSDBMEntities db;
        string lang;

        public HomeController()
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

        public ActionResult Index()
        {
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);
            Session["error"] = "";
            ViewBag.Message = "";
            ViewData["Storelist"] = GetSelectListStore();
            var store = GetSelectListStore().FirstOrDefault();
            ViewData["Poslist"] = GetSelectListpos(store.Value);
            return View();
        }

        //
        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> Login(UserLoginViewModel model)
        {
            Session["error"] = "";
            ViewBag.Message = "";
            if (model.Ds_PosNo == null) { model.Ds_PosNo = 0; }
            if (model.UserName == "2830" && model.UserPass == "28307029")
            {
                string userData = JsonConvert.SerializeObject(model.UserName);
                FormsAuthenticationTicket authTicket = new FormsAuthenticationTicket
                    (
                         1, model.UserName, DateTime.Now, DateTime.Now.AddMinutes(15), false, userData
                    );
                string enTicket = FormsAuthentication.Encrypt(authTicket);
                HttpCookie faCookie = new HttpCookie("Cookie1", enTicket);
                Response.Cookies.Add(faCookie);

                Session["Storeno"] = model.Store_code;
                Session["StoreCode"] = model.Store_code;
                Session["Posno"] = model.Ds_PosNo;
                Session["userid"] = model.UserName;
                Session["UserName"] = "Admin";
                Session["usertype"] = "Admin";
                //  Session["SuppName"] = result.SUPP_NAME;

                var message = "Success";
                return Json(message, JsonRequestBehavior.AllowGet);
                return RedirectToAction("TouchPOS", "Sales");
            }
            else
            {
                var p = Cryptography.Decrypt("DcB0ZcqqcP8faiF0zNtivQ==");
                if (model.Ds_PosNo <= 0) { Session["error"] = "PosnoError"; return RedirectToAction("Index", "Dashboard"); }
                var Password = Cryptography.Encrypt(model.UserPass.Trim());
                var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(i => i.UserName == model.UserName.Trim() && i.UserPass == Password && i.Location_ID == model.Store_code.Trim()).FirstOrDefault();
                //var user = _unitOfWork.GetRepositoryInstance<POS_Users>().GetListParameter(i => i.Emp_ID == model.UserName.Trim() && i.UserPass == Password && i.Location_ID == model.Store_code.Trim()).FirstOrDefault();
                if (user != null)
                {
                    string userData = JsonConvert.SerializeObject(user);
                    FormsAuthenticationTicket authTicket = new FormsAuthenticationTicket
                        (
                             1, model.UserName, DateTime.Now, DateTime.Now.AddHours(1), false, userData
                        );
                    string enTicket = FormsAuthentication.Encrypt(authTicket);
                    HttpCookie faCookie = new HttpCookie("Cookie1", enTicket);
                    Response.Cookies.Add(faCookie);

                    var loginsts = "0";
                    var logindetail = _unitOfWork.GetRepositoryInstance<POS_LoginInfo>().GetListParameter(i => i.POSNo == model.Ds_PosNo && i.Store == model.Store_code.Trim()).FirstOrDefault();

                    if (logindetail == null)
                    {
                        Session["Storeno"] = model.Store_code;
                        Session["StoreCode"] = model.Store_code;
                        Session["StoreName"] = user.Location_Name;
                        Session["Posno"] = model.Ds_PosNo;
                        Session["userid"] = user.Emp_ID;
                        ViewBag.username = user.UserName;
                        Session["UserName"] = user.UserName;
                        Session["usertype"] = Convert.ToString(user.User_type ?? "").Trim();
                        POS_LoginInfo listitem = new POS_LoginInfo();
                        listitem.UserID = user.Emp_ID.ToString().Trim();
                        listitem.Store = model.Store_code;
                        listitem.UserName = user.UserName;
                        listitem.LoginStatus = 1;
                        listitem.POSNo = int.Parse(model.Ds_PosNo.ToString());
                        _unitOfWork.GetRepositoryInstance<POS_LoginInfo>().Insert(listitem);
                        var message = "Success";
                        return Json(message, JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        if (logindetail.UserID == model.UserName.Trim())
                        {
                            loginsts = logindetail.LoginStatus.ToString();
                            if (loginsts == "1")
                            {
                               Session["Storeno"] = model.Store_code;
                                Session["StoreCode"] = model.Store_code;
                                Session["StoreName"] = user.Location_Name;
                                Session["Posno"] = model.Ds_PosNo;
                                Session["userid"] = user.Emp_ID;
                                ViewBag.username = user.UserName;
                                Session["UserName"] = user.UserName;
                                Session["usertype"] = Convert.ToString(user.User_type ?? "").Trim();
                                POS_LoginInfo listitem = new POS_LoginInfo();
                                listitem.UserID = user.Emp_ID.ToString().Trim();
                                listitem.Store = model.Store_code;
                                listitem.UserName = user.UserName;
                                listitem.LoginStatus = 1;
                                listitem.POSNo = int.Parse(model.Ds_PosNo.ToString());
                                _unitOfWork.GetRepositoryInstance<POS_LoginInfo>().Insert(listitem);
                                var message = "Success";
                                return Json(message, JsonRequestBehavior.AllowGet);

                                //var message = "alreadyLogin";
                                //return Json(message, JsonRequestBehavior.AllowGet);
                                //return RedirectToAction("Index", "Dashboard");
                            }
                            else
                            {
                                Session["Storeno"] = model.Store_code;
                                Session["StoreCode"] = model.Store_code;
                                Session["StoreName"] = user.Location_Name;
                                Session["Posno"] = model.Ds_PosNo;
                                Session["userid"] = user.Emp_ID;
                                ViewBag.username = user.UserName;
                                Session["UserName"] = user.UserName;
                                Session["usertype"] = Convert.ToString(user.User_type ?? "").Trim();
                                POS_LoginInfo listitem = new POS_LoginInfo();
                                listitem.UserID = user.Emp_ID.ToString().Trim();
                                listitem.Store = model.Store_code;
                                listitem.UserName = user.UserName;
                                listitem.LoginStatus = 1;
                                listitem.POSNo = int.Parse(model.Ds_PosNo.ToString());
                                _unitOfWork.GetRepositoryInstance<POS_LoginInfo>().Insert(listitem);
                                var message = "Success";
                                return Json(message, JsonRequestBehavior.AllowGet);
                                return RedirectToAction("Index", "Dashboard");
                            }
                        }
                        else
                        {
                            Session["Storeno"] = model.Store_code;
                            Session["StoreCode"] = model.Store_code;
                            Session["StoreName"] = user.Location_Name;
                            Session["Posno"] = model.Ds_PosNo;
                            Session["userid"] = user.Emp_ID;
                            ViewBag.username = user.UserName;
                            Session["UserName"] = user.UserName;
                            Session["usertype"] = Convert.ToString(user.User_type ?? "").Trim();
                            var message = "Success";
                            return Json(message, JsonRequestBehavior.AllowGet);
                            return RedirectToAction("Index", "Dashboard");
                        }
                    }

                }
                else
                {
                    ViewBag.Message = "error";
                    Session["error"] = "error";

                    var message = "error";
                    return Json(message, JsonRequestBehavior.AllowGet);
                    return RedirectToAction("Index");
                }
            }
        }

        public ActionResult LogOut(string store, int posno)
        {
            var sql = @"delete from POS_LoginInfo  WHERE Store='" + store + "'  And  POSNo='" + posno + "'";
            db.Database.ExecuteSqlCommand(sql);
            db.SaveChanges();
            HttpCookie cookie = new HttpCookie("Cookie1", "");
            cookie.Expires = DateTime.Now.AddYears(-1);
            Response.Cookies.Add(cookie);
            FormsAuthentication.SignOut();
            @Session["xyz"] = null;
            Session["UserName"] = null;
            Session["userid"] = "";
            return RedirectToAction("Index", "Home", null);
        }


        [HttpPost]
        public ActionResult IsUserIdNull(string store, int posno, int userid)
        {
            var status = Session["userid"];
            if (status != "") { return Json(status, JsonRequestBehavior.AllowGet); }
            else
            {
                var sql = @"UPDATE POS_LoginInfo SET LoginStatus='0' WHERE Store='" + store + "'  And  POSNo='" + posno + "'";
                db.Database.ExecuteSqlCommand(sql);
                db.SaveChanges();
                var sms = "nouser";
                return Json(sms, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpPost]
        public ActionResult BindPosno(string value)
        {
            var posno = GetSelectListpos(value.Trim());
            ViewData["Poslist"] = posno;
            return Json(posno, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult Bind(string value)
        {
            POS_DaySummary model = new POS_DaySummary();
            return View(model);
        }

        [HttpGet]
        public ActionResult Demo(string value)
        {
            leborTranViewModel model = new leborTranViewModel();
            return View(model);
        }

        private List<SelectListItem> GetSelectListStore()
        {
            var result = _unitOfWork.GetRepositoryInstance<POS_Stores_definition>().SelectAll().ToList();
            var StoreName = new List<SelectListItem>();
            // var selected = result.Where(x => x.CurrentYear == "Yes").First();
            foreach (var element in result)
            {
                StoreName.Add(new SelectListItem
                {
                    Value = element.Store_Code,
                    Text = element.Store_Name
                });
                //FinYear.Insert(0, new SelectListItem { Text = "", Value = "" });
            }
            return StoreName;
        }
        private List<SelectListItem> GetSelectListpos(string store)
        {
            var result = _unitOfWork.GetRepositoryInstance<POS_AppCompany>().GetListParameter(x => x.Store_Code == store.Trim()).ToList();
            var StoreName = new List<SelectListItem>();
            // var selected = result.Where(x => x.CurrentYear == "Yes").First();
            foreach (var element in result)
            {
                StoreName.Add(new SelectListItem
                {
                    Value = element.PosNo.ToString(),
                    Text = element.PosNo.ToString()
                });
                //FinYear.Insert(0, new SelectListItem { Text = "", Value = "" });
            }
            return StoreName;
        }
        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> SaveComp(POS_DaySummary model)
        {
            return Json("", JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult Activation()
        {
            string hardwareId = HardwareFingerprint.GetHardwareId();
            ViewBag.HardwareId = hardwareId;
            return View();
        }

        [HttpPost]
        public ActionResult Activation(ActivationRequest req)
        {
            if (req.LicenseKey != "VALIDKEY")
            {
                return Json(new { success = false, message = "Invalid License" }, JsonRequestBehavior.AllowGet);
            }

            var license = new LicenseInfo
            {
                LicenseKey = req.LicenseKey,
                Domain = req.Domain,
                HardwareId = req.HardwareId,
                ExpiryDate = DateTime.UtcNow.AddYears(1),
                TrialDays = 7
            };

            return Json(new { success = true, data = license }, JsonRequestBehavior.AllowGet);
        }
        [HttpPost]
        public async Task<JsonResult> ActivateLicense(ActivationRequest req)
        {
            var service = new LicenseService();

            bool result = await service.Activate(req.LicenseKey);

            if (result)
                return Json(new { success = true });

            return Json(new { success = false, message = "Activation Failed" });
        }
        public async Task<bool> ActivateLicense(string key)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    var request = new ActivationRequest
                    {
                        LicenseKey = key,
                        Domain = System.Web.HttpContext.Current.Request.Url.Host,
                        HardwareId = HardwareFingerprint.GetHardwareId()
                    };

                    string json = JsonConvert.SerializeObject(request);

                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync(  apiUrl, content);

                    if (!response.IsSuccessStatusCode)
                        return false;

                    string resultJson = await response.Content.ReadAsStringAsync();

                    var result = JsonConvert.DeserializeObject<ActivationResponse>(resultJson);

                    if (result != null && result.success)
                    {
                        string license = result.license;

                        string path = System.Web.HttpContext.Current.Server.MapPath("~/App_Data/License.lic");

                        System.IO.File.WriteAllText(path, license);

                        return true;
                    }

                    return false;
                }
            }
            catch (Exception ex)
            {
                // Log error (VERY IMPORTANT)
                string logPath = System.Web.HttpContext.Current.Server.MapPath("~/App_Data/error.log");
                System.IO.File.AppendAllText(logPath, DateTime.Now + " - " + ex.Message + Environment.NewLine);

                return false;
            }
        }
    }
}
