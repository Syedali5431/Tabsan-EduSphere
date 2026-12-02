# Tabsan EduSphere — Database Scripts v1.1

## Execution Order

| # | Script | Purpose |
|---|--------|---------|
| 0 | `00-Cleanup-Master-Mistake.sql` | Drops existing database for fresh start |
| 1 | `01-Schema-Current.sql` | Creates all tables (EF Migrations generated) |
| 2 | `02-Seed-Core.sql` | Seeds roles, tenants, departments, programs, courses, semesters, core users |
| 3 | `03-FullDummyData.sql` | Full demo data: 295 students, attendance, results, assignments, quizzes, FYP, payments, rubrics, notifications |
| 4 | `04-Maintenance-Indexes-And-Views.sql` | Performance indexes and summary views |
| 5 | `05-PostDeployment-Checks.sql` | Validates data integrity after deployment |
| 6 *(optional)* | `06-Create-SuperAdmin-User.sql` | Creates additional SuperAdmin (`superadmin2`) |
| 7 *(optional)* | `07-Fix-Sidebar-Role-Visibility.sql` | Resets sidebar menu visibility per role, including the menus added up to Plan M20 (School Reports). Run it after the API has started once, because the API creates the menus |
| 8 *(optional)* | `student-journey-class1-10.sql` | Certificate-demo student lifecycle: Class 1-10 with results, attendance, assignments for `col11s6`, under its own isolated department |
| 9 *(optional)* | `08-Create-Test-Admin-User.sql` | Creates testing account `testadmin` (Admin in University tenant, all its departments, no SuperAdmin rights) |
| 10 *(recommended)* | `09-Institution-Dummy-Data.sql` | Balanced School / College / University demo data (new departments, programs, courses, offerings, teachers, 120 students with enrollments, results, attendance and fee receipts, plus 30 newly admitted students not yet enrolled for trying bulk enrollment) plus institution consistency fixes and re-opening of the demo terms so enrollment works. Re-runnable |
| 11 *(optional)* | `Schools-And-Campuses/` | Adds several schools and campuses (School sections, Class 1 to 10) for a School-only installation; the portal then hides College and University until they have departments. See `Schools-And-Campuses/README.md` |
| 12 *(optional)* | `School-Demo-Data/` | Demo data for those schools (staff, teachers, students, subjects, attendance, results, fees, timetables, class tests, homework, modules, outcomes, discussions, live classes, helpdesk tickets; and with script 05 house points, interview and office-hour bookings, school news with comments, events, badges, a wiki, glossary and branching lesson, a practice quiz, students-at-risk follow-up, pastoral notes, a join code and saved reports) so every page of the portal and the app has something to show. Scripts 01, 03 and 04 are SQL; 02 and 05 run through the API. See `School-Demo-Data/README.md` |

There is no `09-Restructure-Sidebar-Menu.sql` (the only 09 script is `09-Institution-Dummy-Data.sql`) or `Seed-Core-Clean.sql` in this folder — earlier revisions of this README referenced scripts that were since renamed or removed; `07-Fix-Sidebar-Role-Visibility.sql` is the script that actually ships.

## Database Summary

Counts below are for the core pipeline (02 → 03 → 04 → 05); running the optional `student-journey-class1-10.sql` adds one extra department and 50 extra courses on top of these, and `09-Institution-Dummy-Data.sql` adds 6 departments, 6 programs, 48 courses and offerings, 6 teachers, 120 enrolled students and 30 new admissions (see the table below).

| Item | Count |
|------|-------|
| **Institutes** | 3 (University, College, School) |
| **Tenants** | 4 (Default + University + College + School) |
| **Campuses** | 4 |
| **Departments** | 5 (IT, BUS, IT-COL, SCI, SPA) |
| **Academic Programs** | 6 |
| **Courses** | ~124 |
| **Semesters** | 29 (BSCS 8 + BBA 8 + School classes 10 + College classes 2 + Spanish 1) |
| **Demo Students** | 295 |
| **FYP Projects** | 22 |
| **Database Version** | 2.4 |

## Programs

| Institute | Program | Duration | Demo Students |
|-----------|---------|----------|----------|
| University | BSCS | 8 Semesters | 80 |
| University | BBA | 8 Semesters | 80 |
| University | MSE | 4 Semesters | 0 — courses/offerings exist but no demo students are enrolled |
| University | Spanish Language | 1 Year | 10 |
| College | ICS | 2 Years | 20 |
| School | Science | 10 Years (Class 1-10) | 100 |
| University | BS Economics (BSECO) — *09 script* | 8 Semesters (Semester 1-2 seeded) | 20 |
| College | FSc Pre-Medical (FSC-PM) — *09 script* | 2 Years (Class 11-12) | 20 |
| College | FSc Pre-Engineering (FSC-PE) — *09 script* | 2 Years (Class 11-12) | 20 |
| College | Intermediate in Commerce (ICOM) — *09 script* | 2 Years (Class 11-12) | 20 |
| School | Arts (ARTS) — *09 script* | Class 9-10 stream | 20 |
| School | Commerce (COMMERCE) — *09 script* | Class 9-10 stream | 20 |

Plus 5 graduated demo students (one per program except MSE) and 5 core login-only users (SuperAdmin + 3 Admins), for 295 total student profiles.

## Login Credentials

**All passwords:** `EduSphere147`

| Username | Role | Scope |
|----------|------|-------|
| `superadmin` | SuperAdmin | Global |
| `superadmin2` | SuperAdmin | Global |
| `admin.uni` | Admin | University |
| `admin.col` | Admin | College |
| `admin.sch` | Admin | School |

Faculty, Student, and Finance users are created by `03-FullDummyData.sql` (e.g. `faculty.it1`, `bscs1s1`, etc.).

Plus 210+ demo students (e.g. `bscs1s1`, `bba3s5`, `col11s3`, `sch5s7`, `mse2s4`, `spanish3`).

`09-Institution-Dummy-Data.sql` adds one teacher per new department (`faculty.sch3`, `faculty.sch4`, `faculty.col3`, `faculty.col4`, `faculty.col5`, `faculty.eco1`) and 10 students per level, named `<program><level>s<n>`: `arts9s1`, `comm10s4`, `fscpm11s2`, `fscpe12s7`, `icom11s5`, `bseco1s3` …, plus 5 not-yet-enrolled new admissions per department (`arts9new1` … `bseco1new5`, registration numbers like `ARTS-9-N01`).

## Departments

| Institute | Department | Code |
|-----------|-----------|------|
| University | Information Technology | IT |
| University | Business Administration | BUS |
| University | Spanish Language | SPA |
| College | Information Technology | IT-COL |
| School | Science Department | SCI |
| University | Economics *(09)* | ECO |
| College | Pre-Medical *(09)* | PMED-COL |
| College | Pre-Engineering *(09)* | PENG-COL |
| College | Commerce (College) *(09)* | ICOM-COL |
| School | Arts & Humanities *(09)* | ARTS-SCH |
| School | Commerce *(09)* | COM-SCH |

## Example Commands

```powershell
$server = "localhost\SQLEXPRESS"   # SQL Server Express, Windows authentication; -C trusts its own certificate

sqlcmd -S $server -C -d master -i "Scripts/00-Cleanup-Master-Mistake.sql"
sqlcmd -S $server -C -d master -i "Scripts/01-Schema-Current.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/02-Seed-Core.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/03-FullDummyData.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/04-Maintenance-Indexes-And-Views.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/05-PostDeployment-Checks.sql"
```

Optional utilities:

```powershell
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/06-Create-SuperAdmin-User.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/07-Fix-Sidebar-Role-Visibility.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/student-journey-class1-10.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/08-Create-Test-Admin-User.sql"
sqlcmd -S $server -C -d "Tabsan-EduSphere" -i "Scripts/09-Institution-Dummy-Data.sql"
```


## Recommended Execution

Demo/full path:

```powershell
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "master" -i "Scripts\00-Cleanup-Master-Mistake.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "master" -i "Scripts\01-Schema-Current.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\02-Seed-Core.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\03-FullDummyData.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\04-Maintenance-Indexes-And-Views.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\05-PostDeployment-Checks.sql"
```

Clean baseline path (core seed only, skip the full 295-student dummy dataset):

```powershell
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "master" -i "Scripts\00-Cleanup-Master-Mistake.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "master" -i "Scripts\01-Schema-Current.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\02-Seed-Core.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\04-Maintenance-Indexes-And-Views.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\05-PostDeployment-Checks-Clean.sql"
```

The maintenance step is optional for strict clean-seed validation, but recommended to keep index/view state aligned with production deployments.

Utility and recovery scripts (run when needed):

```powershell
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\06-Create-SuperAdmin-User.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\07-Fix-Sidebar-Role-Visibility.sql"
sqlcmd -S "localhost\SQLEXPRESS" -E -C -d "Tabsan-EduSphere" -i "Scripts\student-journey-class1-10.sql"
```

## Phase 40.2 Unified Update (2026-05-21)

- Added alignment note for expanded School/College/University operations and Finance workflows.
- Confirmed mobile-ready user handling for import and seeded data (MobileNumber/PhoneNumber).
- Confirmed campus-assignment aware import compatibility (CampusAssignments, pipe-separated GUIDs).
- Confirmed reporting baseline includes payment summary support for Finance role.
- Clarified release policy: upcoming Mobile APP features are roadmap items and do not change current subscription pricing.
- Pricing policy remains unchanged; newly introduced platform enhancements are included free for existing subscribed plans.
