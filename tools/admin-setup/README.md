# Local SQL Server admin setup (manual fallback)

The normal first-admin setup is documented in `docs/DEVELOPMENT_SETUP.md` and runs through `CBK.Web`. Use this helper only when you need to create an admin directly in a local SQL Server database after applying EF Core migrations.

Requirements: .NET 10 SDK and a migrated `CBKDev` database.

1. From the repository root, run `dotnet run --project tools/admin-setup/PasswordHashGenerator.csproj`.
2. Enter an admin password of at least 10 characters. Copy the generated hash.
3. Copy `tools/admin-setup/CreateAdmin.sql` to a location outside the repository.
4. In the copied SQL file, replace `PASTE_IDENTITY_PASSWORD_HASH_HERE` with the hash.
5. Review the database name and connection in SQL Server Management Studio, then run the copied script.
6. Verify that one user has the Admin role.

The SQL script uses `admin@cbk.local`. The password is the one entered in step 2. Never commit a SQL file containing a generated password hash.
