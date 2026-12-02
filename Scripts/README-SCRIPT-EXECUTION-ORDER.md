# Database Script Execution Order — Tabsan EduSphere v1.1

Run scripts in this exact order for a fresh deployment.

## Full Deployment Path

| Step | Script | Runs Against |
|------|--------|-------------|
| 0 | `00-Cleanup-Master-Mistake.sql` | `master` |
| 1 | `01-Schema-Current.sql` | `master` |
| 2 | `02-Seed-Core.sql` | `Tabsan-EduSphere` |
| 3 | `03-FullDummyData.sql` | `Tabsan-EduSphere` |
| 4 | `04-Maintenance-Indexes-And-Views.sql` | `Tabsan-EduSphere` |
| 5 | `05-PostDeployment-Checks.sql` | `Tabsan-EduSphere` |

## Optional Post-Deployment Scripts

| Step | Script | Purpose |
|------|--------|---------|
| 6 | `06-Create-SuperAdmin-User.sql` | Creates an additional SuperAdmin account (`superadmin2`) |
| 7 | `07-Fix-Sidebar-Role-Visibility.sql` | Resets sidebar menu visibility per role from a known-good spec (after the API's first start; includes the menus up to Plan M20) |
| 8 | `student-journey-class1-10.sql` | Attaches a full Class 1-10 certificate-eligible history to student `col11s6`, under its own isolated demo department so it never contaminates 03's course/offering selection |
| 9 | `08-Create-Test-Admin-User.sql` | Creates the `testadmin` testing account: Admin role (every right except SuperAdmin) in the University tenant, assigned to all of its departments. Password `EduSphere147` |
| 10 | `09-Institution-Dummy-Data.sql` | Balanced demo data for all three institution types: adds School (Arts & Humanities, Commerce — Class 9-10), College (Pre-Medical, Pre-Engineering, Commerce — Class 11-12) and University (Economics — BSECO Semester 1-2) departments, programs, courses, offerings, a teacher per department, 10 students per level, enrollments, published results, attendance and fee receipts, plus 5 not-yet-enrolled new admissions per department. Also re-opens the demo classes/semesters and offerings (03 seeds them closed, which blocked every enrollment), aligns student accounts with their profile's institution and gives every offering a teacher of its own institution type. Re-runnable (skips anything already present). Run after 03 and the optional scripts above |
| 11 | `Schools-And-Campuses/` (01 → 02 → 03) | Adds several schools (tenants) with their campuses, a School section and Class 1 to 10 programme per campus, and switches School on in the institution policy. For installations that start with schools only: while School departments are the only active departments, the portal hides College and University menus, filters, dashboard cards and reports, and shows them again once their first department is added. See `Schools-And-Campuses/README.md`; `Run-School-Scripts.ps1` runs all three. Re-runnable |
| 12 | `School-Demo-Data/` (01 → 02 → 04 → 05 → 06) | Fills the schools from step 11 with a term of demo data: per campus an admin, a finance officer and five teachers, six students per class and four new admissions, five subjects per class with enrolments, attendance, published results, fee receipts, timetables, announcements and study links (`01-School-Records.sql`, SQL); then class tests with attempts, homework with hand-ins and marks, modules with progress, learning outcomes, discussions, online classes, helpdesk tickets and the School result settings (`02-Learning-Activity.mjs`, through the API, which must be running). See `School-Demo-Data/README.md`; `Run-School-Demo-Data.ps1` runs both. Re-runnable |

## Notes

- **Run `07-Fix-Sidebar-Role-Visibility.sql` only after the API has started once** (it creates the menus). The script switches every menu off and on again from its lists; since 3 December 2026 these include all menus up to Plan M20 (School Reports). Older copies of the script hide Calendar, Messages, School News, Sports, School Reports and the other newer menus from everyone but SuperAdmins: do not use them.

- `00-Cleanup-Master-Mistake.sql` and `01-Schema-Current.sql` must run against `master` because they create and switch to the `Tabsan-EduSphere` database.
- All other scripts run directly against the `Tabsan-EduSphere` database.
- Default password for all seeded users: **`EduSphere147`**
- Database version marker: currently `db.version = 2.4` (stored in `[Tabsan-EduSphere]` metadata table, set at the end of `03-FullDummyData.sql`)
- The previous domain script packs (`School Scripts/`, `College Scripts/`, `University Scripts/`) have been consolidated into `03-FullDummyData.sql`.
- There is no `09-Restructure-Sidebar-Menu.sql` — that step was superseded by `07-Fix-Sidebar-Role-Visibility.sql`, which is what actually ships in this folder.
- `student-journey-class1-10.sql` demonstrates a full school lifecycle with certificate eligibility (class 1-10 completion + attendance ≥85%). It resolves the target student, faculty, and its own dedicated department dynamically at runtime — it does not depend on any fixed GUIDs, so it stays valid across `03-FullDummyData.sql` re-runs.

## Example Commands (SQL Server Express, `localhost\SQLEXPRESS`, Windows authentication)

`-C` trusts SQL Express's own certificate (current `sqlcmd` versions encrypt by default).

```powershell
$server = "localhost\SQLEXPRESS"

# Step 0-1: Run against master
sqlcmd -S $server -C -d master -i "Scripts/00-Cleanup-Master-Mistake.sql"
sqlcmd -S $server -C -d master -i "Scripts/01-Schema-Current.sql"

# Steps 2-5: Run against Tabsan-EduSphere
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/02-Seed-Core.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/03-FullDummyData.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/04-Maintenance-Indexes-And-Views.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/05-PostDeployment-Checks.sql"

# Optional
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/06-Create-SuperAdmin-User.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/07-Fix-Sidebar-Role-Visibility.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/student-journey-class1-10.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/08-Create-Test-Admin-User.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/09-Institution-Dummy-Data.sql"
```

