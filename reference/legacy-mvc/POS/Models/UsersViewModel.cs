using System;
using System.Collections.Generic;

namespace POS.Models
{
  
    public class UsersViewModel
    {
        public int id { get; set; }

        public string Emp_ID { get; set; }

        public string UserName { get; set; }

        public string UserPass { get; set; }

        public string CivilID { get; set; }

        public string Location_ID { get; set; }

        public string Location_Name { get; set; }

        public string User_type { get; set; }

        public string Item_Cancel { get; set; }

        public string Invoice_Cancel { get; set; }

        public string XPass { get; set; }

        public string ZPass { get; set; }

        public string FULLNAME { get; set; }

        public string MacAddress { get; set; }

        public int? UserStatus { get; set; }

        public string Promotion_pass { get; set; }

        public DateTime? Creation_Date { get; set; }

        public string Report_pass { get; set; }

        public string Reset_pass { get; set; }

        public byte[] Image { get; set; }

        public string Post { get; set; }

        public string Return_Pass { get; set; }
        public List<UsersViewModel> UserList { get; set; }
    }

}