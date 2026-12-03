# SuperAdmin User Guide

Version: 2.0  
Date: 29 November 2026  
Completion Status: Phase 38 complete + ISO 27001 & ISO 9001 Compliance (Phases 1-10) + 2026-06-15 Certificate Enhancements

## 1. Purpose

This guide is for platform-level administrators responsible for licensing, module governance, role access controls, and cross-department platform operations in Tabsan EduSphere.

## 1.1 What's New (June 2026)

- **Professional Certificates** — All 4 certificate types now use professional DOCX templates with navy+gold branding.
- **Institution-Aware Scoring** — University=GPA; School/College=Percentage. Completion eligibility: School≥Class10, College=Class11+12.
- **Certificate Naming** — {RegNo}-{Type}.docx with sanitized filenames.
- **LibreOffice PDF** — Headless DOCX→PDF adapter with auto-detection.
- **MFA Login** — TOTP code validated on same login page; returns 400/401.
- **Dropdown Filters** — Deactivated tenants/campuses hidden from dropdowns.
- **Reports** — Program + Department columns; run without filter selection.
- **Session Timeout** — 5-minute idle logout.
- **Semester Order** — Ascending (oldest first).

## 1.2 What's New (May 2026)

### Governance and Enforcement (Phase 24)
- Backend module enforcement and module-aware sidebar visibility now operate together for safer governance (Phase 24.2-24.3).
- Institution policy and report/analytics scoping behavior has been hardened for parity and authorization consistency.

### Analytics and Reporting (Phase 31)
- Advanced analytics now include top performers ranking, performance trend analysis, and comparative department metrics for admin/faculty/student surfaces (Phase 31.2).
- Institution-specific report sections for School, College, and University contexts automatically filter available reports (Phase 31.1).
- Standardized analytics export metadata across all export surfaces with support for queued jobs on large exports (Phase 31.3).
- New analytics endpoints for top-performers, performance-trends, and comparative-summary with institution-scoped authorization.

### Portal and Infrastructure
- Parent portal capabilities can now include linked-student read surfaces and parent notification fan-out.
- Phase 33 tenant-scope isolation was delivered for tenant operations settings (onboarding, subscription, tenant profile).
- Institution-aware academic vocabulary (Semester/Grade/Year, GPA/Percentage/Marks) configured via license policy.

## 1.2 Documentation Baseline (15 May 2026)

- User import templates are now role-specific under User Import Sheets: faculty-admin-import-template.csv and students-import-template.csv.
- Standard DB deployment run path is Scripts/01 through Scripts/05.
- Consolidated cross-phase planning and enhancement record is maintained in Docs/Consolidated-Execution-Enhancements-Issues.md.

## 1.3 Final Release Packaging Update (Phase 37/38)

- Runtime app and license app are published as separate deliverables.
- Non-runtime documents (including user guides and training assets) are packaged separately.
- Execution evidence:
	- Artifacts/Phase37/Publish-Separation-20260515.md
	- Artifacts/Phase38/NonRuntime-Asset-Separation-20260515.md

## 2. SuperAdmin Responsibilities

Primary responsibilities:
- Platform bootstrap and security posture oversight
- License activation and renewal lifecycle
- Global module activation/deactivation
- Role-level menu and report access governance
- High-impact operational approvals and audit review

SuperAdmin actions can affect all users. Use change control and approval procedures before major updates.

## 3. Initial Environment Readiness

Before onboarding users, confirm:
- License state is active
- Mandatory modules are enabled
- Roles and baseline permissions are seeded
- Department foundations are created
- Authentication and email settings are valid

Recommended startup sequence:
1. Activate valid license.
2. Verify module status.
3. Verify role and sidebar access.
4. Create department admins.
5. Hand over daily operations to Admins.

## 4. License Management

Path: Sidebar > System Settings > License Update

Typical flow:
1. Generate license file using KeyGen utility.
2. Upload license file in License Update screen.
3. Verify status, type, activation time, and expiry details.

Operational controls:
- Keep license private keys outside application servers.
- Store generated licenses in secure vaults.
- Track renewal windows proactively.

What people are told (December 2026):
- The server's licence is checked whenever the app connects, at every sign-in (portal and app), when the app is opened with a saved sign-in, and when somebody returns to it after an hour or more.
- **No licence**, **Licence expired** or **Licence not valid** (changed, or for another address) is shown on the sign-in page, as a banner on every page of the portal, and as a message in the app. SuperAdmins get a link to **License Update**; others are asked to tell the school.
- Signing in stays possible. With `Licensing:EnforceReadOnlyWhenUnlicensed` on (the default) nothing can be saved until there is a valid licence; with it off only the messages are shown.
- `GET /api/v1/license/notice` gives the state without signing in (no dates or other details). The expiry is compared with the clock every time; the signed file is verified again at least every five minutes.

## 5. Module Governance

Path: Sidebar > System Settings > Module Settings

You can:
- Enable or disable optional modules
- Keep mandatory modules always active
- Align module rollout with institutional readiness

Change policy recommendation:
- Announce activation/deactivation before applying
- Validate role assignments after any module change
- Monitor logs for post-change errors

## 6. Sidebar and Feature Access Control

Path: Sidebar > System Settings > Sidebar Settings

Use this area to:
- Grant or revoke role access to specific menus
- Keep sensitive menu items restricted
- Validate visibility for each role

After access changes:
- Test as each role (or use delegated test accounts)
- Confirm no unintended privilege exposure

## 7. Report Access Governance

Path: Sidebar > System Settings > Report Settings

You can configure:
- Which reports exist and are active
- Which roles can access each report

Governance best practice:
- Grant least privilege
- Review report permissions monthly

## 8. Theme and Global UX Policy

Path: Sidebar > System Settings > Theme Settings

You may define default theme behavior and user personalization policy depending on deployment settings.

For accessibility:
- Keep high-contrast option available
- Avoid theme policies that reduce readability

## 9. Security and Audit Oversight (ISO 27001 Enhanced)

### 9.1 Audit Logging (ISO 27001 A.12.4)

The audit_logs table now captures full context for every auditable action:
- **ActorRole**: The role of the user performing the action.
- **UserAgent & DeviceInfo**: Client browser and device details.
- **CorrelationId**: Unique ID for tracing actions across distributed services.
- **Severity**: Event severity — Info, Warning, Error, or Critical.
- **EventCategory**: Event grouping — Security, Academic, Financial, System, Compliance, UserManagement.

Audit logs are **immutable** — records cannot be updated or deleted. Any attempt to modify audit data is blocked at the database level.

To review audit logs, use the audit dashboard at **Settings > Audit Logs** with filters for:
- Actor user, role, action, entity name
- Severity level and event category
- Date range and correlation ID
- Export to CSV, Excel, or PDF for compliance evidence

### 9.2 Password Policy & Session Security (ISO 27001 A.9.4)

- **Password Ageing**: Passwords expire after 90 days. Users are prompted to change on next login.
- **Password History**: The last 5 passwords cannot be reused. History entries auto-expire.
- **Account Lockout**: 5 failed attempts trigger account lockout.
- **MFA (Multi-Factor Authentication)**: TOTP-based MFA available; enable in user profile.
- **Idle Session Timeout**: Sessions without activity for 30 minutes are revoked.
- **Session Management**: View and revoke active sessions at **Settings > Account Security > Active Sessions**.

### 9.3 Login Activity Monitoring (ISO 27001 A.12.4.1)

Every login attempt is recorded in the `login_activity_logs` table with:
- Username, IP address, user agent, device info
- Success/failure status and failure reason (InvalidCredentials, MfaRequired, ConcurrencyLimitReached, SessionRiskBlocked)
- Risk level assessment (Low/Medium/High)
- Account lockout state at time of attempt

Review login activity at **Settings > Login Activity** with filters for user, status, risk level, date range.

### 9.4 Data Protection & Classification (ISO 27001 A.8.2, A.18.1.4)

- **Data Classification**: Entities tagged as Public, Internal, Confidential, or Restricted. View at **Settings > Data Protection > Classifications**.
- **Encryption Service**: AES-256-CBC encryption available for sensitive data. Access via Data Protection API.
- **Data Masking**: PII masking for UI display (email, phone, name).
- **GDPR Consent**: `ConsentToMonitoring` flag on user accounts. `DataRetentionDate` for data lifecycle management.

### 9.5 Incident Management (ISO 27001 A.16)

Full incident lifecycle tracking at **Settings > Incidents**:
- **Status flow**: Open → Investigating → Resolved → Closed (reopen supported)
- **Severity**: Low / Medium / High / Critical
- **Category**: Security / Breach / DataLoss / AccessViolation / System / Other
- **Assignment**: Assign incidents to investigators; track resolution timeline

### 9.6 Backup & Disaster Recovery (ISO 27001 A.17)

Backup operations logged in `backup_logs` with:
- Type (Full/Differential/Log), file path, size, duration
- Status (Started/Completed/Failed/Verified), checksum, error details
- Backup verification records in `backup_verification_logs` (IntegrityCheck, RestoreTest)

Review backup status at **Settings > Backup**, including latest status summary per backup type.

### 9.7 Policy Document Management (ISO 9001 7.5)

Version-controlled policy documents at **Settings > Policy Documents**:
- **Status**: Draft → Published → Archived
- **Access Level**: Public / Internal / Confidential / Restricted
- **Version History**: Every content update creates an immutable version record
- **Categories**: Security, Compliance, Academic, Operations

### 9.8 Compliance Dashboard (ISO 27001 + ISO 9001)

Aggregated compliance posture at **Settings > Compliance** with 7 sections:
1. **Audit**: Recent activity, severity distribution, event categories
2. **Security**: Active sessions, password policy compliance, MFA adoption
3. **Backup**: Latest operations, verification results, DR readiness
4. **Incidents**: Status breakdown, severity distribution, aging
5. **Activity**: Login trends, failure patterns, suspicious IPs
6. **Data Protection**: Classification coverage, consent tracking
7. **Documents**: Policy document status, version counts

### 9.9 Data Integrity Checks (ISO 27001 A.12.7)

Automated integrity verification at **Settings > Data Integrity** covers:
- Audit coverage for critical entities
- Orphaned active users without role assignments
- Student accounts without profiles
- Open offerings in closed semesters
- Unpublished results with pending marks
- Dropped enrollment consistency
- Pending modification requests

### 9.10 Single Sign-On (Plan M1, October 2026)

Configure Microsoft Entra ID, Google Workspace, other OpenID Connect or SAML 2.0 sign-in at **System Settings > Single Sign-On** (SuperAdmin only, requires the licensed **Single Sign-On** module):
- Installation-wide or per-tenant providers (tenant users open `/Login?tenant=CODE`).
- Values to register at the identity provider are shown on the page (redirect URI, SAML entity ID / ACS, SP metadata download).
- Policies per provider: automatic linking by verified email, allowed email domains, trust the provider's MFA, and **Require single sign-on** (password login off for that scope; SuperAdmins always keep password sign-in).
- Users manage their links under **Two-Factor Authentication > Linked sign-in accounts**.
- Login-activity records (`/api/v1/login-activity`) include the sign-in method (`password` / `sso:<Provider>`); settings changes, links and unlinks are audited.

Step-by-step provider setup, roll-out checklist and troubleshooting: [SSO Setup Guide](SSO-Setup-Guide.md).

- **SAML service-provider certificate (October 2026):** EduSphere signs SAML requests and decrypts encrypted assertions with its own certificate, created on first use in `AuthSecurity:Sso:SpCertificateFile` (default `<app-data>/Tabsan/saml-sp-certificate.json`). Back it up and give every API server the same file; replacing it means downloading the SP metadata again and updating it at each SAML IdP. Attribute mapping and the SAML switches are described in the [SSO Setup Guide](SSO-Setup-Guide.md) §6.5 and §7.1.

### 9.11 Submission Files and Document Conversion (Plan M3, October 2026)

- Assignment files are stored by the API in its media storage (`MediaStorage` section) and are only served to the student who submitted them and to staff of the same tenant/campus — never from a public folder. Files uploaded before Plan M3 stay at their old portal address until migrated.
- Word, PowerPoint, Excel, OpenDocument, RTF and text submissions are shown in the grading viewer as PDF after conversion by a [Gotenberg 8](https://gotenberg.dev) service. Set `DocumentConversion:GotenbergUrl` (for example `http://gotenberg:3000`; `docker-compose.yml` already runs one) and keep the service on an internal network. Without it, those files are download-only and everything else works.
- The conversion worker runs inside the API (`DocumentConversion:WorkerEnabled`, `PollSeconds`, `BatchSize`, `TimeoutSeconds`). Several API nodes can run it safely. A file that fails three times is marked *Failed*; graders can press *Try the preview again* after the service is fixed.
- Annotated PDFs need a sans-serif font on the API host (the Docker image installs DejaVu; on Windows Arial is used). Without one, fonts bundled with PDFsharp are used.

### 9.12 Installable App and Web Push (Plan M4, October 2026)

- The portal is a Progressive Web App: the manifest takes the institution's name and logo from **Dashboard Settings › Branding**. Installation and push need the portal on **https** (localhost works for testing).
- Web Push needs a VAPID key pair. The API creates one on first use in `WebPush:KeyFile` (default: the service account's app-data folder, `Tabsan/vapid-keys.json`) or reads `WebPush:PublicKey` / `WebPush:PrivateKey`. Every API node **and** the BackgroundJobs service must use the same keys; back the file up — new keys mean every browser has to turn notifications on again. In Docker the key file is on the `api_keys` volume.
- Set `WebPush:Subject` to a real `mailto:` or `https:` contact (Apple requires it). `WebPush:AllowedHosts` lists the push services subscriptions may point to (Google, Mozilla, Microsoft, Apple by default) — only extend it for a push service you trust.
- Set `WebPush:Enabled=false` to switch device notifications off; in-portal notifications are unaffected.
- **Checking on a phone (about 2 minutes).** The portal must be on https (e.g. the test link). *Android (Chrome):* open the portal, sign in, menu ⋮ › **Install app** (or **Add to Home screen**) — an EduSphere icon appears; open it from the icon, go to **Notifications › Notifications on this device › Turn on**, allow notifications, press **Send a test** and lock the phone — "Notifications are working" should appear in the notification tray. *iPhone/iPad (iOS 16.4 or later, Safari):* open the portal, Share › **Add to Home Screen** (the app is named EduSphere), open it from the Home Screen icon (notifications work only there), sign in, then turn on notifications and send a test as above. *Offline:* open the Dashboard, switch on flight mode and reopen it — a saved copy appears with the offline notice. **Turn off** removes the phone from the device list.

### 9.13 External Tools — LTI 1.3 (Plan M5, October 2026)

- Set `Lti:PlatformUrl` in the API settings to the portal's public https address (the platform issuer) and keep `Lti:KeyFile` (platform signing keys, created on first use) on storage every API node shares — back it up. In Docker it is on the `api_keys` volume.
- **System Settings › External Tools** shows the values to give each tool vendor, registers tools (client ID and deployment ID are generated), limits a tool to a department or a course with deployments, and turns tools on or off. Only SuperAdmins can **rotate the signing key**; the previous key stays published for `Lti:RetiredKeyDays`.
- Admins can manage the registry once you grant the **External Tools** menu in Sidebar Settings.
- Choose the least personal data a tool needs (*Nothing / Name / Email / Name and email*), and allow grades or the class list only when the tool needs them. All registry changes are audited.

Step-by-step registration, teacher workflow and troubleshooting: [LTI Tool Setup Guide](LTI-Tool-Setup-Guide.md).

- **LTI Dynamic Registration (October 2026):** tools with a registration URL register themselves from External Tools and start switched off for review — see the [LTI Tool Setup Guide](LTI-Tool-Setup-Guide.md) §2.

### 9.14 Learning Outcomes & Mastery (Plan M6, October 2026)

- Activate the **Learning Outcomes & Mastery** module (`outcomes`) in Module Composition; menus **Learning Outcomes** (Admin, Faculty) and **My Outcomes** (Student) are seeded.
- Outcomes created by a Super Admin without a tenant are installation-wide and visible to every tenant; tenant admins manage their own.
- Evidence is calculated when work is graded, posted or hidden, when quiz attempts finish or are regraded, and when tool scores arrive (LTI). After bulk data changes, use **Recalculate** on a course's mastery gradebook.

### 9.15 Shared Storage, Request Limits and API Tokens (Plan M14, October 2026)

- **Shared storage for several API servers:** set `MediaStorage:Provider` to `AzureBlob` (`MediaStorage:AzureBlob:ConnectionString` or `ServiceUri` + `SasToken`, `Container`) or `S3` (`MediaStorage:S3:Bucket`, `Region` or `ServiceUrl` for MinIO/R2/Wasabi, access keys or the server's AWS role; `DisablePayloadSigning: true` for Cloudflare R2). Submissions, converted documents, uploads and SCORM package files then go to that store, and downloads use short-lived signed links. Files already stored locally are not moved automatically — copy them to the store with the same paths before switching.
- **Request limits** (`RateLimiting`): per signed-in user 600 requests/minute, per API token 1,200, per address without sign-in 300. Over the limit, callers get 429 with Retry-After. `ExemptIps` lists addresses (or ranges such as `10.0.0.0/8`) never limited by address — by default only the server itself, which covers a portal on the same server. **When the portal runs on another server or container, add its address or network**: the portal makes the sign-in calls for all users, and they would otherwise share one 300/minute allowance (a problem at the start of an exam). Behind a reverse proxy, also set `ReverseProxy:Enabled` and `KnownProxies` so the API sees real client addresses.
- **API tokens** (`ApiTokens`): `AllowedRoles` (default Admin and SuperAdmin), `MaxLifetimeDays` (365), `MaxTokensPerUser` (20). Creating and revoking tokens is audited (`ApiTokenCreated`, `ApiTokenRevoked`).
- **Accessibility:** the portal passes automated WCAG 2.1 AA checks; see `Docs/Accessibility-Conformance-Report.md` for the conformance report and known limitations. Custom theme and branding colours are not covered by the audit — check contrast when you change them.

### 9.16 Course building, school life and insights (Plans M15–M18, November 2026)

- **Menus** (seeded at API start): Message Safeguarding, Students at Risk, Report Builder, Course Catalogue, Bookings, House Points, Badges, My Badges, Portfolios, School News, Events, Forms, Pastoral Care and Wellbeing. Adjust role visibility in Sidebar Settings as usual.
- **Super admins see every school** in Students at Risk and the Report Builder (with a School column); other school pages (pastoral care, house points, activities) follow the super admin's own tenant.
- **AI for teachers:** `AiChat:Provider`, `AiChat:ApiKey`, `AiChat:Model`, `AiChat:BaseUrl`, `AiChat:MaxTokens`. Keep the key in a secret store, not in appsettings.json.
- **Students at Risk:** `AtRisk:Enabled`, `AtRisk:HighScore` (50), `AtRisk:MediumScore` (25), `AtRisk:CheckEveryHours` (6). The InsightsWorker also sends scheduled custom reports.
- **Open Badges:** badge and certificate check links (`/verify/...`) and shared portfolios are public on purpose; everything else needs a sign-in.
- **Admins of several campuses:** assign an admin to departments of other campuses (Departments › admin assignments) and they can open those departments' courses — module progress, quizzes, assignments, results, enrolment, live classes, outcomes, SCORM and LTI — as well as their own campus's. Remove the assignment to take that away.
- **Request limits:** a person using the portal and the app heavily at once can reach the per-user limit (600 requests a minute); the portal then shows "Too many requests. Please wait a moment and try again." with Retry-After instead of an error page.
- **Database:** the migrations up to `HousePoints` (20261128211710) are in `Scripts/01-Schema-Current.sql` and are applied by the API at start-up.


### 9.17 Free local AI, the AI Assistant's knowledge and absence alerts (Plan M19, December 2026)

- **A free AI on the school's own computer.** Install Ollama (ollama.com, MIT licence) on the API server or a computer next to it, then download an open model, for example `ollama pull qwen2.5:3b` (Apache 2.0, about 2 GB; runs well on a 6 GB graphics card). Point the API at it — no key is needed, nothing leaves the school and there is no charge:
  `AiChat__Provider=OpenAI`, `AiChat__BaseUrl=http://127.0.0.1:11434/`, `AiChat__Model=qwen2.5:3b`. Restart the API: the AI buttons, the Lesson Planner and the AI Assistant appear for teachers.
- **Choosing a model.** A 3B model drafts good questions from a pasted passage, plans lessons and answers "how do I…" questions in about 2–6 seconds on a GPU, but gets arithmetic wrong and cannot translate into Urdu or Arabic well. For better maths and translation use a larger model (`qwen2.5:7b`, about 5 GB; slower on a 6 GB card) or a paid service (`AiChat:Provider=Anthropic` with `AiChat:ApiKey`).
- **Other AI settings:** `AiChat:Temperature` (0.2: answers keep to the guides' wording), `AiChat:TeacherDailyLimit` (200 drafts per teacher per day), `AiChat:KnowledgePath` (another folder of guides).
- **What the AI Assistant knows.** It answers from the user guides in this folder and the User Manual's text, copied next to the API into `Knowledge` when it is built (after changing the manual run `node tools/user-manual/export-knowledge.mjs`). Each question brings the most relevant sections into the assistant's instructions, and each role only gets the guides written for it. The change log and the licence key-generator guide are never used. Nothing is retrained: update the guides and the answers follow.
- **Absence alerts** (Absence Explanations page): `AbsenceAlerts:Enabled` (true), `AbsenceAlerts:DelayMinutes` (30 — the wait after a mark, so mistakes can be corrected first), `AbsenceAlerts:IncludeLate` (true). Parents are told once per child per day; marks older than a day are never sent.

### 9.18 Medical records and excursions (Plan M19.4–M19.5, December 2026)

- **Medical Records** (Admin) and **Medical Alerts** (Admin, Faculty) are under the student information licence (`sis`); **Excursions** (Admin, Faculty) under `notifications`. Medical records are sensitive: every look and change is audited, teachers only see alerts, and nothing medical is sent to the AI. Families are told 14 days before a medicine the school keeps expires (checked every hour).
- **Excursion settings:** `Excursions:ApprovalSteps` — the steps in order, separated by semicolons (default `Head of department;Principal`; up to 5); `Excursions:AllowSameApprover` (false — one person may not decide two steps of the same trip; set true for a school with a single administrator); `Excursions:PaymentInstructions` — what families read about paying (for example the school's bank account). Approvers are the school's active Admins (the SuperAdmins when a school has none).
- **Payments:** families pay by bank transfer (giving the reference) or at the office, and the office confirms; card payments need a payment provider, which is not built in yet.

### 9.22 Class Builder (Plan M19.9, December 2026)

- Menus **Class Builder** (Admin) and **Class Requests** (Faculty, Student) under the `sis` licence (`/api/v1/class-plans`); parents use the app. Admins plan the programmes of their departments; SuperAdmins those of their school (or every school). Up to 600 students and 20 classes in a plan.
- Tables `class_plans`, `planned_classes`, `class_plan_students` and `class_requests` (migration `ClassPlans`). Requests may hold sensitive notes about children: they are deleted with the plan, and a plan can be deleted while it is a draft. Publishing, reopening and deleting are in the audit log (`ClassPlanPublished`, `ClassPlanReopened`, `ClassPlanDeleted`).
- New notification type `Classes` (requests opened; a student's class).

### 9.23 Rooms & Equipment (Plan M19.10, December 2026)

- Menu **Rooms & Equipment** (Admin, Faculty, Finance) under the `attendance` licence, as the timetable (`/api/v1/facilities`). Admins manage the campuses of their departments; staff see their campus and what belongs to the whole school. Tables `bookable_resources` and `resource_bookings`. Two people booking the same thing at the same moment: one waits and is told it is taken.

### 9.24 Message templates, groups, email and SMS (Plan M19.11, December 2026)

- `/api/v1/messages/tools`, `/templates`, `/groups` (staff). Tables `message_templates`, `message_groups`, `message_group_members`.
- **By email** needs the mail server: `Email:SmtpHost` with `Email:Username` and `Email:Password` (or a relay without sign-in: `Email:EnableSsl` false). **By SMS** needs a Twilio account: the environment variables `TWILIO_ACCOUNT_SID`, `TWILIO_AUTH_TOKEN` and `TWILIO_PHONE_NUMBER` (each SMS costs money; numbers with country code). Without them the ticks are greyed out. Both are sent in the background, one address after the other; addresses that fail are in the log. A restart of the API loses what has not been sent yet; the messages in EduSphere itself are not affected.

### 9.25 Sports (Plan M19.12, December 2026)

- Menu **Sports** (Admin, Faculty, Student; parents in the app) under the `notifications` licence (`/api/v1/sports`). Tables `sport_teams`, `sport_team_members`, `sport_fixtures`, `sport_fixture_replies`, `sport_choice_rounds`, `sport_options`, `sport_choices`. New notification types `Sports` and `Facilities`.

### 9.26 My Notebook (Plan M19.13, December 2026)

- Menu **My Notebook** (Student) under the `courses` licence (`/api/v1/notebook`). Notes are in `student_notes`; no role can read another person's notes through EduSphere. They are in the database and its backups as plain text, so treat those as confidential.

### 9.27 Sign-in Cards (Plan M19.14, December 2026)

- Menu **Sign-in Cards** (Admin, Faculty) under the `sis` licence (`/api/v1/sign-in-cards`); signing in is `POST /api/v1/auth/card` (no sign-in needed) and the portal's `/Login/Card`. Switch the feature off for the whole installation with `CardSignIn:Enabled` = false.
- Codes have 12 random characters (59 bits); only SHA-256 hashes are kept (`sign_in_cards`). Cards work only while a course of the student is open (`card_sign_in_windows`), unless an admin made them for any time. Never for accounts that are not students', that use two-factor sign-in, or where single sign-on is required. Making and stopping cards is in the audit log (`SignInCardsMade`, `SignInCodeMade`, `SignInCardStopped`); signing in with one is in the login activity with the method `card`.
- The QR codes hold the portal's address. Behind a proxy that does not forward the address, set `Sso:PublicBaseUrl` to the public address of the portal.
- All tables of 9.23–9.27 are in the migration `SchoolLife` (and `Scripts/01-Schema-Current.sql`).

### 9.28 School Reports (Plan M20.1, December 2026)

- The menu **School Reports** is switched on for Admin, Faculty and Student under Sidebar Settings (licence module: sis). A SuperAdmin manages the reports of every school; choose a campus when setting up reports.

### 9.21 AI use: rules and log (Plan M19.8, December 2026)

- Menu **AI Use** (Admin, Faculty) under the `ai_chat` licence (`/api/v1/ai/courses/{id}/rules`, `/api/v1/ai/log`, `/api/v1/ai/allowed`). The API applies the rules: a student's question from a page where the assistant is off is refused before it reaches the AI provider. Teachers see their own courses, admins their departments, SuperAdmins their school (or every school).
- Tables `ai_rules` and `ai_uses` (migration `AiGovernance`). The log holds no text; entries are kept until you delete them from the table. The assistant's conversations are still stored for each person in `chat_conversations`; only that person can open or continue them. Saving rules is in the audit log (`AiRulesSaved`).

### 9.20 Polls (Plan M19.7, December 2026)

- Menu **Polls** (Admin, Faculty, Student, Finance; parents vote in the app) under the `notifications` licence (`/api/v1/polls`). Teachers ask their own classes; admins their school (or campus); SuperAdmins any school. Opening a poll tells its audience once (notification type School news). Tables `school_polls`, `poll_options`, `poll_votes` (migration `Polls`); every create, change, open, close and removal is in the audit log.

### 9.19 Email summaries of notifications (Plan M19.6, December 2026)

- Everyone chooses on **Notifications** (portal) or in the app's Settings whether they get one email with their unread notifications, daily or weekly at an hour in their own time zone. While it is on, single notification emails (`NotificationEmail`) stop for that person unless they ask for both. A background job checks every 5 minutes; nothing is sent when there is nothing new; a failed send is tried again with the same notifications.
- **Settings (`EmailDigest`):** `Enabled` (true; false hides it and sends none); `PortalBaseUrl` — the portal address used in the links (empty: taken from `NotificationEmail:PortalUrl`); `MaxItems` (40 listed, the rest counted); `SendNowMinutes` (10 — how often **Send me one now** may be used); `SigningKey` — signs the stop link (empty: the sign-in key is used; changing it makes the links in emails already sent invalid). The `Email` (SMTP) settings must work.
- The **stop these emails** link (`/email-summary/stop`) opens without signing in; it is signed for one person, asks once, and only turns that person's summary off.

## 10. Operational Workflows

### 10.1 New Department Onboarding

1. Create department metadata.
2. Assign department admins.
3. Validate academic program and semester setup readiness.
4. Confirm module and menu access.
5. Notify stakeholders.

### 10.2 Semester Transition

1. Verify current semester closure process.
2. Open next semester windows.
3. Confirm timetable readiness and offering assignments.
4. Validate reporting and notification configuration.

### 10.3 Incident Response (Access or Data)

1. Contain impact (disable affected accounts if needed).
2. Review audit events.
3. Coordinate with department admin and infrastructure owner.
4. Apply corrective changes.
5. Document timeline and controls improved.

## 11. Common SuperAdmin Issues

1. License appears active but feature unavailable:
- Verify module is enabled
- Verify role access for feature menus

2. Admin cannot see expected settings:
- Confirm role assignment and restricted menu policy

3. Reports visible to wrong role:
- Re-check Report Settings role mapping

4. Unexpected failed logins:
- Inspect lockout and failed attempt controls
- Validate identity provider/config state

## 12. SuperAdmin Weekly Checklist (ISO Enhanced)

- Verify license health and upcoming expiry window
- Review module status and any pending change requests
- Review privileged access changes
- Validate report and sidebar permission consistency
- Check critical notifications and operational warnings
- **Review Compliance Dashboard**: Check all 7 sections for anomalies
- **Review Audit Logs**: Spot-check high-severity and security-category events
- **Review Login Activity**: Check for suspicious IP patterns or brute-force attempts
- **Review Open Incidents**: Ensure critical/high incidents are progressing
- **Verify Backup Status**: Confirm latest backup completed successfully

## 13. SuperAdmin Monthly Checklist (ISO Enhanced)

- Conduct role and permission audit
- Review module utilization and disable unused optional modules
- Validate backup and recovery readiness — verify at least one RestoreTest passed
- Review security findings and remediation progress
- **Review Incident Trends**: Analyze incident categories and resolution times
- **Review Password Policy Compliance**: Check password expiry status across users
- **Review Active Sessions**: Revoke stale or suspicious sessions
- **Review Data Classification Coverage**: Ensure all critical entities classified
- **Review Policy Documents**: Update and publish any documents in Draft for >30 days
- **Run Data Integrity Check**: Review findings and remediate warnings/errors
- **Archive Expired Audit Logs**: Per institutional retention policy

## 14. Institute Parity Support Handover Checklist

When reviewing School, College, or University parity incidents:
1. Confirm the caller role, institution type, and active department/offering scope.
2. Verify whether the issue is an expected authorization denial or a true defect.
3. Check the selected report or analytics filter values and reproduce the request with the same context.
4. Confirm the target module is active and the visible menu matches the requested route.
5. Capture endpoint name, request time, status code, and any correlation/request identifiers.
6. Escalate only after confirming assignment, institute compatibility, and module availability.

Common parity-scope signals to record:
- report endpoint returns `400/403/500`
- analytics data appears empty only under one institute context
- direct URL access differs from sidebar visibility
- Student can see an operational route that should be restricted

## Phase 40.2 Unified Update (2026-05-21)

- Added alignment note for expanded School/College/University operations and Finance workflows.
- Confirmed mobile-ready user handling for import and seeded data (MobileNumber/PhoneNumber).
- Confirmed campus-assignment aware import compatibility (CampusAssignments, pipe-separated GUIDs).
- Confirmed reporting baseline includes payment summary support for Finance role.
- Clarified release policy: upcoming Mobile APP features are roadmap items and do not change current subscription pricing.
- Pricing policy remains unchanged; newly introduced platform enhancements are included free for existing subscribed plans.

## Phase 40.3 Scoped Governance Update (2026-05-25)

- Program management governance now includes tenant and campus scoped create, update, activate, and deactivate controls.
- Report Center activation status is now managed per tenant and campus scope with explicit activate/deactivate operations.
- Sidebar governance synchronization now self-heals role-access and active-status mappings in existing environments.
- Settings governance catalog now explicitly includes Admin Users, Tenant Management, and Campus Management alongside Sidebar Settings, Report Settings, Institution Policy, and Module Composition.
- User import governance now enforces claim-aware effective scope resolution to prevent cross-scope onboarding mistakes.

## Phase 40.4 Institution-Aware Certificates Update (2026-05-26)

- Certificate governance now differentiates university vs non-university operational paths.
- University mode enables degree/transcript generation flows subject to role and scope controls.
- School/College mode enables additional student certificate upload/list/download flows under authorized operations.
- License/policy controls can disable university behavior; when disabled, degree/transcript surfaces are hidden.
- Scope validation for certificate operations remains tenant/campus and role-assignment aware.

## Phase 40.5 Results and Attendance Governance Update (2026-05-28)

- Results workflows now enforce explicit separation between entry and publication authority.
- Correction operations require reasoned audit context and published-state eligibility before change.
- Import report access is hardened through one-time token validation and expiry controls.
- Full dummy validation now expects `DemoDatasetVersion = FullDummyData-v9` with mixed results lifecycle and attendance timeline seed data.

## Phase 40.6 ISO 27001 + ISO 9001 Compliance Update (2026-06-04)

- **ISO 27001 (Information Security)** and **ISO 9001 (Quality Management)** compliance instrumentation deployed across 10 phases.
- New governance surfaces: Compliance Dashboard, Audit Logs (enhanced), Login Activity Monitor, Incident Management, Backup Status, Data Protection, Policy Documents, Data Integrity.
- Audit logging enhanced with CorrelationId, Severity, EventCategory, ActorRole, UserAgent, DeviceInfo — all audit records immutable.
- Security hardening: 90-day password ageing, password history with expiry, 30-minute idle session timeout, MFA support, session revocation.
- 7 new compliance tables and 20+ new indexes for optimized compliance queries.
- All changes are additive and backward-compatible. See Section 9 for full operational details.

## 15. SuperAdmin Governance Runbook

This runbook helps execute predictable and auditable governance changes.

### 15.1 Change Categories

1. License changes
- Activation, renewal, replacement, emergency rollback.

2. Module composition changes
- Enable/disable optional modules with approval and communication.

3. Access governance changes
- Sidebar and report role mapping updates.

4. Scope governance changes
- Tenant/campus-specific activation, deactivation, and access boundaries.

### 15.2 Required Approval Pattern

1. Raise change request with objective and impact scope.
2. Capture affected roles, modules, and tenant/campus targets.
3. Approve through designated authority.
4. Execute during defined maintenance window where applicable.
5. Validate using role-based smoke checklist.

### 15.3 Post-Change Validation

1. Validate menus per role.
2. Validate API and UI behavior parity.
3. Validate no unauthorized privilege expansion.
4. Confirm audit logs captured change events.

## 15.5 The Dashboard (December 2026)

The Dashboard opens with today's figures for every campus: students enrolled, average attendance, average marks (a percentage) and fee receipts paid. **Go to** leads to Analytics, Students at risk, School Reports, the Report Center, News, Timetable Admin, Payments and Students. The API connection settings are folded up at the bottom; they are set when you sign in.

## 15.4 Schools kept apart, and choosing the school first (December 2026)

- **One border for all pages:** the API checks the school of every record that an address or a form names. Admins, finance officers, teachers, students and parents get "You do not have access to this record." for another school's records. Only SuperAdmins work across schools.
- **Shared by design:** semesters, academic deadlines, policy documents, incidents and accreditation templates belong to the whole installation and can be read by the admins of every school. Do not put one school's confidential details there.
- **Choose the school and the campus at the top of the page** before creating a department; the page asks for it when they are missing.
- **Grading Config:** the sections for School, College and University are each saved on their own (University, on a scale of 0 to 4, could not be saved before).
- **Backup Verification** keeps a record of each backup you checked or restored as a test (who, when, how long, what was found). Entries cannot be changed later.

## 16. Audit and Compliance Rhythm

### 16.1 Daily

- High-risk action audit checks.
- Failed login and lockout review.
- Critical incident queue review.

### 16.2 Weekly

- Role-to-menu and role-to-report spot validation.
- Module activation consistency review.
- Random access-denial sample review to detect misconfiguration.

### 16.3 Monthly

- Full role entitlement audit.
- License and module alignment review.
- Tenant/campus scope conformance review.
- Security control effectiveness check.

## 17. Emergency Operations

### 17.1 License Incident

1. Confirm active license state and expiry.
2. Validate signature/public-key consistency.
3. Roll back to previous valid license only if approved.
4. Record incident timeline and preventive actions.

### 17.2 Unauthorized Access Suspicion

1. Contain affected account/session.
2. Capture audit logs and scope impact.
3. Review recent role/module/scope changes.
4. Apply corrective governance updates.
5. Notify stakeholders per policy.

### 17.3 Governance Drift

1. Reconcile module registry and sidebar/report settings.
2. Reapply intended role mappings.
3. Validate with role test accounts.
4. Document root cause and preventive control.

## 18. Release Governance Checklist

Before production release:

- License validity confirmed for deployment window.
- Required modules activated and optional modules intentionally configured.
- Sidebar settings validated for all privileged roles.
- Report settings validated for role-based least privilege.
- Institution policy and terminology mode confirmed.
- Tenant/campus scope behavior spot-tested.
- Training and user guides updated for release changes.

After production release:

- Role smoke tests passed.
- Critical workflows validated (auth, attendance, results, reports, notifications).
- No high-severity governance incidents in first 24h.
- Hypercare monitoring enabled with ownership assignment.

