# CBK — Software Requirements Specification (SRS)

**Project:** Stock Transfer & Purchase Receiving System  
**Source:** [Stock_Transfer_SRS_Developer_2_Day](https://docs.google.com/document/d/1rEBQUjV6qTLCPXloyEsxaRhYpnfv3zgXfiay0XJknoE/edit?usp=drivesdk)  
**Reviewed:** 2026-11-02  
**Target:** ASP.NET Core MVC + SQL Server (default), Oracle Database (alternative provider)  
**Authority:** Original Google Doc controls business requirements; differences and unresolved details are explicitly identified below.

## 1. Objective

Manage multiple locations with **exactly one Main Location**, suppliers, categories, brands, units and items, opening stock, purchase orders, partial/full receiving, stock by location, and controlled transfers from the Main Location to another location.

```text
Masters -> Opening Stock -> Purchase Order -> Receiving
-> Main Location Stock -> Transfer Request -> Admin Approval
-> User Clicks Transfer -> Destination Stock -> Dashboard / Reports
```

## 2. Roles

| Capability | Admin | User | Viewer |
| --- | --- | --- | --- |
| Master setup | Yes | No | No |
| Create purchase orders | Yes | Yes | No |
| Record receiving | Yes | Yes | No |
| View inventory | Yes | Yes | Reports only |
| Request transfer | Yes | Yes | No |
| Approve/reject transfer | Yes | No | No |
| Execute approved transfer | Yes | Yes | No |
| View dashboard | Yes | As permitted | Yes |
| View reports | All | Permitted reports | Yes |

Authorization must be checked server-side. All user, role and domain primary keys are numeric and database generated.

## 3. Location Master

- **Location Code:** system-generated, required (e.g. `LOC001`).
- **Name:** English name required.
- **Arabic Name:** required, requested automatic fill.
- **Main Location:** Yes/No; exactly one main location must exist for transactions.
- **Status:** Active / Inactive.
- Inactive destination locations are excluded from transfer selection.
- Every transfer originates at the Main Location; the user cannot change its source location.

## 4. Supplier Master

- **Supplier Code:** automatic sequential display code (e.g. `0001`, `0002`).
- **Supplier English Name:** required.
- **Supplier Arabic Name:** required, requested automatic fill.
- **Mobile:** optional.
- **Email:** optional.
- **Status:** Active / Inactive.
- **Supplier is selected in Purchase Order only.** Do not add SupplierId or Supplier field to Item Master.

## 5. Category, Brand and Unit

- Category: Category Code, English Name, Arabic Name, Status.
- Brand: Brand Code, English Name, Arabic Name, Status.
- Unit: initial entries are `CTN`, `PKT`, `PCS`.

## 6. Item Master

| Field | Required? |
| --- | --- |
| Item Code | Yes, unique |
| English Item Name | Yes |
| Arabic Item Name | As required; auto-fill requested |
| Category | Yes |
| Brand | No |
| Unit | Yes |
| Status | Yes |

No supplier link in Item Master.

## 7. Opening Stock

- Opening stock is entered for the Main Location.
- Original SRS permits saving when **Item Code, Item Name, Quantity, Cost or Sale** are blank.
- Cost and Sale are optional; do not silently replace missing prices with zero.
- Design clarification: incomplete opening-stock lines can be saved as **drafts**; they must not post stock without a valid Item and Quantity. This preserves the "save blank" requirement without creating inventory with no item.

## 8. Purchase Order (PO)

**Header:** PO No (manual, required, unique); PO Date (required); Supplier Code/Name (required, loaded from Supplier Master); Remarks (optional).

**Lines:** Item (required); Quantity (required); Cost (optional); Sale (optional).

- PO can be saved with blank Cost/Sale.
- Duplicate manually entered PO No must be rejected by a database unique constraint.
- Supplier is associated to the PO header, not to each Item Master record.

## 9. Purchase Receiving

- User selects/binds an existing PO or enters PO No and loads it.
- Receiving No is generated automatically.
- Receiving Date is required; Supplier comes from the PO.
- Remarks optional.
- Receiving Quantity required per receiving line.
- Cost and Sale optional per receiving line.
- Multiple receiving transactions against the same PO are permitted.
- Example: PO Qty 100; receive 40 -> `Partially Received`; receive 60 -> `Fully Received`.
- Successful receiving increases the **Main Location** stock. Re-saving or retrying the same receiving must not post stock twice.

## 10. Stock

Main location stock is calculated as:

```text
Opening Quantity + Received Quantity - Completed Transfer Out Quantity
```

Destination stock increases only after a transfer is executed. Track inventory at Location + Item level and record every posted movement with transaction types `OPENING`, `RECEIVING`, `TRANSFER_OUT`, `TRANSFER_IN`.

## 11. Stock Transfer Request

- From Location: automatically the Main Location, read-only.
- To Location: required active location, different from Main Location.
- Item: required.
- Available Stock: display-only current Main stock.
- Transfer Quantity: required.
- Unit: populated from Item Master.
- Remarks: optional.
- Saving creates **Pending Approval**, with **no stock reduction**.

## 12. Approval and execution

1. User saves request: `Pending Approval`. SMS is sent to Admin.
2. Admin reviews Transfer No, From/To, Item and Quantity.
3. Admin clicks Approve or Reject.
4. Approve -> `Approved`; SMS to user. **No stock movement yet**.
5. Reject -> `Rejected`; **no stock movement**.
6. User clicks **Transfer** on an approved request.
7. At execution time, validate that Main Location currently has sufficient stock.
8. In one database transaction: deduct Main stock, credit destination stock, record both ledger movements and mark `Transferred`.

States: `Pending Approval`, `Approved`, `Rejected`, `Transferred`.

Example: Main 120 / destination 0; executing Qty 30 -> Main 90 / destination 30.

Important invariants:
- Do not update quantities on request or approval.
- Check availability at execution, not just on request.
- Block duplicate execution and negative Main balance.
- Transfer-out, transfer-in and status change must commit or roll back together.

## 13. Dashboard

Minimum KPI cards:
1. Total Locations
2. Total Suppliers
3. Total Items
4. Main Location Stock Items
5. Pending Purchase Orders
6. Pending Receivings
7. Pending Transfer Requests
8. Approved Transfers
9. Today's Receiving
10. Today's Transfer
11. Low Stock Items

## 14. Reports

| Report | Filters | Columns / Measures |
| --- | --- | --- |
| Stock Report | Location, Item, Category, Brand, Date | Opening Qty, Received Qty, Transferred Qty, Current Qty |
| Opening Stock Report | Date, Item, Category | Opening stock details |
| Purchase Order Report | Date range, Supplier, PO No, Status | PO, Supplier, Item, Qty, Cost, Sale, Status |
| Receiving Report | Date range, Supplier, PO No, Item | Receiving No, PO, Ordered Qty, Received Qty, Cost, Sale |
| Transfer Report | Date, From/To, Item, Status, Transfer No | Qty, Status, Approved By/Date, Transfer Date |
| Location-wise Stock | Location, Item, Category | Item quantities by location |
| Supplier-wise Purchase | Supplier, Date, PO No | Supplier purchase summary |

Reports must not double count movements from multiple partial receivings or transfer details.

## 15. Database tables (from SRS)

`LocationMaster`, `SupplierMaster`, `CategoryMaster`, `BrandMaster`, `UnitMaster`, `ItemMaster`, `OpeningStock`, `OpeningStockDetail`, `PurchaseOrder`, `PurchaseOrderDetail`, `Receiving`, `ReceivingDetail`, `Stock`, `StockTransaction`, `StockTransfer`, `StockTransferDetail`.

Authentication tables are required in addition to the above.

**Platform rule:** SQL Server is the default database; Oracle Database must also be supported by the same application, using a configurable EF Core provider and separate provider-specific migrations. Primary keys map to C# `long`: SQL Server `BIGINT IDENTITY`, Oracle `NUMBER(19)` identity. Human-readable codes and PO numbers are not primary keys. No UUID/GUID IDs.

## 16. SMS workflow

```text
Request Saved -> Admin SMS -> Admin Approves -> User SMS
-> User Executes Transfer -> Stock Updated
```

Implement SMS as a replaceable small service; provider and mobile format are configuration decisions. SMS failure must not leave stock partially updated.

## 17. SRS validations / acceptance tests

- [ ] Only one Main Location exists for posting transactions.
- [ ] Inactive destination cannot receive a transfer.
- [ ] Supplier Code and Location Code are unique, generated values.
- [ ] Item Code is unique.
- [ ] PO No is manually provided, required and unique.
- [ ] PO saves with nullable Cost and Sale.
- [ ] Receiving saves with nullable Cost and Sale.
- [ ] PO can be received in several transactions (partial to full).
- [ ] Incomplete opening stock can be saved without posting invalid stock.
- [ ] Pending / Rejected / Approved (but unexecuted) transfer leaves stock unchanged.
- [ ] Executed transfer deducts source and credits destination exactly once.
- [ ] Insufficient stock blocks execution.
- [ ] Concurrent transfer execution cannot result in negative or duplicate stock.
- [ ] Unauthorized users cannot approve or mutate masters.
- [ ] Ledger and reports reconcile with posted stock.

## 18. Two-day scope in the source document

**Day 1 morning:** SQL Server schema (default), provider-neutral entity model, Location/Supplier/Category/Brand/Unit/Item masters.  
**Day 1 afternoon:** Opening Stock, PO + lines, receiving + partial/full, Main Location stock.  
**Day 2 morning:** Transfer, approve/reject, execution and inventory movement.  
**Day 2 afternoon:** Dashboard, reports, SMS integration and testing.

This is the *requested priority order*, not a verified delivery estimate.

## 18A. Stock Adjustment Voucher (added 2026-11-05)

- Admin can request adjustments at any active location. Location Manager can request adjustments only for assigned locations.
- Enter item codes, physical counted quantities, reason, and optional remarks. The system stores the quantity at submission.
- A voucher begins in Pending Approval. Only Admin may approve/reject and post an approved voucher.
- Creating or approving a voucher never updates stock.
- Posting checks that system stock still matches the original quantity. Stale vouchers must be replaced, not silently applied.
- Successful posting updates stock balance and a signed ADJUSTMENT ledger row in the same transaction; negative balances and duplicate posting are forbidden.
- Voucher ID and detail IDs are numeric identity keys. Display reference uses SA- followed by the padded voucher ID.

## 19. Phase 2 (not in initial release)

Barcode scan; Excel import/export; WhatsApp; automated reorder levels; multi-level approval; detailed audit trail; advanced analytics; mobile app.

## 20. Decisions still needed

1. SQL Server version/connection for first deployment, and target Oracle version, schema privileges and connection for Oracle compatibility testing.
2. Arabic names are entered manually for now; auto-translation provider and correction rules remain undecided.
3. Opening stock: draft-first handling of blank Item/Quantity (recommended).
4. Whether cumulative receiving is strictly capped at ordered quantity (recommended).
5. Whether CTN/PKT/PCS need conversion factors or are labels only.
6. Low stock means an active item with zero available quantity across visible locations; other KPI status definitions remain to be confirmed.
7. Permission for admins approving their own requests / executing others' approved requests.
8. SMS provider, credentials, phone number format and retry policy.
9. Report PDF/print renderer and Arabic font requirements.

See [Architecture](ARCHITECTURE.md) for engineering decisions.
