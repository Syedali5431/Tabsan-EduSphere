# Tabsan EduSphere User Guides

This folder contains role-based manuals for day-to-day use of the platform.

Version: 2.0 — updated 2 December 2026  
Completion Status: Phase 38 complete + ISO 27001 & ISO 9001 Compliance (Phases 1-10) + 2026-06-15 Certificate Enhancements

## Complete Illustrated User Manual (v1.6, 2026-10-25)

- **[Tabsan-EduSphere-User-Manual.pdf](Tabsan-EduSphere-User-Manual.pdf)** and the editable **[Tabsan-EduSphere-User-Manual.docx](Tabsan-EduSphere-User-Manual.docx)** — 155 pages in 17 chapters covering every portal screen for SuperAdmin, Admin, Faculty, Student and Finance users.
- Step-by-step procedures with 122 screenshots captured from the running application, a contents page, a menu-access-by-role appendix, a glossary and an index.
- Uses the `testadmin` testing account (Admin, every right except SuperAdmin) created by `Scripts/08-Create-Test-Admin-User.sql`.
- v1.1: new Tabsan logo on the cover and page headers, refreshed screenshots showing the new app branding, and updated User Import, Departments and Announcements sections.
- v1.2: expanded text throughout — new Key Concepts and Quick Start by Role chapters, "Before you start", step-by-step procedures, field-by-field explanations, status tables and "What happens next" notes for every module, and a larger Troubleshooting and FAQ.
- v1.3: rewritten Enrollments section for bulk enrollment by department and class/semester (roll numbers and names, courses and students selected together, per-student outcome reasons, roster with bulk drop and CSV).
- v1.4: all screenshots re-captured from the current app (Institute filter, readable themes, new School/College/University departments and data); new figures for the Institute filter and the dark theme; updated demo accounts and institution-types tables.
- v1.5: everything added by Plan M, with new screenshots of the running app: single sign-on (sign-in and settings, linked accounts), languages and right-to-left layout, installing the app and phone notifications, the mobile app, accessibility; course modules with requirements and release rules, Course Content and Module Progress, live classes, external tools (LTI 1.3) and SCORM packages (including packages in parts); a new **Quizzes and Assessment** chapter (quiz builder and question types, question banks, taking and marking quizzes, statistics and regrading, late and missing work, groups, assignment options, the grading workspace, similarity checking, peer review); a new **Learning Outcomes** chapter (outcomes, alignment, mastery gradebook, program attainment, My Outcomes); API tokens; a new **Integrations and Platform Settings** chapter (Single Sign-On, External Tools, Similarity Checking, Live Class Settings, Language & Translations, Learning Record Store); an online-learning troubleshooting table and new glossary terms. Every screenshot was re-captured.
- v1.6: SCORM packages that set their own order (SCORM 2004 sequencing: locked parts, Next decided by the package, end of package), SCORM 1.2 prerequisites, older packages read again automatically; new screenshot of a sequenced package and the updated SCORM card on Manage Course Content; two new troubleshooting rows.
- v1.7: chapters 17–20 for Plans M15–M18 (course building, school life and pastoral care, insights, the mobile app).
- v1.8 (2 December 2026): new screenshots for the content editor, video captions and questions (teacher and student), Google and Microsoft documents (starting document and handing in), and the app's sign-in and home pages; the mobile app sections now match the app (quizzes in the app, School page, admins' tabs, English only, what Settings holds).
- v3.0 (7 December 2026): Microsoft Teams — attendance of Teams classes matched to students and their student IDs, the Teams attendance file, classes held in Teams added afterwards, the saved class chat and course channels, and Microsoft Teams settings.
- v2.9 (4 December 2026): the SuperAdmin Dashboard with today’s figures; average marks as a percentage; people shown and found by name; students see the work of all their courses together; attendance, enrolments, the gradebook and the reports also open with your busiest course; timetables of a school name the class; marks of a whole class are typed and saved in Enter Results; attendance corrections take Late and Excused.
- v2.8 (3 December 2026): every page and button checked again; each school's admins, teachers and finance officers see their own school's records only; pages open with your own course; homework in the app shows marks and feedback first, and package homework continues in the browser.
- v2.7 (3 December 2026): the portal and the app check the server's licence when connecting and signing in, and ask for a licence or a renewal.
- v2.6 (3 December 2026): School Reports (teachers' comments and ratings, approval, publishing to families, correcting, PDF); report cards and completion certificates show only what is recorded.
- v2.5 (3 December 2026): booking rooms and equipment; message templates and groups, messages also by email and SMS; sports teams, fixtures, results and choosing a sport; the student's notebook; signing in with a card (QR code).
- v2.4 (2 December 2026): Class Builder — next year's classes from friendship and separation requests, balanced, changed by drag and drop and published to families.
- v2.3 (2 December 2026): AI use — teachers turn the AI assistant on or off for a course and for each assignment, quiz and activity, and the log of every use of AI.
- v2.2 (2 December 2026): polls in news, courses and the app — one or several answers, anonymous or not, results after voting, after closing or for staff only, changing a vote until the poll closes.
- v2.1 (2 December 2026): email summaries of unread notifications, daily or weekly in each person's time zone (portal and app), with a preview, send now and a signed stop link.
- v2.0 (2 December 2026): medical records and medical alerts (portal and app), and excursions with approval steps, consent and payment in one step, and the roll with medical alerts (portal and app).
- v1.9 (2 December 2026): the AI tools with a free local model (Ollama, Qwen2.5 3B), with screenshots of AI question drafts, the editor's AI help and the AI Assistant answering from the guides; new sections for the lesson planner and for absence alerts and explanations (portal and app).
- To regenerate after UI changes, see `tools/user-manual/README.md`.

## Mobile App Connection Guide (v1.1, 2026-11-07)

- **[Tabsan-EduSphere-Mobile-App-Connection-Guide.pdf](Tabsan-EduSphere-Mobile-App-Connection-Guide.pdf)** and the editable **[.docx](Tabsan-EduSphere-Mobile-App-Connection-Guide.docx)** — 53 pages: one app for every institute (the server address is entered in the app); preparing the server on the internet (HTTPS) or on the institute's own network (listening on the network, firewall, which addresses count as local); the `Mobile` settings and checking `api/v1/mobile/config`; the standard APK, giving users the server address, branded builds; preparing the portal (branding, parent accounts, linking parents to children, single sign-on, push); installing the APK, connecting, connection errors, signing in (including the first-time password change), changing the server; using the app as a student, teacher, parent and administrator; how the app and portal stay in step; troubleshooting; settings and endpoint references, a Quick Start Card and a glossary.
- App screenshots were taken from the standard APK on an Android 14 emulator connected over the institute's Wi-Fi address to a server with the School demo data, with matching portal screenshots from the same server.
- To regenerate, see `tools/user-manual/mobile-guide/README.md`.

## Installation and Connection Guide (v1.1, 2026-11-08)

- **[Tabsan-EduSphere-Installation-and-Connection-Guide.pdf](Tabsan-EduSphere-Installation-and-Connection-Guide.pdf)** and the editable **[.docx](Tabsan-EduSphere-Installation-and-Connection-Guide.docx)** — 34 pages for IT staff: how the database, API, web portal and mobile app connect and which setting makes each connection; where the programs read their settings (environment variables first); preparing SQL Server, rights and connection strings; the API's Database Setup page (open only while the API has no working database) and changing the database later; what the first start of a new database creates (including the first SuperAdmin); publishing and starting the API and the portal, pointing the portal at its API, naming the institute, the licence; connecting the app (portal address for phones, firewall, API address not portal address, changing server); a worked example of a second institute with its own database on the same server; Production settings, HTTPS and protecting `/setup`; troubleshooting; settings reference.
- v1.1: the API closes `/setup` (404) once its database works; sections 2.4 and 7.5, troubleshooting and the appendices follow, and Figure 2.1 was taken again on an API without a working database.
- Every screenshot comes from that worked example ("Northfield Model School", database `EduSphere-Northfield`, API 5281, portal 5163) running next to the main installation, with the standard APK on an Android 14 emulator.
- To regenerate, see `tools/user-manual/connection-guide/README.md`.

## 2026-06-15 Certificate Enhancements

- **Professional Certificates** — All 4 certificate types (Degree, Transcript, Completion, Report Card) use professional DOCX templates with navy+gold branding.
- **Institution-Aware Scoring** — University=GPA/CGPA; School/College=Percentage.
- **Certificate Naming** — Files named as {RegNo}-{Type}.docx (e.g., COL-REG-11-06-Transcript.docx).
- **Completion Eligibility** — School≥Class10; College=Class11+12 results.
- **Degree Restricted** — University-only; School/College directed to Completion Certificate.

## 2026-06-10 Enhancements

- **MFA Single-Step Login** — 2FA code validated on the same login page; proper error codes (400/401).
- **Active-Only Filters** — Deactivated tenants and campuses hidden from all portal dropdowns.
- **Enhanced Reports** — Program and Department columns added to all summary reports.
- **Reports Without Filters** — All report endpoints run without mandatory department/course selection.
- **Session Timeout** — Idle timeout reduced to 5 minutes.
- **Semester Sorting** — Semesters now ascending (Semester 1 before Semester 2).

Repository Sync Note (15 May 2026):

- Operations now support dual deployment flows:
  - Demo flow (with full dummy data)
  - Clean flow (startup-only baseline without dummy data)
- Refer to `Scripts/README.md` and `Scripts/README-SCRIPT-EXECUTION-ORDER.md` for exact commands.

## Final Release Packaging Update (Phase 37/38)

- Runtime app publish output is separated from the license app publish output.
- Non-runtime documentation and training assets are distributed as a separate package.
- Canonical package outputs:
  - Artifacts/Phase37/Tabsan.EduSphere-App-Publish-20260515.zip
  - Artifacts/Phase37/Tabsan.Lic-Publish-20260515.zip
  - Artifacts/Phase38/NonRuntime-Assets-20260515.zip

## Documents

- [Student-Guide.md](Student-Guide.md)
- [Faculty-Guide.md](Faculty-Guide.md)
- [Admin-Guide.md](Admin-Guide.md)
- [Finance-Guide.md](Finance-Guide.md)
- [SuperAdmin-Guide.md](SuperAdmin-Guide.md)
- [License-KeyGen-Guide.md](License-KeyGen-Guide.md)
- [SSO-Setup-Guide.md](SSO-Setup-Guide.md) — single sign-on with Microsoft, Google, OIDC or SAML (Plan M1)
- [LTI-Tool-Setup-Guide.md](LTI-Tool-Setup-Guide.md) — external tools such as H5P, Zoom, Turnitin (Plan M5)
- [Training Manual.md](Training Manual.md)
- [User Guide.md](User Guide.md)
- **Tabsan-EduSphere-User-Manual.docx / .pdf** — the illustrated manual for every role (version 2.8, 248 pages: chapters 17–20 cover Plans M15–M19 and the mobile app)
- **Tabsan-EduSphere-Mobile-App-Connection-Guide.docx / .pdf** — connecting the phone app to your server

## Who Should Read What

- Students: start with Student Guide
- Faculty members: start with Faculty Guide
- Department admins: start with Admin Guide
- Finance officers: start with Finance Guide
- Platform owners / IT administrators: start with SuperAdmin Guide
- Teams responsible for issuing licenses: use License KeyGen Guide

## Notes

- Features shown in each guide depend on activated modules and current license state.
- Role and institute filters are enforced together: visible menus, data scope, and report behavior can differ between School, College, and University contexts.
- Some screens can look slightly different depending on theme and deployment settings.
- Audit-sensitive actions such as publishing results and system-level changes are logged.
- User import templates are now role-specific under User Import Sheets: faculty-admin-import-template.csv and students-import-template.csv.
- Standard database deployment run order is Scripts/01-Schema-Current.sql through Scripts/05-PostDeployment-Checks.sql.
- Consolidated planning and enhancement history is maintained in Docs/Consolidated-Execution-Enhancements-Issues.md.
- **ISO 27001 + ISO 9001 Compliance (New)**: The platform now includes full compliance instrumentation across 10 phases — audit logging with immutability, password ageing & session timeout, login activity monitoring, backup & DR logging, data protection & classification, incident management, policy document versioning, backup verification, data integrity checks, and a compliance dashboard. See SuperAdmin-Guide.md and Admin-Guide.md for operational details.
- **Compliance Dashboard (New)**: SuperAdmin users can access the compliance dashboard at Settings > Compliance providing aggregated posture across audit, security, backup, incidents, activity, data protection, and documents.

## Phase 40.6 ISO 27001 + ISO 9001 Compliance Update (2026-06-04)

- **ISO 27001 (Information Security)** and **ISO 9001 (Quality Management)** compliance instrumentation deployed across 10 phases.
- New compliance tables: login_activity_logs, backup_logs, incident_logs, policy_documents, policy_document_versions, backup_verification_logs, data_classification_entries.
- New columns on existing tables: audit_logs (CorrelationId, Severity, EventCategory, ActorRole, UserAgent, DeviceInfo), users (LastPasswordChangedAt, ConsentToMonitoring, DataRetentionDate), password_history (ExpiresAt), user_sessions (LastActivityAt).
- 20+ new performance indexes for compliance queries.
- Compliance dashboard at Settings > Compliance with 7-section aggregated posture.
- New API endpoints: login-activity, backup/logs, incidents, policy-documents, backup-verifications, data-protection, data-integrity/check, compliance/dashboard.
- All changes are additive and backward-compatible — no existing APIs or workflows modified.

## Phase 40.2 Unified Update (2026-05-21)

- Added alignment note for expanded School/College/University operations and Finance workflows.
- Confirmed mobile-ready user handling for import and seeded data (MobileNumber/PhoneNumber).
- Confirmed campus-assignment aware import compatibility (CampusAssignments, pipe-separated GUIDs).
- Confirmed reporting baseline includes payment summary support for Finance role.
- Clarified release policy: upcoming Mobile APP features are roadmap items and do not change current subscription pricing.
- Pricing policy remains unchanged; newly introduced platform enhancements are included free for existing subscribed plans.

## Phase 40.3 Scoped Governance Update (2026-05-25)

- Program management is now tenant and campus scoped with explicit activate/deactivate controls.
- Report Center availability can now be toggled per tenant and campus scope by authorized governance users.
- Sidebar governance synchronization now self-heals role/menu visibility mappings in existing environments.
- Settings and governance coverage now explicitly includes Sidebar Settings, Report Settings, Institution Policy, Module Composition, Admin Users, Tenant Management, and Campus Management surfaces.
- User import operations now follow claim-aware tenant and campus scope resolution for safer onboarding boundaries.

## Phase 40.4 Institution-Aware Certificates Update (2026-05-26)

- Generate Certificates behavior now adapts by institution mode.
- University mode supports degree generation and period-scoped transcript generation.
- School/College mode supports additional student certificate upload, listing, and download workflows.
- Degree/transcript actions are hidden when university mode is disabled by active policy/license.
- Certificate period label now adapts by context (`Class` in university mode, `Semester` otherwise).

## Phase 40.5 Results and Attendance Governance Update (2026-05-28)

- User guides now align with stricter Enter Results governance (write scope checks, publish role controls, correction reason requirement).
- Demo validation baseline for training/UAT now includes mixed result states (`Midterm`, published `Final`, draft `FinalReview`) and expanded attendance timeline rows.
- Script marker for full dataset path is now `DemoDatasetVersion = FullDummyData-v9`.

## Plan M15–M18 Update (2026-11-29)

- New features: course copy, templates and Common Cartridge/Moodle import and export; the content editor with AI help and AI drafts of quiz questions and rubrics; wikis, glossaries, databases and branching lessons; video captions and in-video questions; Google and Microsoft documents in assignments; badges, certificates and portfolios; the course catalogue and join codes; school news (pictures and comments), events and forms; bookings for parent–teacher interviews and office hours; house points; pastoral care and wellbeing; message safeguarding; Students at Risk; the Report Builder; and in the mobile app the School page, bookings, quizzes, pastoral notes, document links and reporting messages.
- Where to read: **Tabsan-EduSphere-User-Manual** (.docx/.pdf, version 2.8) chapters 17–20; Faculty-Guide §10.11–10.14; Student-Guide §5.7–5.12; Admin-Guide *Course building, school life and insights*; SuperAdmin-Guide §9.16.
- Demo data: `Scripts/School-Demo-Data/05-School-Life-Demo.mjs` (run by `Run-School-Demo-Data.ps1`).


## Comprehensive Guide Index (Detailed)

Use this section to quickly identify the right guide for each operational need.

### Student Journey Docs

- Student onboarding, course participation, assignments, quizzes, attendance, and result tracking:
  - Student-Guide.md
- End-user consolidated guidance and quick troubleshooting:
  - User Guide.md

### Teaching and Academic Delivery Docs

- Day-to-day teaching operations, grading, publication readiness, and class analytics:
  - Faculty-Guide.md
- Instructor classroom readiness and escalation patterns:
  - Training Manual.md (Faculty sessions)

### Department and Governance Docs

- Department administration operations, user and semester controls, and compliance checks:
  - Admin-Guide.md
- Finance operations for payments, reports, analytics, and scope controls:
  - Finance-Guide.md
- Platform governance, licensing, module composition, sidebar/report governance, and audit handling:
  - SuperAdmin-Guide.md

### License and Crypto Operations Docs

- Key generation and secure license lifecycle operations:
  - License-KeyGen-Guide.md

### Training Delivery Docs

- Instructor-led enablement programs, exercises, acceptance criteria, and completion scoring:
  - Training Manual.md

## Recommended Reading Paths

Use these paths for faster onboarding by responsibility.

1. Student Support Team
- Start: User Guide.md
- Then: Student-Guide.md
- Then: Training Manual.md (Student sessions)

2. Faculty Support Coordinator
- Start: Faculty-Guide.md
- Then: Admin-Guide.md
- Then: Training Manual.md (Faculty and Admin sessions)

3. Department Administrator
- Start: Admin-Guide.md
- Then: SuperAdmin-Guide.md (governance dependencies)
- Then: User Guide.md (cross-role impact)

4. Platform Owner / IT Lead
- Start: SuperAdmin-Guide.md
- Then: License-KeyGen-Guide.md
- Then: Training Manual.md (IT and SuperAdmin sessions)

5. Finance Team
- Start: Finance-Guide.md
- Then: User Guide.md
- Then: Training Manual.md (Finance session)

## Operational Quality Bar

The following outcomes should be achievable after reading the role-specific guide:

- User can complete core tasks without escalation.
- User understands permission boundaries and when access denial is expected.
- User can identify whether an issue is data, scope, module, or license related.
- User can provide support-ready incident details (role, institution mode, tenant/campus, module, route, timestamp).
- User understands basic security requirements: password policy, MFA, session timeout, and audit logging.
- SuperAdmin users can interpret the Compliance Dashboard and escalate security incidents through the incident management workflow.

## Documentation Maintenance Protocol

When the product is updated, refresh these documents in this order:

1. Update User Guide.md for consolidated behavior changes.
2. Update role guides impacted by the release.
3. Update Training Manual.md with new session drills.
4. Verify all internal references and script/version markers.
5. Include a dated release-note block in each modified guide.
6. Update ISO compliance sections when new controls or audit requirements are added.
