using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
namespace POS.Models
{
    public class CountryMasterRecord
    {
        [Range(0,int.MaxValue)] public int CountryId { get; set; }
        [Required, StringLength(100)] public string CountryNameEng { get; set; }
        [Required, StringLength(100)] public string CountryNameArb { get; set; }
    }
    public class CountryMasterPage
    {
        public CountryMasterRecord Form { get; set; } = new CountryMasterRecord();
        public List<CountryMasterRecord> Countries { get; set; } = new List<CountryMasterRecord>();
        public string Search { get; set; }
        public int Page { get; set; }
        public int Total { get; set; }
        public long NextCountryId { get; set; }
        public int PageCount { get { return System.Math.Max(1,(Total+24)/25); } }
    }
}
