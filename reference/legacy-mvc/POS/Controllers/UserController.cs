using POS;
using POS.Models;
using POS.Repository;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Web.Mvc;
using System.Web.UI.WebControls;
namespace Beverages.Controllers
{
    public class UserController : Controller
    {
        public GenericUnitOfWork _unitOfWork = new GenericUnitOfWork();
        private POSDBMEntities db;
        string lang;
        public UserController()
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
        public ActionResult Index(string userId)
        {
            if (Session["UserName"] == null) { return RedirectToAction("Index", "Home"); }
            string lang = GetSessionValue();
            ViewBag.lang = lang;
            setlang(lang);

            ViewData["Store"] = GetSelectListStore();

            var model = new UsersViewModel
            {
                UserList = db.POS_Users
                    .OrderByDescending(x => x.id)
                    .Select(x => new UsersViewModel
                    {
                        id = x.id,
                        UserName = x.UserName,
                        CivilID = x.CivilID,
                        Location_ID = x.Location_ID
                    })
                    .ToList()
            };
            var sql = @"SELECT id, Emp_ID, UserName, UserPass, CivilID, Location_ID, Location_Name, User_type, Item_Cancel, Invoice_Cancel, XPass, ZPass, FULLNAME, MacAddress, UserStatus, Promotion_pass, Creation_Date, Report_pass, Reset_pass,    Image, Post, Return_Pass FROM     POS_Users order by id desc";
            var userList = db.Database.SqlQuery<UsersViewModel>(sql).ToList();
            ViewData["UserList"] = userList;
            return View(model);
        }


        [HttpPost]
        public ActionResult Index(UsersViewModel obj)
        {
            using (var context = new POSDBMEntities())
            {
                // Trim Emp_ID to avoid whitespace issues
                var empId = obj.Emp_ID?.Trim();
                if (string.IsNullOrEmpty(empId))
                {
                    return Json(new { success = false, message = "Employee Code is required" });
                }

                // Check if user exists
                var user = context.POS_Users.FirstOrDefault(x => x.Emp_ID == empId);

                if (user != null)
                {
                    // Update existing user
                    user.UserName = obj.UserName;
                    user.UserPass = Cryptography.Encrypt(obj.UserPass);
                    user.Location_ID = obj.Location_ID;
                    user.XPass = !string.IsNullOrEmpty(obj.XPass) ? Cryptography.Encrypt(obj.XPass) : user.XPass;
                    user.ZPass = !string.IsNullOrEmpty(obj.ZPass) ? Cryptography.Encrypt(obj.ZPass) : user.ZPass;
                    user.Item_Cancel = !string.IsNullOrEmpty(obj.Item_Cancel) ? Cryptography.Encrypt(obj.Item_Cancel) : user.Item_Cancel;
                    user.Invoice_Cancel = !string.IsNullOrEmpty(obj.Invoice_Cancel) ? Cryptography.Encrypt(obj.Invoice_Cancel) : user.Invoice_Cancel;
                    user.Return_Pass = !string.IsNullOrEmpty(obj.Return_Pass) ? Cryptography.Encrypt(obj.Return_Pass) : user.Return_Pass;
                    user.FULLNAME = obj.FULLNAME;
                    user.CivilID = obj.CivilID;
                    user.User_type = obj.User_type;

                    context.SaveChanges();
                    ViewBag.Message = "Success";
                }
                else
                {
                    // Add new user
                    var newUser = new POS_Users
                    {
                        Emp_ID = obj.Emp_ID,
                        UserName = obj.UserName,
                        UserPass = Cryptography.Encrypt(obj.UserPass),
                        Location_ID = obj.Location_ID,
                        Location_Name = obj.Location_Name,
                        XPass = !string.IsNullOrEmpty(obj.XPass) ? Cryptography.Encrypt(obj.XPass) : null,
                        ZPass = !string.IsNullOrEmpty(obj.ZPass) ? Cryptography.Encrypt(obj.ZPass) : null,
                        Item_Cancel = !string.IsNullOrEmpty(obj.Item_Cancel) ? Cryptography.Encrypt(obj.Item_Cancel) : null,
                        Invoice_Cancel = !string.IsNullOrEmpty(obj.Invoice_Cancel) ? Cryptography.Encrypt(obj.Invoice_Cancel) : null,
                        Return_Pass = !string.IsNullOrEmpty(obj.Return_Pass) ? Cryptography.Encrypt(obj.Return_Pass) : null,
                        FULLNAME = obj.FULLNAME,
                        CivilID = obj.CivilID,
                        User_type = obj.User_type,
                        Creation_Date = DateTime.Now
                    };

                    context.POS_Users.Add(newUser);
                    context.SaveChanges();
                    ViewBag.Message = "Success";
                }

                // Reload user list
                var sql = @"SELECT id, Emp_ID, UserName, UserPass, CivilID, Location_ID, Location_Name, User_type, 
                    Item_Cancel, Invoice_Cancel, XPass, ZPass, FULLNAME, MacAddress, UserStatus, Promotion_pass, 
                    Creation_Date, Report_pass, Reset_pass, Image, Post, Return_Pass
                    FROM POS_Users ORDER BY id DESC";

                var userList = context.Database.SqlQuery<UsersViewModel>(sql).ToList();
                ViewData["UserList"] = userList;
                //return Json(new { success = true }, JsonRequestBehavior.AllowGet);

                return PartialView("_UserPartial", userList);
            }
        }



        // GET: User/AutoGenerateCode
        [HttpGet]
        public ActionResult AutoGenerateCode()
        {
            // Using 'using' for context is optional if db is your class-level POSDBMEntities
            int nextId = db.Database.SqlQuery<int>(
                @"SELECT ISNULL(MAX(CONVERT(int, Emp_ID)) + 1, 1) AS Emp_ID FROM POS_Users"
            ).FirstOrDefault();

            return Json(nextId, JsonRequestBehavior.AllowGet);
        }
        //[HttpGet]
        //public ActionResult GetUser(string UserCode)
        //{
        //    string lang = GetSessionValue();
        //    ViewBag.lang = lang;    
        //    setlang(lang);
        //    if (UserCode != "")
        //    {
        //        var sds = UserCode.Trim();
        //         var result = _unitOfWork.GetRepositoryInstance<AspNetUser>().GetListParameter(x => x.Id == sds).FirstOrDefault();             
        //        var data = db.AspNetUsers.AsEnumerable().OrderByDescending(x => int.Parse(x.Id)).ToList();
        //        List<AspUserViewModel> aspUserViewModel = new List<AspUserViewModel>();
        //        foreach (var item in data)
        //        {
        //            var aspuser = new AspUserViewModel
        //            {
        //                Id = item.Id,
        //                UserName = item.UserName,
        //                Phone = item.Phone,
        //                Area = item.Area,
        //                Block = item.Block,
        //                Street1 = item.Street1,
        //                Street2 = item.Street2,
        //                Building = item.Building,
        //                FloorNo = item.FloorNo,
        //                FlatNo = item.FlatNo,
        //                PasswordHash = item.PasswordHash,
        //                Email = item.Email
        //            };
        //            aspUserViewModel.Add(aspuser);
        //        }
        //        ViewData["UserList"] = aspUserViewModel;
        //        var roletype = db.AspNetRoles.AsEnumerable().OrderBy(x => int.Parse(x.Id)).ToList();


        //        var viewModel = new UserRolesViewModel
        //        {
        //            Roles = roletype.Select(role => new RoleViewModel
        //            {
        //                Id = role.Id,
        //                Name = role.Name,
        //                IsSelected = db.AspNetUserRoles.Any(ur => ur.UserId == UserCode && ur.RoleId == role.Id)
        //            }).ToList()
        //        };
        //        ViewData["RoleList"] = viewModel.Roles;
        //        if (result != null)
        //        {
        //            return Json(result, JsonRequestBehavior.AllowGet);
        //        }
        //        else
        //        {
        //            return Json(result, JsonRequestBehavior.AllowGet);
        //        }
        //    }

        //    return View();
        //}
        [HttpGet]
        public ActionResult GetUserRolesById(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "UserId is required" }, JsonRequestBehavior.AllowGet);
            }
            var id = userId.Trim();
            var user = db.POS_Users.FirstOrDefault(x => x.Emp_ID == id);

            if (user == null)
            {
                return Json(new { success = false, message = "User not found" }, JsonRequestBehavior.AllowGet);
            }

            UsersViewModel model = new UsersViewModel
            {
                id = user.id,
                Emp_ID = user.Emp_ID,
                UserName = user.UserName,
                UserPass = user.UserPass != null ? Cryptography.Decrypt(user.UserPass) : "",
                CivilID = user.CivilID,

                Location_ID = user.Location_ID,
                Location_Name = user.Location_Name,

                User_type = user.User_type,

                Item_Cancel = user.Item_Cancel,
                Invoice_Cancel = user.Invoice_Cancel,

                XPass = user.XPass != null ? Cryptography.Decrypt(user.XPass) : "",
                ZPass = user.ZPass != null ? Cryptography.Decrypt(user.ZPass) : "",

                FULLNAME = user.FULLNAME,
                MacAddress = user.MacAddress,

                UserStatus = user.UserStatus,
                Promotion_pass = user.Promotion_pass,

                Creation_Date = user.Creation_Date,

                Report_pass = user.Report_pass,
                Reset_pass = user.Reset_pass,

                Image = user.Image,

                Post = user.Post,
                Return_Pass = user.Return_Pass
            };

            return Json(new { success = true, data = model }, JsonRequestBehavior.AllowGet);
        }


        // GET: SubGroup/UserSearch
        [HttpGet]
        public ActionResult UserSearch(string UserSearch)
        {

            var sql = @"SELECT id, Emp_ID, UserName, UserPass, CivilID, Location_ID, Location_Name, User_type, Item_Cancel, Invoice_Cancel, XPass, ZPass, FULLNAME, MacAddress, UserStatus, Promotion_pass, Creation_Date, Report_pass, Reset_pass,    Image, Post, Return_Pass FROM     POS_Users  where (UserName LIKE N'%' + @search + N'%' OR Emp_ID LIKE  N'%' + @search + '%' OR CivilID LIKE N'%' + @search + '%' OR FULLNAME LIKE N'%' + @search + '%')  order by Emp_ID ";

            var userList = db.Database.SqlQuery<UsersViewModel>(
                   sql,new SqlParameter("@search", UserSearch ?? "")
                ).ToList();
            ViewData["UserList"] = userList;
            return PartialView("_UserPartial", userList);

        }
        [HttpPost]
        public ActionResult Delete(int[] deleteUser)
        {
            try
            {
                using (var context = new POSDBMEntities())
                {
                    ViewBag.Message = string.Empty;
                    if (deleteUser == null || deleteUser.Length == 0)
                    {
                        ViewBag.Message = "SelectUser";
                    }
                    else
                    {
                        foreach (var empId in deleteUser)
                        {
                            var user = context.POS_Users.FirstOrDefault(x => x.Emp_ID == empId.ToString());
                            if (user != null)
                            {
                                context.POS_Users.Remove(user);
                                ViewBag.Message = "Deleted";
                            }
                        }
                        context.SaveChanges();
                    }

                    // Reload the updated user list
                    var sql = @"SELECT id, Emp_ID, UserName, UserPass, CivilID, Location_ID, Location_Name, User_type, 
                        Item_Cancel, Invoice_Cancel, XPass, ZPass, FULLNAME, MacAddress, UserStatus, Promotion_pass, 
                        Creation_Date, Report_pass, Reset_pass, Image, Post, Return_Pass
                        FROM POS_Users ORDER BY id DESC";

                    var userList = context.Database.SqlQuery<UsersViewModel>(sql).ToList();
                    ViewData["UserList"] = userList;

                    return PartialView("_UserPartial", userList);
                }
            }
            catch (Exception ex)
            {
                // Log exception
                Console.WriteLine(ex.Message);
                ViewBag.Message = "Error deleting user";
                return PartialView("_UserPartial", new List<UsersViewModel>());
            }
        }


        private List<SelectListItem> GetSelectListStore()
        {
            var lag = ViewBag.lang;
            var result = _unitOfWork.GetRepositoryInstance<POS_Stores_definition>().SelectAll().ToList().OrderBy(x => x.id);
            var Store = new List<SelectListItem>();
            //var selected = result.Where(x => x.CurrentYear == "Yes").First();
            foreach (var element in result)
            {
                if (lag == "arb")
                {
                    Store.Add(new SelectListItem
                    {

                        Value = element.Store_Code.ToString(),
                        Text = element.Store_Name
                    });
                }
                else
                {
                    Store.Add(new SelectListItem
                    {

                        Value = element.Store_Code.ToString(),
                        Text = element.Store_Name
                    });
                }
            }
            return Store;
        }
    }
}

