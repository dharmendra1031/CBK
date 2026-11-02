using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace POS.Models
{
    public class ItemCreateViewModel
    {
        public POS_ITEM Item { get; set; }
        public List<POS_ItemPacking> PackingList { get; set; } = new List<POS_ItemPacking>();

        // For file upload
        public HttpPostedFileBase ItemImageFile { get; set; }

        public string IsEditMode { get; set; }
        //public string IsEditMode { get; set; }
    }
}