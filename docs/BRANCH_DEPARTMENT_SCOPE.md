# CBK — Branch and department scope

Approved target: one Main Branch (existing Locations.IsMain); all opening stock, purchasing and receiving at that branch; transfer request, Admin approval and execution to a specific branch department; department-wise balances, adjustment and reporting. Warehouse and consumption are out of scope.

This batch makes Departments reusable across branches with BranchDepartments (numeric identity, unique DepartmentId + LocationId, active flag). Existing department IDs and their branch assignments are preserved by copying assignments before removing the old LocationId column. No legacy departments are automatically merged. Back up both database types before upgrading; downgrade requires restoring that backup because multiple assignments cannot be represented by the old schema.

Current batch does not change stock posting, stock dimensions, transfer access, user assignment, adjustments or reports. Existing branch-level balances are unchanged and must not be silently assigned to a department. Those workflows require a subsequent coordinated migration and provider tests.

## Department user provisioning

DepartmentUser is a separately provisioned role; a CBK.BranchDepartmentId Identity claim refers to one specific BranchDepartments row. No location claim is inferred or granted. Active mappings require active branches and departments. Admin can configure these accounts, but they must remain inactive and the login role allowlist intentionally excludes them until transfer, stock, dashboard and report endpoints are department-scoped. Existing LocationManager accounts remain unchanged; no automatic authorization widening or conversion.

## Department stock foundation

Existing stock, transfer and ledger tables now support nullable BranchDepartmentId. Composite foreign keys enforce that the department mapping belongs to the recorded branch. Existing rows keep null and remain branch-level balances or historical records. The shared stock movement service supports explicit department scope; the current transfer UI does not yet post to it. New department posting is not enabled until all dependent queries are updated. Both provider migrations use an unfiltered unique branch/item/department index; integration tests verify independent balances and cross-branch rejection in disposable databases. Back up before upgrade; downgrade requires restoring the pre-migration backup.
