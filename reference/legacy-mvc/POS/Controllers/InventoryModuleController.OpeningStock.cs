using POS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Xml;
using System.Xml.Linq;

namespace POS.Controllers
{
    public partial class InventoryModuleController
    {
        private const string OpeningPreviewKey = "OpeningStockPreview";
        private static readonly CultureInfo OpeningCulture = CultureInfo.InvariantCulture;

        private void PrepareOpeningPage()
        {
            ViewBag.OpeningUnits = string.Join(", ", db.POS_UOM.OrderBy(x => x.UOM_ID).ToList().Select(x => x.UOM_ID + " = " + (IsArabic() ? x.UOM_AR : x.UOM)));
            ViewBag.OpeningStores = db.POS_Stores_definition.OrderBy(x => x.Store_Code)
                .ToList().Where(x => IsAdminUser() || x.Store_Code == Convert.ToString(Session["StoreCode"]))
                .Select(x => new SelectListItem { Value = x.Store_Code, Text = x.Store_Code + " - " + x.Store_Name }).ToList();
        }

        [HttpGet]
        public ActionResult OpeningStock()
        {
            if (!HasLoginSession()) return RedirectToAction("Index", "Home");
            PrepareOpeningPage();
            return View(new OpeningStockPage { StoreCode = Convert.ToString(Session["StoreCode"]), StockDate = DateTime.Today.ToString("dd-MM-yyyy", OpeningCulture) });
        }

        [HttpGet]
        public ActionResult OpeningStockTemplate()
        {
            if (!HasLoginSession()) return new HttpStatusCodeResult(401);
            return File(CreateOpeningWorkbook(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "OpeningStock_Template.xlsx");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult PreviewOpeningStock(string storeCode, string stockDate, HttpPostedFileBase excelFile)
        {
            if (!HasLoginSession()) return new HttpStatusCodeResult(401);
            Session.Remove(OpeningPreviewKey);
            var page = new OpeningStockPage { StoreCode = storeCode, StockDate = stockDate };
            string actualStore, storeName, error;
            DateTime date;
            if (!TryResolveEffectiveFromStore(storeCode, out actualStore, out storeName, out error)) page.Errors.Add(error);
            else page.StoreCode = actualStore;
            if (!DateTime.TryParseExact(stockDate, "dd-MM-yyyy", OpeningCulture, DateTimeStyles.None, out date) || date.Date > DateTime.Today)
                page.Errors.Add("Enter a valid opening date in dd-MM-yyyy format, not a future date.");
            if (excelFile == null || excelFile.ContentLength == 0 || excelFile.ContentLength > 3 * 1024 * 1024 || !string.Equals(Path.GetExtension(excelFile.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
                page.Errors.Add("Select the .xlsx template, maximum size 3 MB.");
            if (page.Errors.Count == 0)
            {
                try
                {
                    ReadOpeningWorkbook(excelFile.InputStream, page);
                    ValidateOpeningLines(page);
                    if (page.Errors.Count == 0)
                    {
                        page.Token = Guid.NewGuid().ToString("N");
                        Session[OpeningPreviewKey] = page;
                    }
                }
                catch (Exception ex) { page.Errors.Add("Excel validation failed: " + ex.Message); }
            }
            PrepareOpeningPage();
            return View("OpeningStock", page);
        }

        private void ValidateOpeningLines(OpeningStockPage page)
        {
            if (page.Lines.Count == 0) { page.Errors.Add("No stock rows found. Fill the template before uploading."); return; }
            var catalog = db.Database.SqlQuery<OpeningStockLine>(@"
SELECT M.Barcode, M.UOM_ID AS Uomid, M.Product_No AS ProductNo,
 COALESCE(I.Product_NameEng,I.Product_NameArb,M.Product_No) ItemName,
 ISNULL(U.UOM,'') UomName, ISNULL(CONVERT(nvarchar(50),I.Product_Group),'') GroupCode,
 M.FactorToBase, CAST(ISNULL(P.Price,0) AS decimal(18,3)) UnitPrice
FROM dbo.POS_InventoryUnitMap M
JOIN dbo.POS_InventoryBaseUnit B ON B.Product_No=M.Product_No
JOIN dbo.POS_ItemPacking P ON P.Product_No=M.Product_No AND LTRIM(RTRIM(P.BarCode))=M.Barcode AND P.UnitID=M.UOM_ID
JOIN dbo.POS_ITEM I ON I.Product_No=M.Product_No
JOIN dbo.POS_UOM U ON U.UOM_ID=M.UOM_ID
WHERE M.FactorToBase>0 AND B.BasePacking>0 AND EXISTS(SELECT 1 FROM dbo.POS_UOM X WHERE X.UOM_ID=B.BaseUOM_ID)").ToList()
                .GroupBy(x => x.Barcode.Trim() + "|" + x.Uomid).ToDictionary(x => x.Key, x => x.ToList());
            var seen = new HashSet<string>();
            foreach (var line in page.Lines)
            {
                string key = line.Barcode + "|" + line.Uomid;
                if (!seen.Add(key)) page.Errors.Add("Row " + line.Row + ": duplicate Barcode/UOM_ID.");
                List<OpeningStockLine> matches;
                if (!catalog.TryGetValue(key, out matches) || matches.Count != 1)
                { page.Errors.Add("Row " + line.Row + ": barcode/UOM mapping is missing or ambiguous."); continue; }
                var item = matches[0];
                line.ProductNo = item.ProductNo; line.ItemName = item.ItemName; line.UomName = item.UomName;
                line.GroupCode = item.GroupCode; line.FactorToBase = item.FactorToBase; line.UnitPrice = item.UnitPrice;
                if (line.Quantity * line.UnitCost > 999999999999999.999m || line.Quantity * line.UnitPrice > 999999999999999.999m)
                    page.Errors.Add("Row " + line.Row + ": stock value exceeds decimal(18,3).");
            }
            if (page.Errors.Count == 0 && (page.Lines.Sum(x => decimal.Round(x.Quantity * x.UnitCost, 3)) > 999999999999999.999m || page.Lines.Sum(x => decimal.Round(x.Quantity * x.UnitPrice, 3)) > 999999999999999.999m))
                page.Errors.Add("Total stock value exceeds decimal(18,3).");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ConfirmOpeningStock(string token)
        {
            if (!HasLoginSession()) return new HttpStatusCodeResult(401);
            var page = Session[OpeningPreviewKey] as OpeningStockPage;
            if (page == null || !string.Equals(page.Token, token, StringComparison.Ordinal))
                return new HttpStatusCodeResult(400, "Preview expired or already saved. Upload again.");
            page.Errors.Clear();
            string store, name, error;
            if (!TryResolveEffectiveFromStore(page.StoreCode, out store, out name, out error)) page.Errors.Add(error);
            try
            {
                string oldMapping = string.Join(";", page.Lines.Select(x => x.ProductNo + ":" + x.FactorToBase.ToString(OpeningCulture)));
                ValidateOpeningLines(page);
                string newMapping = string.Join(";", page.Lines.Select(x => x.ProductNo + ":" + x.FactorToBase.ToString(OpeningCulture)));
                if (oldMapping != newMapping) page.Errors.Add("Item conversion changed after preview. Upload again.");
                if (page.Errors.Count == 0)
                {
                    DateTime date = DateTime.ParseExact(page.StockDate, "dd-MM-yyyy", OpeningCulture);
                    if (date > DateTime.Today) throw new InvalidOperationException("Future opening dates are not allowed.");
                    // Canonical reference detects repeated identical imports, including reordered worksheets.
                    string canonical = page.StoreCode + "|" + page.StockDate + "|" + string.Join(";", page.Lines.OrderBy(x => x.Barcode).ThenBy(x => x.Uomid)
                        .Select(x => x.Barcode + ":" + x.Uomid + ":" + x.Quantity.ToString("0.000", OpeningCulture) + ":" + x.UnitCost.ToString("0.000", OpeningCulture)));
                    string reference;
                    using (var sha = SHA256.Create()) reference = "O" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(canonical))).Replace("-", "").Substring(0, 19);
                    using (var con = new SqlConnection(connectionString))
                    {
                        con.Open();
                        using (var tx = con.BeginTransaction(IsolationLevel.Serializable))
                        {
                            try
                            {
                                using (var guard = new SqlCommand(@"
DECLARE @R int;
EXEC @R=sys.sp_getapplock @Resource=N'OpeningStockExcelUpload',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=15000;
IF @R<0 THROW 57200,'Another opening import is running. Try again.',1;
IF EXISTS(SELECT 1 FROM dbo.POS_PurchaseHD WHERE Doc_Type=N'Inventory' AND Store_Code=@Store AND Ds_InvoiceNo=@Ref)
THROW 57201,'This opening stock data has already been imported for the selected store/date.',1;", con, tx))
                                { guard.Parameters.AddWithValue("@Store", page.StoreCode); guard.Parameters.AddWithValue("@Ref", reference); guard.ExecuteNonQuery(); }
                                int transactionNo;
                                using (var cmd = new SqlCommand("dbo.SP_SaveInventory", con, tx))
                                {
                                    cmd.CommandType = CommandType.StoredProcedure; cmd.CommandTimeout = 120;
                                    cmd.Parameters.AddWithValue("@TransType", "New"); cmd.Parameters.AddWithValue("@Ds_TransNo", DBNull.Value);
                                    cmd.Parameters.AddWithValue("@NetTotal", page.Lines.Sum(x => decimal.Round(x.Quantity * x.UnitCost, 3)));
                                    cmd.Parameters.Add("@Ds_Date", SqlDbType.Date).Value = date;
                                    cmd.Parameters.AddWithValue("@UserName", Convert.ToString(Session["UserName"]));
                                    cmd.Parameters.AddWithValue("@NetTotalSale", page.Lines.Sum(x => decimal.Round(x.Quantity * x.UnitPrice, 3)));
                                    cmd.Parameters.AddWithValue("@StoreCode", page.StoreCode);
                                    var param = cmd.Parameters.Add("@Detail", SqlDbType.Structured); param.TypeName = "dbo.POS_InventoryItemType"; param.Value = OpeningDetails(page.Lines);
                                    using (var reader = cmd.ExecuteReader())
                                    {
                                        if (!reader.Read()) throw new InvalidOperationException("Inventory procedure returned no result.");
                                        if (Convert.ToInt32(reader["Success"]) != 1) throw new InvalidOperationException(Convert.ToString(reader["Message"]));
                                        transactionNo = Convert.ToInt32(reader["TranNo"]);
                                    }
                                }
                                using (var tag = new SqlCommand("UPDATE dbo.POS_PurchaseHD SET Ds_InvoiceNo=@Ref WHERE Doc_Type=N'Inventory' AND Store_Code=@Store AND Ds_TransNo=@No", con, tx))
                                {
                                    tag.Parameters.AddWithValue("@Ref", reference); tag.Parameters.AddWithValue("@Store", page.StoreCode); tag.Parameters.AddWithValue("@No", transactionNo);
                                    if (tag.ExecuteNonQuery() != 1) throw new InvalidOperationException("Opening voucher could not be identified uniquely.");
                                }
                                tx.Commit(); Session.Remove(OpeningPreviewKey);
                                TempData["OpeningStockSuccess"] = "Opening stock saved. Inventory transaction: " + transactionNo + ". Reference: " + reference;
                                return RedirectToAction("OpeningStock");
                            }
                            catch { try { tx.Rollback(); } catch { } throw; }
                        }
                    }
                }
            }
            catch (Exception ex) { page.Errors.Add("Stock was not imported: " + ex.Message); }
            PrepareOpeningPage(); return View("OpeningStock", page);
        }

        private static DataTable OpeningDetails(List<OpeningStockLine> lines)
        {
            var t = new DataTable();
            t.Columns.Add("Sno", typeof(int));
            foreach (string name in new[] { "Product_CostPrice", "Ds_Rate", "Ds_Qty", "Ds_Total", "TotalSale" }) t.Columns.Add(name, typeof(decimal));
            foreach (string name in new[] { "Ds_BarCode", "Ds_ProdID", "group_code", "Ds_PName" }) t.Columns.Add(name, typeof(string));
            t.Columns.Add("UOM_ID", typeof(int)); t.Columns.Add("NetTotal", typeof(decimal));
            for (int i = 0; i < lines.Count; i++)
            {
                var x = lines[i]; decimal total = decimal.Round(x.Quantity * x.UnitCost, 3);
                t.Rows.Add(i + 1, x.UnitCost, x.UnitPrice, x.Quantity, total, decimal.Round(x.Quantity * x.UnitPrice, 3), x.Barcode, x.ProductNo, x.GroupCode, x.ItemName, x.Uomid, total);
            }
            return t;
        }

        private static XDocument OpeningXml(ZipArchiveEntry entry)
        {
            if (entry == null || entry.Length > 16 * 1024 * 1024) throw new InvalidOperationException("Missing or oversized worksheet.");
            using (var stream = entry.Open())
            using (var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 16 * 1024 * 1024 }))
                return XDocument.Load(reader);
        }

        private static void ReadOpeningWorkbook(Stream stream, OpeningStockPage page)
        {
            XNamespace n = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, true))
            {
                if (zip.Entries.Count > 200 || zip.Entries.Sum(x => x.Length) > 20 * 1024 * 1024) throw new InvalidOperationException("Workbook is too large.");
                var shared = zip.GetEntry("xl/sharedStrings.xml");
                var strings = shared == null ? new List<string>() : OpeningXml(shared).Descendants(n + "si").Select(x => string.Concat(x.Descendants(n + "t").Select(y => y.Value))).ToList();
                var rows = OpeningXml(zip.GetEntry("xl/worksheets/sheet1.xml")).Descendants(n + "row").ToList();
                if (rows.Count > 2001) throw new InvalidOperationException("Maximum 2,000 data rows per upload.");
                bool header = false;
                foreach (var row in rows)
                {
                    var cells = new Dictionary<string, string>();
                    foreach (var c in row.Elements(n + "c"))
                    {
                        string column = new string(((string)c.Attribute("r") ?? "").TakeWhile(char.IsLetter).ToArray());
                        if (!new[] { "A", "B", "C", "D" }.Contains(column)) continue;
                        if (c.Element(n + "f") != null) throw new InvalidOperationException("Formulas are not allowed. Paste values only.");
                        string value = (string)c.Element(n + "v") ?? "";
                        string type = (string)c.Attribute("t");
                        if (type == "s") { int index; if (!int.TryParse(value, out index) || index < 0 || index >= strings.Count) throw new InvalidOperationException("Invalid shared string."); value = strings[index]; }
                        else if (type == "inlineStr") value = string.Concat(c.Descendants(n + "t").Select(x => x.Value));
                        if (header && column == "A" && value != "" && type != "s" && type != "inlineStr" && type != "str") throw new InvalidOperationException("Barcode cells must be Text to preserve leading zeros.");
                        cells[column] = value.Trim();
                    }
                    Func<string, string> get = k => cells.ContainsKey(k) ? cells[k] : "";
                    if (cells.Values.All(string.IsNullOrWhiteSpace)) continue;
                    if (!header)
                    {
                        if (get("A") != "Barcode" || get("B") != "UOM_ID" || get("C") != "Quantity" || get("D") != "UnitCost") throw new InvalidOperationException("Use the downloaded template without changing column headers/order.");
                        header = true; continue;
                    }
                    int uom; decimal qty, cost; int number = (int?)row.Attribute("r") ?? 0;
                    if (get("A").Length == 0 || get("A").Length > 50 || !int.TryParse(get("B"), NumberStyles.None, OpeningCulture, out uom) || uom <= 0 ||
                        !decimal.TryParse(get("C"), NumberStyles.AllowDecimalPoint, OpeningCulture, out qty) || qty <= 0 || qty > 999999999m || decimal.Round(qty, 3) != qty ||
                        !decimal.TryParse(get("D"), NumberStyles.AllowDecimalPoint, OpeningCulture, out cost) || cost < 0 || cost > 999999999m || decimal.Round(cost, 3) != cost)
                    { page.Errors.Add("Row " + number + ": enter Barcode, positive UOM_ID/Quantity, and non-negative UnitCost; maximum 3 decimal places."); continue; }
                    page.Lines.Add(new OpeningStockLine { Row = number, Barcode = get("A"), Uomid = uom, Quantity = qty, UnitCost = cost });
                }
            }
        }

        private static byte[] CreateOpeningWorkbook()
        {
            using (var memory = new MemoryStream())
            {
                using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
                {
                    Action<string, string> put = (path, xml) => { using (var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false))) writer.Write(xml); };
                    put("[Content_Types].xml", "<Types xmlns='http://schemas.openxmlformats.org/package/2006/content-types'><Default Extension='rels' ContentType='application/vnd.openxmlformats-package.relationships+xml'/><Default Extension='xml' ContentType='application/xml'/><Override PartName='/xl/workbook.xml' ContentType='application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml'/><Override PartName='/xl/worksheets/sheet1.xml' ContentType='application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml'/><Override PartName='/xl/styles.xml' ContentType='application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml'/></Types>");
                    put("_rels/.rels", "<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='rId1' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument' Target='xl/workbook.xml'/></Relationships>");
                    put("xl/workbook.xml", "<workbook xmlns='http://schemas.openxmlformats.org/spreadsheetml/2006/main' xmlns:r='http://schemas.openxmlformats.org/officeDocument/2006/relationships'><sheets><sheet name='OpeningStock' sheetId='1' r:id='rId1'/></sheets></workbook>");
                    put("xl/_rels/workbook.xml.rels", "<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='rId1' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet' Target='worksheets/sheet1.xml'/><Relationship Id='rId2' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles' Target='styles.xml'/></Relationships>");
                    put("xl/styles.xml", "<styleSheet xmlns='http://schemas.openxmlformats.org/spreadsheetml/2006/main'><fonts count='1'><font><sz val='11'/><name val='Calibri'/></font></fonts><fills count='2'><fill><patternFill patternType='none'/></fill><fill><patternFill patternType='gray125'/></fill></fills><borders count='1'><border/></borders><cellStyleXfs count='1'><xf numFmtId='0' fontId='0' fillId='0' borderId='0'/></cellStyleXfs><cellXfs count='2'><xf numFmtId='0' fontId='0' fillId='0' borderId='0' xfId='0'/><xf numFmtId='49' fontId='0' fillId='0' borderId='0' xfId='0' applyNumberFormat='1'/></cellXfs></styleSheet>");
                    put("xl/worksheets/sheet1.xml", "<worksheet xmlns='http://schemas.openxmlformats.org/spreadsheetml/2006/main'><cols><col min='1' max='1' width='24' customWidth='1' style='1'/><col min='2' max='4' width='18' customWidth='1'/></cols><sheetData><row r='1'><c r='A1' t='inlineStr'><is><t>Barcode</t></is></c><c r='B1' t='inlineStr'><is><t>UOM_ID</t></is></c><c r='C1' t='inlineStr'><is><t>Quantity</t></is></c><c r='D1' t='inlineStr'><is><t>UnitCost</t></is></c></row></sheetData></worksheet>");
                }
                return memory.ToArray();
            }
        }
    }
}
