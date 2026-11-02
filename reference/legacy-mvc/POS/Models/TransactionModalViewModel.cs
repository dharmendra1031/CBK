using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class TransactionModalViewModel
    {
        public int ID { get; set; }
        public string Tran_No { get; set; }
        public string Invoice_No { get; set; }
        public DateTime? Tran_date { get; set; }
        public string Supp_Code { get; set; }
        public string Supp_Name { get; set; }
        public decimal? NetCost { get; set; }
        public decimal? NetSale { get; set; }
        public int TotalRecords { get; set; }
    }
}