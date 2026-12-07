<!-- markdownlint-disable MD007 MD010 MD012 MD022 MD029 MD032 MD060 -->

# Admin User Guide

Version: 2.0  
Date: 29 November 2026  
Completion Status: Phase 38 complete + ISO 27001 & ISO 9001 Compliance (Phases 1-10) + 2026-06-15 Certificate Enhancements

## 1. Purpose

This guide covers departmental administration in Tabsan EduSphere: user operations, academic structure, course offerings, timetables, reporting, and operational oversight.

## 1.1 What's New (June 2026)

- **Professional Certificates** — Generate professional Degree, Transcript, Completion, and Report Card documents with navy+gold branding and signature blocks.
- **Scoring Rules** — University=GPA/CGPA; School/College=Percentage. Certificates auto-adapt.
- **Certificate Naming** — Files named as {RegNo}-{Type}.docx.
- **Reports** — Program + Department columns in summaries; reports run without mandatory filters.
- **Dropdown Filters** — Deactivated tenants/campuses hidden from dropdowns.
- **MFA Login** — TOTP code validated on same login page.
- **Session Timeout** — 5-minute idle logout.
- **Semester Order** — Ascending chronological.

## 1.2 What's New (May 2026)

- Module-aware sidebar filtering is now enforced with backend module licensing checks for protected routes.
- Advanced analytics now include top performers ranking, performance trend analysis, and comparative department metrics (Phase 31.2).
- Institution-specific report sections are available for School, College, and University contexts (Phase 31.1).
- Analytics exports to PDF/Excel are standardized with deterministic naming and support queued export jobs (Phase 31.3).
- Analytics and report flows include stronger institute-aware scope checks for Admin requests.
- Student lifecycle views support institution-driven academic-level wording (Semester/Grade/Year).
- School stream support for Grades 9-12 with stream-aware subject filtering is available where School mode is active.
- Parent-facing read-only features and notifications are available when parent portal module is enabled.
- **ISO Compliance Features (June 2026)**: Incident reporting and tracking now available for department-level security events. Data classification scheme active — student and faculty data tagged with protection levels. Audit logging enhanced with full context capture (actor role, severity, event category). Password policy enforcement visible in user management. Policy documents accessible for department-level review.

## 1.2 Documentation Baseline (15 May 2026)

- Institution parity baseline remains active for School, College, and University contexts.
- User import templates are role-specific in User Import Sheets: faculty-admin-import-template.csv and students-import-template.csv.
- Standard DB deployment run path is Scripts/01 through Scripts/05.
- Cross-phase planning and enhancement tracking is consolidated in Docs/Consolidated-Execution-Enhancements-Issues.md.
- **ISO Compliance (New)**: Incident reporting, data classification, and enhanced audit logging are now operational. See SuperAdmin-Guide.md for governance-level compliance management.

## 1.3 Final Release Packaging Update (Phase 37/38)

- Runtime app artifact and license app artifact are now published separately.
- User guides and import templates are delivered through the non-runtime package workflow.
- Packaging evidence:
	- Artifacts/Phase37/Publish-Separation-20260515.md
	- Artifacts/Phase38/NonRuntime-Asset-Separation-20260515.md

## 2. Admin Scope

Admin role is department-focused. Typical responsibilities:
- Maintain department users
- Configure semester operations
- Coordinate course offerings
- Monitor attendance and results lifecycle
- Communicate policy notices

System-wide controls such as licensing and global module switches remain with SuperAdmin.

## 3. Dashboard and Operational Monitoring

Dashboard can include:
- Enrollment overview
- Attendance risk indicators
- Result publication status
- Pending requests and alerts

Daily routine recommendation:
- Check unresolved alerts
- Confirm key academic workflows are progressing

## 3.1 Role and Institute Filter Behavior

Admin visibility and actions are controlled by both role and institute scope:
- Menus and data listings can differ by active institution context (School/College/University).
- Department-scoped operations remain limited to assigned and institute-compatible departments.
- Report and analytics requests may be denied when institution context mismatches requested scope.

Operational recommendation:
- If data appears missing, verify selected department/institution filters and assignment scope before raising incident tickets.

## 4. User Management (Department)

Path: Sidebar > Users or Department Management

Typical tasks:
- Create/update faculty and student-linked accounts per policy
- Reset passwords when required
- Activate/deactivate accounts
- Escalate lockout patterns to security process

Security notes:
- Do not share temporary passwords in plain channels.
- Enforce role correctness before enabling account access.

### 4.X Incident Reporting (ISO 27001 A.16)

Department admins can report security and operational incidents:
- Navigate to Settings > Incidents and click "Report Incident".
- Provide title, description, severity (Low/Medium/High/Critical), and category.
- Incidents are reviewed by SuperAdmin and follow Open → Investigating → Resolved → Closed workflow.
- Track incident status and resolution from the incident list view.

### 4.Y Data Classification Awareness (ISO 27001 A.8.2)

All major entity types are tagged with classification levels:
- **Public**: Department listings, course catalog — unrestricted.
- **Internal**: Course materials, timetables — institution use only.
- **Confidential**: Student profiles, results — limited to authorized personnel.
- **Restricted**: Payment data, financial records — need-to-know basis only.

Be mindful of classification when sharing data or exporting reports.

## 5. Academic Structure and Scheduling

Path: Sidebar > Academic / Courses / Timetable

Core actions:
1. Verify department and program setup.
2. Open/close semester windows.
3. Create or verify course offerings.
4. Assign faculty to offerings.
5. Publish timetable after conflict check.

Before publishing timetable:
- Check room capacity
- Check faculty overlap
- Check class time collisions

## 6. Enrollment and SIS Oversight

Path: Sidebar > Enrollments

Admin enrollment workflows:
- **View roster**: Select a course offering from the dropdown to see all enrolled students (registration number, program, semester).
- **Enroll a student**: When an offering is selected, click "Enroll Student", choose the student profile from the dropdown, and confirm.
- **Drop an enrollment**: Click the Drop button next to any active enrollment row in the roster.

SIS oversight tasks:
- Verify student profiles and program mapping
- Monitor active enrollments
- Address registration exceptions

If a student cannot access course content, verify enrollment status first.

## 8. Analytics and Advanced Reporting

Path: Sidebar > Analytics, Reports

### Standard Analytics
Admin analytics coverage includes:
- Enrollment metrics by course, program, and department
- Attendance trends and at-risk student identification
- Result publication status and grade distributions
- Assignment and quiz completion rates

### Advanced Analytics (Phase 31.2)

#### Top Performers
1. Navigate to **Analytics > Top Performers**.
2. Select **Academic Level** (Semester/Grade/Year based on institution mode) and **Department**.
3. View ranked students by performance metric (GPA/Percentage).
4. Export to **PDF** or **Excel** for reporting or distribution.

#### Performance Trends
1. Navigate to **Analytics > Performance Trends**.
2. Select **Time Period** and **Academic Level**.
3. Review trend charts showing performance changes over selected period.
4. Identify improvement or decline patterns by course or department.
5. Export trend analysis to PDF/Excel.

#### Comparative Department Metrics
1. Navigate to **Analytics > Comparative Metrics**.
2. Select **Metric Type** (average GPA, enrollment, attendance).
3. Review cross-department comparison charts and tables.
4. Identify high and low-performing departments.
5. Export for executive briefing or board reporting.

### Institution-Specific Report Sections (Phase 31.1)

Reports are partitioned by institution type:
- **School Mode**: school_outcomes section includes grade-promotion metrics and class-level analytics.
- **College Mode**: college_progression section includes progression rates and year-wise analytics.
- **University Mode**: university_academics section includes semester progression, GPA analysis, and degree-completion metrics.

When accessing Reports:
1. Navigate to **Reports**.
2. Available report sections are automatically filtered by institution context.
3. Select a report from available sections.
4. Apply filters (department, academic level, date range) as needed.
5. Review and export results.

### Export Enhancements (Phase 31.3)

Exports are now standardized across all analytics and report surfaces:
- **Synchronous Export**: PDF/Excel downloads complete in seconds for typical report sizes (< 50MB).
- **Queued Export**: Large reports (> 50MB) are processed asynchronously. You receive a job ID and email notification when complete.
- **Filename Convention**: All exports follow pattern `{report-key}-{timestamp}.{extension}` (e.g., `analytics-top-performers-2026-05-14-143022.pdf`).
- **Access Queued Export**: Navigate to **Admin Dashboard > Export History** to view and download completed jobs.

Export workflow:
1. Select a report or analytics view.
2. Click **Export as PDF** or **Export as Excel**.
3. If synchronous, download begins immediately.
4. If queued, you receive a reference ID. Check Export History for status.
5. Once complete, download from Export History or via email link.

## 9. Lifecycle and Stream Management (School Mode)

Path: Sidebar > Student Lifecycle, Stream Management (where applicable)

### Grade-Based Lifecycle (School/College)
For institutions in School or College mode:
- Academic levels are labeled **Grade** (School) or **Year** (College) instead of Semester.
- Promotion workflows enforce institution-specific pass-threshold rules.
- Stream assignment (School, Grades 9-12) controls subject visibility for students.

### Stream Assignment (School Grades 9-12)
1. Navigate to **Student Lifecycle > Stream Management** (if visible).
2. Select **Grade 9, 10, 11, or 12**.
3. Choose **Stream**: Science, Biology, Computer, Commerce, or Arts.
4. Click **Assign** to apply to student group or individual students.
5. Verify students can now see stream-aligned subjects in their course listings.

Stream subject alignment:
- **Science**: Physics, Chemistry, Biology, Math, English (core subjects always visible).
- **Commerce**: Accounting, Economics, Business Studies, Math, English.
- **Arts**: History, Geography, Literature, Philosophy, English.
- **Computer**: Computer Science, Mathematics, Physics, English.
- **Biology**: Biology, Chemistry, Botany, Zoology, English.

## 10. Institution-Aware Academic Terminology

Vocabulary adapts by institution policy (Phase 23.2):
- **Semester/Grade/Year**: Period label changes based on institution type.
- **Progression/Promotion**: Advancement label changes based on context.
- **GPA/Percentage/Marks**: Grading interpretation changes based on institution type.

When managing students or viewing reports, terminology will automatically adjust. No configuration is needed; it is driven by the active institution license policy.
- Monitor attendance compliance and outliers
- Review correction requests where policy requires approval
- Track publication status of results
- Ensure governance timelines are met

Audit guidance:
- Keep clear review notes when approving or rejecting changes.

## 8. Notifications and Communication

Path: Sidebar > Notifications

Use notifications for:
- Registration windows
- Deadline reminders
- Policy updates
- Emergency announcements

Message template recommendation:
- What changed
- Who is affected
- Required action
- Deadline

## 9. Reports

Path: Sidebar > Reports

Useful report categories:
- Attendance summary
- Results summary
- Enrollment summary
- Department KPI snapshots

For executive review, export periodic summaries and archive according to institutional policy.

## 10. Payment and Request Workflows

If enabled in deployment:
- Review payment receipt statuses
- Track submitted and pending receipts
- Coordinate verification with finance policy

For change requests:
- Review pending requests with evidence
- Approve/reject with concise justification

## 10.1 External Tools — LTI 1.3 (Plan M5)

- If a SuperAdmin grants you the **External Tools** menu, you can register tools and limit them to your departments or courses: see the [LTI Tool Setup Guide](LTI-Tool-Setup-Guide.md).
- Teachers add registered tools to their courses from **LMS Manage**; scores from graded tools reach the gradebook like assignment grades.

## 10.2 Learning Outcomes and Accreditation (Plan M6)

- **Learning Outcomes** lets you define institution outcomes and program learning outcomes (PLOs) for each academic program; teachers define course outcomes (CLOs) and map them to PLOs. Import many at once with the Excel template.
- **Program attainment** reports, per PLO, how many students of the program attained it against your target (e.g. 70%), with the courses the evidence came from. Download it as PDF or Excel for PEC/HEC/NCAAA/ABET-style reviews.
- Turning an outcome off hides it from lists and reports but keeps its evidence.

## 10.3 Course Modules and Progress (Plan M7)

- Teachers organise modules into ordered items with completion requirements, opening dates, prerequisites and "in order" progression on **LMS Manage**; **Student progress** shows where each student is.
- "Activate", "Turn on" and "Show" buttons across the portal (departments, programs, buildings, rooms, tenants, campuses, modules, reports, announcements, materials and others) now work; they previously sent an empty value and silently did nothing.

## 11. Common Issues

1. Faculty cannot see assigned course:
- Check course offering assignment and semester state

2. Students missing from attendance sheet:
- Check enrollment status and offering linkage

3. Results visible for wrong audience:
- Verify publication status and role access settings

4. Timetable conflicts:
- Re-run conflict checks before publish

## 12. Admin Weekly Checklist

- Verify active semester health
- Review pending user/account actions
- Validate attendance anomalies
- Confirm results publication progress
- Publish necessary departmental notices
- Escalate system-wide issues to SuperAdmin

## Phase 40.2 Unified Update (2026-05-21)

- Added alignment note for expanded School/College/University operations and Finance workflows.
- Confirmed mobile-ready user handling for import and seeded data (MobileNumber/PhoneNumber).
- Confirmed campus-assignment aware import compatibility (CampusAssignments, pipe-separated GUIDs).
- Confirmed reporting baseline includes payment summary support for Finance role.
- Clarified release policy: upcoming Mobile APP features are roadmap items and do not change current subscription pricing.
- Pricing policy remains unchanged; newly introduced platform enhancements are included free for existing subscribed plans.

## Phase 40.3 Scoped Governance Update (2026-05-25)

- Department-level Program operations now run under tenant and campus scoped rules with explicit activation and deactivation support.
- Program create and update actions now require department ownership inside effective scope.
- Report Center availability may now vary by tenant and campus because report activation is governed per scope.
- Sidebar and module governance synchronization now updates existing environments so admin-visible menus better match configured role and module policy.
- New governance surfaces may appear only for privileged roles: Admin Users, Tenant Management, and Campus Management.

## Phase 40.4 Institution-Aware Certificates Update (2026-05-26)

- Generate Certificates now uses institution-aware behavior:
	- University mode: generate degree and transcript for scoped, graduation-ready students.
	- School/College mode: upload and manage additional student certificates.
- Additional certificate uploads are admin-managed and remain restricted by tenant/campus/department scope.
- Degree/transcript actions are hidden automatically when university mode is disabled in policy/license.
- Period filter wording is now context-aware (`Class` in university mode; `Semester` in non-university modes).

## Phase 40.6 ISO 27001 + ISO 9001 Compliance Update (2026-06-04)

- Incident reporting workflow now available for Admin users to report security and operational events.
- Data classification scheme applied across all major entities (Public/Internal/Confidential/Restricted).
- Enhanced audit logging with severity, event category, and full context capture.
- Password ageing policy (90-day) and session timeout (30 min) enforced.
- All changes are additive and backward-compatible.

## Phase 40.5 Results and Attendance Governance Update (2026-05-28)

- Results governance now separates write vs publish responsibilities with stricter role checks.
- Correction requests for marks require explicit reason capture and published-state precondition.
- Attendance and result audits should include both bulk seeded rows and non-bulk timeline rows.
- Post-deployment checks now include published/draft result counts and attendance status distribution checks.
- Full demo validation marker is now `DemoDatasetVersion = FullDummyData-v9`.

## 13. Detailed Admin SOP (End-to-End)

This section provides a practical day-cycle flow for Admin operations.

### 13.1 Start-of-Day Checks (10-20 minutes)

1. Open dashboard and review alerts by severity.
2. Validate active academic period status.
3. Check pending requests queue for enrollment, attendance correction, and result-related tasks.
4. Confirm no critical menu visibility regressions were reported after last deployment.
5. Review notifications requiring department-wide communication.

### 13.2 Midday Operations

1. Verify timetables for collision and unpublished changes.
2. Review enrollment exceptions and unresolved drops.
3. Confirm faculty assignment coverage for active offerings.
4. Run report spot-checks for attendance and result publication status.

### 13.3 End-of-Day Closure

1. Resolve or triage all high-priority pending requests.
2. Publish required notices for next-day operations.
3. Capture unresolved items in a handover note.
4. Escalate platform-level issues to SuperAdmin with full context.

## 14. Admin Decision Matrix

Use the matrix below to reduce incorrect escalations.

1. Missing Menu Item
- Check role assignment.
- Check module activation status.
- Check sidebar role access entry.
- Check tenant/campus scope assignment.
- Escalate only if all checks pass and issue persists.

2. Empty Report Data
- Confirm selected filters (department, period, course, date range).
- Confirm user scope is valid for requested data.
- Confirm source data exists in operations modules.
- Escalate only after reproducing with known-valid filters.

3. Faculty Cannot Publish Results
- Confirm publish permission is assigned to role.
- Confirm workflow state allows publication.
- Confirm write scope and institute compatibility.
- Deny or escalate according to governance policy.

## 15. Data Quality Controls

Apply these controls weekly.

1. Enrollment Integrity
- Every active offering should have at least one faculty assignment or a documented reason.
- Dropped enrollments should match request and approval records.

2. Attendance Integrity
- Validate outlier detection (all present, all absent, or repeated identical marks).
- Confirm correction requests include clear reason and traceability.

3. Results Integrity
- Verify no unauthorized draft-to-published transitions.
- Ensure correction entries include reason fields.

4. Notification Integrity
- Confirm critical notices are published once and not duplicated.
- Validate audience targeting for department vs institute-wide messaging.

## 16. Incident Handling Template

When opening a support incident, include all fields below:

- Role of reporter
- Institution mode (School/College/University)
- Tenant and campus (if applicable)
- Department and offering (if academic issue)
- Module and menu key involved
- Exact route or endpoint
- Time of incident with timezone
- Expected behavior vs actual behavior
- Screenshot and request ID/correlation ID if available

## Similarity Checking (Plan M9)

Path: Settings › **Similarity Checking** (SuperAdmin by default; grant Admins in Sidebar Settings). Requires the *Similarity / Plagiarism Checking* licence module.

- **Built-in comparison** needs no account: choose whether it compares with the same assignment, every assignment of the course, or the whole institution.
- **Copyleaks** also checks web pages and publications: enter the account email and API key (stored encrypted, never shown again), optionally *Sandbox*, then **Test connection**. Copyleaks sends results back to the API, so the API's public https address must be set in `Similarity:PublicApiBaseUrl`.
- SuperAdmins can also set the **installation default** used by institutions without their own settings.

## Live Class Settings (Plan M10)

Path: Settings › **Live Class Settings** (SuperAdmin by default; grant Admins in Sidebar Settings). Requires the *Live Classes* licence module.

- **Meeting links only:** teachers paste a link for each class — nothing to connect.
- **BigBlueButton:** API address (`https://…/bigbluebutton/api`) and shared secret (`bbb-conf --secret`).
- **Zoom:** a Server-to-Server OAuth app — account id, client id, client secret; scopes for meetings, reports (attendance minutes) and cloud recordings. Optional host user (default the app's account user).
- **Microsoft Teams:** an Entra app (tenant id, client id, client secret) with OnlineMeetings.ReadWrite.All and OnlineMeetingArtifact.Read.All application permissions, an application access policy, and the organiser's user id.
- Secrets are encrypted and never shown again; changing the service forgets the old secret. **Test connection** checks the details. Set `LiveClasses:PortalBaseUrl` so calendar files link back to the portal.

## Microsoft Teams settings

Path: Live Class Settings › **Microsoft Teams settings** (SuperAdmin by default — it follows the *Live Class Settings* menu, so Admins granted that menu can use it too; only a SuperAdmin sets the installation default). Reads who attended Teams classes — matched to students, so attendance is marked against their student ID — and saves the class chat and linked course channels.

1. Your Microsoft 365 administrator registers an app in the Microsoft Entra admin centre, creates a client secret, adds the Microsoft Graph application permissions `OnlineMeetings.Read.All`, `OnlineMeetingArtifact.Read.All`, `Chat.Read.All`, `ChannelMessage.Read.All`, `Channel.ReadBasic.All` and `User.Read.All`, and grants administrator consent.
2. They allow the app to read teachers' meetings in Teams PowerShell: `New-CsApplicationAccessPolicy -Identity EduSphere -AppIds <client id>` then `Grant-CsApplicationAccessPolicy -PolicyName EduSphere -Global`, and request Microsoft's approval for reading chat and channel messages (protected APIs).
3. Turn on **Connect to Microsoft Teams**, enter the tenant id, application (client) id and client secret, choose **Save each Teams class's meeting chat** and **Copy linked course channels every hour**, **Save**, then **Test connection**.

If Live Class Settings already use Microsoft Teams, that connection is used until separate settings are saved here. Without any connection teachers can still upload the attendance file from Teams.

## Language & Translations (Plan M11)

Path: Settings › **Language & Translations** (SuperAdmin).

- **Default language:** English, Urdu, Arabic, or *the browser's language*. Used for people who have not chosen a language, on the login page, and for emails to them. Everyone can still switch from the top bar.
- **Translations:** shows how many texts are translated per language. **Export to Excel** gives one row per English text with Urdu and Arabic columns (and where it is used). Translators fill in or correct the language columns — keeping `{0}`, `{1}` … — and you **Import** the workbook. Only changed texts are stored (in `App_Data/translations`, or `Localization:OverridesPath`); the portal uses them at once.
- PDFs and emails follow the reader's language; official certificates keep their template language.

## Mobile App (Plan M12)

- Settings live in the API's `appsettings.json` section **Mobile**: `MinimumVersion` (older apps must update), `LatestVersion`, store links, `PortalBaseUrl`, `AppRedirectUri` (also in the portal's settings — must match the app's scheme), and `Fcm` (push: `Enabled`, service-account file). Never commit the Firebase key.
- Parents see only children linked to them (Parent Portal links). Crash reports from phones are stored in `mobile_crash_reports`.
- Institution-branded store builds: `mobile/build-whitelabel.ps1` (see `mobile/README.md`).

## SCORM Packages and Learning Record Store (Plan M13)

- **Package limits and storage** (API `appsettings.json`, section **Scorm**): `StoragePath` (extracted packages; back it up), `MaxPackageMb` (default 500), `MaxUncompressedMb` (2048), `MaxFiles` (20,000), `PlayTokenHours` (12).
- **Isolating package scripts** (recommended): packages are third-party HTML and JavaScript. Point a second host name (e.g. `scorm.your-institution.edu`) at the portal and set the portal's `Scorm:ContentOrigin` to it and `Scorm:PortalOrigin` to the portal's address; the player then runs where it cannot read portal pages or cookies.
- **Learning Record Store (xAPI):** Settings › **Learning Record Store** (SuperAdmin; grant Admins in Sidebar Settings). Create credentials per activity provider — the secret is shown once — and enter the endpoint, key and secret in the activity. Switch credentials off to stop an activity. The latest statements are listed below.

## API Tokens (Plan M14)

Integrations (student information systems, reporting tools, scripts) call the EduSphere REST API with a personal access token. Open **API Tokens** in the sidebar, enter a name (e.g. "Nightly SIS sync"), how many days it is valid (up to 365) and whether it is **Read only**, and press **Create token**. Copy the token at once — it is shown only once; EduSphere keeps only a fingerprint. The token acts as you (your role and access), so give each integration its own token and **Revoke** it when it is no longer used. Administrators see everyone's tokens under **All tokens** and can revoke any of them. Developers: the API's `/swagger` page and `Docs/Public-API.md`.

## Course building, school life and insights (Plans M15–M18)

- **Course Copy, templates and course files:** teachers copy content between courses, share templates that other courses follow, and export or import Common Cartridge, Moodle backups and QTI quizzes.
- **AI help for teachers** (the editor's AI button, drafted quiz questions and rubrics) needs a provider: set `AiChat:Provider`, `AiChat:ApiKey` and `AiChat:Model` (optionally `AiChat:BaseUrl` and `AiChat:MaxTokens`) in the API's settings. Without them the AI buttons are hidden.
- **School News, Events and Forms** for the school, a campus, a year level or one class; news can have pictures and comments.
- **Bookings:** teachers offer parent–teacher interviews and office hours; admins can manage the times of every course in the school.
- **House Points:** add the houses (**Add the house**: name, colour, motto), put students in them by registration number or **Sort the students without a house evenly**, and give points to whole houses.
- **Pastoral Care:** set up the wellbeing team (who sees confidential notes and check-ins), follow up notes and support plans.
- **Message Safeguarding:** review reported and flagged messages (with the messages around them), close each as no concern or a concern with what was done, hide a message, pause someone's messaging, set the **watch words** and whether students may start conversations.
- **Badges and certificates** for the whole school or a course; **Portfolios** shared with staff.
- **Students at Risk** for every course of the school; risk scores (0–100) from attendance, missing work, marks, falling marks, inactivity and late work; thresholds `AtRisk:HighScore` (50) and `AtRisk:MediumScore` (25), checked every `AtRisk:CheckEveryHours` (6) hours.
- **Report Builder:** reports about students, enrolments, attendance, assignment work, quiz attempts, results, courses and students at risk, shared with roles and sent on a schedule.
- **Course Catalogue:** students join open courses themselves (seats and prerequisites still apply), or with a course's join code.
- The **User Manual** (chapters 17–20) explains each page with screenshots; demo data for all of it: `Scripts/School-Demo-Data/05-School-Life-Demo.mjs`.


## Absence alerts, the lesson planner and the AI Assistant (Plan M19)

- **Absence Explanations** shows the school's absences families were told about, their explanations and the decisions. Students without a linked parent are marked "No parent is linked" — link parents on **Parent Links** so families are told.
- **Lesson Planner** and the AI buttons need an AI provider; a free local model works (see the SuperAdmin Guide, 9.17).
- The **AI Assistant** answers questions about using EduSphere from these guides; admins get the admin and teacher guides as well as the general ones.

## Class Builder (Plan M19.9)

- **Class Builder**: plan next year's classes for a year level of your departments. Create the plan (present class, the new classes' names, most students in a class, friends each family may name), open requests until a date, balance, change the classes by drag and drop, choose the teachers and publish.
- **Must** = has to be kept; other requests are wishes; **Set aside** = not used. Names families typed that fit no student, or several, ask you which student is meant. Families never see the other students, other requests or what became of theirs.
- Balancing looks at size, averages, support plans (not confidential ones), groups you set and friends. Lock a student (**Change** on the card) to keep them where they are.
- Publishing tells each family its class; it does not promote students or change courses. Then **Enrol a class in its courses** enrols all its students at once (tick **Do not check for timetable clashes** while this year's courses still run).

## School Reports (Plan M20.1)

- **School Reports › New reports**: choose the campus, the classes, the part of the year, when the comments are due, which results to show (for example only the midterm) and whether attendance, learning outcomes and ratings for effort and behaviour are on the reports. Choose a class teacher for each class that gets general comments, then click **Let the teachers write**.
- Check the courses under **To check**: **Approve**, or **Send back** with what to change. **Remind who has not finished** tells the teachers who are late. You can also write or change comments yourself.
- **Publish to families** gives every student and parent the report (portal, app, PDF). Courses that were not handed in show the marks without the teacher's words. **Hold back** keeps one student's report from the family.
- A published report does not change by itself. To correct one: **Students** next to the class, the student, **Correct this report**. The family is told.
- Letter grades come from the grade bands in Grading Configuration.
- **Generate Certificates**: report cards now show only what is recorded. Completion certificates show the student's own years of admission and completion. Certificates made before 3 December 2026 can have wrong years, marks or names of signatories: make them again.

## Rooms & Equipment (Plan M19.10)

- **Rooms & Equipment › What can be booked**: **Add these rooms** makes the timetable's rooms bookable (of all your campuses or one); add equipment with how many there are, or other places. Choose for each whether an admin approves bookings; switch off what should not be booked.
- **To approve** lists bookings that wait (the time is held). A weekly booking is approved or declined for all its weeks. You can cancel anybody's booking; they are told, with your note.
- Nothing is booked over a lesson of a published timetable while its semester runs. Moving a lesson later does not cancel bookings.

## Message templates and groups (Plan M19.11)

- **Messages › Templates and groups**: tick **All staff of the school may use it** to share a template or group. A shared group reaches, for each person, only the people they may write to.
- Groups can follow a class or semester of your departments (its parents, students or both). Admins write to up to 2000 people at once.
- **Also send the whole text by email / by SMS** works when the server is set up for it (SuperAdmin-Guide 9.24).

## Sports (Plan M19.12)

- **Sports**: make teams, choose their coaches (teachers) and close teams at the end of the season. Coaches keep members, fixtures and results; you can do all of that too.
- **New choice** lets students of some classes choose a sport for a season: enter the sports and places, open it, give out the places (first choices first, then a lot), change places by hand, publish, and make the teams.

## Sign-in Cards (Plan M19.14)

- **Sign-in Cards**: cards with a QR code for the courses of your departments. They work only while a teacher (or you) has opened signing in for a course of the student; tick **Also outside lessons** only where you must.
- Codes are shown once. Stop a lost card, or make a new one (the old one stops). **Code for now** helps a student who forgot their password: once, within ten minutes.

## AI use (Plan M19.8)

- **AI Use** shows the log of every use of AI in your departments: when, who, the feature (AI Assistant, quiz questions, rubric, lesson plan, rewriting), the course and item, the result (answered, refused, no answer) and tokens — never the questions or answers. Choose a course to see only its log and to set where its students may use the assistant, as its teacher does.

## Polls (Plan M19.7)

- **Polls › New poll:** a question with 2 to 10 answers for the whole school, a campus, a year level or a class (students, parents and/or staff), or **Add a poll** under one of your news posts (then for the post's audience). Choose one or several answers, anonymous or not, who sees the results (after voting, after closing, or only you) and an optional closing time. **Polls I manage** shows the counts, who voted for what (unless anonymous) and how many of those asked have voted; **Close the poll** or **Open again**. Answers are fixed once votes come in.

## Email summaries (Plan M19.6)

- Staff, students and parents can get one email with their unread notifications, daily or weekly (**Notifications › Email summary**, or Settings in the app), instead of an email for each. Accounts need an email address for it; nothing is sent when there is nothing new, and every email has a link to stop it.

## Medical records and excursions (Plan M19.4–M19.5)

- **Medical Records:** choose a student (or find one by name or registration number) to keep their conditions and allergies (how serious, the signs, what staff should do — needed for severe and life-threatening ones), medicines (dose, when and how, whether the school keeps a supply, expiry date), the family doctor and sick-bay visits. **Record the visit and tell the family** tells the parents at once. What parents add in the app is marked **From a parent, not checked yet** until you click **Mark as checked**. Medicines the school keeps that expire within 30 days are listed on the left; families are told 14 days before. Every look at a record and every change goes into the audit log; medical details never go to the AI.
- **Medical Alerts:** the allergies, conditions that need attention and medicines kept at school of every student who has any, with what to do. Teachers see the same for the students they teach (they cannot open Medical Records).
- **Excursions:** teachers plan a trip for an event; you decide the approval steps (**Approve**, or **Do not approve** with a reason). You cannot decide a step for a trip you planned, nor two steps of the same trip — another administrator (or the SuperAdmin) decides the next one. Once approved, parents give consent and pay in the app; on the trip's page **Confirm paid** a bank transfer, **Mark paid** cash at the office, or **Waive** the cost. **Remind families who have not answered or paid**, **Download (CSV)** and the **Roll on the day** (cleared students only, with their medical alerts) are on the same page.

## Figures and names (December 2026)

- **Names instead of sign-in names:** Students, Courses (the teacher), Gradebook, Student Lifecycle, Announcements, Helpdesk, Timetable Admin and Analytics show the full name. **Search** finds people by their name too.
- **Average marks** (Analytics) is a percentage of the marks possible. Students without a result are left out. Earlier it was an average of raw marks, so the figure can differ from the one you noted before.
- **Reports, Attendance, Enrollments, Gradebook, Grading Config** open with the course that has the most students; **Payment Summary** shows every receipt until you filter it.
- **Timetables** of a school or college are called "Class 9 of …" and are listed class by class.
- **Enter Results** works for a whole class: choose the exam type, type the marks in the grid and press **Save marks**; then **Publish All**. The exam types are the active components of Result Calculation. Schools see percentages as the grade.
- **Attendance** is corrected with **Correct** (Present, Absent, Late, Excused).
- **Grading Config:** the grading of a course is changed by a SuperAdmin; admins and teachers see it read-only.

## Your school's records only (December 2026)

- **Several schools on one installation:** you see and change the records of your own school only. This now covers every page: helpdesk tickets, change requests, sign-in sessions and login activity, API tokens, learning outcomes and the lists in filters. An address copied from another school answers "You do not have access to this record."
- **Pages open with a course:** Assignments, Results, Enter Results, Announcements, Discussions, Course Content, Course Copy, Activities, Module Progress, Assignment Policies, Student Lifecycle and the timetables open with the course that has the most students. Choose another one with the filters at the top.
- **Promoting students** (Results) is done by admins; teachers no longer see the button.
- **Helpdesk:** **Resolve** and **Close** are shown only while they make sense. A closed ticket can be reopened by the person who wrote it.
- **Messages:** when a code or name is taken, the page says "This already exists: the code or name is used by another entry."

## 17. Admin Handover Template

Use this at shift handover or weekly closure.

1. Pending approvals:
- Enrollment: <count>
- Attendance corrections: <count>
- Result corrections/publication requests: <count>

2. Operational risks:
- Timetable conflicts: <count>
- Unassigned offerings: <count>
- Data quality anomalies: <count>

3. Escalations sent to SuperAdmin:
- <ticket IDs>

4. Notices published:
- <notice titles and audience>

