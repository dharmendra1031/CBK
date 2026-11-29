# CBK — Branch and department scope

Approved target: one Main Branch (existing Locations.IsMain); all opening stock, purchasing and receiving at that branch; transfer request, Admin approval and execution to a specific branch department; department-wise balances, adjustment and reporting. Warehouse and consumption are out of scope.

This batch makes Departments reusable across branches with BranchDepartments (numeric identity, unique DepartmentId + LocationId, active flag). Existing department IDs and their branch assignments are preserved by copying assignments before removing the old LocationId column. No legacy departments are automatically merged. Back up both database types before upgrading; downgrade requires restoring that backup because multiple assignments cannot be represented by the old schema.

Current batch does not change stock posting, stock dimensions, transfer access, user assignment, adjustments or reports. Existing branch-level balances are unchanged and must not be silently assigned to a department. Those workflows require a subsequent coordinated migration and provider tests.

## Department user provisioning

DepartmentUser is a separately provisioned role; a CBK.BranchDepartmentId Identity claim refers to one specific BranchDepartments row. No location claim is inferred or granted. Active mappings require active branches and departments. Admin can configure these accounts, but they must remain inactive and the login role allowlist intentionally excludes them until transfer, stock, dashboard and report endpoints are department-scoped. Existing LocationManager accounts remain unchanged; no automatic authorization widening or conversion.

## Department stock foundation

Existing stock, transfer and ledger tables now support nullable BranchDepartmentId. Composite foreign keys enforce that the department mapping belongs to the recorded branch. Existing rows keep null and remain branch-level balances or historical records. The shared stock movement service supports explicit department scope. New transfer requests now require an active mapping in the selected destination branch. Approval never moves stock; execution debits central branch-level inventory and credits the mapped department. Legacy unexecuted transfers with no department cannot post. Existing branch-level stock is not automatically distributed. Department login remains inactive until department-scoped dashboards, reports, and adjustments are complete. Current stock and location-wise report labels identify department balances; ledger summary still aggregates by branch. Both provider migrations use an unfiltered unique branch/item/department index; integration tests verify independent balances and cross-branch rejection in disposable databases. Back up before upgrade; downgrade requires restoring the pre-migration backup.

## Department adjustments and reporting

The existing adjustment voucher accepts a branch department or explicit branch-level scope, verifies current stock within that scope, and posts through the shared movement service after Admin approval. Details and the existing RDLC voucher include the branch/department label. Stock and transfer reports filter by branch department and separate ledger totals by mapping, using existing RDLC columns. The live stock screen includes a department filter. Existing branch manager rights are unchanged; DepartmentUser login is still disabled pending end-to-end role isolation.

Department-role endpoint isolation is implemented for stock, transfers, adjustments, dashboard, item lookups and report generation/printing. Role activation remains disabled until tests pass; department stock access is never inferred from branch-level lookup IDs. Tests cover forged report filters, same-branch isolation, and branch-level stock denial.

## Branch availability management

Location Create defaults to all active Departments selected. Location Edit shows the saved active mappings; Admin can uncheck departments absent at that branch. Department Create defaults to all active Locations, and Department Edit can manage the same mappings. An active master may exist without any assigned branch. Both forms update existing BranchDepartments in place (never delete mapping identities) and reject removal or effective deactivation with nonzero stock or pending/approved transfers or adjustments. Existing unmapped branches are not automatically backfilled; Admin confirms real availability. No schema change or separate mapping screen is required.

## Current deployment scope: Admin only

Only Admin accounts may sign in. Existing non-Admin application cookies are rejected during validation. LocationManager and DepartmentUser roles, user records, claims and scoped endpoints remain available in the source for future deployment; no role or assignment data is removed. Admin continues managing all branch and department inventory.
