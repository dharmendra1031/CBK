using POS.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Web.Mvc;

namespace POS.Controllers
{
    public class SalesReturnController : Controller
    {
        private readonly POSDBMEntities db;

        public SalesReturnController()
        {
            db = new POSDBMEntities();
        }

        public ActionResult Index()
        {
            if (Session["UserName"] == null)
                return RedirectToAction("Index", "Home");

            string language = GetLanguage();
            SetLanguage(language);

            bool isAdmin = IsAdminUser();
            string storeCode = isAdmin ? string.Empty : GetLoginStoreCode();
            string storeName = string.Empty;
            int returnPosNo = GetSessionPosNo();
            int nextInvoiceNo = 0;

            if (!string.IsNullOrWhiteSpace(storeCode))
            {
                var store = db.POS_Stores_definition
                    .Where(x => x.Store_Code == storeCode)
                    .Select(x => new { x.Store_Code, x.Store_Name })
                    .FirstOrDefault();

                if (store != null)
                {
                    storeCode = Convert.ToString(store.Store_Code ?? string.Empty).Trim();
                    storeName = Convert.ToString(store.Store_Name ?? string.Empty).Trim();
                    nextInvoiceNo = GetNextInvoicePreview(storeCode, returnPosNo);
                }
            }

            var model = new SalesReturnPageViewModel
            {
                IsAdmin = isAdmin,
                Language = language,
                Currency = IsArabic(language) ? "د.ك" : "KD",
                StoreCode = storeCode,
                StoreName = storeName,
                ReturnPosNo = returnPosNo,
                NextReturnInvoiceNo = nextInvoiceNo,
                UserName = GetUserName(),
                Today = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
            };

            ViewBag.lang = language;
            ViewBag.PageName = "SalesReturn";
            return View(model);
        }

        [HttpGet]
        public JsonResult SearchStores(string search)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired. Please login again." }, JsonRequestBehavior.AllowGet);

            string term = Convert.ToString(search ?? string.Empty).Trim();
            IQueryable<POS_Stores_definition> query = db.POS_Stores_definition;

            if (!IsAdminUser())
            {
                string loginStore = GetLoginStoreCode();
                query = query.Where(x => x.Store_Code == loginStore);
            }
            else if (!string.IsNullOrWhiteSpace(term))
            {
                query = query.Where(x => x.Store_Code.Contains(term) || x.Store_Name.Contains(term));
            }

            var stores = query
                .OrderBy(x => x.Store_Code)
                .Take(100)
                .Select(x => new
                {
                    storeCode = x.Store_Code,
                    storeName = x.Store_Name
                })
                .ToList();

            return Json(new { success = true, stores = stores }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetReturnInfo(string storeCode, int returnPosNo)
        {
            string resolvedStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out resolvedStoreCode, out storeName, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            int resolvedPosNo;
            if (!TryResolveReturnPos(resolvedStoreCode, returnPosNo, out resolvedPosNo, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                success = true,
                storeCode = resolvedStoreCode,
                storeName = storeName,
                returnPosNo = resolvedPosNo,
                nextInvoiceNo = GetNextInvoicePreview(resolvedStoreCode, resolvedPosNo)
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult SearchInvoices(string storeCode, int? posNo, string search)
        {
            string resolvedStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out resolvedStoreCode, out storeName, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            int invoiceSearch;
            bool hasInvoiceSearch = int.TryParse(Convert.ToString(search), out invoiceSearch);
            string term = Convert.ToString(search ?? string.Empty).Trim();

            const string sql = @"
SELECT TOP (100)
    CAST(ISNULL(DM.Store_No, '') AS nvarchar(20)) AS StoreCode,
    CAST(ISNULL(DM.Ds_PosNo, 0) AS int) AS PosNo,
    CAST(ISNULL(DM.Ds_InvoiceNo, 0) AS int) AS InvoiceNo,
    CAST(ISNULL(DM.Ds_Date, '') AS nvarchar(30)) AS InvoiceDate,
    CAST(ISNULL(DM.Ds_CustName, '') AS nvarchar(250)) AS CustomerName,
    CAST(ISNULL(DM.Ds_Cashier, '') AS nvarchar(100)) AS Cashier,
CAST(
    CASE WHEN ABS(ISNULL(DM.Ds_Amount, 0))  - ABS(ISNULL(DM.DeliveryCharges, 0)) > 0
        THEN ABS(ISNULL(DM.Ds_Amount, 0))   - ABS(ISNULL(DM.DeliveryCharges, 0)) ELSE 0
    END
    AS decimal(18,3)
) AS InvoiceAmount,
    CAST(ISNULL(RA.ReturnedAmount, 0) AS decimal(18,3)) AS ReturnedAmount,
CAST(
    CASE
        WHEN
            ABS(ISNULL(DM.Ds_Amount, 0))
            - ABS(ISNULL(DM.DeliveryCharges, 0))
            - ISNULL(RA.ReturnedAmount, 0) > 0
        THEN
            ABS(ISNULL(DM.Ds_Amount, 0))
            - ABS(ISNULL(DM.DeliveryCharges, 0))
            - ISNULL(RA.ReturnedAmount, 0)
        ELSE 0
    END
    AS decimal(18,3)
) AS BalanceAmount
FROM dbo.POS_DayMast DM
OUTER APPLY
(
    SELECT SUM(ABS(ISNULL(RH.Ds_Amount, 0))) AS ReturnedAmount
    FROM dbo.POS_DayMast RH
    WHERE RH.Store_No = DM.Store_No
      AND RH.Pre_PosNo = DM.Ds_PosNo
      AND RH.Pre_InvoiceNo = DM.Ds_InvoiceNo
      AND ISNULL(RH.Ds_Cancel, 0) = 0
      AND ISNULL(RH.Ds_Amount, 0) < 0
) RA
WHERE DM.Store_No = @StoreCode
  AND ISNULL(DM.Ds_Amount, 0) > 0
  AND ISNULL(DM.Ds_Cancel, 0) = 0
  AND (@PosNo IS NULL OR DM.Ds_PosNo = @PosNo)
  AND
  (
      @Search = ''
      OR CAST(DM.Ds_InvoiceNo AS nvarchar(30)) LIKE '%' + @Search + '%'
      OR ISNULL(DM.Ds_CustName, '') LIKE '%' + @Search + '%'
      OR ISNULL(DM.Ds_Cashier, '') LIKE '%' + @Search + '%'
  )
    AND ABS(ISNULL(DM.Ds_Amount, 0)) - ABS(ISNULL(DM.DeliveryCharges, 0))  - ISNULL(RA.ReturnedAmount, 0) > 0
  AND EXISTS
  (
      SELECT 1
      FROM dbo.POS_DayTran OD
      OUTER APPLY
      (
          SELECT SUM(ABS(ISNULL(RD.Ds_Qty, 0))) AS ReturnedQty
          FROM dbo.POS_DayMast RH
          INNER JOIN dbo.POS_DayTran RD
              ON RH.Store_No = RD.Store_No
             AND RH.Ds_PosNo = RD.Ds_PosNo
             AND RH.Ds_InvoiceNo = RD.Ds_InvoiceNo
          WHERE RH.Store_No = OD.Store_No
            AND RH.Pre_PosNo = OD.Ds_PosNo
            AND RH.Pre_InvoiceNo = OD.Ds_InvoiceNo
            AND ISNULL(RH.Ds_Cancel, 0) = 0
            AND ISNULL(RH.Ds_Amount, 0) < 0
            AND ISNULL(RD.Ds_Rate, 0) < 0
            AND
            (
                ISNULL(RD.tran_tr, 0) = ISNULL(OD.Sno, 0)
                OR
                (
                    ISNULL(RD.tran_tr, 0) = 0
                    AND LTRIM(RTRIM(ISNULL(RD.Ds_BarCode, ''))) = LTRIM(RTRIM(ISNULL(OD.Ds_BarCode, '')))
                    AND ISNULL(RD.UOM_ID, 0) = ISNULL(OD.UOM_ID, 0)
                )
            )
      ) ORQ
      WHERE OD.Store_No = DM.Store_No
        AND OD.Ds_PosNo = DM.Ds_PosNo
        AND OD.Ds_InvoiceNo = DM.Ds_InvoiceNo
        AND ISNULL(OD.Ds_Rate, 0) > 0
        AND ABS(ISNULL(OD.Ds_Qty, 0)) - ISNULL(ORQ.ReturnedQty, 0) > 0
  )
ORDER BY ISNULL(DM.Ds_DateNo, 0) DESC, DM.Ds_InvoiceNo DESC;";

            var rows = db.Database.SqlQuery<SalesReturnInvoiceSearchRow>(
                sql,
                new SqlParameter("@StoreCode", resolvedStoreCode),
                new SqlParameter("@PosNo", posNo.HasValue && posNo.Value > 0 ? (object)posNo.Value : DBNull.Value),
                new SqlParameter("@Search", hasInvoiceSearch ? invoiceSearch.ToString(CultureInfo.InvariantCulture) : term)
            ).ToList();

            return Json(new { success = true, invoices = rows }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetOriginalInvoice(string storeCode, int originalPosNo, int originalInvoiceNo)
        {
            string resolvedStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out resolvedStoreCode, out storeName, out error))
                return Json(new { success = false, message = error }, JsonRequestBehavior.AllowGet);

            if (originalPosNo <= 0 || originalInvoiceNo <= 0)
                return Json(new { success = false, message = "Enter valid original POS and invoice number." }, JsonRequestBehavior.AllowGet);

            SalesReturnHeaderDbRow header = LoadOriginalHeader(resolvedStoreCode, originalPosNo, originalInvoiceNo, false);
            if (header == null)
                return Json(new { success = false, message = "Original sales invoice not found, cancelled, or it is already a return invoice." }, JsonRequestBehavior.AllowGet);

            List<SalesReturnLineViewModel> lines = LoadOriginalLines(resolvedStoreCode, originalPosNo, originalInvoiceNo, false);
            ApplyInvoiceDiscount(header, lines);

            var available = lines.Where(x => x.BalanceQty > 0).OrderBy(x => x.SourceSno).ToList();
            if (available.Count == 0)
                return Json(new { success = false, message = "This invoice is fully returned. No quantity is available for return." }, JsonRequestBehavior.AllowGet);

            var model = new SalesReturnInvoiceViewModel
            {
                StoreCode = header.StoreCode,
                PosNo = header.PosNo,
                InvoiceNo = header.InvoiceNo,
                InvoiceDate = header.InvoiceDate,
                InvoiceTime = header.InvoiceTime,
                Cashier = header.Cashier,
                CustomerCode = header.CustomerCode,
                CustomerName = header.CustomerName,
                PaymentMode = header.PaymentMode,
                InvoiceAmount = header.InvoiceAmount,
                PreviouslyRefundedAmount = header.PreviouslyRefundedAmount,
                RefundableAmount = Math.Max(0, Math.Round(header.InvoiceAmount - header.PreviouslyRefundedAmount, 3)),
                Items = available
            };

            return Json(new { success = true, invoice = model }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Save(SalesReturnSaveRequest model)
        {
            if (Session["UserName"] == null)
                return Json(new { success = false, message = "Session expired. Please login again." });

            if (model == null)
                return Json(new { success = false, message = "Invalid sales return data." });

            string resolvedStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(model.StoreCode, out resolvedStoreCode, out storeName, out error))
                return Json(new { success = false, message = error });

            int returnPosNo;
            if (!TryResolveReturnPos(resolvedStoreCode, model.ReturnPosNo, out returnPosNo, out error))
                return Json(new { success = false, message = error });

            if (model.OriginalPosNo <= 0 || model.OriginalInvoiceNo <= 0)
                return Json(new { success = false, message = "Select a valid original invoice." });

            if (!ValidateReturnApproval(model.ApprovalPassword, out error))
                return Json(new { success = false, message = error });

            string refundMode = string.Equals(model.RefundMode, "KNET", StringComparison.OrdinalIgnoreCase)
                ? "KNET"
                : "CASH";

            var requestedItems = (model.Items ?? new List<SalesReturnSaveItemRequest>())
                .Where(x => x != null && x.SourceSno > 0 && x.ReturnQty > 0)
                .GroupBy(x => x.SourceSno)
                .Select(x => new SalesReturnSaveItemRequest
                {
                    SourceSno = x.Key,
                    ReturnQty = Math.Round(x.Sum(y => y.ReturnQty), 3)
                })
                .ToList();

            if (requestedItems.Count == 0)
                return Json(new { success = false, message = "Enter return quantity for at least one item." });

            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    db.Database.CommandTimeout = 120;
                    db.Database.ExecuteSqlCommand("EXEC dbo.usp_InventoryBegin;");

                    SalesReturnHeaderDbRow header = LoadOriginalHeader(
                        resolvedStoreCode,
                        model.OriginalPosNo,
                        model.OriginalInvoiceNo,
                        true);

                    if (header == null)
                        throw new InvalidOperationException("Original sales invoice not found, cancelled, or it is not valid for return.");

                    List<SalesReturnLineViewModel> sourceLines = LoadOriginalLines(
                        resolvedStoreCode,
                        model.OriginalPosNo,
                        model.OriginalInvoiceNo,
                        true);

                    ApplyInvoiceDiscount(header, sourceLines);
                    var sourceBySno = sourceLines.ToDictionary(x => x.SourceSno);
                    var validatedLines = new List<ValidatedReturnLine>();

                    foreach (SalesReturnSaveItemRequest requested in requestedItems)
                    {
                        SalesReturnLineViewModel source;
                        if (!sourceBySno.TryGetValue(requested.SourceSno, out source))
                            throw new InvalidOperationException("One selected invoice item was not found. Reload the invoice and try again.");

                        if (requested.ReturnQty <= 0)
                            throw new InvalidOperationException("Return quantity must be greater than zero.");

                        if (requested.ReturnQty > source.BalanceQty)
                        {
                            throw new InvalidOperationException(
                                "Return quantity cannot exceed available quantity for " +
                                (!string.IsNullOrWhiteSpace(source.ItemNameEng) ? source.ItemNameEng : source.Barcode) +
                                ". Available: " + source.BalanceQty.ToString("0.000", CultureInfo.InvariantCulture));
                        }

                        decimal lineAmount = Math.Round(requested.ReturnQty * source.UnitPrice, 3);
                        decimal lineCost = Math.Round(requested.ReturnQty * source.UnitCost, 3);

                        validatedLines.Add(new ValidatedReturnLine
                        {
                            Source = source,
                            ReturnQty = requested.ReturnQty,
                            ReturnUnitPrice = source.UnitPrice,
                            RefundAmount = lineAmount,
                            ReturnCost = lineCost
                        });
                    }

                    decimal refundTotal = Math.Round(validatedLines.Sum(x => x.RefundAmount), 3);
                    decimal costTotal = Math.Round(validatedLines.Sum(x => x.ReturnCost), 3);
                    decimal refundableBalance = Math.Max(0, Math.Round(header.InvoiceAmount - header.PreviouslyRefundedAmount, 3));

                    bool completesInvoice = sourceLines
                        .Where(x => x.BalanceQty > 0)
                        .All(x => requestedItems.Any(r =>
                            r.SourceSno == x.SourceSno &&
                            r.ReturnQty >= x.BalanceQty));

                    // Keep the final full-return invoice exactly equal to the remaining
                    // refundable header balance. This removes 0.001 rounding residues
                    // caused by invoice-level discount allocation across several lines.
                    if (completesInvoice && validatedLines.Count > 0 && refundTotal != refundableBalance)
                    {
                        ValidatedReturnLine lastLine = validatedLines[validatedLines.Count - 1];
                        decimal adjustedLastAmount = Math.Round(
                            lastLine.RefundAmount + (refundableBalance - refundTotal),
                            3);

                        if (adjustedLastAmount <= 0)
                            throw new InvalidOperationException("Invoice refund balance is inconsistent with the remaining return quantity.");

                        lastLine.RefundAmount = adjustedLastAmount;
                        lastLine.ReturnUnitPrice = Math.Round(adjustedLastAmount / lastLine.ReturnQty, 6);
                        refundTotal = refundableBalance;
                    }

                    if (refundTotal <= 0)
                        throw new InvalidOperationException("Refund amount must be greater than zero.");

                    if (refundTotal > refundableBalance)
                    {
                        throw new InvalidOperationException(
                            "Refund amount exceeds invoice refundable balance. Available refund: " +
                            refundableBalance.ToString("0.000", CultureInfo.InvariantCulture));
                    }

                    int returnInvoiceNo = AllocateNextInvoiceNo(resolvedStoreCode, returnPosNo);
                    int shiftNo = GetShiftNo(resolvedStoreCode, returnPosNo);
                    string cashier = GetUserName();
                    DateTime now = DateTime.Now;
                    string date = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    string time = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                    int dateNo = int.Parse(now.ToString("yyyyMMdd", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

                    int lineNo = 1;
                    foreach (ValidatedReturnLine line in validatedLines)
                    {
                        SalesReturnLineViewModel source = line.Source;

                        db.Database.ExecuteSqlCommand(@"
INSERT INTO dbo.POS_DayTran
(
    Sno, Ds_PosNo, Ds_InvoiceNo, Ds_Date, Ds_Time, Ds_DateNo,
    Ds_Rate, Ds_Qty, Ds_Total, Ds_Cashier, Ds_BarCode, Ds_ProdID,
    Transfer_State, sup_no, group_code, Ds_PName, ProfitPer, Ds_CustCode,
    Ds_Zno, Ds_Zflag, tran_tr, Ds_Cost, IUC_ID, Store_No, UOM_ID,
    Packing, SUPP_CODE, SUPP_NAME, Product_CostPrice, Ds_RetFlag, Ds_PnameEng
)
VALUES
(
    @Sno, @PosNo, @InvoiceNo, @Date, @Time, @DateNo,
    @Rate, @Qty, @Total, @Cashier, @Barcode, @ProductNo,
    0, @SupplierCode, @GroupCode, @ItemNameArb, @ProfitPer, @CustomerCode,
    @ShiftNo, 0, @SourceSno, @Cost, @IucId, @StoreCode, @UomId,
    @Packing, @SupplierCode, @SupplierName, @ProductCostPrice, 0, @ItemNameEng
);",
                            new SqlParameter("@Sno", lineNo),
                            new SqlParameter("@PosNo", returnPosNo),
                            new SqlParameter("@InvoiceNo", returnInvoiceNo),
                            new SqlParameter("@Date", date),
                            new SqlParameter("@Time", time),
                            new SqlParameter("@DateNo", dateNo),
                            new SqlParameter("@Rate", -Math.Abs(line.ReturnUnitPrice)),
                            new SqlParameter("@Qty", Convert.ToDouble(line.ReturnQty)),
                            new SqlParameter("@Total", -Math.Abs(line.RefundAmount)),
                            new SqlParameter("@Cashier", cashier),
                            new SqlParameter("@Barcode", source.Barcode ?? string.Empty),
                            new SqlParameter("@ProductNo", source.ProductNo ?? string.Empty),
                            new SqlParameter("@SupplierCode", source.SupplierCode ?? string.Empty),
                            new SqlParameter("@GroupCode", source.GroupCode ?? string.Empty),
                            new SqlParameter("@ItemNameArb", source.ItemNameArb ?? string.Empty),
                            new SqlParameter("@ProfitPer", source.ProfitPer),
                            new SqlParameter("@CustomerCode", header.CustomerCode),
                            new SqlParameter("@ShiftNo", shiftNo),
                            new SqlParameter("@SourceSno", source.SourceSno),
                            new SqlParameter("@Cost", -Math.Abs(line.ReturnCost)),
                            new SqlParameter("@IucId", source.IucId),
                            new SqlParameter("@StoreCode", resolvedStoreCode),
                            new SqlParameter("@UomId", source.UomId),
                            new SqlParameter("@Packing", source.Packing ?? string.Empty),
                            new SqlParameter("@SupplierName", source.SupplierName ?? string.Empty),
                            new SqlParameter("@ProductCostPrice", -Math.Abs(line.ReturnCost)),
                            new SqlParameter("@ItemNameEng", source.ItemNameEng ?? string.Empty));

                        db.Database.ExecuteSqlCommand(@"
INSERT INTO dbo.POS_Stock
(
    Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
    SalesReturn, StockQty, Store_Code,Store_Name
)
VALUES
(
    N'Sale Return', @ItemCode, @InvoiceNo, @TranDate, @UomId,
    @Qty, @Qty, @StoreCode , @StoreName
);",
                            new SqlParameter("@ItemCode", source.Barcode ?? string.Empty),
                            new SqlParameter("@InvoiceNo", returnInvoiceNo),
                            new SqlParameter("@TranDate", date),
                            new SqlParameter("@UomId", source.UomId),
                            new SqlParameter("@Qty", Convert.ToDouble(line.ReturnQty)),
                            //new SqlParameter("@StoreCode", resolvedStoreCode))
                        new SqlParameter("@StoreCode", SqlDbType.NVarChar, 64)
                        {
                            Value = resolvedStoreCode
                        },
                         new SqlParameter("@StoreName", SqlDbType.NVarChar, 250)

                         {
                             Value = storeName ?? string.Empty
                         });


                        lineNo++;
                    }

                    decimal cashRefund = refundMode == "CASH" ? -refundTotal : 0;
                    decimal cardRefund = refundMode == "KNET" ? -refundTotal : 0;

                    db.Database.ExecuteSqlCommand(@"
INSERT INTO dbo.POS_DayMast
(
    Ds_PosNo, Ds_InvoiceNo, Ds_Date, Ds_Time, Ds_DateNo,
    Ds_CustCode, Ds_Amount, Ds_Amount1, Ds_Amount2, Ds_Cashier,
    Ds_PayMode, Ds_PayMode2, Ds_PayAmt, Ds_Change, Ds_CustBalance,
    Ds_Shift, Ds_Cancel, Ds_ZFlag, Ds_ZNo, Transfer_State, Navart,
    Ds_Cash, Ds_Knet, Ds_Visa, Ds_Master, Ds_AmEx, Ds_Coupon,
    Ds_RetAmt, Ds_Barcode, Store_No, Ds_CustName,
    Pre_PosNo, Pre_InvoiceNo, Ds_CostAmount
)
VALUES
(
    @PosNo, @InvoiceNo, @Date, @Time, @DateNo,
    @CustomerCode, @Amount, @Amount1, @Amount2, @Cashier,
    @PayMode, '', @PayAmount, 0, 0,
    @ShiftNo, 0, 0, @ShiftNo, '0', 0,
    @Cash, @Knet, 0, 0, 0, 0,
    @ReturnAmount, @Barcode, @StoreCode, @CustomerName,
    @OriginalPosNo, @OriginalInvoiceNo, @CostAmount
);",
                        new SqlParameter("@PosNo", returnPosNo),
                        new SqlParameter("@InvoiceNo", returnInvoiceNo),
                        new SqlParameter("@Date", date),
                        new SqlParameter("@Time", time),
                        new SqlParameter("@DateNo", dateNo),
                        new SqlParameter("@CustomerCode", header.CustomerCode),
                        new SqlParameter("@Amount", -refundTotal),
                        new SqlParameter("@Amount1", cashRefund),
                        new SqlParameter("@Amount2", cardRefund),
                        new SqlParameter("@Cashier", cashier),
                        new SqlParameter("@PayMode", refundMode),
                        new SqlParameter("@PayAmount", -refundTotal),
                        new SqlParameter("@ShiftNo", shiftNo),
                        new SqlParameter("@Cash", cashRefund),
                        new SqlParameter("@Knet", cardRefund),
                        new SqlParameter("@ReturnAmount", refundTotal),
                        new SqlParameter("@Barcode", dateNo.ToString(CultureInfo.InvariantCulture) + returnInvoiceNo.ToString(CultureInfo.InvariantCulture)),
                        new SqlParameter("@StoreCode", resolvedStoreCode),
                        new SqlParameter("@CustomerName", header.CustomerName ?? string.Empty),
                        new SqlParameter("@OriginalPosNo", model.OriginalPosNo),
                        new SqlParameter("@OriginalInvoiceNo", model.OriginalInvoiceNo),
                        new SqlParameter("@CostAmount", -Math.Abs(costTotal)));

                    foreach (ValidatedReturnLine line in validatedLines)
                    {
                        db.Database.ExecuteSqlCommand(@"
UPDATE O
SET O.Ds_RetFlag =
    CASE WHEN ABS(ISNULL(O.Ds_Qty, 0)) <= ISNULL(RQ.ReturnedQty, 0)
         THEN 1 ELSE 0 END
FROM dbo.POS_DayTran O
OUTER APPLY
(
    SELECT SUM(ABS(ISNULL(RD.Ds_Qty, 0))) AS ReturnedQty
    FROM dbo.POS_DayMast RH
    INNER JOIN dbo.POS_DayTran RD
        ON RH.Store_No = RD.Store_No
       AND RH.Ds_PosNo = RD.Ds_PosNo
       AND RH.Ds_InvoiceNo = RD.Ds_InvoiceNo
    WHERE RH.Store_No = O.Store_No
      AND RH.Pre_PosNo = O.Ds_PosNo
      AND RH.Pre_InvoiceNo = O.Ds_InvoiceNo
      AND ISNULL(RH.Ds_Cancel, 0) = 0
      AND ISNULL(RH.Ds_Amount, 0) < 0
      AND ISNULL(RD.Ds_Rate, 0) < 0
      AND
      (
          ISNULL(RD.tran_tr, 0) = ISNULL(O.Sno, 0)
          OR
          (
              ISNULL(RD.tran_tr, 0) = 0
              AND LTRIM(RTRIM(ISNULL(RD.Ds_BarCode, ''))) = LTRIM(RTRIM(ISNULL(O.Ds_BarCode, '')))
              AND ISNULL(RD.UOM_ID, 0) = ISNULL(O.UOM_ID, 0)
          )
      )
) RQ
WHERE O.Store_No = @StoreCode
  AND O.Ds_PosNo = @OriginalPosNo
  AND O.Ds_InvoiceNo = @OriginalInvoiceNo
  AND O.Sno = @SourceSno;",
                            new SqlParameter("@StoreCode", resolvedStoreCode),
                            new SqlParameter("@OriginalPosNo", model.OriginalPosNo),
                            new SqlParameter("@OriginalInvoiceNo", model.OriginalInvoiceNo),
                            new SqlParameter("@SourceSno", line.Source.SourceSno));
                    }

                    db.Database.ExecuteSqlCommand(@"
UPDATE dbo.POS_AppSetup
SET LastInv = @InvoiceNo
WHERE store_code = @StoreCode
  AND PosNo = @PosNo;",
                        new SqlParameter("@InvoiceNo", returnInvoiceNo),
                        new SqlParameter("@StoreCode", resolvedStoreCode),
                        new SqlParameter("@PosNo", returnPosNo));

                    if (header.CustomerCode > 0)
                    {
                        db.Database.ExecuteSqlCommand(@"
UPDATE dbo.POS_ShareHolder
SET Purchaseamt =
    CASE WHEN ISNULL(Purchaseamt, 0) - @RefundAmount < 0
         THEN 0
         ELSE ISNULL(Purchaseamt, 0) - @RefundAmount
    END
WHERE Custno = @CustomerCode;",
                            new SqlParameter("@RefundAmount", refundTotal),
                            new SqlParameter("@CustomerCode", header.CustomerCode));
                    }


                    string printLayout = "A5";

                    try
                    {
                        printLayout = db.Database.SqlQuery<string>(@"
SELECT TOP 1 ISNULL(Layout, 'A5')
FROM dbo.POS_AppSetup
WHERE LTRIM(RTRIM(store_code)) = @StoreCode
  AND PosNo = @PosNo;",
                            new SqlParameter("@StoreCode", resolvedStoreCode),
                            new SqlParameter("@PosNo", returnPosNo)
                        ).FirstOrDefault();

                        if (string.IsNullOrWhiteSpace(printLayout))
                            printLayout = "A5";
                    }
                    catch
                    {
                        // Layout issue se saved return rollback nahi hoga.
                        printLayout = "A5";
                    }

                    bool isReceipt = !printLayout.Trim().Equals(
                        "A5",
                        StringComparison.OrdinalIgnoreCase
                    );

                    db.Database.ExecuteSqlCommand("EXEC dbo.usp_InventoryAssertChanged @Enforce=0;");
                    transaction.Commit();

                    return Json(new
                    {
                        success = true,
                        message = "Sales return saved successfully.",
                        returnInvoiceNo = returnInvoiceNo,
                        refundAmount = refundTotal,

                        printUrl = isReceipt
        ? Url.Action("OpenReceipt", "Sales", new
        {
            storeno = resolvedStoreCode,
            posno = returnPosNo,
            invno = returnInvoiceNo
        })
        : Url.Action("PrintReturnInvoiceA5", "SalesReturn", new
        {
            storeNo = resolvedStoreCode,
            posNo = returnPosNo,
            invoiceNo = returnInvoiceNo
        }),

                        isReceipt = isReceipt,

                        nextInvoiceNo =
        GetNextInvoicePreview(
            resolvedStoreCode,
            returnPosNo
        )
                    });

                    //return Json(new
                    //{
                    //    success = true,
                    //    message = "Sales return saved successfully.",
                    //    returnInvoiceNo = returnInvoiceNo,
                    //    refundAmount = refundTotal,
                    //    printUrl = Url.Action("PrintReturnInvoiceA5", "SalesReturn", new
                    //    {
                    //        storeCode = resolvedStoreCode,
                    //        returnPosNo = returnPosNo,
                    //        returnInvoiceNo = returnInvoiceNo
                    //    }),
                    //    nextInvoiceNo = GetNextInvoicePreview(resolvedStoreCode, returnPosNo)
                    //});
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = ex.Message });
                }
            }
        }

        [HttpGet]
        public ActionResult PrintReturnInvoiceA5(string storeCode, int returnPosNo, int returnInvoiceNo)
        {
            if (Session["UserName"] == null)
                return Content("Session expired. Please login again.");

            string resolvedStoreCode;
            string storeName;
            string error;
            if (!TryResolveStore(storeCode, out resolvedStoreCode, out storeName, out error))
                return Content(error);

            if (returnPosNo <= 0 || returnInvoiceNo <= 0)
                return Content("Invalid return invoice number.");

            const string sql = @"
SELECT
    CAST(ISNULL(DM.Store_No, '') AS nvarchar(20)) AS StoreCode,
    CAST(ISNULL(DM.Ds_PosNo, 0) AS int) AS ReturnPosNo,
    CAST(ISNULL(DM.Ds_InvoiceNo, 0) AS int) AS ReturnInvoiceNo,
    CAST(ISNULL(DM.Pre_PosNo, 0) AS int) AS OriginalPosNo,
    CAST(ISNULL(DM.Pre_InvoiceNo, 0) AS int) AS OriginalInvoiceNo,
    CAST(ISNULL(DM.Ds_Date, '') AS nvarchar(30)) AS ReturnDate,
    CAST(ISNULL(DM.Ds_Time, '') AS nvarchar(30)) AS ReturnTime,
    CAST(ISNULL(DM.Ds_Cashier, '') AS nvarchar(100)) AS Cashier,
    CAST(ISNULL(DM.Ds_CustName, '') AS nvarchar(250)) AS CustomerName,
    CAST(ISNULL(DM.Ds_PayMode, '') AS nvarchar(50)) AS RefundMode,
    CAST(ABS(ISNULL(DM.Ds_Amount, 0)) AS decimal(18,3)) AS RefundAmount,

    CAST(ISNULL(AP.CompanyName, '') AS nvarchar(250)) AS CompanyName,
    CAST(ISNULL(AP.CompanyNameArb, '') AS nvarchar(250)) AS CompanyNameArb,
    CAST(ISNULL(AP.BranchNameArb, '') AS nvarchar(250)) AS BranchNameArb,
    CAST(ISNULL(AP.Address1, '') AS nvarchar(500)) AS AddressEng,
    CAST(ISNULL(AP.AddressArb1, '') AS nvarchar(500)) AS AddressArb,
    CAST(ISNULL(AP.Phone, '') AS nvarchar(100)) AS Phone,
    CAST(ISNULL(AP.Whatsapp_no, '') AS nvarchar(100)) AS WhatsappNo,
    CAST(ISNULL(AP.Email, '') AS nvarchar(250)) AS Email,
    CAST(ISNULL(ASTUP.InvMes1, '') AS nvarchar(500)) AS InvoiceMessage1,
    CAST(ISNULL(ASTUP.InvMes2, '') AS nvarchar(500)) AS InvoiceMessage2,
    AP.Image1 AS LogoImage,
    AP.Image2 AS QrImage,

    CAST(ISNULL(DT.Sno, 0) AS int) AS SNo,
    CAST(ISNULL(DT.Ds_ProdID, '') AS nvarchar(50)) AS ProductNo,
    CAST(ISNULL(DT.Ds_BarCode, '') AS nvarchar(100)) AS Barcode,
    CAST(ISNULL(DT.Ds_PnameEng, '') AS nvarchar(250)) AS ItemNameEng,
    CAST(ISNULL(DT.Ds_PName, '') AS nvarchar(250)) AS ItemNameArb,
    CAST(ISNULL(U.UOM, '') AS nvarchar(100)) AS UomNameEng,
    CAST(ISNULL(U.UOM_AR, '') AS nvarchar(100)) AS UomNameArb,
    CAST(ABS(ISNULL(DT.Ds_Qty, 0)) AS decimal(18,3)) AS Qty,
    CAST((ISNULL(DT.Ds_Rate, 0)) AS decimal(18,3)) AS UnitPrice,
    CAST((ISNULL(DT.Ds_Total, 0)) AS decimal(18,3)) AS TotalAmount
FROM dbo.POS_DayMast DM
INNER JOIN dbo.POS_DayTran DT
    ON DM.Store_No = DT.Store_No
   AND DM.Ds_PosNo = DT.Ds_PosNo
   AND DM.Ds_InvoiceNo = DT.Ds_InvoiceNo
OUTER APPLY
(
    SELECT TOP (1)
        CompanyName, CompanyNameArb, BranchNameArb,
        Address1, AddressArb1, Phone, Whatsapp_no, Email,
        Image1, Image2
    FROM dbo.POS_AppCompany
    WHERE Store_Code = DM.Store_No
    ORDER BY PosNo
) AP
LEFT JOIN dbo.POS_AppSetup ASTUP
    ON DM.Store_No = ASTUP.store_code
   AND DM.Ds_PosNo = ASTUP.PosNo
LEFT JOIN dbo.POS_UOM U
    ON DT.UOM_ID = U.UOM_ID
WHERE DM.Store_No = @StoreCode
  AND DM.Ds_PosNo = @PosNo
  AND DM.Ds_InvoiceNo = @InvoiceNo
  AND ISNULL(DM.Ds_Amount, 0) < 0
ORDER BY DT.Sno;";

            List<SalesReturnPrintFlatRow> rows = db.Database.SqlQuery<SalesReturnPrintFlatRow>(
                sql,
                new SqlParameter("@StoreCode", resolvedStoreCode),
                new SqlParameter("@PosNo", returnPosNo),
                new SqlParameter("@InvoiceNo", returnInvoiceNo)
            ).ToList();

            if (rows.Count == 0)
                return Content("Sales return invoice not found.");

            SalesReturnPrintFlatRow first = rows[0];
            var model = new SalesReturnPrintViewModel
            {
                StoreCode = first.StoreCode,
                ReturnPosNo = first.ReturnPosNo,
                ReturnInvoiceNo = first.ReturnInvoiceNo,
                OriginalPosNo = first.OriginalPosNo,
                OriginalInvoiceNo = first.OriginalInvoiceNo,
                ReturnDate = first.ReturnDate,
                ReturnTime = first.ReturnTime,
                Cashier = first.Cashier,
                CustomerName = first.CustomerName,
                RefundMode = first.RefundMode,
                RefundAmount = first.RefundAmount,
                CompanyName = first.CompanyName,
                CompanyNameArb = first.CompanyNameArb,
                BranchNameArb = first.BranchNameArb,
                AddressEng = first.AddressEng,
                AddressArb = first.AddressArb,
                Phone = first.Phone,
                WhatsappNo = first.WhatsappNo,
                Email = first.Email,
                InvoiceMessage1 = first.InvoiceMessage1,
                InvoiceMessage2 = first.InvoiceMessage2,
                LogoImage = first.LogoImage,
                QrImage = first.QrImage,
                Items = rows.Select(x => new SalesReturnPrintLineViewModel
                {
                    SNo = x.SNo,
                    ProductNo = x.ProductNo,
                    Barcode = x.Barcode,
                    ItemNameEng = x.ItemNameEng,
                    ItemNameArb = x.ItemNameArb,
                    UomNameEng = x.UomNameEng,
                    UomNameArb = x.UomNameArb,
                    Qty = x.Qty,
                    UnitPrice = x.UnitPrice,
                    TotalAmount = x.TotalAmount
                }).ToList()
            };

            Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            ViewBag.lang = GetLanguage();
            return View("SalesReturnInvoiceA5", model);
        }

        private SalesReturnHeaderDbRow LoadOriginalHeader(string storeCode, int posNo, int invoiceNo, bool lockRows)
        {
            string hint = lockRows ? " WITH (UPDLOCK, HOLDLOCK) " : " ";
            string sql = @"
SELECT TOP (1)
    CAST(ISNULL(DM.Store_No, '') AS nvarchar(20)) AS StoreCode,
    CAST(ISNULL(DM.Ds_PosNo, 0) AS int) AS PosNo,
    CAST(ISNULL(DM.Ds_InvoiceNo, 0) AS int) AS InvoiceNo,
    CAST(ISNULL(DM.Ds_Date, '') AS nvarchar(30)) AS InvoiceDate,
    CAST(ISNULL(DM.Ds_Time, '') AS nvarchar(30)) AS InvoiceTime,
    CAST(ISNULL(DM.Ds_Cashier, '') AS nvarchar(100)) AS Cashier,
    CAST(ISNULL(DM.Ds_CustCode, 0) AS int) AS CustomerCode,
    CAST(ISNULL(DM.Ds_CustName, '') AS nvarchar(250)) AS CustomerName,
    CAST(ISNULL(DM.Ds_PayMode, '') AS nvarchar(50)) AS PaymentMode,
CAST(CASE  WHEN ABS(ISNULL(DM.Ds_Amount, 0)) - ABS(ISNULL(DM.DeliveryCharges, 0)) > 0
     THEN ABS(ISNULL(DM.Ds_Amount, 0))  - ABS(ISNULL(DM.DeliveryCharges, 0)) ELSE 0
        END
    AS decimal(18,3)
) AS InvoiceAmount,  
    CAST(ISNULL(RA.ReturnedAmount, 0) AS decimal(18,3)) AS PreviouslyRefundedAmount
FROM dbo.POS_DayMast DM" + hint + @"
OUTER APPLY
(
    SELECT SUM(ABS(ISNULL(RH.Ds_Amount, 0))) AS ReturnedAmount
    FROM dbo.POS_DayMast RH" + hint + @"
    WHERE RH.Store_No = DM.Store_No
      AND RH.Pre_PosNo = DM.Ds_PosNo
      AND RH.Pre_InvoiceNo = DM.Ds_InvoiceNo
      AND ISNULL(RH.Ds_Cancel, 0) = 0
      AND ISNULL(RH.Ds_Amount, 0) < 0
) RA
WHERE DM.Store_No = @StoreCode
  AND DM.Ds_PosNo = @PosNo
  AND DM.Ds_InvoiceNo = @InvoiceNo
  AND ISNULL(DM.Ds_Cancel, 0) = 0
  AND ISNULL(DM.Ds_Amount, 0) > 0;";

            return db.Database.SqlQuery<SalesReturnHeaderDbRow>(
                sql,
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@PosNo", posNo),
                new SqlParameter("@InvoiceNo", invoiceNo)
            ).FirstOrDefault();
        }

        private List<SalesReturnLineViewModel> LoadOriginalLines(string storeCode, int posNo, int invoiceNo, bool lockRows)
        {
            string tranHint = lockRows ? " WITH (UPDLOCK, HOLDLOCK) " : " ";
            string mastHint = lockRows ? " WITH (UPDLOCK, HOLDLOCK) " : " ";
            string sql = @"
SELECT
    CAST(ISNULL(DT.Sno, 0) AS int) AS SourceSno,
    CAST(ISNULL(DT.Ds_ProdID, '') AS nvarchar(50)) AS ProductNo,
    CAST(ISNULL(DT.Ds_BarCode, '') AS nvarchar(100)) AS Barcode,
    CAST(ISNULL(DT.Ds_PnameEng, '') AS nvarchar(250)) AS ItemNameEng,
    CAST(ISNULL(DT.Ds_PName, '') AS nvarchar(250)) AS ItemNameArb,
    CAST(ISNULL(DT.UOM_ID, 0) AS int) AS UomId,
    CAST(ISNULL(U.UOM, '') AS nvarchar(100)) AS UomNameEng,
    CAST(ISNULL(U.UOM_AR, '') AS nvarchar(100)) AS UomNameArb,
    CAST(ISNULL(DT.Packing, '') AS nvarchar(50)) AS Packing,
    CAST(ABS(ISNULL(DT.Ds_Qty, 0)) AS decimal(18,3)) AS SoldQty,
    CAST(ISNULL(RQ.ReturnedQty, 0) AS decimal(18,3)) AS ReturnedQty,
    CAST(ABS(ISNULL(DT.Ds_Qty, 0)) - ISNULL(RQ.ReturnedQty, 0) AS decimal(18,3)) AS BalanceQty,
    CAST(CASE WHEN ISNULL(DT.ItemDiscountAmount,0)>0 AND ABS(ISNULL(DT.Ds_Qty,0))>0
              THEN ABS(DT.Ds_Total)/ABS(DT.Ds_Qty)
              ELSE ABS(ISNULL(DT.Ds_Rate,0)) END AS decimal(18,6)) AS UnitPrice,
    CAST(
        CASE WHEN ABS(ISNULL(DT.Ds_Qty, 0)) > 0
             THEN ABS(ISNULL(DT.Ds_Cost, ISNULL(DT.Product_CostPrice, 0))) / ABS(DT.Ds_Qty)
             ELSE 0 END
        AS decimal(18,6)) AS UnitCost,
    CAST(ISNULL(DT.group_code, '') AS nvarchar(50)) AS GroupCode,
    CAST(ISNULL(DT.SUPP_CODE, ISNULL(DT.sup_no, '')) AS nvarchar(50)) AS SupplierCode,
    CAST(ISNULL(DT.SUPP_NAME, '') AS nvarchar(250)) AS SupplierName,
    CAST(ISNULL(DT.ProfitPer, 0) AS int) AS ProfitPer,
    CAST(ISNULL(DT.IUC_ID, 0) AS int) AS IucId
FROM dbo.POS_DayTran DT" + tranHint + @"
LEFT JOIN dbo.POS_UOM U ON DT.UOM_ID = U.UOM_ID
OUTER APPLY
(
    SELECT SUM(ABS(ISNULL(RD.Ds_Qty, 0))) AS ReturnedQty
    FROM dbo.POS_DayMast RH" + mastHint + @"
    INNER JOIN dbo.POS_DayTran RD" + tranHint + @"
        ON RH.Store_No = RD.Store_No
       AND RH.Ds_PosNo = RD.Ds_PosNo
       AND RH.Ds_InvoiceNo = RD.Ds_InvoiceNo
    WHERE RH.Store_No = DT.Store_No
      AND RH.Pre_PosNo = DT.Ds_PosNo
      AND RH.Pre_InvoiceNo = DT.Ds_InvoiceNo
      AND ISNULL(RH.Ds_Cancel, 0) = 0
      AND ISNULL(RH.Ds_Amount, 0) < 0
      AND ISNULL(RD.Ds_Rate, 0) < 0
      AND
      (
          ISNULL(RD.tran_tr, 0) = ISNULL(DT.Sno, 0)
          OR
          (
              ISNULL(RD.tran_tr, 0) = 0
              AND LTRIM(RTRIM(ISNULL(RD.Ds_BarCode, ''))) = LTRIM(RTRIM(ISNULL(DT.Ds_BarCode, '')))
              AND ISNULL(RD.UOM_ID, 0) = ISNULL(DT.UOM_ID, 0)
          )
      )
) RQ
WHERE DT.Store_No = @StoreCode
  AND DT.Ds_PosNo = @PosNo
  AND DT.Ds_InvoiceNo = @InvoiceNo
  AND ISNULL(DT.Ds_Rate, 0) > 0
ORDER BY DT.Sno;";

            return db.Database.SqlQuery<SalesReturnLineViewModel>(
                sql,
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@PosNo", posNo),
                new SqlParameter("@InvoiceNo", invoiceNo)
            ).ToList();
        }

        private static void ApplyInvoiceDiscount(SalesReturnHeaderDbRow header, IList<SalesReturnLineViewModel> lines)
        {
            if (header == null || lines == null || lines.Count == 0)
                return;

            decimal gross = lines.Sum(x => Math.Round(x.SoldQty * x.UnitPrice, 6));
            decimal factor = gross > 0 ? header.InvoiceAmount / gross : 1;

            if (factor <= 0 || factor > 1)
                factor = 1;

            foreach (SalesReturnLineViewModel line in lines)
                line.UnitPrice = Math.Round(line.UnitPrice * factor, 6);
        }

        private int AllocateNextInvoiceNo(string storeCode, int posNo)
        {
            int lastInvoice = db.Database.SqlQuery<int>(@"
SELECT CAST(ISNULL(MAX(ISNULL(LastInv, 0)), 0) AS int)
FROM dbo.POS_AppSetup WITH (UPDLOCK, HOLDLOCK)
WHERE store_code = @StoreCode
  AND PosNo = @PosNo;",
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@PosNo", posNo)).FirstOrDefault();

            int maxSaved = db.Database.SqlQuery<int>(@"
SELECT CAST(ISNULL(MAX(ISNULL(Ds_InvoiceNo, 0)), 0) AS int)
FROM dbo.POS_DayMast WITH (UPDLOCK, HOLDLOCK)
WHERE Store_No = @StoreCode
  AND Ds_PosNo = @PosNo;",
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@PosNo", posNo)).FirstOrDefault();

            return Math.Max(lastInvoice, maxSaved) + 1;
        }

        private int GetNextInvoicePreview(string storeCode, int posNo)
        {
            if (string.IsNullOrWhiteSpace(storeCode) || posNo <= 0)
                return 0;

            int lastInvoice = db.Database.SqlQuery<int>(@"
SELECT CAST(ISNULL(MAX(ISNULL(LastInv, 0)), 0) AS int)
FROM dbo.POS_AppSetup
WHERE store_code = @StoreCode
  AND PosNo = @PosNo;",
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@PosNo", posNo)).FirstOrDefault();

            int maxSaved = db.Database.SqlQuery<int>(@"
SELECT CAST(ISNULL(MAX(ISNULL(Ds_InvoiceNo, 0)), 0) AS int)
FROM dbo.POS_DayMast
WHERE Store_No = @StoreCode
  AND Ds_PosNo = @PosNo;",
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@PosNo", posNo)).FirstOrDefault();

            return Math.Max(lastInvoice, maxSaved) + 1;
        }

        private int GetShiftNo(string storeCode, int posNo)
        {
            int shiftNo = db.Database.SqlQuery<int>(@"
SELECT CAST(ISNULL(MAX(ISNULL(Ds_Shift, 0)), 1) AS int)
FROM dbo.POS_DayMast
WHERE Store_No = @StoreCode
  AND Ds_PosNo = @PosNo;",
                new SqlParameter("@StoreCode", storeCode),
                new SqlParameter("@PosNo", posNo)).FirstOrDefault();

            return Math.Max(1, shiftNo);
        }

        private bool ValidateReturnApproval(string password, out string error)
        {
            error = string.Empty;
            if (IsAdminUser())
                return true;

            if (string.IsNullOrWhiteSpace(password))
            {
                error = "Supervisor return password is required.";
                return false;
            }

            string encrypted = Cryptography.Encrypt(password.Trim());
            bool valid = db.POS_Users.Any(x => x.Return_Pass == encrypted);
            if (!valid)
            {
                error = "Invalid supervisor return password.";
                return false;
            }

            return true;
        }

        private bool TryResolveStore(string requestedStoreCode, out string storeCode, out string storeName, out string error)
        {
            storeCode = string.Empty;
            storeName = string.Empty;
            error = string.Empty;

            if (Session["UserName"] == null)
            {
                error = "Session expired. Please login again.";
                return false;
            }

            storeCode = IsAdminUser()
                ? Convert.ToString(requestedStoreCode ?? string.Empty).Trim()
                : GetLoginStoreCode();

            if (string.IsNullOrWhiteSpace(storeCode))
            {
                error = IsAdminUser()
                    ? "Please select Store Code."
                    : "Login Store Code is missing. Please login again.";
                return false;
            }

            string localCode = storeCode;
            var store = db.POS_Stores_definition
                .Where(x => x.Store_Code == localCode)
                .Select(x => new { x.Store_Code, x.Store_Name })
                .FirstOrDefault();

            if (store == null)
            {
                error = "Invalid Store Code.";
                return false;
            }

            storeCode = Convert.ToString(store.Store_Code ?? string.Empty).Trim();
            storeName = Convert.ToString(store.Store_Name ?? string.Empty).Trim();
            return true;
        }

        private bool TryResolveReturnPos(string storeCode, int requestedPosNo, out int posNo, out string error)
        {
            error = string.Empty;
            posNo = IsAdminUser() ? requestedPosNo : GetSessionPosNo();
            var loaclposno = posNo;


            if (posNo <= 0)
            {
                error = "Enter valid Return POS No.";
                return false;
            }

            bool exists = db.POS_AppSetup.Any(x => x.store_code == storeCode && x.PosNo == loaclposno);
            if (!exists)
            {
                error = "POS No. " + posNo + " is not configured for Store " + storeCode + ".";
                return false;
            }

            return true;
        }

        private bool IsAdminUser()
        {
            string userType = Convert.ToString(Session["usertype"] ?? string.Empty).Trim();
            return User.IsInRole("Admin") ||
                   User.IsInRole("SuperAdmin") ||
                   userType.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                   userType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
        }

        private string GetLoginStoreCode()
        {
            string[] keys = { "StoreCode", "Storeno", "Store_No", "StoreNo" };
            foreach (string key in keys)
            {
                if (Session[key] != null)
                {
                    string value = Convert.ToString(Session[key]).Trim();
                    if (!string.IsNullOrWhiteSpace(value))
                        return value;
                }
            }
            return string.Empty;
        }

        private int GetSessionPosNo()
        {
            string[] keys = { "Posno", "POS_No", "PosNo" };
            foreach (string key in keys)
            {
                if (Session[key] == null)
                    continue;

                int value;
                if (int.TryParse(Convert.ToString(Session[key]), out value) && value > 0)
                    return value;
            }
            return 1;
        }

        private string GetUserName()
        {
            if (Session["UserName"] != null)
                return Convert.ToString(Session["UserName"]);
            return User != null && User.Identity != null ? User.Identity.Name : string.Empty;
        }

        private string GetLanguage()
        {
            if (Session["lang"] != null)
                return Convert.ToString(Session["lang"]);
            if (Session["Language"] != null)
                return Convert.ToString(Session["Language"]);
            return "en";
        }

        private void SetLanguage(string language)
        {
            language = IsArabic(language)
        ? "arb"
        : "en";
            if (string.IsNullOrWhiteSpace(language))
                language = "en";

            string cultureName = IsArabic(language) ? "arb" : language;
            try
            {
                Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);
                Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
            }
            catch
            {
                Thread.CurrentThread.CurrentUICulture = new CultureInfo("en");
                Thread.CurrentThread.CurrentCulture = new CultureInfo("en");
            }

            Session["lang"] = language;
            ViewBag.lang = language;


            
        }

        private static bool IsArabic(string language)
        {
            return string.Equals(language, "ar", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(language, "arb", StringComparison.OrdinalIgnoreCase);
        }

        private sealed class ValidatedReturnLine
        {
            public SalesReturnLineViewModel Source { get; set; }
            public decimal ReturnQty { get; set; }
            public decimal ReturnUnitPrice { get; set; }
            public decimal RefundAmount { get; set; }
            public decimal ReturnCost { get; set; }
        }
    }
}
