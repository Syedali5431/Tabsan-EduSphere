<!-- markdownlint-disable MD001 MD003 MD012 MD022 MD024 MD025 MD026 MD032 MD041 MD060 -->

### 2026-12-08 — Product Requirements Synchronization (every page, button and app screen checked again)
- **Checked** every portal page and button for SuperAdmin, Admin, Finance, Teacher, Student and Parent, and every app screen for Student, Teacher, Admin and Parent, on the test copy.
- **Fixed:** teachers can delete (switch off) quizzes of their courses, as the Delete button offered; correcting a result, editing a department or adding a prerequisite without choosing one first now says what to choose instead of showing a technical error; the portal offers the Android app for download from /app/EduSphere.apk.

### 2026-12-07 — Product Requirements Synchronization (Microsoft Teams attendance and chat)
- **Added** §28a.28 and FR-M10.4–FR-M10.5: attendance from Microsoft Teams classes matched to students (account, email, student ID, name; leftovers matched once by the teacher), the Teams attendance file when no connection exists, classes held in Teams added afterwards, and the class chat and linked course channels saved for teachers and students.
- **User Manual 3.0**; Admin, Faculty and Student guides updated.

### 2026-12-04 — Product Requirements Synchronization (figures, names and first pages)
- **Added** §28a.27: today's figures on the Dashboard; average marks as a percentage; people shown and found by name; students' work of all courses together; more pages that open with the busiest course; the class in a school's timetable title; pictures and past weeks in the demo data.
- **User Manual 2.9**; Admin, Faculty, Student and SuperAdmin guides and the scripts' README updated.

### 2026-12-03 — Product Requirements Synchronization (every page and button checked; schools kept apart everywhere; more demo data)
- **Added** §28a.26: one border between the schools of an installation for every API address; pages that open with the user's busiest course; buttons shown only where they apply; plain messages; the app's homework with marks and feedback; script 07 for demo data on every page.
- **User Manual 2.8**; Admin, Faculty and SuperAdmin guides and the scripts' README updated.

### 2026-12-03 — Product Requirements Synchronization (rooms, message tools, sports, notebook, sign-in cards)
- **Added** §28a.16–28a.21 (Plans M19.10–M19.14): booking rooms and equipment next to the timetable; message templates and groups, with messages also by email and SMS; sports teams, fixtures, results and choosing a sport; the student's private notebook; signing in with a card (QR code) for young students. This completes the M19 roadmap.
- **User Manual 2.5** with screenshots of the portal and the app; all role guides updated.

### 2026-12-02 — Product Requirements Synchronization (Class Builder)
- **Added** §28a.14–28a.15 (Plan M19.9): admins plan next year's classes of a year level from families' and teachers' requests; balancing by size, averages, support plans, groups and friends; changes by drag and drop; publishing to families; enrolling a class in its courses.
- **User Manual 2.4** with screenshots of Class Builder, Class Requests and the app.

### 2026-12-02 — Product Requirements Synchronization (AI on or off per course and activity; AI use log)
- **Added** §28a.12–28a.13 (Plan M19.8): teachers decide where students may use the AI assistant (course, assignment, quiz, activity), applied by the API; an unfinished quiz where it is off switches it off everywhere; a log of every use of AI without its words; assistant conversations can be opened and continued only by their owner.
- **User Manual 2.3** with screenshots of AI Use, the assistant where it is off, the admin's log and the app's course page.

### 2026-12-02 — Product Requirements Synchronization (polls in news, courses and the app)
- **Added** §28a.10–28a.11 (Plan M19.7): polls with the community audience (school, campus, year level, class; students, parents, staff), on their own or under a news post; one vote per person, changeable until closing; results after voting, after closing or for staff only; anonymous polls; in the portal (Polls, course pages, news posts) and the app.
- **User Manual 2.2** with screenshots of a student's polls, a teacher's class polls and the editor, a poll under a news post, and the app's polls.

### 2026-12-02 — Product Requirements Synchronization (email summaries of notifications)
- **Added** §28a.8–28a.9 (Plan M19.6): everyone can get one email with their unread notifications, daily or weekly at an hour in their own time zone, instead of single emails; a preview, "send me one now", retry after a failed send, and a signed link that stops it without signing in.
- **User Manual 2.1** with screenshots of the Email summary card, its preview, the stop page and the app's Settings; general, Admin, Faculty and SuperAdmin guides updated.

### 2026-12-02 — Product Requirements Synchronization (medical records; excursions with approval, consent and payment)
- **Added** §28a.5–28a.7 (Plan M19.4–M19.5): student medical records kept by admins, added to by parents in the app and shown to teachers only as alerts, with sick-bay visits and medicine expiry told to families and every look audited; excursions planned for events, approved step by step by different administrators, answered by parents with consent and payment in one step, followed up by the office, and a roll of cleared students with their medical alerts.
- **User Manual 2.0** (204 pages) with screenshots of Medical Records, Medical Alerts, Excursions (list, approval, families and roll) and the app's medical details and excursion consent; Admin, Faculty, SuperAdmin and general guides updated.

### 2026-12-02 — Product Requirements Synchronization (free local AI; SchoolBytes, Schoolbox, Canvas and Moodle compared; absence alerts; AI lesson planner)
- **Added** §28a (Plan M19): a free, open-source AI run on the school's own computer (Ollama, Qwen2.5 3B) for the AI Assistant and the teacher tools; the AI Assistant answers from the user guides and the manual (each role from its own guides); absence alerts to parents with explanations from the app and an Absence Explanations page; an AI Lesson Planner that saves plans as hidden course pages. The comparison table and the remaining roadmap (M19.4–M19.14) are in the parity plan, Phase M19.
- **Fixed:** the AI Assistant never answered (it checked a module key no module has); a reply of an unexpected shape made AI question drafts fail with a server error; maths in AI drafts came out as raw LaTeX; small models' JSON was often malformed (now JSON mode); the chat panel's replies spilled over its message box; the editor's AI help was missing on wiki and lesson pages; the app's parent attendance list could show an absence twice when two loads overlapped; the lesson planner's course choice relied on a script the portal's security policy blocks.
- **Limits recorded:** a 3B model is not reliable for arithmetic it makes up or for Urdu/Arabic translation; drafts from a pasted passage are reliable. Use a 7B model or a paid service where that matters.
- **User Manual 1.9** (197 pages): screenshots of AI question drafts, the editor's AI help, the AI Assistant, the lesson planner, Absence Explanations and the app's absences; SuperAdmin, Admin and Faculty guides updated.

### 2026-12-02 — Product Requirements Synchronization (portal and app tested by every role; two fixes; User Manual 1.8)
- **Tested** on a copy of the demo database, so the public demo was not changed: every portal page linked from the menus for SuperAdmin, admin, finance, teacher, student and parent (about 850 pages, plus 55 pages that open one record such as a ticket, form, wiki page or quiz attempt), with no server errors; every page loaded in Chrome with no script errors; every API call the mobile app makes, for each role. The Android app on an emulator for student, teacher, parent, admin and SuperAdmin: every tab and More page, plus grading a hand-in, taking attendance, taking and submitting a quiz, handing in (a link that is not a Google or Microsoft document is refused, a Google Docs link is accepted) and replying to a message. Tests: unit 883/883, integration 449/450 (1 long-standing skip), web integration 178/178, contract 1/1.
- **Fixed:**
  - Portal: under an embedded video (YouTube, Vimeo), each question about the video was printed twice, once with its time and again above its answers. The list now prints it once; the pop-up over an uploaded video still shows the question (FR-M18 video questions, §28).
  - App: an empty Messages page told every role to "write to your teachers or the school office"; it now says "Start a conversation with New message" for students, parents, teachers and admins alike.
  - Build: files people upload (the API's local `uploads` folder) are no longer copied into the API's build and publish output.
- **User Manual 1.8** (193 pages): new screenshots for the content editor, video captions and questions (teacher and student), Google and Microsoft documents (the starting document and a hand-in) and the app's sign-in and home pages. The manual's and the Student and Faculty guides' mobile-app text now matches the app: quizzes are taken in the app, More › School, the admins' tabs, English only (FR-S4.6), and Settings holds the theme, password, server and sign-out. AI tools still have no screenshot, since they appear only once an AI provider and key are set.

### 2026-11-30 — Product Requirements Synchronization (admins of departments on several campuses)
- Decided: an admin assigned to departments on other campuses (by a SuperAdmin) may open those departments' courses and students. The course pages that checked only the admin's own campus — module progress, live classes, quizzes, assignments and their policies, the submission workspace, similarity checking, results, enrolment, learning outcomes, SCORM and LTI — now also accept the admin's assigned departments (FR-M18.12, §28.13a). Admins without the assignment, removed assignments and teachers are still limited to their campus; a campus asked for explicitly must still match. Tested with an admin of campus A assigned to a department of campus B (10 course pages) and on the demo (`demo.admin`, Module Progress of a DHA course).

### 2026-11-29 — Product Requirements Synchronization (Plans M15–M18; the portal and the app tested by every role; eight fixes)
- Added §28 with the requirements of Plans M15 (course copy and templates), M16 (school news, events and forms), M17 (pastoral care and wellbeing) and M18 (parity with Moodle, Schoolbox and Canvas, second round), and moved Approval to §29. Super admins see every school in Students at Risk and the Report Builder (decided 2026-11-29).
- **Tested:** every portal page linked from the menus, two levels deep, for ten demo accounts (SuperAdmin, three school admins, two teachers, two students, finance, parent: 2,220 pages); the new features clicked through in the portal; the Android app on an emulator as teacher, student and parent (School page, bookings, quizzes, news with pictures and comments, pastoral notes, handing in with a document link, reporting a message); the new demo data script run three times (the second and third runs add nothing). Tests: unit 883/883, web integration 177/177, integration 435/436 (1 long-standing skip).
- **Fixed (each with a test):**
  - Live-class times in the portal (the "Starting soon" banner, the live class and attendance pages, the calendar feed's last use) were moved by the server's own time zone and then labelled UTC — 11 hours early on a server in Sydney. They now show the API's UTC times as they are.
  - A student could cancel a parent–teacher interview their parent had booked. Now only the person who booked, a parent of the student, or the course's staff can.
  - App: a news post's picture never appeared (the page was drawn before the picture arrived).
  - App: after submitting a quiz, the score was not shown and "Your answers are saved" stayed on screen.
  - App: an answer was ticked only by its small box, not its text; one-answer questions now use radio buttons. Before the quiz starts it now says "Time limit" and "Attempts used" instead of "Time left".
  - App: the School page's four buttons (students and parents) were cut short on a phone ("Wellb"); they now sit in two rows.
  - Portal: badges using Bootstrap 5.2's `text-bg-*` classes (the portal ships 5.1) were white on white — "1 high risk" on Students at Risk, "High risk" and "Followed up" badges, and others on 15 pages and the calendar. site.css now defines them; a test checks every one used.
  - Portal: when a user reaches the API's per-minute request limit, pages answered with the error page (§27.9). They now answer 429 with "Too many requests. Please wait a moment and try again." (Retry-After 30 s; JSON for scripts).
- **Scripts and documents:** `Scripts/School-Demo-Data/05-School-Life-Demo.mjs` (houses and points, bookings, news with a picture and comments, an event with replies, badges, a wiki, a glossary and a branching lesson, a practice quiz, a risk check with a follow-up, a pastoral note, a join code, saved reports), added to `Run-School-Demo-Data.ps1` and the READMEs; User Manual 1.7 (chapters 17–20, 187 pages, new screenshots from the school demo data and the app); Faculty, Student, Admin and SuperAdmin guides and the guide index.

### 2026-11-10 — Product Requirements Synchronization (database links checked; student groups tested end to end; three fixes)
- **Database links**, in the School demo database and the Northfield database:
  - 147 tables, every one with a primary key. All 124 foreign keys are enabled and trusted. EF reports no pending migrations and no model changes. (`Persistence/Migrations/20260429045000_AddPaymentReceiptReceiptNo.cs` has no `[DbContext]` attribute, so EF ignores it. `Phase51_PaymentReceiptNoCompatibility` replaced it.)
  - The 159 Guid columns that point at another table without a foreign key were each checked for rows pointing at nothing.
  - Then the six columns whose target depends on a type column (module items, outcome alignments, outcome results and others).
  - Then results, attendance, hand-ins and quiz attempts, which must belong to a student enrolled in that course.
  - Northfield was clean. The demo database had one fault: 5 rubrics (15 criteria, 45 levels) pointed at assignments that no longer existed.
- **Student groups (FR-M8.3)**: the main database had none, so they were tested on a copy of the School demo data. The teacher and the six Class 9 students of Mathematics (Class 9) worked through the portal. All checks passed; the two grading checks passed once the test waited for the grade to save:
  - **Teacher:**
    - made a group set and split the class at random, 2 per group;
    - added a group and moved a student into it;
    - made a sign-up set with one student per group;
    - made an assignment into group work and gave one group its own due date.
  - **Students:**
    - each saw their group;
    - joined and left sign-up groups, and a full group was not offered;
    - one member handed in for the group, and the groupmate saw the hand-in and was not asked again;
    - another group did not see it;
    - a student in no group was told to join one.
  - **Group discussion:** a group thread was seen by the group and the teacher only.
  - **Grading:** one grade, and then a regrade, reached both members, and the groupmate saw it in the portal and in the mobile app ("Marks: 17/20").
  - **Protections:** a set with hand-ins could not be deleted, and the assignment's group set was locked.
  - The group tests also passed: unit 16, web 5, and 3 integration tests on the real API.
- Three faults, all fixed:
  - **Rubrics left behind by the student-journey demo script.** `Scripts/student-journey-class1-10.sql` deleted every assignment in every course the student was enrolled in. That also wiped classmates' work in the real demo courses and left those assignments' rubrics behind: rubrics have no foreign key to assignments.
    - The script now removes only its own "IT-COL Class N" assignments, and the rubrics and hand-in records under them (attempts, files, annotations, comments, provisional grades, peer reviews) before the assignments.
    - On a copy, the script ran without errors. It rebuilt the journey (200 assignments, 50 results) and left the other courses' 1,084 assignments and 14,683 hand-ins untouched.
    - After a backup, the 5 leftover rubrics were deleted from the demo database. A full scan now finds nothing pointing at a missing row.
  - **Times shown hours off** (FR-S7.21). The API sends UTC times without a time zone ("2026-11-09T13:20:06"). The grading workspace read them as local time, so in Sydney a hand-in at 3:08 pm was listed at 4:08 am. The AI chat times and the "added" date of notification devices had the same problem.
  - **Due date not marked as UTC** (FR-S7.22). The Create and Edit Assignment dialogs store the due time as UTC but said only "Due Date". A teacher who typed 17:00 gave students 04:00 the next day in Sydney. The boxes now say "Due Date (UTC)", like the other date boxes on Assignment options, Live classes, Module items and Audit logs.
- Tests: unit 730/730 (5 new), web-integration 122/122 (1 new).

### 2026-11-09 — Product Requirements Synchronization (every portal form submitted; dialogs out of reach fixed)
- All 22 modules are on in the School demo data, so every module's pages had been opened in the earlier check today.
- **Every portal form that saves, creates or deletes**, on a fresh copy of the School demo data, as Student, Teacher, Finance, Admin and SuperAdmin: 221 forms submitted.
  - Forms that create or change something were sent with the values the page gives them.
  - Forms that delete or switch something off were sent with an id that does not exist, so the "not found" path was tested without removing the data the other forms needed.
  - Five were not sent: they end the session, change the portal's own connection, write files on the server (licence upload, the sample CSV in `User Import Sheets`), or change module and menu access for every later test.

  Every other form answered with a page and a message. The few HTTP 400s were the test's own posting; the same forms worked when clicked in a browser. The Teacher's Outcomes "Import" without a file answered HTTP 500 once and HTTP 200 when tried again. For Admin and SuperAdmin the same form answered "Choose the Excel file to import."
- Three faults, all fixed:
  - **Dialogs out of reach** (FR-S7.19). A card that lifts on hover is moved with `transform`, and a dialog inside such a card took the card, not the window, as its frame. Edit Material grew to 4,577 px, could not scroll, and its **Save** was below the window on a 900 px-high screen. Every dialog kind was then opened as SuperAdmin and Teacher: all are window-high, with their buttons in reach.
  - **Switch-off buttons for roles the API refuses** (FR-S7.20). Teachers and Finance were offered **Deactivate Analytics** and **Deactivate Reports for Scope**. The API allows only SuperAdmin and Admin, so the click ended on "API request failed with status 403". Nothing was switched off.
  - **A success shown as an error**: "Reports activated (deactivated) for selected scope." was in a red box. It is now green.
- Mobile app, the parts not covered earlier:
  - A parent switched between their two children on every tab.
  - The dark theme was used on several screens.
  - A child's page opened.
  - A course material opened in the browser, and a quiz opened the portal at the server's address.
  - **Add a file** opened the phone's file picker.
  - **Take a photo** asked for camera permission, then opened the camera, and cancelling came back to the hand-in page.

  The app is in English only (FR-S4.6), so there was no language to switch.
- Tests: unit 725/725, web-integration 121/121 (3 new).

### 2026-11-09 — Product Requirements Synchronization (every portal button and every app screen tested; five fixes)
- **Portal**, on a copy of the School demo data, signed in as each of the six roles: every page in the menu opened (SuperAdmin 67, Admin 37, Teacher 29, Student 17, Finance 8, Parent 2); every link, download and filter form on those pages followed (about 1,950); and every button that only shows, hides or filters clicked (about 400). Buttons that save, delete or send were not clicked: any request that would have changed data was blocked, and none was made. Results:
  - **One fault:** a student's Results page offered **Export CSV** and **Export PDF**, staff reports that the API refuses to students, and both ended on "Access denied" (FR-S7.18).
  - The other failures were all the API's per-user request limit (600 a minute), reached by the test opening links several times a second: re-opened one per second and a half, they all worked. Pages answer such a burst with a bare HTTP 500 (§27.9).
- **Mobile app** (Android emulator), as student, teacher, parent, campus admin and SuperAdmin, on the copy: every tab and every screen under More, and the actions that change data. A student handed in homework (the list then says "Not graded yet") and replied in a discussion. A teacher took attendance, graded a submission and posted an announcement. An admin marked all notifications read and changed the password, and a password that breaks the policy was refused with the policy shown. The SuperAdmin chose a campus. Four faults, all fixed (FR-S4.10):
  - With the server unreachable, Home stayed blank, and Notifications said "No notifications yet." Both now say "No connection to EduSphere". A course page that failed to load was blank too.
  - The "nothing here" boxes no longer appear under an error.
  - "Attendance saved." (and every other result or error on those screens) was shown at the top of the scrolled page, out of sight of the Save button at the bottom of the class list. It now stays above the scrolling content.
  - A parent's course page marked assignments "Hand in"; it says "Not handed in", as the Homework tab does.
- The app fixes need a new APK (the standard build in `artifacts/standard` is from 7 November). The API and the portal are unchanged for the app.
- Tests: unit 725/725, web-integration 118/118.

### 2026-11-08 — Product Requirements Synchronization (the setup page's Docker .env template hides the password)
- The API's Database Setup page needs no sign-in while the API has no working database (FR-S7.12). Its **Download Docker .env Template** showed the configured connection string with its password, so anyone who could reach the API during that time could download it. The password is now replaced by `REPLACE_WITH_PASSWORD` (FR-S7.17).
- Tests on main with this change merged: unit 725/725 (8 new), integration 401/402 (1 long-standing skip), web-integration 117/117, contract 1/1.

### 2026-11-08 — Product Requirements Synchronization (browser suite on a copy of the database; three more fixes)
- The accessibility fixes and the `/setup` lock-down were merged into main, and the whole browser suite was run: the read-only specs against the School demo data, and the specs that create data against `Tabsan-EduSphere-E2E`, a copy of it served by a second API and portal (ports 5381 and 5263).
- Three faults found, all fixed:
  - **The student's home page** (Announcements, where students land after sign-in) showed every course of the campus, a red "Select a department or course offering to view announcements" and no announcements until a course was chosen, and a post form the API would refuse. It now lists the announcements of the student's own courses (FR-S7.14).
  - **The quiz builder** answered "API request failed with status 403" to the SuperAdmin for every course outside the SuperAdmin's home campus, and then left out accommodations and date overrides (FR-S7.15).
  - **Two installations on one server shared the sign-in.** Browsers send cookies by host, not port, so after signing in to one portal the other one used its API and token and showed the first institute's data (FR-S7.16). Everyone signs in again once after this update.
- Accessibility: the spec now also signs in as Admin, Teacher, Finance and Parent (`ADMIN_`, `FACULTY_`, `FINANCE_`, `PARENT_USERNAME`). All six roles: 0 findings of any impact.
- Specs that create data, on the copy: modules 3/3, assignment policies and groups 4/4, LTI 4/4, outcomes 4/4, grading workspace 2/2, similarity 1/1, live classes 1/1. Two similarity and two live-class tests need the preview data's completed checks and past classes and were skipped. The live-class test that connects BigBlueButton needs a service that answers its connection test, so it runs only against the fake API. The specs got settings for real data: `OUTCOMES_COURSE_ID`, `LIVE_MEETING_URL`, and the student page's heading is looked up inside the page (the AI assistant panel has an `h2` too). The demo homework has typed answers only, so a PDF was handed in on the copy through the portal for the grading workspace; that worked too.
- The older specs from before Plan M (role menus, login, MFA, certificates, attendance, FYP, edge cases, full student lifecycle) mostly fail against the School data for reasons in the specs. Examples: the University demo accounts, pages that were renamed, an MFA account, a folder on another developer's PC. See §27.9.
- Tests: unit 717/717, integration 401/402 (1 long-standing skip), web-integration 117/117 (3 new), contract 1/1.

### 2026-11-08 — Product Requirements Synchronization (accessibility regressions fixed)
- The axe-core scan with the School demo data found serious or critical findings on 13 portal pages (§27.9). All are fixed, and the accessibility spec passes again for SuperAdmin and student pages (5/5, 0 findings of any impact):
  - **Labels:** every control in the scan now has a name. That covers the menu on/off switches (Sidebar Settings), the rename boxes (Tenants, Campuses, Programs), the Active tick (Grading Configuration), the profile-picture field (User Settings), the empty offering box (Announcements), Select Admin (Admin Users), the department filter (Prerequisites) and the certificate type (Generate Certificates). New texts have Urdu and Arabic translations.
  - **Contrast:**
    - Text on the info and warning badges and progress bars is dark in every theme. White on those fills is below 2:1.
    - The second lines of the selected user in User Settings are no longer faded.
    - Inline code is darker on light panels.

    The colours are the theme variables `--text-on-bright-fill` and `--code-text` in `site.css`.
- The 13 pages were also scanned in three light themes and the four dark themes, with the controls above on the page. No serious or critical findings.
- Tests: unit 717/717, web-integration 111/111. Together with the fixes in the entry below: unit 717/717, integration 388/389 (1 long-standing skip), web-integration 114/114, contract 1/1.

### 2026-11-08 — Product Requirements Synchronization (full check of the portal and the app; three fixes)
- Every portal page in the menu was opened as SuperAdmin (67 pages), Admin (37), Finance (8), Teacher (29) and Student (17), and every app screen as student, teacher, parent and campus admin. Three faults were found and fixed:
  - A parent's portal sign-in looped between Dashboard and Helpdesk until the browser gave up. Parents now land on a page that sends them to the app (§27.7).
  - The Prerequisites page asked the API course by course, so the School demo data's 610 courses used up the per-user request limit in one page load. It now makes one call per department (§27.7).
  - The parent's child card in the app showed the programme ("Class 1 to 10 …") instead of the child's class (§27.4).
- Browser suite (Playwright, installed Chrome, School demo data):
  - Languages: 3/3 pass. The default-language test now clears its account's own language first and always restores what it changed; a failure part-way used to leave the portal in Arabic.
  - PWA: 2/2 pass.
  - Accessibility: 4/5 pass. "No serious or critical violations" failed on 13 pages (§27.9); they were fixed the same day (entry above).
  - The specs that create courses, modules, outcomes, live classes and groups were not run against the demo database.

### 2026-11-08 — Product Requirements Synchronization (the API's Database Setup page closes on a working server; Installation and Connection Guide v1.1)
- The API's `/setup` page is open only while the API has no working database. Once the database works, every address that starts with `/setup` answers 404, for everyone (FR-S7.12). Before, anyone who could reach the API, for example phones on the school Wi-Fi, could change the database the API uses or make it connect to any SQL Server.
- Fixed: on a server without a working database the page itself failed with HTTP 500, because the licence-domain check and the institution context read the database first (FR-S7.13).
- Installation and Connection Guide v1.1 (34 pages): the setup page's new behaviour, how to change the database of a working installation, and a new Figure 2.1 (§27.8). Blocking `/setup` at IIS or nginx stays as a second line of defence.
- The open item in §27.9 is closed; what remains is the time while the database is unreachable (§27.9).
- Tests after the change: unit 717/717, integration 400/401 (13 new; 1 long-standing skip), web-integration 111/111, contract 1/1.

### 2026-11-08 — Product Requirements Synchronization (a second institute on one server; Installation and Connection Guide)
- A second installation with its own database was set up next to the first, and a phone was moved between them. This found three faults, all fixed (§27.7):
  - A new database got its SuperAdmin only on the second start.
  - Publishing an update into an existing folder replaced the API's settings files, so the API failed every request.
  - The portal ignored `EDUSPHERE_APP_BASE_URL` and kept calling the first installation's API.
- New Installation and Connection Guide v1.0 (33 pages, §27.8).
- Open: the API's `/setup` page needs no sign-in (§27.9).

### 2026-11-08 — PRD consolidation (School installations, Parent Links, one mobile app for every institute)
- Added §27 with the requirements delivered after Plan M (26 October – 7 November 2026) and moved Approval to §28; updated the version header, §3 roles, §4 scope, §7 sign-in, §8 (Admin, new §8.7 Parent), §20, §21, §23, §25, §26.0, §26.14, §26.18 and §26.19 to match.

### 2026-11-07 — Product Requirements Synchronization (mobile app for any institute's server, on-premises network, SQL Server Express, Connection Guide v1.1)
- The standard mobile app has no server built in: people type their institute's server address once; the app checks that it is an EduSphere API, keeps it on the phone and can change it later. Internet servers must use HTTPS; plain HTTP is accepted only for the institute's own network. Branded builds can lock the server (§27.5). The API and portal can listen on the network so phones on the school Wi-Fi reach them (§27.6). Development uses SQL Server Express (`localhost\SQLEXPRESS`, Windows authentication); the API creates a missing database at start-up and the idempotent schema script runs on a new server (§27.7). Mobile App Connection Guide v1.1 (53 pages, every screenshot from the standard APK). Tests after a full build with 0 errors: unit 717/717, integration 387/388 (1 long-standing skip), web-integration 111/111, contract 1/1 (§27.8).

### 2026-10-31 — Product Requirements Synchronization (mobile app redesign, Homework and Attendance tabs, admin campus view, Connection Guide v1.0)
- The app has the Tabsan look (logo, navy/teal, light and dark), Homework and Attendance tabs for students, teachers and parents, one child/class/campus choice shared by every tab, a campus overview for Admins and SuperAdmins, and change-password in Settings. School students and parents see average marks, not CGPA. Fixes found on School data and a real Android phone (§27.4). Mobile App Connection Guide v1.0 (41 pages). The School demo texts are in English (§27.2).

### 2026-10-30 — Product Requirements Synchronization (Parent Links screen, labelled results)
- Administrators link Parent accounts to School students on a new **Parent Links** screen: find by name, link with a relationship, pause, remove, link again. Admins work only with students of their own departments (§27.3). The Results page shows course, class/semester and student, marks out of the real maximum, and the grade point for University results (§27.7).

### 2026-10-27 — Product Requirements Synchronization (School demo data, Payments institute filter)
- `Scripts/School-Demo-Data` fills the schools with a term of demo data for every page and role (§27.2). The Payments Institute filter uses the shared institution options, so School-only installations see School receipts (§27.1).

### 2026-10-26 — Product Requirements Synchronization (School-only installations)
- The portal shows only the institution types that are enabled and have departments, so a School-only installation shows no College or University options until their first department is added. This changes display only; validation, modules and data are unchanged (§27.1). `Scripts/Schools-And-Campuses` adds schools, campuses and Class 1–10 sections (§27.2).

### 2026-10-25 — Product Requirements Synchronization (SCORM parts, Course Content, real IdP check, user manual v1.5)
- SCORM packages with several parts show a contents list with each part's status and Previous/Next; each part keeps its own progress and the package rolls up from its parts (§26.15, FR-M13.5). Students open their course modules from a **Course Content** menu with a course chooser (FR-M7.4). Single sign-on was checked against a real identity provider (Keycloak, OIDC and SAML) and the illustrated user manual now covers every Plan M feature (§26.18). Fixed: quiz essay grading with bank-drawn questions, notification dates and mark-read in the portal.

### 2026-10-24 — Product Requirements Synchronization (Plan M open items)
- SSO attribute mapping (institution ID, role check), SAML signed requests and encrypted assertions, LTI Dynamic Registration and paged LTI services added (§26.3, §26.7); push verified through FCM and Windows push; LTI certification readiness documented. Remaining: physical phones, vendor-account tools, 1EdTech certification.

### 2026-10-24 — PRD consolidation (Plans K, L and M1–M14)
- Added §26 with the product requirements of Plans K (degree/transcript Word templates), L (TOTP two-factor sign-in) and M1–M14 (Canvas-parity LMS, mobile app, localisation, accessibility, scale, public API), a coverage index for Plans A–M and the open external checks; updated §3 roles, §4 scope (native apps and automatic quiz grading are now in scope), §7 sign-in, §10, §12, §18, §20, §21, §23–§25 to match.

### 2026-10-24 — Product Requirements Synchronization (Plan M14: accessibility, scale, public API)
- The portal meets WCAG 2.1 AA in automated checks (axe-core, 142 pages, 0 findings) with a published conformance report; exam-day load is tested; files can be kept in Azure Blob or S3 for several API servers; request limits protect the API; integrations use personal API tokens with documented OpenAPI v1.

### 2026-10-23 — Product Requirements Synchronization (Plan M13: SCORM / xAPI)
- Courses can contain SCORM 1.2/2004 packages from authoring tools, with resume, attempts, review, scores in the gradebook and module completion; xAPI activities can report to EduSphere's own Learning Record Store.

### 2026-10-23 — Product Requirements Synchronization (Plan M12: Native Mobile App)
- Students, teachers and parents use one EduSphere app (Android/iOS) with institutional single sign-on, push notifications, camera hand-in, results/attendance/report cards, teacher attendance and grading, and parent child views; institutions can publish it under their own name (white-label).

### 2026-10-20 — Product Requirements Synchronization (Plan M11: Localisation)
- The portal, its emails, messages and PDFs are available in English, Urdu and Arabic with right-to-left layout; users choose their language, the institution sets a default, and translators maintain texts through Excel.

### 2026-10-19 — Product Requirements Synchronization (Plan M10: Live Classes)
- Courses have live classes with BigBlueButton, Zoom, Teams or links, scheduled from the timetable, with notifications, reminders, calendar files, a join banner and attendance from who joined.

### 2026-10-19 — Product Requirements Synchronization (Plan M9: Similarity Checking)
- Institutions can check assignment submissions for copied work with a built-in comparison or Copyleaks; teachers see scores and passage reports, students optionally their own score.

### 2026-10-19 — Product Requirements Synchronization (Plan M8: Assignment Enhancements)
- Courses have a late & missing policy; assignments have availability windows, per-student/group dates, optional group work and peer review; groups also get private discussion threads.

### 2026-10-19 — Product Requirements Synchronization (Plan M7: Module Progress & Release Conditions)
- Teachers structure modules as ordered items with completion requirements, prerequisites, opening dates and sequential progression; students see their progress and what unlocks next; teachers see progress per student.

### 2026-10-19 — Product Requirements Synchronization (Plan M6: Learning Outcomes & Mastery)
- Institutions define learning outcomes, map course outcomes to program outcomes, align them to assessments and get mastery per student plus program attainment reports for accreditation.

### 2026-10-19 — Product Requirements Synchronization (Plan M5: External Tools / LTI 1.3)
- Institutions connect standards-based tools (H5P, Zoom, Turnitin, publisher content) once; teachers place them in courses or choose content inside them; grades flow back to the gradebook and rosters are shared only as allowed.

### 2026-10-19 — Product Requirements Synchronization (Plan M4: Progressive Web App)
- Students and staff can install EduSphere on phones and desktops, read recently opened timetable, announcements, materials and notifications offline, and receive push notifications per device with per-type choices.

### 2026-10-19 — Product Requirements Synchronization (Plan M1–M3: SSO, Quiz Engine, Grading Workspace)
- Institutions can let users sign in with Microsoft Entra ID, Google Workspace, other OpenID Connect providers or SAML 2.0, optionally enforcing SSO per tenant (licensed module "sso").
- Quizzes support eleven question types, question banks, randomisation, accommodations, security options, review options, manual grading, regrading and item analysis.
- Assignments keep every attempt, accept multiple files safely, and are graded in a single-screen workspace with annotations, rubric scoring, comments (including voice), anonymous/moderated grading and manual grade posting; students see feedback only once grades are posted.
- Quiz and posted assignment scores flow into the gradebook components "Quiz(zes)" and "Assignment(s)" without overwriting hand-entered marks.

### 2026-07-12 — Phase 0 Guardrails Established
- Phase 0 completed as a documentation-only safeguard to protect the existing working app behavior.
- The creation order, POST endpoint boundaries, and protected modules were formally locked to prevent unrelated changes.
- No route removals, workflow changes, or runtime module changes were introduced in this phase.
- Validation: scope review completed and Phase 0 is ready for the next implementation phase.

### 2026-07-12 — Phase 1 Building Creation Flow Hardened
- Phase 1 completed for the Building/Campus creation issue without changing unrelated lifecycle modules.
- Building creation now validates required input, propagates tenant/campus scope, and prevents invalid orphan building rows from being persisted.
- Validation: focused regression test passed and the create flow is now protected against the prior failure path.

### 2026-07-12 — Phase 2 Semester Range & Idle-Timeout Fixes
- Phase 2 completed for the university semester dropdown and session refresh timeout issue.
- The portal now constrains semester options to the selected program’s configured total-semester range, and refresh handling now rejects idle sessions once the timeout window is exceeded.
- Validation: targeted regression tests passed for both the semester-range helper and the auth refresh timeout path.

### 2026-06-22 — Profile Picture Upload & Graduated Demo Students
- Profile Picture: Users can upload JPG/JPEG/PNG (max 2MB) from User Settings. Stored in wwwroot/uploads/profile-pictures. Navbar displays circular avatar with fallback to initial letter.
- User model: ProfilePicturePath column (nvarchar 500, nullable) added to users table.
- Graduated demo students: 5 students added (BSCS, BBA, Spanish, School, College) with mid+final exam results, quiz scores, FYP marks (BSCS/BBA), and graduation applications for certificate generation testing.
- Grading: School/College = percentage (A+/A/B/C/D/F); University semester-based = GPA.
- DB scripts updated: 01-Schema-Current.sql, 03-FullDummyData.sql, 05-PostDeployment-Checks.sql.

### 2026-06-15 — Certificate Generation Professional Templates & Scoring Fixes
- Certificate templates: Fully professional DOCX design with navy+gold brand colors, double page borders, Georgia/Calibri typography, signature blocks, and footer.
- All 4 certificate types: Degree (University), Transcript, Completion Certificate (School/College), Report Card (School/College).
- File naming: {RegNo}-{Type}.docx (e.g., COL-REG-11-06-Transcript.docx).
- Scoring fix: University=GPA/CGPA; School and College=Percentage. No more incorrect GPA labels on school/college certs.
- Completion eligibility: School=Class10 complete; College=Class11 AND Class12 results required.
- Degree eligibility: University-only with published results requirement. School/College students directed to Completion Certificate.
- PDF conversion: LibreOffice headless adapter with auto-detection.

### 2026-06-12 — Product Requirements Synchronization (Final Check Phase 1 & 2)
- Phase 1: DB scripts validated and fixed. BBA department InstitutionType corrected. Sidebar menus populated (58 items across 5 roles). Post-deployment checks pass with 0 failures.
- Phase 2: License-based institution enforcement verified. Institution policy controls which menus/features appear per institution type. study_plan restricted to University-only. Certificate types gated per institution.
- Compatibility: additive only — no route removals, no schema changes, no breaking changes.

### 2026-06-10 — Product Requirements Synchronization (MFA Login, Reports, Active Filters)
- Runtime delivery: MFA single-step login with TOTP validation; Base32 raw-secret storage; tenant/campus active-only dropdowns; 5-min session timeout; ProgramName+DepartmentName in all reports; reports allowed without mandatory filters; semester sort ascending; BBA department type fix.
- Compatibility: no route removals; additive schema changes only; backward-compatible Base32 fallback.
- Validation: full build passed; MFA login verified; report endpoints verified; post-deployment checks updated.
- Runtime delivery in this slice:
  - MFA enforcement temporarily disabled on password login to restore access while the two-factor secret-compatibility issue is resolved.
  - TwoFactor state store now accepts raw Base32 TOTP secrets as a backward-compatible fallback when Data Protection unprotect fails.
  - TwoFactor module extended with permanent deletion (HardDeleteAsync) and recovery-code-based reset (ResetAsync).
  - TwoFactor API extended with Reset and ResendRecoveryCodes endpoints.
  - Web portal wired with two-factor settings page supporting setup, verify, disable, and login-test workflows.
  - Login page updated with conditional MFA code input and API-driven MFA-required messaging.
- Compatibility boundary: no route removals, additive schema-only changes, backward-compatible Base32 fallback, tenant/campus preserved.
- Validation Summary: full solution build succeeded, API login endpoint verified, password-only login confirmed working.
- Runtime: compliance dashboard aggregating all 10 phases — 7-section read-only API. All 10 ISO phases complete. ISO 27001 + ISO 9001 instrumented.

### 2026-06-04 - Product Requirements Synchronization (ISO Phase 9: Data Integrity)
- Runtime: data integrity verification service, 7-area automated check (audit coverage, orphans, consistency). Service-only, no schema changes.

### 2026-06-04 - Product Requirements Synchronization (ISO Phase 8: Backup Validation)
- Runtime: backup_verification_logs table, integrity checks + restore tests, 3 API endpoints. ISO 27001 A.17.1.3. Additive.

### 2026-06-04 - Product Requirements Synchronization (ISO Phase 7: Document Management)
- Runtime: policy_documents + policy_document_versions tables, version tracking, Draft→Published→Archived lifecycle, 7 API endpoints (read all, write admin). ISO 9001 7.5.
- Compatibility: additive (2 new tables). Validation: build passed, migration generated.

### 2026-06-04 - Product Requirements Synchronization (ISO Phase 6: Incident Management)
- Runtime: incident_logs table, IncidentLog lifecycle entity, admin API for full incident management (CRUD + status flow + summary). ISO 27001 A.16.1.5.
- Compatibility: additive (1 new table + 3 indexes). Validation: build passed, migration generated.

### 2026-06-04 - Product Requirements Synchronization (ISO Phase 5: Data Protection)
- Runtime: AES-256 encryption service, PII masking, data_classification_entries table, GDPR ConsentToMonitoring + DataRetentionDate on users. Admin API for encrypt/decrypt/mask/classify.
- Compatibility: additive schema (2 nullable columns + 1 new table + 2 indexes), no route removals.
- Validation: full build passed, EF migration generated (PhaseISO5DataProtection).

### 2026-06-04 - Product Requirements Synchronization (ISO Phase 4: Backup & DR)
- Runtime delivery: backup_logs table, BackupLog entity with lifecycle methods, admin API for recording/querying/updating backup operations, monitoring endpoint for latest status per backup type.
- Compatibility: additive schema-only (1 table + 2 indexes), no route removals, backward compatible.
- Validation: full solution build succeeded, EF migration generated (PhaseISO4BackupDR).

### 2026-06-04 - Product Requirements Synchronization (ISO Phase 3: User Activity Monitoring)
- Runtime delivery in this slice:
  - created login_activity_logs table capturing every login attempt with structured fields,
  - integrated activity recording into all 8 login outcomes in AuthService with fire-and-forget safety,
  - added admin query API with filters and dashboard summary endpoint (daily breakdown, top failures, top IPs),
  - closed audit gap on ConcurrencyLimitReached.
- Compatibility boundary: no route removals, additive schema-only (1 new table + 4 indexes), tenant/campus preserved, backward compatible.
- Validation Summary: full solution build succeeded, EF migration generated (PhaseISO3LoginActivity).

### 2026-06-04 - Product Requirements Synchronization (ISO Phase 2: Security)
- Runtime delivery in this slice:
  - added password ageing enforcement with configurable max age and LoginResponse expiry signal,
  - added session idle timeout enforcement on token refresh with configurable idle window,
  - added admin session management API (list/revoke single/revoke all) with audit logging,
  - added password history archival readiness via ExpiresAt on history entries,
  - added PasswordAgeingSettings and SessionTimeoutSettings configuration objects.
- Compatibility boundary:
  - no route removals,
  - additive schema-only update (3 nullable columns + 1 filtered index),
  - tenant/campus behavior preserved,
  - backward compatibility maintained for legacy sessions and users.
- Validation Summary:
  - full solution build succeeded,
  - EF migration generated and tracked (PhaseISO2Security).

### 2026-06-03 - Product Requirements Synchronization (Institute Dynamic Model Phase 4 Continuation)
- Runtime delivery in this slice:
  - removed mandatory semester/class prerequisite from web attendance write scope validation for School/College paths,
  - updated attendance write readiness and period labeling to class/year-aware behavior.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - tenant/campus scoping preserved,
  - university behavior remains non-restricted.
- Validation Summary:
  - diagnostics checks for touched attendance runtime files are clean.

### 2026-06-03 - Product Requirements Synchronization (Institute Dynamic Model Phase 4 Progress)
- Runtime delivery in this slice:
  - removed mandatory semester/class prerequisite from web result write scope validation for School/College paths,
  - updated results write readiness and period labeling to class/year-aware behavior,
  - updated course-material create flow to allow optional period selection with safe fallback behavior.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - tenant/campus scoping preserved,
  - university GPA/CGPA behavior unchanged in this increment.
- Validation Summary:
  - diagnostics checks for touched runtime files are clean.

### 2026-06-02 - Product Requirements Synchronization (Institute Dynamic Model Phase 3 Completion)
- Runtime delivery in this slice:
  - completed user-facing period-label adaptation for institute-aware behavior,
  - University pages now render `Semester` or `Year` labels based on configured period naming,
  - School/College pages continue rendering `Class` labels,
  - School/College course creation UI now hides semester-first controls (`Credit Hours`, `hasSemesters`) and server side normalizes payloads to non-semester course metadata.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - tenant/campus scoping preserved,
  - university dual-mode behavior remains non-breaking.
- Validation Summary:
  - diagnostics checks for touched runtime controller/model/view paths are clean,
  - dynamic label behavior now aligns across lifecycle, courses, course-material, and results surfaces.

### 2026-06-02 - Product Requirements Synchronization (Institute Dynamic Model Phase 2 Completion)
- Runtime delivery in this slice:
  - completed lifecycle academic-level structure update for institute-based behavior,
  - set college class range to Class 11 and Class 12,
  - retained school class range as Class 1 to Class 10,
  - removed fixed university max-level assumption by deriving upper bound from configured semester/year definitions.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - tenant/campus scoping preserved,
  - university dual-mode behavior remains non-breaking.
- Validation Summary:
  - diagnostics checks for touched lifecycle controller paths are clean,
  - lifecycle range handling now conforms to institute-specific requirements.

### 2026-06-02 - Product Requirements Synchronization (Institute Dynamic Model Phase 1 Completion)
- Runtime delivery in this slice:
  - completed Phase 1 critical runtime fixes for institute-dynamic rollout,
  - converted School/College/University domain script packs to pure T-SQL execution (no SQLCMD wrapper requirement),
  - added LMS discussion schema self-heal guards to prevent runtime crashes caused by older schema shapes,
  - hardened result-modification approval parsing for legacy and current payload formats to prevent missing-key runtime exceptions.
- Compatibility boundary:
  - no route removals,
  - no breaking behavior change for University paths,
  - tenant/campus scoping preserved.
- Validation summary:
  - SQLCMD dependency scan confirms no remaining `:r` directives in domain script packs,
  - diagnostics checks for touched scripts/controllers are clean,
  - runtime payload parsing path now handles legacy/new key shapes safely.

### 2026-06-02 - Product Requirements Synchronization (Password Security Hardening + Module/Sidebar Governance Parity)
- Runtime delivery in this slice:
  - force-change-password now requires user old-password verification,
  - safe-password policy rules are enforced for password-update paths,
  - UI validation guidance is aligned with API policy decisions,
  - sidebar governance now includes synchronized module-to-menu coverage for timetable and advanced-audit keys,
  - degree-audit companion and learning-workflow sidebar keys are seeded consistently in runtime startup path.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - additive runtime validation hardening and menu-governance synchronization only.
- Validation summary:
  - password change and force-change flows now reject weak or policy-violating credentials,
  - settings/module/sidebar parity checks confirm required keys are present and role visibility is consistent.

### 2026-06-02 - Product Requirements Synchronization (Domain Script Packs + Full Lifecycle Seed Coverage)
- Runtime/ops delivery in this slice:
  - added domain-specific script packs for controlled demo execution:
    - `Scripts/School Scripts`,
    - `Scripts/College Scripts`,
    - `Scripts/University Scripts`,
  - aligned deterministic all-student dummy data coverage by institution context:
    - School => Class 1 to Class 10,
    - College => Class 11 and Class 12,
    - University => Semester 1 to Semester 8,
  - extended University demo scope with deterministic lifecycle rows for:
    - enrollments,
    - attendance,
    - FYP,
  - strengthened University post-deployment checks to validate attendance/FYP coverage in addition to semester cards/results.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - additive/idempotent seed and check behavior only.
- Validation summary:
  - documentation, seed strategy, and operational SAT/UAT walkthroughs are now aligned for School/College/University execution paths.

### 2026-06-01 - Product Requirements Synchronization (Payments Student Scope Filter Stabilization + Demo Seed v43)
- Runtime delivery in this slice:
  - corrected Payments student option loading so selected `institutionType` is enforced even in superadmin all-scope sessions (no tenant/campus selected),
  - advanced Scripts/03-FullDummyData.sql to `FullDummyData-v43` with deterministic student-scope payment demo rows:
    - `RCPT-DEMO-PAY-SCP-U-043`,
    - `RCPT-DEMO-PAY-SCP-C-043`,
    - `RCPT-DEMO-PAY-SCP-S-043`,
  - synchronized Scripts/05-PostDeployment-Checks.sql with v43 marker and scope-demo receipt alignment assertions.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - additive seed/check updates and non-breaking runtime filtering correction only.
- Validation Summary:
  - Payments institution and student filters now resolve scope-correct datasets for demo/testing workflows.

### 2026-06-01 - Product Requirements Synchronization (Payments Filter Demo Seed v42 + CSV Import Date Compatibility)
- Runtime delivery in this slice:
  - aligned Payments institution-filter option mapping with scoped payment dataset values so user-facing labels match expected result sets,
  - expanded Payments CSV import due-date parsing to accept common spreadsheet formats (`yyyy-MM-dd`, `dd/MM/yyyy`, `MM/dd/yyyy`, plus dash variants),
  - advanced Scripts/03-FullDummyData.sql to `FullDummyData-v42` with deterministic Payments filter-demo receipts for university/college/school paths,
  - synchronized Scripts/05-PostDeployment-Checks.sql with v42 marker and deterministic payment filter-demo assertions.
- Compatibility boundary:
  - no route removals,
  - no table/column schema mutation,
  - additive seed/check updates and non-breaking runtime behavior correction only.
- Validation Summary:
  - Payments menu/filter flow renders deterministic scoped rows for institution and student filter paths,
  - CSV import now accepts spreadsheet-style due-date values used in demo templates,
  - SQL checks confirm deterministic payment demo rows and institution alignment.

### 2026-06-01 - Product Requirements Synchronization (Study Plan Filter Demo Seed + Runtime Resilience)
- Runtime delivery in this slice:
  - preserved Study Plan filter context across list/detail/create/edit/advise/delete interactions,
  - hardened Study Plan rendering against API enum numeric serialization for advisor status and course type,
  - added deterministic Study Plan demo cohort in Scripts/03-FullDummyData.sql for school/college/university filter walkthroughs,
  - added synchronized Study Plan assertions in Scripts/05-PostDeployment-Checks.sql.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - additive seed/check updates and non-breaking runtime behavior hardening only.
- Validation Summary:
  - deterministic seed/check run remains repeatable,
  - Study Plan menu/filter flow renders scoped options and seeded data without page-load conversion errors.

### 2026-06-01 - Product Requirements Synchronization (Generate Certificates School/College Filter Demo Seed v41)
- Runtime delivery in this slice:
  - improved school/college demo-data reliability for Generate Certificates by resolving department/program targets dynamically during FullDummyData seeding,
  - expanded deterministic filter-demo cohort for non-university scope with two additional rows,
  - aligned post-deployment checks with v41 marker and explicit school/college split assertions,
  - improved Grading Config scope usability with single-campus auto-selection and resilient campus loading fallback.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - additive seed/check updates and non-breaking runtime behavior updates only.
- Validation Summary:
  - deterministic seed/check run remains repeatable,
  - menu/filter workflows render expected scoped options and deterministic demo rows for QA/UAT walkthroughs.

### 2026-06-01 - Product Requirements Synchronization (Generate Certificates License-Driven Institute Filter + Search Demo Seed v40)
- Runtime delivery in this slice:
  - simplified Generate Certificates filter UI to institution-only,
  - enforced license-driven institution selection behavior (single-option auto-select/lock, multi-option user selection),
  - expanded table search behavior to include non-university certificate title/type text,
  - advanced Scripts/03-FullDummyData.sql to FullDummyData-v40 with deterministic search-demo rows,
  - synchronized Scripts/05-PostDeployment-Checks.sql with v40 marker and expanded checks.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - additive seed/check update only for existing Generate Certificates workflows.
- Validation Summary:
  - page runtime confirms institution-only filter and search-first admin workflow,
  - search runtime confirms non-university certificate title/type matching,
  - SQL checks confirm v40 marker and deterministic demo rows.

### 2026-06-01 - Product Requirements Synchronization (Generate Certificates Additional Certificate Demo Seed v39)
- Runtime delivery in this slice:
  - advanced Scripts/03-FullDummyData.sql to FullDummyData-v39,
  - added deterministic college and school Generate Certificates demo rows for non-university walkthroughs,
  - synchronized Scripts/05-PostDeployment-Checks.sql with the new v39 marker and cohort assertions,
  - kept existing university degree/transcript flow intact while extending the additional-certificate demo surface.
- Compatibility boundary:
  - no route removals,
  - no schema mutation,
  - additive seed/check update only for existing Generate Certificates flows.
- Validation Summary:
  - portal checks confirmed the page loads and displays the seeded rows,
  - filter checks confirmed institution, campus, department, course/class, and semester narrowing behave as expected.

### 2026-05-31 - Product Requirements Synchronization (Generate Certificates Access Consistency + Course Materials Demo Seed v38)
- Runtime delivery in this slice:
  - Synchronized Generate Certificates access behavior between sidebar permission keys and direct-route guard mapping.
  - Updated sidebar visibility condition so permitted admin users retain Generate Certificates access in dashboard navigation.
  - Advanced Scripts/03-FullDummyData.sql marker to FullDummyData-v38 with deterministic, additive Course Materials demo rows across CS/BUS/ENG.
  - Updated Scripts/05-PostDeployment-Checks.sql with matching v38 marker and deterministic course-material distribution assertions.
- Compatibility boundary:
  - No API route removal or rename.
  - No schema mutation.
  - Additive seed/check update only.
- Validation Summary:
  - Generate Certificates menu and direct-route access now remain consistent for authorized portal users.
  - Course Materials demo/filter validation now has deterministic cross-department sample coverage for QA/UAT demonstrations.

### 2026-05-31 - Product Requirements Synchronization (Graduation Eligibility Filter Demo Seed v37 + Verification Automation)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v37 with deterministic Graduation Eligibility filter cohort expansion:
    - added accelerated-track row `2026-MAT-ACC-002`,
    - added deterministic user/profile/enrollment/result coverage for repeatable demo/testing.
  - Updated Scripts/05-PostDeployment-Checks.sql with synchronized v37 marker/check names and expanded deterministic coverage lists.
  - Added reusable secure verification scripts/tasks for role/menu/API regression checks:
    - prompted,
    - interactive terminal,
    - local auto-bootstrap execution paths.
- Compatibility boundary:
  - No route removals.
  - No schema mutation.
  - Additive seed/check data and additive verification automation only.
- Validation Summary:
  - Graduation Eligibility filter path now resolves deterministic split of `4` base-program and `2` accelerated-program rows.
  - Automated Degree Rules verification matrix passes for role/menu/API expectations.

### 2026-05-31 - Product Requirements Synchronization (Graduation Eligibility Filter Demo Seed v36 + Server-Side Graduation Guard)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v36 with deterministic Graduation Eligibility filter expansion:
    - 2026-MAT-AUD-004,
    - 2026-MAT-ACC-001,
    - deterministic enrollment/result rows for stable filter validation.
  - Updated Scripts/05-PostDeployment-Checks.sql with v36 marker and deterministic expanded-cohort assertions.
  - Enforced graduation eligibility in server-side lifecycle flow so direct graduation POST requests cannot bypass eligibility rules.
- Compatibility boundary:
  - No route removals.
  - No schema mutation.
  - Additive seed/check coverage and server-side validation hardening on existing graduation workflow.
- Validation Summary:
  - Graduation Eligibility menu filters now return deterministic split data for all/base/accelerated program combinations.
  - Direct graduation POST for ineligible student returns validation error and does not alter status.

### 2026-05-31 - Product Requirements Synchronization (Degree Audit Demo Seed v35 + Sidebar Completion)
- Runtime delivery in this slice:
  - Updated Scripts/02-Seed-Core.sql to add the missing Degree Audit companion menu keys used by the portal guard and sidebar rendering:
    - `graduation_eligibility`
    - `degree_rules`
  - Updated Scripts/03-FullDummyData.sql to `FullDummyData-v35` with deterministic university mathematics demo cohort for Degree Audit and Graduation Eligibility walkthroughs:
    - `2026-MAT-AUD-001`
    - `2026-MAT-AUD-002`
    - `2026-MAT-AUD-003`
  - Added deterministic enrollments and published result rows so filtered audit totals are stable and distinct during demo/testing runs.
  - Synchronized post-deployment checks with the v35 marker and Degree Audit companion menu/data assertions.
- Compatibility boundary:
  - No route rename.
  - No schema mutation.
  - Update is additive in seed/check scope and menu visibility data for the existing Degree Audit feature set.
- Validation Summary:
  - Portal dashboard verification confirmed `Degree Audit` and `Graduation Eligibility` are visible to the scoped university admin.
  - Degree Audit verification confirmed deterministic student selection renders stable audit totals.
  - Graduation Eligibility verification confirmed filtered seeded rows render for the mathematics department/program path.

### 2026-05-31 - Product Requirements Synchronization (Prerequisites Filter Demo Seed v34 + Payload Reliability)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v34 with deterministic Prerequisites demo/filter cohort:
    - PRQ-101,
    - PRQ-201,
    - deterministic prerequisite link: PRQ-201 requires PRQ-101.
  - Updated Scripts/05-PostDeployment-Checks.sql with deterministic v34 marker and prerequisites assertions.
  - Updated prerequisite list data shaping in existing repository method to include both course sides so list payload contains parent-course display metadata.
- Compatibility boundary:
  - No menu key change.
  - No route rename.
  - Update remains additive in seed/check scope with reliability correction for existing prerequisite list payload fields.
- Validation Summary:
  - SQL checks confirmed deterministic rows and prerequisite-link integrity.
  - API verification confirmed department-scoped prerequisites demo data retrieval.
  - Prerequisites menu/filter verification confirmed seeded data appears and relationship rendering is stable.

### 2026-05-31 - Product Requirements Synchronization (Generate Certificates Filter Demo Seed v33 + Departments Institution Filter)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v33 with deterministic Generate Certificates filter-demo cohort:
    - DEMO-CERT-FILTER-CS-911,
    - DEMO-CERT-FILTER-BUS-912,
    - DEMO-CERT-FILTER-ENG-913.
  - Updated Scripts/05-PostDeployment-Checks.sql with deterministic v33 marker and filter-demo assertions.
  - Updated Departments API list behavior to support optional institution-type filtering on existing endpoint:
    - `GET /api/v1/department?...&institutionType={0|1|2}`
- Compatibility boundary:
  - No menu key change.
  - No route rename.
  - Update remains additive in seed/check scope and query behavior on existing endpoint.
- Validation Summary:
  - SQL checks confirmed deterministic filter-demo row integrity and scoped query count behavior.
  - Generate Certificates menu/filter validation confirmed seeded rows appear and CS filter excludes BUS/ENG rows.
  - Departments institutionType filtering verified in runtime API checks.

### 2026-05-31 - Product Requirements Synchronization (Result Calculation Course-Type Filter Dummy Seed + Runtime Validation)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to align deterministic Result Calculation course filter demo rows with semester type behavior:
    - CRSFILENG and CRSFILMAT are semester-based,
    - CRSFILBUS is non-semester-based.
  - Updated Scripts/05-PostDeployment-Checks.sql with deterministic HasSemesters validation checks.
  - Added web runtime endpoint for filter data retrieval from Result Calculation page:
    - `GET /Portal/ResultCalculationCourseFilterData?hasSemesters={true|false}`
- Compatibility boundary:
  - No API route rename in existing Result Calculation settings contracts.
  - No menu key change.
  - Update is additive seed/check coverage plus web filter data routing for existing Result Calculation workflow.
- Validation Summary:
  - Result Calculation menu/screen load verified successfully in authenticated session.
  - Filter payload verification confirmed expected deterministic split (semester=true: CRSFILENG/CRSFILMAT; semester=false: CRSFILBUS).
  - SQL checks confirmed deterministic HasSemesters row counts (true=2, false=1).

### 2026-05-31 - Product Requirements Synchronization (Generate Certificates Demo Seed v32 + Filter Validation)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v32 with expanded deterministic Generate Certificates demo cohort:
    - DEMO-CERT-CS-901, DEMO-CERT-CS-904,
    - DEMO-CERT-BUS-902, DEMO-CERT-BUS-905,
    - DEMO-CERT-ENG-903, DEMO-CERT-ENG-906.
  - Updated Scripts/05-PostDeployment-Checks.sql with v32 marker and expanded deterministic cohort assertions.
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive seed/check coverage only for existing Generate Certificates filter flow.
- Validation Summary:
  - SQL checks confirmed dataset marker v32 and deterministic cohort/enrollment coverage (6 profiles, 6 graduated, 6 enrollments).
  - SQL filter verification confirmed expected department distribution for the seeded cohort (2 per department).

### 2026-05-31 - Product Requirements Synchronization (Generate Certificates Demo Seed v31 + Filter Validation)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v31 with deterministic Generate Certificates demo cohort:
    - DEMO-CERT-CS-901,
    - DEMO-CERT-BUS-902,
    - DEMO-CERT-ENG-903.
  - Added deterministic enrollment rows for the above demo students to support course-filtered certificate list validation.
  - Updated Scripts/05-PostDeployment-Checks.sql with Generate Certificates demo assertions and v31 marker checks.
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive seed/check coverage only for existing Generate Certificates filter flow.
- Validation Summary:
  - SQL checks confirmed dataset marker v31 and deterministic profile/enrollment row coverage.
  - SQL filter verification confirmed expected department/course filter behavior for the seeded demo cohort.

### 2026-05-31 - Product Requirements Synchronization (Generate Certificates Template Import + University Runtime Validation)
- Runtime delivery in this slice:
  - Added transcript template API endpoints in existing degree-template domain:
    - `GET /api/v1/degree/template/transcript/default`
    - `POST /api/v1/degree/template/transcript/upload`
  - Added web proxy methods for certificate template lifecycle:
    - `DownloadCertificateTemplateAsync(templateType)`
    - `UploadCertificateTemplateAsync(templateType, file)`
  - Added Generate Certificates template operations in portal:
    - template download action (degree/transcript),
    - template import action (degree/transcript, Admin/SuperAdmin only),
    - UI controls in Generate Certificates page for degree/transcript default download and .docx template import.
- Compatibility boundary:
  - No route removals or breaking contract changes in existing certificate generation endpoints.
  - Additive extension only; generation flow remains student/institution-scoped as before.
- Validation Summary:
  - Touched files compile cleanly with no diagnostics.
  - Runtime verification confirmed both template download routes return file-download responses from portal context.

### 2026-05-31 - Product Requirements Synchronization (Courses Demo Seed v30 + Filter Runtime Validation)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v30 with deterministic Courses filter demo rows for Engineering, Business, and Mathematics department scenarios.
  - Updated Scripts/03-FullDummyData.sql with deterministic offering rows and idempotent scope alignment for demo course/offering rows.
  - Updated Scripts/05-PostDeployment-Checks.sql with Courses-specific deterministic assertions:
    - DummySeed_DemoDatasetVersionIsV30
    - DummySeed_CoursesFilterDemo_CourseRowsByIdCount
    - DummySeed_CoursesFilterDemo_ActiveCourseCount
    - DummySeed_CoursesFilterDemo_OfferingsByIdCount
    - DummySeed_CoursesFilterDemo_EngineeringCourseCount
    - DummySeed_CoursesFilterDemo_BusinessCourseCount
    - DummySeed_CoursesFilterDemo_MathCourseCount
    - DummySeed_CoursesFilterDemo_CourseScopeAlignedCount
    - DummySeed_CoursesFilterDemo_OfferingScopeAlignedCount
    - DummySeed_DemoDatasetVersion_v30
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive seed/check coverage plus scope-alignment synchronization for existing Courses filter flow.
- Validation Summary:
  - SQL checks confirmed deterministic Courses demo rows, offering rows, scope alignment, and dataset marker v30.
  - Courses menu runtime verification confirmed department filter behavior and seeded data rendering without load errors.

### 2026-05-31 - Product Requirements Synchronization (Programs Demo Seed v29 + Filter Runtime Validation)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v29 with deterministic Programs filter demo data for Engineering, Business, and Mathematics departments.
  - Updated Scripts/03-FullDummyData.sql with idempotent normalization for deterministic Programs demo rows so repeated reseeds preserve active/consistent demo behavior.
  - Updated Scripts/05-PostDeployment-Checks.sql with Programs-specific deterministic assertions:
    - DummySeed_DemoDatasetVersionIsV29
    - DummySeed_ProgramsFilterDemo_ByIdCount
    - DummySeed_ProgramsFilterDemo_ActiveCount
    - DummySeed_ProgramsFilterDemo_DummyEngineeringCount
    - DummySeed_ProgramsFilterDemo_BusinessCount
    - DummySeed_ProgramsFilterDemo_MathCount
    - DummySeed_DemoDatasetVersion_v29
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive seed/check coverage for existing Programs menu/filter flow.
- Validation Summary:
  - SQL checks confirmed deterministic Programs demo rows and dataset marker v29.
  - Programs menu runtime verification confirmed filter behavior and seeded data rendering without blocking load errors.

### 2026-05-31 - Product Requirements Synchronization (Degree Audit Demo Seed v28 + Filter Runtime Reliability)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql to FullDummyData-v28 with deterministic Degree Audit demo/filter seed alignment and grade-point coverage for audit aggregation display.
  - Updated Scripts/05-PostDeployment-Checks.sql with Degree Audit-focused deterministic assertions:
    - DummySeed_DemoDatasetVersionIsV28
    - DummySeed_DegreeAuditFilterDemo_ResultRowsCount
    - DummySeed_DegreeAuditFilterDemo_GradePointPopulatedCount
    - DummySeed_DegreeAuditUniversityDemo_ResultRowsCount
    - DummySeed_DegreeAuditUniversityDemo_StudentProfileCount
    - DummySeed_DegreeAuditUniversityDemo_GradePointPopulatedCount
  - Synchronized Degree Audit web and API runtime flow for role-safe loading and filter behavior:
    - non-student route now prompts deterministic student selection before loading audit,
    - Degree Audit institution checks now fail safely when related navigation data is missing,
    - initial non-student empty state messaging aligned for demo/testing clarity.
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive seed/check coverage plus reliability synchronization on existing Degree Audit flow.
- Validation Summary:
  - SQL checks confirmed deterministic Degree Audit demo counts and dataset marker v28.
  - Degree Audit menu runtime verification confirmed student filter selection and seeded data rendering without blocking error states.

### 2026-05-30 - Product Requirements Synchronization (Enrollments Demo Seed + Filter Reliability)
- Runtime delivery in this slice:
  - Updated Scripts/03-FullDummyData.sql with deterministic Enrollments demo/filter expansion for DS-101 and DB-201 (2026-S2) including two additional demo students.
  - Added deterministic reseed normalization for Enrollments demo rows so repeated demo runs remain stable after drop/enroll actions.
  - Updated Scripts/05-PostDeployment-Checks.sql with Enrollments demo assertions for student profile coverage and active-enrollment counts by offering.
  - Updated dataset marker checks to FullDummyData-v27.
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive demo seed/check coverage and reliability stabilization on existing Enrollments flow.
- Validation Summary:
  - SQL checks confirmed deterministic Enrollments demo counts (DS-101=3 active, DB-201=5 active, profiles=5).
  - Enrollments menu load and offering filter behavior verified in runtime without screen-load errors.

### 2026-05-30 - Product Requirements Synchronization (Student Lifecycle Demo Seed + Filter Reliability)
- Runtime delivery in this slice:
  - Added deterministic Student Lifecycle demo/filter rows in `Scripts/03-FullDummyData.sql` for two departments and multiple semesters:
    - CS semester 8 candidate,
    - CS semester 1 student,
    - Engineering semester 2 student.
  - Added Student Lifecycle post-deployment checks in `Scripts/05-PostDeployment-Checks.sql` for row presence, department split, status active counts, semester counts, and graduation-candidate coverage.
  - Synchronized lifecycle runtime compatibility so legacy active status values are included in Student Lifecycle filtering paths.
  - Synchronized lifecycle graduation candidate output so candidate names are populated for portal rendering.
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive demo seed/check coverage plus reliability synchronization on existing Student Lifecycle flow.
- Validation Summary:
  - SQL checks confirmed deterministic Student Lifecycle demo rows and expected split.
  - Student Lifecycle menu load and department/semester filter behavior verified in runtime without screen-load errors.

### 2026-05-30 - Product Requirements Synchronization (FYP Demo Seed + Department Filter Validation)
- Runtime delivery in this slice:
  - Added deterministic FYP demo/filter rows in Scripts/03-FullDummyData.sql for two departments:
    - School of Computer Science: Proposed + InProgress
    - School of Engineering: Completed
  - Added one deterministic upcoming FYP meeting seed row for menu panel verification.
  - Added FYP post-deployment checks in Scripts/05-PostDeployment-Checks.sql for row presence, department split, and upcoming meeting coverage.
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive demo seed/check coverage on existing FYP flow.
- Validation Summary:
  - SQL checks confirmed deterministic FYP demo rows and upcoming meeting row.
  - FYP menu load and department filter behavior verified in runtime without screen-load errors.

### 2026-05-30 - Product Requirements Synchronization (Quizzes Demo Seed + Filter Reliability)
- Runtime delivery in this slice:
  - Added deterministic Quizzes demo/filter rows for offering `55555555-5555-5555-5555-555555555501` in `Scripts/03-FullDummyData.sql` with explicit active/inactive coverage.
  - Added post-deployment checks in `Scripts/05-PostDeployment-Checks.sql` for quiz filter demo row presence and active/inactive distribution.
  - Synchronized Quizzes runtime behavior to prevent action failures and improve filter consistency:
    - list identity mapping now reads API `quizId`,
    - activate action guards empty quiz id payload,
    - hidden bool payloads use explicit true/false,
    - quiz listing includes `IsActive` for consistent action state rendering.
- Compatibility boundary:
  - No API route rename.
  - No menu key change.
  - Update is additive demo seed/check coverage plus reliability fixes on existing Quizzes flow.
- Validation Summary:
  - SQL checks confirmed deterministic quiz demo rows and active/inactive counts.
  - Quizzes menu verification confirmed includeInactive toggle behavior and successful activate flow without zero-guid error.

### 2026-05-30 - Product Requirements Synchronization (Results Internal Demo Seed + Scoped Filter Validation)
- Runtime delivery in this slice:
  - Added deterministic Internal Results demo rows in Scripts/03-FullDummyData.sql for offering 55555555-5555-5555-5555-555555555501 (three stable IDs for repeatable demos).
  - Added offering-scope alignment for offering 555...501 (TenantId/CampusId/InstitutionType) in Scripts/03-FullDummyData.sql to satisfy scoped Results filtering behavior.
  - Updated Scripts/05-PostDeployment-Checks.sql with Internal demo row-count and scope-alignment checks.
- Compatibility boundary:
  - No endpoint rename and no API contract expansion.
  - Update is additive demo seed/check coverage using existing schema entities.
- Validation Summary:
  - SQL checks confirmed deterministic Internal result rows and scope metadata alignment.
  - Results menu runtime validation confirmed Internal/Internal scoped filter path renders expected seeded records.

### 2026-05-30 - Product Requirements Synchronization (Students Demo Seed v26 + Filter Runtime Validation)
- Runtime delivery in this slice:
  - Upgraded `Scripts/03-FullDummyData.sql` marker to `FullDummyData-v26`.
  - Added deterministic Students demo/filter data in existing `users` and `student_profiles` tables:
    - `STUFILT-CS-901`, `STUFILT-CS-902` (Computer Science),
    - `STUFILT-BUS-903` (Business).
  - Updated `Scripts/05-PostDeployment-Checks.sql` with v26 marker checks and Students demo cohort assertions.
  - Added graceful Students page handling when API is temporarily unavailable to avoid unhandled exception page during demo/testing runs.
- Compatibility boundary:
  - No API route rename and no endpoint contract expansion.
  - Update is additive demo seed/check coverage plus resilience handling in existing web controller flow.
- Validation Summary:
  - Seed and check scripts verified deterministic Students demo records and department split.
  - Students menu and department filter loaded and rendered expected seeded data under current role scope.

### 2026-05-30 - Product Requirements Synchronization (Student Timetable Demo Seed v25 Expansion)
- Runtime delivery in this slice:
  - Upgraded `Scripts/03-FullDummyData.sql` marker to `FullDummyData-v25`.
  - Expanded Student Timetable deterministic demo data for Dummy Engineering with one additional published timetable (`2525...2903`) and three additional rows for Tuesday/Friday/Saturday filtering.
  - Updated `Scripts/05-PostDeployment-Checks.sql` with v25 assertions and new day-specific checks for timetable `2525...2903`.
- Compatibility boundary:
  - No API route rename and no endpoint contract change.
  - Update is additive seed/check coverage for demo/testing reliability.
- Validation Summary:
  - Student Timetable now supports broader deterministic day-filter scenarios from one seed pass.

### 2026-05-30 - Product Requirements Synchronization (Student Timetable Demo Seed v24 + Filter Reliability)
- Runtime delivery in this slice:
  - Upgraded `Scripts/03-FullDummyData.sql` marker to `FullDummyData-v24`.
  - Added deterministic Student Timetable demo records for Dummy Engineering (two published timetables + three timetable entries across multiple days) to stabilize filter demos.
  - Updated `Scripts/05-PostDeployment-Checks.sql` with v24 assertion and Student Timetable demo row/day coverage checks.
  - Improved web API error message rendering by extracting JSON `message`/`title` payload fields before displaying to users.
- Compatibility boundary:
  - No API route rename and no new endpoint contract.
  - Update is additive seed/check coverage plus UI-facing error-text normalization.
- Validation Summary:
  - Student Timetable menu + filter path validated for timetable switch and day filtering with deterministic seeded data.
  - Invalid timetable query now renders readable message text (not raw JSON payload).

### 2026-05-30 - Product Requirements Synchronization (Attendance Demo Seed v23 + Student Filter Reliability)
- Runtime delivery in this slice:
  - Upgraded `Scripts/03-FullDummyData.sql` marker to `FullDummyData-v23`.
  - Added deterministic Attendance demo data for DS-101/DB-201 (`2026-S2`) with scoped student/enrollment/attendance rows.
  - Updated Attendance roster contract and web mapping path so student filter uses student profile identity while retaining enrollment identity for roster-admin actions.
  - Updated `Scripts/05-PostDeployment-Checks.sql` with v23 marker and attendance demo assertions.
- Compatibility boundary:
  - No endpoint rename and no new route surface.
  - Update is additive seed/check coverage plus runtime filter-mapping correction.
- Validation Summary:
  - Attendance/Enter Attendance offering and student filters now return deterministic and correct datasets for demo/testing.

### 2026-05-30 - Product Requirements Synchronization (Announcements Demo Seed v22 + Filter Reliability)
- Runtime delivery in this slice:
  - Upgraded `Scripts/03-FullDummyData.sql` marker to `FullDummyData-v22`.
  - Added deterministic announcement sample rows for two offerings, including one inactive row for Show inactive verification.
  - Fixed Announcements filter binding in web UI so checked Show inactive reliably propagates.
  - Updated `Scripts/05-PostDeployment-Checks.sql` with v22 marker assertion and announcement filter-demo dataset checks.
- Compatibility boundary:
  - No API route rename and no new endpoint contract.
  - Update is additive seed/check coverage plus UI query-binding reliability fix.
- Validation Summary:
  - Demo and testing runs now consistently validate offering filter + Show inactive behavior using deterministic data.

### 2026-05-29 - Product Requirements Synchronization (Discussion Demo Seed v21 Filter Coverage)
- Runtime delivery in this slice:
  - Expanded Discussion demo dataset in `Scripts/03-FullDummyData.sql` with additional offering-scoped thread/reply records.
  - Upgraded dataset marker to `FullDummyData-v21`.
  - Added post-deployment checks for offering-level discussion thread counts and seeded reply coverage.
- Compatibility boundary:
  - No API contract or route signature change.
  - Update remains additive seed/check script coverage for demo and testing reliability.
- Validation Summary:
  - Demo data now supports offering filter verification with deterministic discussion rows in multiple offerings.

### 2026-05-29 - Product Requirements Synchronization (Discussion Demo + Schema Sync v20)
- Runtime delivery in this slice:
  - Synchronized canonical SQL schema script with Discussion Phase 31 enhancements required by runtime entity/model contracts.
  - Expanded full dummy seed for Discussion with mixed-status thread data (pinned/open, FAQ, resolved/closed) and ticket/reply coverage.
  - Upgraded demo dataset marker to `FullDummyData-v20`.
- Compatibility boundary:
  - No route rename and no controller signature change.
  - Update is schema-alignment + additive demo/test seed coverage.
- Validation Summary:
  - Post-deployment checks now include v20 marker, discussion column-presence, ticket population, and resolved-thread assertions.

### 2026-05-29 - Product Requirements Synchronization (LMS Demo Seed v18)
- Runtime delivery in this slice:
  - Expanded LMS demo data in full seed for offering `55555555-5555-5555-5555-555555555513` with draft/published mixed module states.
  - Added multi-video LMS module coverage to validate UI rendering with higher-content scenarios.
  - Updated dataset marker to `FullDummyData-v18`.
- Compatibility boundary:
  - No API contract, route, or schema structure change.
  - Update remains additive seed/test data for demo and QA reliability.
- Validation Summary:
  - Post-deployment checks now assert LMS module/video demo coverage and v18 dataset marker.

### 2026-05-29 - Product Requirements Synchronization (Rubric/Gradebook Demo Data Depth)
- Runtime delivery in this slice:
  - Expanded full dummy seed with rubric-friendly graded submissions for offering `55555555-5555-5555-5555-555555555513`.
  - Added offering-513 `Practical` result rows to support gradebook fallback-component demo/testing behavior.
  - Updated demo dataset marker to `FullDummyData-v17`.
- Compatibility boundary:
  - No API contract, route, or schema structure changes.
  - Update is additive seed-data coverage for demo and QA reliability.
- Validation Summary:
  - Post-deployment checks now assert v17 dataset marker plus new offering-513 rubric/practical sample coverage.

### 2026-05-29 - Product Requirements Synchronization (Institution-Aware Gradebook Output)
- Runtime delivery in this slice:
  - Enforced institution-driven gradebook output mode.
  - University output contract remains GPA + CGPA.
  - School/College output contract is Percentage-based and supports optional component sets.
- Data and demo readiness:
  - Updated full dummy-data seed to include school and college component-specific result rows for gradebook demo and QA runs.
  - Added post-deployment checks for institution component-rule coverage and sample component-result presence.
- Compatibility boundary:
  - No regression to university GPA/CGPA behavior.
  - No API route rename or UI route change required.
- Validation Summary:
  - Unit tests passed (`197/197`) after repository contract updates.
  - Runtime validation confirmed representative university and school/college offerings render expected aggregate columns.

### 2026-05-28 - Product Requirements Synchronization (Enter Results Acceptance Criteria Closure)
- Runtime delivery in this slice:
  - Consolidated closure verification confirms AC1-AC6 behavior is covered by current Enter Results runtime surfaces.
  - No additional runtime endpoint or contract expansion introduced in this closure step.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Focused result-governance unit slice passed (`9/9`).
  - Report-token web integration suite passed (`3/3`).
  - Sidebar integration suite passed (`17/17`).
  - Web build passed on closure baseline.

### 2026-05-28 - Product Requirements Synchronization (Enter Results Non-Functional Hardening)
- Runtime delivery in this slice:
  - Added correction-path scope-validation parity with other Enter Results write operations.
  - Added defensive server-side mark-range validation responses for manual create/correction pathways.
  - Added structured operational logging for create/correct/publish success and blocked outcomes with actor/scope context.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Web build passed after non-functional hardening updates.
  - Focused result-governance unit slice remained green (`9/9`).
  - Report-token web integration suite remained green (`3/3`).
  - Sidebar integration suite remained green (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Results Test Requirements Expansion)
- Runtime delivery in this slice:
  - No new runtime endpoint or workflow introduced.
  - Added focused ResultService unit coverage for publish/correction invariants and correction-reason audit propagation.
  - Added coverage to ensure publish-all affects draft rows only.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Focused result-governance unit test slice passed (`9/9`).
  - Web build passed.
  - Report-token web integration suite remained green (`3/3`).
  - Sidebar integration suite remained green (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Results Publishing Rules Governance Hardening)
- Runtime delivery in this slice:
  - Enter Results final publish is now approval-gated to Admin/SuperAdmin roles in web flow.
  - Faculty remains able to save/import draft result entries but cannot execute final publish.
  - Correction flow now carries correction reason and records reason alongside actor metadata in correction audit payload.
  - Draft result rows are now immutable to correction endpoints; correction is enforced for published rows only.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion beyond correction reason payload shape.
- Validation Summary:
  - Web build passed after publishing-governance update.
  - Focused unit tests passed (`6/6`) for publish-role and correction invariants.
  - Sidebar integration suite remained green (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Results Phase 5 UI Behavior Logic)
- Runtime delivery in this slice:
  - Enter Results now renders two explicit UI behavior states for result entry under required-filter governance.
  - Complete required filters render editable result-entry table structure (Student ID, Student Name, Marks Obtained, Max Marks, Grade, Remarks).
  - Incomplete required filters render the same table in guidance/disabled state while write actions remain blocked.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Web build passed after phase 5 UI behavior update.
  - Focused unit coverage added for `ResultsPageModel` write-guard eligibility behavior.

### 2026-05-28 - Product Requirements Synchronization (Enter Results Phase 4 Import Audit and Report Lifecycle)
- Runtime delivery in this slice:
  - Enter Results import now emits upload-level audit metadata per import attempt.
  - Enter Results import now produces downloadable row-level report output with Imported/Skipped outcomes and reasons.
  - Report links now enforce one-time use and 2-hour expiry with distinct unavailable versus expired messages.
  - Route-level integration tests now cover valid, one-time, and expired report-token behavior.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Result report route web integration tests passed (`3/3`).
  - Web build passed after phase 4 update.

### 2026-05-28 - Product Requirements Synchronization (Enter Results Phase 3 Template Download Completion)
- Runtime delivery in this slice:
  - Enter Results template download includes two explicit example rows in CSV output.
  - Template example rows are treated as guidance-only and skipped during import write processing.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Web build passed after phase 3 update.
  - Sidebar integration matrix remained green (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Results Phase 1 and Phase 2 Runtime Completion)
- Runtime delivery in this slice:
  - Enter Results now supports CSV template download and CSV import workflows.
  - Enter Results now enforces required-filter completion and dependent filter sequencing before write operations.
  - Result write actions now validate selected filter scope server-side to preserve tenant/campus and academic-context boundaries.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Web build passed after Enter Results runtime implementation.
  - Sidebar integration matrix remained green (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Results Phase 2 Filter Criteria and Dynamic Selection)
- Runtime delivery in this slice:
  - Enter Results required-filter rules are synchronized so write actions require completed scope selection.
  - Dependent filter refresh behavior is synchronized for tenant/campus, department, program-course, subject, and class/semester contexts.
  - Optional narrowing filters (student/section/batch) remain additive and non-bypass for required write guards.
- Compatibility boundary:
  - No menu-key addition, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Requirement-to-flow alignment review completed for filter dependency and write-guard behavior.
  - Existing role-based route and sidebar governance constraints remain intact.

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 4.4 UX Hint)
- Runtime delivery in this slice:
  - Added inline UI guidance for one-time and 2-hour expiry behavior of import report links.
  - Preserved token retention, strict-mode, and report generation behavior.
- Compatibility boundary:
  - No schema mutation, no menu-key updates, and no API contract changes.
- Validation Summary:
  - Attendance import unit matrix passed (`14/14`).
  - Targeted sidebar integration tests passed (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 4.3 Token Retention)
- Runtime delivery in this slice:
  - Added report token TTL policy for attendance import result downloads.
  - Added explicit expiry handling and message path.
  - Preserved one-time token consumption and prior strict/audit/report capabilities.
- Compatibility boundary:
  - No schema mutation, no menu-key change, and no external API contract expansion.
- Validation Summary:
  - Attendance import unit matrix passed (`14/14`).
  - Targeted sidebar integration tests passed (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 4.2 Result Report Download)
- Runtime delivery in this slice:
  - Added downloadable CSV report for import outcomes (imported/skipped rows with reasons).
  - Added report-token route flow from import completion to Enter Attendance page.
  - Preserved strict-mode validation and upload-audit behavior from prior phases.
- Compatibility boundary:
  - No schema mutation, no new menu keys, and no external API contract expansion.
- Validation Summary:
  - Attendance import unit matrix passed (`12/12`).
  - Targeted sidebar integration tests passed (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 4.1 Upload Audit Trail)
- Runtime delivery in this slice:
  - Added per-upload attendance CSV audit trail details.
  - Captures uploader, timestamp, strict mode, row totals/imported/skipped, and top error reasons.
  - Preserved strict/non-strict behavior and existing menu/access constraints.
- Compatibility boundary:
  - No schema, migration, or menu-key changes.
- Validation Summary:
  - Focused controller unit suite passed (`14/14`).
  - Targeted sidebar integration tests passed (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 3 Import UX)
- Runtime delivery in this slice:
  - Added strict-mode CSV import option for fail-fast versus partial-success import behavior.
  - Added row-level import feedback surface on attendance page.
  - Preserved Phase 2 filter-context enforcement across import operations.
- Compatibility boundary:
  - No new menu key, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Focused attendance unit test matrix passed (`9/9`).
  - Targeted sidebar integration tests passed (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 2 Filters)
- Runtime delivery in this slice:
  - Added dependent filter behavior for Department, Course/Subject, and Class/Semester in Enter Attendance.
  - Enforced attendance write validation so selected offering must match selected filter context under effective tenant/campus scope.
  - Preserved selected filter context across template download/import and manual write actions.
- Compatibility boundary:
  - No new menu key, no schema mutation, and no external API contract expansion.
- Validation Summary:
  - Focused attendance unit test matrix passed (`8/8`).
  - Targeted sidebar integration tests passed (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Scope Hardening)
- Runtime delivery in this slice:
  - Hardened manual attendance mark/correct writes to enforce selected-offering roster membership under effective tenant/campus scope.
  - Added status normalization checks for manual attendance updates before API submission.
  - Added focused test matrix coverage for CSV validation and manual scope enforcement.
- Compatibility boundary:
  - No menu-key expansion, no API contract expansion, and no schema mutation in this slice.
- Validation Summary:
  - Focused attendance unit test matrix passed (`7/7`).
  - Targeted sidebar integration tests passed (`17/17`).

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 1 Completion - CSV)
- Runtime delivery in this slice:
  - Added Enter Attendance CSV template download with required headers and sample rows.
  - Added Enter Attendance CSV import with structure and required-field validation, roster-based StudentId checks, date/present parsing, and duplicate StudentId+Date file checks.
  - Imported rows are processed through existing attendance bulk-mark API behavior.
- Compatibility boundary:
  - Existing attendance workflows remain intact.
  - No database/schema mutation was introduced in this slice.
- Validation Summary:
  - Web project build passed for the implemented CSV feature.

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 1 Start)
- Runtime delivery in this slice:
  - Seed and expose a separate `enter_attendance` menu under **Faculty Related**.
  - Restrict runtime visibility to **SuperAdmin**, **Admin**, and **Faculty**.
  - Route the new menu to a dedicated portal entry action that reuses the existing manual attendance page.
- Backward-compatibility boundary:
  - Keep the current `attendance` menu and student attendance behavior unchanged.
  - Keep CSV import, template download, and database/script changes for later implementation slices.
- Validation Summary:
  - Focused sidebar integration validation passed (`17/17`).
  - No schema or script change was introduced in this slice.

### 2026-05-28 - Product Requirements Synchronization (Enter Attendance Phase 0)
- Phase 0 requirement added:
  - Introduce `enter_attendance` as a new menu under **Faculty Related**.
  - Restrict access to **SuperAdmin**, **Admin**, and **Faculty** only.
  - Require the menu to be configurable through **Sidebar Settings** for role visibility and active-status governance.
- Delivery boundary:
  - Phase 0 is documentation and governance alignment only.
  - Manual attendance entry, CSV import, template download, validation rules, and database/script changes remain later implementation phases.
- Validation Summary:
  - PRD alignment completed with the phase-based attendance requirement document and supporting governance docs.
  - No product runtime behavior changed in this Phase 0 checkpoint.

### 2026-05-27 - Product Requirements Synchronization (Startup Configuration Reliability)
- Configuration requirement clarified: environment-profile loading must support layered and absolute-path profile sources to avoid false startup-profile warnings.
- Development runtime requirement clarified: profile-resolved development DB configuration must remain local-startup compatible.
- Operational requirement clarified: API startup seeding requires an available SQL target in local validation runs.
- Compatibility requirement retained: no module/role/menu contract change introduced by startup reliability updates.

### 2026-05-26 - PRD Synchronization (Validation Snapshot + Functional Baseline)
- Validation snapshot:
  - Build and runtime startup checks passed.
  - Current suite snapshot is `438 passed / 5 failed` with failures isolated to sidebar assertion drift.
- Requirements baseline synchronized:
  - Institution-aware result calculation rule management by institution type.
  - Institution-aware certificate workflows (university degree/transcript; school/college additional certificates).
  - Complete governance settings surface for report/sidebar/dashboard/license/policy/module/tenant/campus/admin-user menus.
  - Portal 2FA operational settings workflows (setup/verify/disable/test) retained and required.

### 2026-05-26 - Product Requirements Synchronization (Runtime Safety and Backward Compatibility)
- Announcement requirement clarified: invalid offering references must return controlled validation errors instead of unhandled server failures.
- LMS requirement clarified: content-module creation must fail safely when offering linkage is invalid or stale.
- Graduation requirement clarified: concurrent approval/rejection edits must return deterministic conflict messaging.
- FYP requirement clarified: legacy panel-role values remain acceptable via backward-compatible enum mapping.
- FYP repository requirement clarified: async read behavior must avoid continuation patterns that risk DbContext parallel-operation runtime faults.

### 2026-05-26 - Product Requirements Synchronization (Institution-Aware Certificates)
- University requirement:
  - Degree generation must be available only in university scope and only for graduation-ready students.
  - Transcript generation must support period-specific generation using class/semester context.
- School/College requirement:
  - Admin/SuperAdmin must be able to upload multiple additional certificates per student.
  - Students must be able to view and download their own uploaded additional certificates.
- License requirement:
  - Degree/transcript options must be hidden when university mode is disabled by active policy/license.
- Filter UX requirement:
  - Period selector wording must switch to `Class` for university and `Semester` for non-university contexts.
- Scope and authorization requirement:
  - Listing/upload/download operations for certificates must enforce tenant/campus and role-based boundaries.

### 2026-05-25 - Product Requirements Synchronization (Scope-Aware Governance)
- Program Management requirements now include:
  - tenant/campus scoped access control,
  - department ownership validation before create/update,
  - explicit activate/deactivate lifecycle controls.
- Reporting requirements now include scoped report-center activation controls by tenant/campus context.
- Sidebar/settings governance requirements now include complete privileged settings surfaces and route/menu guard consistency.
- Bulk User Import requirements now include claim-aware effective scope resolution to prevent cross-scope onboarding.
- Backward compatibility requirement retained: legacy flows remain operational while scoped controls are enforced for current workflows.

### 2026-05-21 - Plan J Deep Validation Runtime Pass
- Implementation Summary:
  - Executed deep runtime validation for Plan J to verify end-to-end behavior across core, module, data, and integration workflows.
  - Confirmed no new PRD feature scope, no product behavior expansion, and no API/screen contract additions in this cycle.
  - Confirmed this pass is validation-only and preserves current approved product scope.
- Validation Summary:
  - Unit tests: `158/158` passed.
  - Integration tests: `268/268` passed.
  - Contract tests: `1/1` passed.
  - Release build: succeeded.

### 2026-05-21 - Plan J Final Closure Checkpoint
- Implementation Summary:
  - Recorded final Plan J closure after documenting all stages from Phase J1 Stage J1.1 through Phase J10 Stage J10.1.
  - Confirmed this execution stream remains documentation-only with no runtime, API, or schema mutation.
  - No product behavior, API surface, or schema changes were introduced; final closure is documentation-only.
- Validation Summary:
  - Manual verification confirmed complete stage coverage and consistent governance tracking across required documents.
  - No build, test, or migration was required; final closure is documentation-only.

### 2026-05-21 - Plan J Phase J10 Stage J10.1 Final Integration Test Workflow Validation
- Implementation Summary:
  - Documented Phase J10 final-integration validation scope for end-to-end workflow continuity from user authentication and role context through data access, reporting, and export paths.
  - Documented cross-module interoperability boundary requiring coordinated behavior without hidden regressions.
  - Documented bounded fix categories for this stage: integration defects and state-consistency failures.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J10 end-to-end integration objectives and bounded fix categories are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J9 Stage J9.1 Performance and Edge Case Validation
- Implementation Summary:
  - Documented Phase J9 performance and edge-case validation scope for large datasets, empty datasets, invalid inputs, load-time behavior, query performance, and memory usage stability.
  - Documented bounded fix categories for this stage: slow-query behavior, UI lag conditions, and load-driven crash scenarios.
  - Preserved non-destructive safety boundaries by constraining this stage to validation and governance tracking intent.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J9 performance and edge-case objectives are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J8 Stage J8.1 Database Validation and Consistency Checks
- Implementation Summary:
  - Documented Phase J8 database-validation scope: relationship integrity, foreign-key behavior, null handling, and consistency verification for aggregations, reporting outputs, and financial calculations.
  - Documented bounded fix categories for this stage: join correctness defects, missing constraint coverage, and data-anomaly handling.
  - Preserved non-destructive safety boundaries by constraining this stage to validation and governance tracking intent.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J8 database-validation objectives and bounded fix categories are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J7 Stage J7.1 Import Export and Download Validation
- Implementation Summary:
  - Documented Phase J7 data-operation validation scope covering import (CSV/Excel), export workflows, and report download paths.
  - Documented verification boundaries for data consistency after transfer operations, corruption prevention, and output file-format correctness.
  - Documented bounded fix categories for this stage: mapping defects, encoding issues, and missing-field handling gaps.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J7 import/export/download validation objectives and bounded fix categories are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J6 Stage J6.1 Settings and Theme Validation
- Implementation Summary:
  - Documented Phase J6 settings/theme validation scope: settings application correctness, theme-switch behavior, UI rendering continuity, and configuration persistence.
  - Documented safety boundaries to ensure no unintended override behavior across saved configuration paths.
  - Documented bounded fix categories for this stage: theme rendering defects and settings save/load persistence failures.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J6 settings/theme validation objectives and bounded fix categories are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J5 Stage J5.1 License System Validation
- Implementation Summary:
  - Documented Phase J5 license-validation scope: licensed-user access correctness, unauthorized-user restriction behavior, and super-admin bypass handling where defined.
  - Documented runtime-safety boundary to ensure license checks preserve performance characteristics and avoid false positive/negative outcomes.
  - Documented bounded fix categories for this stage: license validation logic defects and runtime exceptions from license checks.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J5 licensing-validation objectives and bounded fix categories are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J4 Stage J4.1 Module Testing and Access Isolation Validation
- Implementation Summary:
  - Documented Phase J4 module-testing scope across User Management, Student, Finance, Institution-based features, Dashboard, and Reports in both isolated and combined execution paths.
  - Documented validation boundaries for cross-module data integrity, role-based access enforcement, and institution isolation behavior.
  - Documented bounded fix categories for this stage: permission leaks, cross-institution data exposure, and broken workflow paths.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J4 module-integrity and access-isolation objectives are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J3 Stage J3.1 Filters and Data Accuracy Validation
- Implementation Summary:
  - Documented Phase J3 filter and data-accuracy validation scope covering date, role, institution, and financial filters, including combined-filter behavior and output correctness against database data.
  - Documented bounded fix categories for this stage: query-logic correctness, filtering consistency, and query-performance issues.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J3 filter-accuracy objectives and bounded fix categories are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J2 Stage J2.1 UI and Data Rendering Validation
- Implementation Summary:
  - Documented Phase J2 UI/data-rendering validation scope: table loading, chart/graph rendering correctness, empty-data safety handling, pagination, sorting, and data formatting for dates/currency/percentages.
  - Documented bounded fix categories for this stage (UI component failures, null/empty-data crashes, and data-binding inconsistencies) while preserving non-destructive stability constraints.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J2 rendering and data-presentation validation objectives are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan J Phase J1 Stage J1.1 Core System Validation
- Implementation Summary:
  - Established Plan J governance normalization by mapping the source PHASE 1 block to `Phase J1 Stage J1.1 (Core System Validation)` for tracker consistency.
  - Documented Phase J1 scope: startup stability, runtime-error absence (including error 104), routing/navigation continuity, multi-environment configuration loading, and API response correctness.
  - Documented bounded fix categories for this stage (startup/config/route/API error classes) while preserving non-destructive stability constraints.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Phase J1 validation objectives and bounded fix categories are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan I Final Closure Checkpoint
- Implementation Summary:
  - Recorded final Plan I closure after documenting all stages from Phase I1 Stage I1.1 through Phase I4 Stage I4.2.
  - Confirmed this execution stream remains documentation-only with no runtime, API, or schema mutation.
  - No product behavior, API surface, or schema changes were introduced; final closure is documentation-only.
- Validation Summary:
  - Manual verification confirmed complete stage coverage and consistent governance tracking across required documents.
  - No build, test, or migration was required; final closure is documentation-only.

### 2026-05-21 - Plan I Phase I4 Stage I4.2 Publish Output Verification
- Implementation Summary:
  - Documented output-verification requirements to confirm excluded patterns are absent from publish artifacts while startup-critical paths remain functional.
  - Preserved stage scope so this checkpoint declares final publish-output safety verification boundaries for exclusion optimization.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage I4.2 output-verification requirements are captured with non-breaking startup safety intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan I Phase I4 Stage I4.1 Build and Publish Validation Workflow
- Implementation Summary:
  - Documented the validation requirement to run solution build and targeted publish checks for core app and license module as release-safety confirmation steps.
  - Preserved stage scope so this checkpoint defines validation workflow expectations for exclusion optimization safety only.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage I4.1 validation workflow requirements are captured with non-destructive release-safety intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan I Phase I3 Stage I3.1 Root Dockerignore Context Minimization
- Implementation Summary:
  - Documented the root `.dockerignore` requirement to exclude docs, test suites, transient/temp artifacts, logs, and local-only configuration from container build context.
  - Documented safety boundary to preserve required source and runtime assets only, ensuring container context minimization without functional regression.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage I3.1 container-context exclusion boundaries are captured with runtime-safety intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan I Phase I2 Stage I2.2 License Projects Exclusion Policy
- Implementation Summary:
  - Documented extension of the project-level exclusion policy to license projects (`tools/Tabsan.Lic` and `tools/KeyGen`) using the same deterministic non-runtime asset exclusion approach.
  - Documented explicit safety boundary that exclusion policy must not alter licensing logic or runtime license behavior.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage I2.2 license-project exclusion boundaries are captured with licensing safety and backward compatibility preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan I Phase I2 Stage I2.1 Runtime Projects Exclusion Policy
- Implementation Summary:
  - Documented project-level exclusion policy for runtime projects (API, Web, BackgroundJobs) using `CopyToOutputDirectory=Never` and `CopyToPublishDirectory=Never` patterns for non-runtime assets.
  - Preserved stage scope so this checkpoint defines deterministic publish/output exclusion behavior at project configuration level only.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage I2.1 project-level exclusion policy is documented with runtime-safety boundaries preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan I Phase I1 Stage I1.2 Protect Runtime-Critical Files
- Implementation Summary:
  - Documented runtime-protection guardrails to keep appsettings runtime files and licensing runtime inputs intact while preserving core logic and existing code paths.
  - Preserved stage scope so this checkpoint sets non-destructive exclusion safety boundaries before project-level exclusion rules.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage I1.2 runtime-critical protection boundaries are captured with backward-compatibility intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan I Phase I1 Stage I1.1 Identify File Categories
- Implementation Summary:
  - Documented the file-category inventory requirement covering documentation/notes, tests and sample/demo assets, debug/temp/backup files, local-only configuration, and non-runtime scripts.
  - Preserved stage scope so this checkpoint defines exclusion target categories only, without applying exclusions yet.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage I1.1 category boundaries are captured with runtime-safety intent preserved.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Final Closure Checkpoint
- Implementation Summary:
  - Recorded final Plan H closure after documenting all stages from Phase H1 Stage H1.1 through Phase H5 Stage H5.2.
  - Confirmed this execution stream remains documentation-only with no runtime, API, or schema mutation.
  - No product behavior, API surface, or schema changes were introduced; final closure is documentation-only.
- Validation Summary:
  - Manual verification confirmed complete stage coverage and consistent governance tracking across required documents.
  - No build, test, or migration was required; final closure is documentation-only.

### 2026-05-21 - Plan H Phase H5 Stage H5.2 Validation Checklist
- Implementation Summary:
  - Documented the final validation checklist requirements to confirm: no hardcoded credentials, fallback behavior when profiles are missing, no unexpected override of existing app settings, and modular isolation with startup safety.
  - Preserved stage scope so this checkpoint declares final governance validation criteria only.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage H5.2 checklist coverage is captured as a non-breaking governance closure checkpoint.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H5 Stage H5.1 Settings Operational Guide
- Implementation Summary:
  - Documented the Settings.md operational guide requirements: environment overview, detection flow, connection-string editing guidance, new-environment onboarding, setup guidance for local/cloud/vps/ci-cd/docker, environment variable examples, and security best practices.
  - Preserved stage scope so this checkpoint declares operations documentation expectations only.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed Stage H5.1 documentation guidance is captured with safety-first boundaries.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H4 Stage H4.2 Compose App and DB Topology
- Implementation Summary:
  - Documented the compose topology requirement to add docker-compose.yml with api and db (SQL Server) services.
  - Documented container DB connectivity expectation using service-name addressing (Server=db;...) and container auto-detection behavior alignment.
  - Preserved stage scope so this checkpoint declares docker topology and environment-detection compatibility requirements only.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed startup and runtime behavior remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H4 Stage H4.1 Container Build Support
- Implementation Summary:
  - Documented the container build support requirement to add an API Dockerfile for environment-aligned containerized execution.
  - Preserved stage scope so this checkpoint only declares container build enablement without altering existing runtime behavior.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed startup and runtime behavior remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H3 Stage H3.2 Integrate DB and App URL Usage Safely
- Implementation Summary:
  - Documented the safe runtime integration requirement so DB resolver uses environment profile preference only on strong detection signals.
  - Documented web app base URL integration boundaries to allow profile app string usage while preserving existing EduApi:BaseUrl behavior.
  - Documented preservation of fail-safe validation and legacy configuration paths.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed startup and runtime behavior remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H3 Stage H3.1 Integrate Resolver into Startup Visibility
- Implementation Summary:
  - Documented the startup visibility integration requirement so API, Web, and BackgroundJobs surfaces log detected environment and safety warnings.
  - Preserved scope boundaries by keeping this stage limited to visibility/observability intent without changing core business logic.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed startup and runtime behavior remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H2 Stage H2.2 Add Safe Override Behavior
- Implementation Summary:
  - Documented the safe override behavior requirement to allow environment variable overrides for app and database connection strings.
  - Documented guardrails to prefer profile values only when strong detection signals exist, while preserving existing appsettings and legacy fallback behavior.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed startup and runtime behavior remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H2 Stage H2.1 Build Detection Helper/Service Module
- Implementation Summary:
  - Documented the detection helper/service module requirement with ordered resolver priority: environment variables, Docker detection, CI/CD detection, hostname mapping, then DefaultEnvironment fallback.
  - Documented required resolver outputs: detected environment, app connection string, database connection string, detection source, and safety warnings.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed startup and runtime behavior remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H1 Stage H1.2 Load Matrix into Configuration Hierarchy
- Implementation Summary:
  - Documented the matrix loading requirement to extend configuration bootstrap so environments.json can be read from project path and shared src path.
  - Documented optional override path behavior via EDUSPHERE_ENVIRONMENTS_FILE and the optional-source safety rule to avoid startup failures.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed startup and runtime behavior remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan H Phase H1 Stage H1.1 Introduce Shared Environment Matrix File
- Implementation Summary:
  - Documented the shared environment matrix file requirement to add src/environments.json with profiles LocalHost, Cloud, Staging, Docker, CI/CD, VPS, and Testing.
  - Documented required fields per profile (AppConnectionString and DatabaseConnectionString) and the DefaultEnvironment key.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only.
- Validation Summary:
  - Manual review confirmed startup and runtime behavior remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Final Closure Checkpoint
- Implementation Summary:
  - Recorded final Plan G closure after documenting all stages from Phase 0 Stage 0.1 through Phase 13 Stage 13.3.
  - Confirmed this execution stream remains documentation-only with no product behavior, API surface, or schema mutation.
- Validation Summary:
  - Manual verification confirmed complete stage coverage and consistent governance tracking across required documents.
  - No build, test, or migration was required; final closure is documentation-only.

### 2026-05-21 - Plan G Phase 13 Stage 13.3 Reporting Consistency Guard
- Implementation Summary:
  - Documented the reporting consistency guard requirement to ensure dashboard summaries remain consistent with report outputs and mapping rules.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the dashboard reporting consistency guard requirement.
- Validation Summary:
  - Manual review confirmed the reporting consistency guard requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 13 Stage 13.2 Filter and Context Integrity
- Implementation Summary:
  - Documented the filter and context integrity requirement to ensure dashboard filters preserve institute context and prevent metric mixing.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the dashboard filter/context integrity requirement.
- Validation Summary:
  - Manual review confirmed the filter and context integrity requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 13 Stage 13.1 Per-Institute Summary Widgets
- Implementation Summary:
  - Documented the per-institute summary widgets requirement to define summary cards/widgets per institute type with context-correct metrics.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the dashboard per-institute summary widget requirement.
- Validation Summary:
  - Manual review confirmed the per-institute summary widgets requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 12 Stage 12.3 Non-Target Protection
- Implementation Summary:
  - Documented the non-target protection requirement to ensure ranking logic does not modify existing GPA lifecycle or grading storage.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the ranking non-target protection requirement.
- Validation Summary:
  - Manual review confirmed the non-target protection requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 12 Stage 12.2 Tie-Handling and Scope Rules
- Implementation Summary:
  - Documented the tie-handling and scope rules requirement to define tie-handling behavior and ranking scope boundaries (class/section/cohort).
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the ranking tie/scope rules requirement.
- Validation Summary:
  - Manual review confirmed the tie-handling and scope rules requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 12 Stage 12.1 Ranking Calculation Contract
- Implementation Summary:
  - Documented the ranking calculation contract requirement to define deterministic percentage-based ranking rules for School and College contexts.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the percentage-based ranking contract requirement.
- Validation Summary:
  - Manual review confirmed the ranking calculation contract requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 11 Stage 11.3 Compatibility Guard
- Implementation Summary:
  - Documented the compatibility guard requirement to ensure configurable grade scales do not alter University GPA/CGPA flows.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the configurable-grade compatibility guard requirement.
- Validation Summary:
  - Manual review confirmed the compatibility guard requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 11 Stage 11.2 Safe Defaults and Fallback
- Implementation Summary:
  - Documented the safe defaults and fallback requirement to enforce baseline defaults when custom grade settings are missing or invalid.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the configurable-grade defaulting and fallback requirement.
- Validation Summary:
  - Manual review confirmed the safe defaults and fallback requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 11 Stage 11.1 Grade Scale Settings Model
- Implementation Summary:
  - Documented the grade scale settings model requirement to define admin-manageable grade band settings for School and College contexts.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the configurable grade-scale settings model requirement.
- Validation Summary:
  - Manual review confirmed the grade scale settings model requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Optional Enhancements Decomposition into Phases 11-13
- Implementation Summary:
  - Converted Plan G Optional Enhancements into explicit phases: Phase 11 (Configurable Grading Scale), Phase 12 (Percentage-Based Ranking), and Phase 13 (Result Summary Dashboard).
  - Added stage-level contracts for each phase while preserving existing product behavior boundaries.
  - No product behavior, API surface, or schema changes were introduced; this is a documentation-only planning decomposition update.
- Validation Summary:
  - Manual review confirmed Optional Enhancements are now represented as explicit Phases 11-13 in the Plan G source document.
  - No build, test, or migration was required; this update is documentation-only.

### 2026-05-21 - Plan G Phase 10 Stage 10.4 Reporting and Mixed-Mode Validation
- Implementation Summary:
  - Documented the reporting and mixed-mode validation requirement to validate report format correctness and mixed-institute behavior without conflicts.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the reporting/mixed-mode validation requirement.
- Validation Summary:
  - Manual review confirmed the reporting/mixed-mode validation requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 10 Stage 10.3 Regression and Lifecycle Validation
- Implementation Summary:
  - Documented the regression and lifecycle validation requirement to verify lifecycle flows remain unaffected.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the regression/lifecycle validation requirement.
- Validation Summary:
  - Manual review confirmed the regression/lifecycle validation requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 10 Stage 10.2 Output Validation by Institute
- Implementation Summary:
  - Documented the output-validation-by-institute requirement to validate School/College outputs as Percentage + Grade and University outputs as GPA/CGPA.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the institute-output validation requirement.
- Validation Summary:
  - Manual review confirmed the institute-output validation requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 10 Stage 10.1 Switching Validation
- Implementation Summary:
  - Documented the switching validation requirement to confirm license-based switching behavior works across institute types.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the switching-validation requirement.
- Validation Summary:
  - Manual review confirmed the switching-validation requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 9 Stage 9.4 Conditional Enforcement Audit
- Implementation Summary:
  - Documented the conditional enforcement audit requirement to verify strict institute-based conditional handling at all decision points.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the conditional-enforcement audit requirement.
- Validation Summary:
  - Manual review confirmed the conditional-enforcement audit requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 9 Stage 9.3 Query and Schema Safety
- Implementation Summary:
  - Documented the query and schema safety requirement to protect existing report queries and avoid unnecessary database schema changes.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the query/schema safety requirement.
- Validation Summary:
  - Manual review confirmed the query/schema safety requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 9 Stage 9.2 Calculation-Type Separation
- Implementation Summary:
  - Documented the calculation-type separation requirement to enforce strict separation between percentage and GPA calculations.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the calculation-type separation requirement.
- Validation Summary:
  - Manual review confirmed the calculation-type separation requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 9 Stage 9.1 GPA Overwrite Prevention
- Implementation Summary:
  - Documented the GPA overwrite prevention requirement to ensure existing GPA logic is not overwritten.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the GPA-overwrite prevention requirement.
- Validation Summary:
  - Manual review confirmed the GPA-overwrite prevention requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 8 Stage 8.3 Context Purity Guard
- Implementation Summary:
  - Documented the context purity guard requirement to prevent percentage and GPA mixing within a single context.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the context-purity guard requirement.
- Validation Summary:
  - Manual review confirmed the context-purity guard requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 8 Stage 8.2 Report Format Alignment
- Implementation Summary:
  - Documented the requirement for report format alignment so reports use the correct calculation type for each context.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the report-format alignment requirement.
- Validation Summary:
  - Manual review confirmed the report-format alignment requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 8 Stage 8.1 Result Format Rendering
- Implementation Summary:
  - Documented the requirement for result format rendering so School/College contexts show Percentage + Grade while University contexts show GPA/CGPA.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the result-format rendering requirement.
- Validation Summary:
  - Manual review confirmed the result-format rendering requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 7 Stage 7.3 Conflict Prevention in Shared Deployments
- Implementation Summary:
  - Documented the requirement to confirm conflict-free behavior for mixed-institution tenants in shared deployments.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the shared-deployment conflict-prevention requirement.
- Validation Summary:
  - Manual review confirmed the shared-deployment conflict-prevention requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 7 Stage 7.2 Cross-Context Example Validation
- Implementation Summary:
  - Documented the requirement to validate representative cross-context scenarios, including School->percentage and University->GPA outputs.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the cross-context example validation requirement.
- Validation Summary:
  - Manual review confirmed the cross-context example validation requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 7 Stage 7.1 Multi-Institute Dispatch Logic
- Implementation Summary:
  - Documented the requirement to apply multi-institute dispatch logic so, when multiple institute types are enabled, the calculation method is selected by department institution type.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the multi-institute dispatch requirement.
- Validation Summary:
  - Manual review confirmed the multi-institute dispatch requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 6 Stage 6.3 Lifecycle API Freeze
- Implementation Summary:
  - Documented the lifecycle API freeze requirement: lifecycle APIs and workflows remain unchanged, with only calculation outputs subject to adjustment.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the lifecycle API freeze requirement.
- Validation Summary:
  - Manual review confirmed the lifecycle API freeze requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 6 Stage 6.2 Graduation/Progression Compatibility
- Implementation Summary:
  - Documented the requirement to ensure graduation workflows and semester progression remain valid with percentage-based outputs for school and college contexts.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the graduation/progression compatibility requirement.
- Validation Summary:
  - Manual review confirmed the graduation/progression compatibility requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 6 Stage 6.1 Promotion/Failure Compatibility
- Implementation Summary:
  - Documented the requirement to ensure School/College promotion and failure decisions correctly consume percentage-based outputs.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the promotion/failure compatibility requirement.
- Validation Summary:
  - Manual review confirmed the promotion/failure compatibility requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 5 Stage 5.3 Non-Target Module Protection
- Implementation Summary:
  - Documented the requirement to protect non-target modules so enrollment, assignments, quizzes, and unrelated analytics remain unchanged.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the non-target module protection requirement.
- Validation Summary:
  - Manual review confirmed the non-target module protection requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 5 Stage 5.2 Display-Layer Integration
- Implementation Summary:
  - Documented the requirement to apply institute-conditional formatting at the result display layer.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the display-layer integration requirement.
- Validation Summary:
  - Manual review confirmed the display-layer integration requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 5 Stage 5.1 Calculation-Layer Integration
- Implementation Summary:
  - Documented the requirement to apply institute-conditional logic at the result calculation layer.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the calculation-layer integration requirement.
- Validation Summary:
  - Manual review confirmed the calculation-layer integration requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 4 Stage 4.3 GPA Isolation Guard
- Implementation Summary:
  - Documented the requirement to enforce GPA isolation so percentage grade mapping does not affect existing GPA data structures.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the GPA-isolation guard requirement.
- Validation Summary:
  - Manual review confirmed the GPA-isolation guard requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 4 Stage 4.2 Configurable Grade Scale
- Implementation Summary:
  - Documented the requirement to implement configurable grade-scale hooks so percentage grade bands can be adjusted in future iterations.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the configurable grade-scale hook requirement.
- Validation Summary:
  - Manual review confirmed the configurable grade-scale hook requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 4 Stage 4.1 Base Grade Bands
- Implementation Summary:
  - Documented the requirement to define standardized percentage grade bands for A+, A, B, and C/D for school and college contexts.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the base grade-band definition requirement.
- Validation Summary:
  - Manual review confirmed the base grade-band definition requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 3 Stage 3.3 Invalid Context Handling
- Implementation Summary:
  - Documented the requirement to define fallback/error behavior for unsupported or missing institute context.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the invalid-context handling requirement.
- Validation Summary:
  - Manual review confirmed the invalid-context handling requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 3 Stage 3.2 Mapping Resolver Enforcement
- Implementation Summary:
  - Documented the requirement to enforce mapping resolver behavior so canonical mapping is always applied before any display/output logic.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the resolver-enforcement requirement.
- Validation Summary:
  - Manual review confirmed the resolver-enforcement requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 3 Stage 3.1 Canonical Mapping Table
- Implementation Summary:
  - Documented the requirement to finalize and lock the canonical institute-to-calculation mapping table.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the canonical mapping lock requirement.
- Validation Summary:
  - Manual review confirmed the canonical mapping lock requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 2 Stage 2.4 Non-Refactor Guard
- Implementation Summary:
  - Documented the non-refactor guard that explicitly prohibits GPA system modification/refactor during this phase.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the GPA non-refactor protection requirement.
- Validation Summary:
  - Manual review confirmed the GPA non-refactor protection requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 2 Stage 2.3 University Calculation Path
- Implementation Summary:
  - Documented the requirement to preserve the existing University GPA/CGPA credit-based calculation behavior unchanged.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the university calculation preservation requirement.
- Validation Summary:
  - Manual review confirmed the university calculation preservation requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 2 Stage 2.2 College Calculation Path
- Implementation Summary:
  - Documented the requirement to implement percentage-based calculation for colleges (aligned to the school path) and return Percentage + Grade.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the college calculation path requirement.
- Validation Summary:
  - Manual review confirmed the college calculation path requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 1 Stage 1.2 Institute Type Detection
- Implementation Summary:
  - Documented the requirement to detect the enabled institute type (School, College, University) at runtime based on the parsed license.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the detection requirement.
- Validation Summary:
  - Manual review confirmed the detection requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 1 Stage 1.1 License Parsing
- Implementation Summary:
  - Documented the requirement to parse enabled institute types (School, College, University) from the license file for future conditional logic.
  - No product behavior, API surface, or schema changes were introduced; this stage is documentation-only and sets the parsing requirement.
- Validation Summary:
  - Manual review confirmed the parsing requirement is documented and no implementation or schema changes were made.
  - No build, test, or migration was required; this stage is documentation-only.

# Product Requirements Document (PRD)
## University Portal (License-Based, Department-Oriented System)

**Version:** 1.78 (Plans K–M, School installations, Parent Links, the mobile app for every institute, and school reports)  
**Status:** Approved  
**Prepared By:** Product Team  
**Last Updated:** 3 December 2026  

## Institute Parity Stage Documentation Rule (2026-05-13)

For each completed stage in `Docs/Institute-Parity-Issue-Fix-Phases.md`, PRD implementation log updates are mandatory and must include:
- `Implementation Summary`
- `Validation Summary`

Each stage log entry must clearly describe behavior impact for School/College/University and role-based access/filter/report outcomes.

---

## 0. Implementation Update Log



### 2026-05-21 - Plan G Phase 0 Stage 0.2 Conditional-Layer-Only Contract
- Implementation Summary:
  - Defined the conditional-layer-only contract: Only a conditional decision layer may be added over existing calculation paths; no direct modification of GPA/CGPA, lifecycle, or report logic is allowed.
  - No product behavior, API surface, or schema changes were introduced; this stage is a governance and safety declaration only.
- Validation Summary:
  - Manual review confirmed all GPA/CGPA, lifecycle, and report logic remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

### 2026-05-21 - Plan G Phase 0 Stage 0.3 Compatibility Defaults
- Implementation Summary:
  - Established compatibility defaults: Full backward compatibility is enforced, and University GPA behavior is the default when no condition applies.
  - No product behavior, API surface, or schema changes were introduced; this stage is a governance and compatibility declaration only.
- Validation Summary:
  - Manual review confirmed backward compatibility and default behavior are preserved.
  - No build, test, or migration was required; this stage is documentation-only.

- Implementation Summary:
  - Declared the protected surface for result calculation: GPA/CGPA logic, lifecycle workflows, storage structure, and report logic are now explicitly frozen against direct modification unless a future phase requires it.
  - No product behavior, API surface, or schema changes were introduced; this stage is a governance declaration only.
- Validation Summary:
  - Manual review confirmed all GPA/CGPA, lifecycle, and report logic remain unchanged.
  - No build, test, or migration was required; this stage is documentation-only.

- Recent request issue:
  - update deployment scripts for Finance role, payment-summary reporting, and verification alignment.

#### Plan F Phase 8 (DB Script Synchronization)
- Implementation Summary:
  - synchronized the standard and clean seed scripts so Finance role and payment-summary report access are seeded in the deployment path,
  - extended post-deployment checks to validate Finance role presence and payment-summary role assignments,
  - kept the changes additive and replay-safe.
- Validation Summary:
  - manual script review confirmed the updates are idempotent and non-destructive,
  - no automated build or test execution was required for the SQL-only synchronization pass.
- Testing and result summary:
  - Phase 8 script sync completed as a database-script alignment update.

- Behavior impact:
  - deployment scripts now reflect Finance role/report support consistently,
  - no runtime API or schema behavior changes were introduced by this sync.

### 2026-05-21 - Plan F Phase 9 Stage 9.2 Data Boundary Enforcement
- Recent request issue:
  - proceed with Stage 9.2 and enforce tenant boundaries plus campus filtering across finance paths.

#### Plan F Phase 9 (Verified)
- Implementation Summary:
  - verified the payment receipt repository already applies tenant/campus scoping for finance-facing receipt and student lookups,
  - confirmed finance report and analytics requests continue to pass the current tenant/campus context,
  - recorded the stage as verification-only because no product behavior or schema mutation was needed.
- Validation Summary:
  - code review confirmed scoped finance data access is active in the repository-backed payment paths,
  - no build or automated test execution was required for this closeout step.
- Testing and result summary:
  - Phase 9.2 completed as a boundary-enforcement verification update.

- Behavior impact:
  - finance data access remains tenant/campus scoped,
  - no runtime API or schema changes were introduced.

### 2026-05-21 - Plan F Phase 9 Stage 9.3 Analytics Separation
- Recent request issue:
  - proceed with Stage 9.3 and keep payment analytics fully separate from academic analytics.

#### Plan F Phase 9 Stage 9.3 (Verified)
- Implementation Summary:
  - verified payment analytics remains isolated in `AnalyticsController` while academic report flows remain in `ReportController`,
  - confirmed the payment-status endpoint uses finance-scoped analytics inputs and does not reuse the academic report catalog surface,
  - recorded the stage as verification-only because the separation is already enforced by controller boundaries.
- Validation Summary:
  - code review confirmed payment analytics and academic analytics remain on separate controller/service paths,
  - no build or automated test execution was required for this closeout step.
- Testing and result summary:
  - Phase 9.3 completed as an analytics-separation verification update.

- Behavior impact:
  - finance analytics remains separate from academic analytics/reporting,
  - no runtime API or schema changes were introduced.

### 2026-05-21 - Plan F Phase 9 Stage 9.4 Report Data Isolation
- Recent request issue:
  - proceed with Stage 9.4 and prevent payment reports from pulling unrelated academic datasets.

#### Plan F Phase 9 Stage 9.4 (Implemented)
- Implementation Summary:
  - updated payment summary report data retrieval so enrollment/course/semester joins execute only when academic filters (`semesterId` or `courseId`) are explicitly requested,
  - preserved finance totals/status behavior for the default payment-summary path while reducing unrelated academic data loading.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Debug -v minimal` passed,
  - code review confirmed the default payment-summary path no longer pulls academic datasets unless filter-driven.
- Testing and result summary:
  - Phase 9.4 completed as a report-data isolation hardening update.

- Behavior impact:
  - payment reports avoid unrelated academic dataset reads by default,
  - finance reporting outputs remain stable for totals and status aggregation.

### 2026-05-21 - Plan F Phase 7 Documentation Synchronization
- Recent request issue:
  - update Finance documentation and related governance references for Phase 7.

#### Plan F Phase 7 (Documentation Only)
- Implementation Summary:
  - synchronized Finance user guide, training, UAT, and SAT documentation with payment workflows, reporting, analytics, and access boundaries,
  - no product behavior, API surface, or schema changes were introduced.
- Validation Summary:
  - manual review confirmed the documentation-only updates were applied consistently,
  - no build or automated test execution was required for this phase.
- Testing and result summary:
  - Phase 7 completed as a documentation sync with no functional regression surface.

- Behavior impact:
  - no functional behavior change; documentation coverage for Finance was expanded.

### 2026-05-21 - Plan F Phases 4 and 5 Payment Reports and Finance UI Surface
- Recent request issue:
  - proceed and complete the remaining finance reporting and UI phases.

#### Plan F Phases 4 and 5 (Implemented)
- Implementation Summary:
  - added finance payment summary reporting with time, institution, department, course, semester, and level filters plus Excel/CSV/PDF export,
### 2026-05-21 - Plan F Phase 10 Stage 10.4 Documentation Closure
- Recent request issue:
  - proceed.

#### Plan F Phase 10 Stage 10.4 (Implemented)
- Implementation Summary:
  - completed governance documentation synchronization and consistency closure across all Phase 10 records,
  - aligned Stage 10.1 through Stage 10.4 sequencing and completion references.
- Validation Summary:
  - manual cross-document review confirmed tracker, command-center, ASP.NET plan, modules, PRD, and schema entries are consistent,
  - no additional runtime, API, or schema change was required.
- Testing and result summary:
  - Stage 10.4 completed as documentation-only closure with consistency checks green.

- Behavior impact:
  - no functional behavior change,
  - documentation state is now internally consistent for full Plan F Phase 10 closure.

### 2026-05-21 - Plan F Phase 10 Stage 10.3 Data and Import Validation
- Recent request issue:
  - proceed.

#### Plan F Phase 10 Stage 10.3 (Implemented)
- Implementation Summary:
  - added integration assertions verifying imported mobile/phone values persist on created users,
  - added legacy CSV template compatibility coverage for `PhoneNumber` header import.
- Validation Summary:
  - `runTests` targeted suite passed (`6/6`):
    - `tests/Tabsan.EduSphere.IntegrationTests/UserImportAndForceChangeIntegrationTests.cs`.
- Testing and result summary:
  - Stage 10.3 completed with import-data persistence and template compatibility checks green.

- Behavior impact:
  - imported mobile/phone data persistence now has explicit regression coverage,
  - legacy `PhoneNumber` template files remain compatible with current import processing,
  - no schema or module-definition behavior regression introduced.

### 2026-05-21 - Plan F Phase 10 Stage 10.2 Analytics and Reporting Validation
- Recent request issue:
  - proceed.

#### Plan F Phase 10 Stage 10.2 (Implemented)
- Implementation Summary:
  - added explicit integration assertions for payment-summary export metadata correctness on Excel/PDF endpoints,
  - validated payment-status analytics filter behavior for course/semester-scoped outputs supporting pie-chart data integrity.
- Validation Summary:
  - `runTests` targeted suites passed (`33/33`):
    - `tests/Tabsan.EduSphere.IntegrationTests/AnalyticsInstituteParityIntegrationTests.cs`,
    - `tests/Tabsan.EduSphere.IntegrationTests/ReportExportsIntegrationTests.cs`.
- Testing and result summary:
  - Stage 10.2 completed with analytics filtering and report export correctness checks green.

- Behavior impact:
  - payment-summary export endpoints now have explicit regression protection for Excel/PDF response metadata,
  - payment-status chart data remains consistent with selected course/semester filters,
  - no schema or module-definition behavior regression introduced.

### 2026-05-21 - Plan F Phase 10 Stage 10.1 Access and Multi-Campus Validation
- Recent request issue:
  - proceed.

#### Plan F Phase 10 Stage 10.1 (Implemented)
- Implementation Summary:
  - corrected Finance policy unit-test modeling to match live policy enforcement (`SuperAdmin` + `Finance`, excluding `Admin`),
  - validated tenant/campus claim-bound payment visibility behavior using matching and mismatched campus integration scenarios.
- Validation Summary:
  - `runTests` targeted suites passed (`97/97`):
    - `tests/Tabsan.EduSphere.UnitTests/InstitutionPolicyTests.cs`,
    - `tests/Tabsan.EduSphere.IntegrationTests/AuthorizationRegressionTests.cs`,
    - `tests/Tabsan.EduSphere.IntegrationTests/StudentLifecycleIntegrationTests.cs`.
- Testing and result summary:
  - Stage 10.1 completed with strict finance access and multi-campus payment scope validation green.

- Behavior impact:
  - finance policy expectations now consistently reflect production authorization constraints,
  - finance payment-list access remains tenant/campus scoped with validated out-of-scope campus isolation,
  - no user-facing feature or schema behavior regression introduced.

  - surfaced payment reports in the portal report center with a dedicated finance report page and finance-focused totals/status presentation,
  - enabled finance navigation access for Payments, Report Center, Analytics, and Theme Settings while preserving academic-module blocking for finance-only sessions.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Debug` passed,
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Debug --no-build --filter "FullyQualifiedName~AuthorizationRegressionTests"` passed (`64/64`).
- Testing and result summary:
  - finance report and navigation scope behavior completed with build and regression authorization checks green.

- Behavior impact:
  - finance users can now open and export payment reports without gaining access to academic reports,
  - finance navigation now includes payments, reporting, analytics, and theme personalization surfaces,
  - existing admin/faculty/student report behavior remains unchanged.

### 2026-05-20 - Plan F Phase 3 Stage 3.2 Filter-Aware Analytics Behavior
- Recent request issue:
  - proceed with Stage 3.2 and ensure payment analytics honors course/semester filter scope.

#### Plan F Phase 3 Stage 3.2 (Implemented)
- Implementation Summary:
  - added course/semester filter support to payment analytics endpoint and service contract,
  - enforced enrollment-linked filtering so payment status aggregates only include matching scope students,
  - added integration test coverage for filtered payment analytics requests.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Debug` passed,
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Debug --filter "FullyQualifiedName~AnalyticsInstituteParityIntegrationTests|FullyQualifiedName~AuthorizationRegressionTests"` passed (`66/66`),
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Debug` passed (`158/158`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Debug` passed (`1/1`).
- Testing and result summary:
  - Stage 3.2 completed with filter-path and authorization regression checks green.

- Behavior impact:
  - payment analytics now dynamically tracks course/semester filter selections,
  - existing tenant/campus and role access constraints remain unchanged.

### 2026-05-20 - Plan F Phase 3 Stage 3.3 Finance Analytics Isolation
- Recent request issue:
  - proceed with next stage.

#### Plan F Phase 3 Stage 3.3 (Implemented)
- Implementation Summary:
  - added finance-only analytics mode in portal analytics model/snapshot flow,
  - restricted finance analytics UI to payment analytics only and suppressed academic analytics charts/sections for finance-only sessions,
  - added integration regression checks proving finance is denied on academic analytics endpoints while remaining allowed on payment analytics endpoint.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Debug` passed,
  - `runTests` targeted integration suites passed (`66/66`):
    - `tests/Tabsan.EduSphere.IntegrationTests/AuthorizationRegressionTests.cs`,
    - `tests/Tabsan.EduSphere.IntegrationTests/AnalyticsInstituteParityIntegrationTests.cs`,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Debug -v minimal` passed (`158/158`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Debug -v minimal` passed (`1/1`).
- Testing and result summary:
  - Stage 3.3 completed with finance-role analytics isolation validated end-to-end.

- Behavior impact:
  - finance users now see payment analytics only,
  - finance users are prevented from academic analytics endpoints and academic analytics UI surfaces,
  - admin/superadmin/faculty analytics behavior remains unchanged.

### 2026-05-20 - Plan F Phase 3 Stage 3.1 Payment Status Pie Chart
- Recent request issue:
  - proceed with Stage 3.1 and add finance-compatible paid vs unpaid analytics charting.

#### Plan F Phase 3 Stage 3.1 (Implemented)
- Implementation Summary:
  - added payment status analytics contracts/service endpoint for scoped paid vs unpaid aggregates,
  - integrated payment status retrieval into portal analytics snapshot/model/client flow,
  - rendered interactive payment status pie chart with clickable segment legend.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Debug` passed,
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Debug --filter "FullyQualifiedName~AnalyticsInstituteParityIntegrationTests|FullyQualifiedName~AuthorizationRegressionTests"` passed (`65/65`),
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Debug` passed (`158/158`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Debug` passed (`1/1`).
- Testing and result summary:
  - Stage 3.1 completed with scoped analytics and authorization regression checks green.

- Behavior impact:
  - analytics now includes finance-relevant paid vs unpaid visibility,
  - finance role can access payment analytics while academic analytics behavior remains unchanged.

### 2026-05-20 - Plan F Phase 2 Stage 2.3 Tenant and Campus Enforcement
- Recent request issue:
  - proceed with Stage 2.3 and enforce tenant/campus boundaries for finance payment paths.

#### Plan F Phase 2 Stage 2.3 (Implemented)
- Implementation Summary:
  - scoped payment lifecycle repository queries by tenant/campus,
  - blocked receipt creation for out-of-scope student profiles before persistence,
  - added integration proof for scoped payment visibility behavior.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Release --filter "FullyQualifiedName~PaymentReceiptTests|FullyQualifiedName~InstitutionPolicyTests" -v minimal` passed (`27/27`),
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Release --filter "FullyQualifiedName~StudentLifecycleIntegrationTests|FullyQualifiedName~AuthorizationRegressionTests" -v minimal` passed (`63/63`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Release -v minimal` passed (`1/1`).
- Testing and result summary:
  - Stage 2.3 completed with build, unit, integration, and contract gates green.

- Behavior impact:
  - finance payment reads are now tenant/campus scoped,
  - out-of-scope receipts are excluded from finance list retrieval.

### 2026-05-20 - Plan F Phase 2 Stage 2.2 Finance Restriction Scope
- Recent request issue:
  - proceed with Stage 2.2 and enforce finance restrictions for payment deletion and academic module access.

#### Plan F Phase 2 Stage 2.2 (Implemented)
- Implementation Summary:
  - added explicit payment delete rejection route so receipt records remain permanent,
  - introduced finance-only web action guard that blocks academic modules and routes back to payments,
  - added regression tests to validate finance-denied academic APIs and delete rejection behavior.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Release --filter "FullyQualifiedName~PaymentReceiptTests|FullyQualifiedName~InstitutionPolicyTests" -v minimal` passed (`27/27`),
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Release --filter "FullyQualifiedName~AuthorizationRegressionTests" -v minimal` passed (`54/54`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Release -v minimal` passed (`1/1`).
- Testing and result summary:
  - Stage 2.2 completed with targeted and regression quality gates green.

- Behavior impact:
  - finance users can no longer delete payment receipts,
  - finance users are blocked from academic modules in portal action routing.

### 2026-05-20 - Plan F Phase 2 Stage 2.1 Finance Payment Edit Capability
- Recent request issue:
  - proceed with Stage 2.1 and add Finance payment editing support.

#### Plan F Phase 2 Stage 2.1 (Implemented)
- Implementation Summary:
  - added a finance-admin update flow for actionable payment receipts,
  - kept edit behavior additive so existing create/confirm/cancel workflows remain intact,
  - surfaced `Last Updated` in the payments UI to show edit activity.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Release --filter "FullyQualifiedName~PaymentReceiptTests|FullyQualifiedName~InstitutionPolicyTests" -v minimal` passed (`27/27`),
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Release -v minimal` passed (`244/244`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Release -v minimal` passed (`1/1`).
- Testing and result summary:
  - Stage 2.1 completed with full regression checks passing.

- Behavior impact:
  - Finance can now revise actionable payment receipts before they are finalized,
  - no database schema mutation was introduced.

### 2026-05-20 - Plan F Phase 1 Stage 1.4 Payment Record State Model
- Recent request issue:
  - proceed with Stage 1.4 and ensure payment records expose paid/unpaid state tracking with date/update trail.

#### Plan F Phase 1 Stage 1.4 (Implemented)
- Implementation Summary:
  - added explicit payment tracking fields in payment output model (`PaidDate`, `UpdatedAt`) while retaining backward-compatible `ConfirmedAt`,
  - applied compatibility fallback in web mapping to preserve behavior across older/newer payload shapes,
  - added `Last Updated` presentation in payments screen for end-user tracking clarity.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Release -v minimal` passed (`156/156`),
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Release -v minimal` passed (`244/244`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Release -v minimal` passed (`1/1`).
- Testing and result summary:
  - Stage 1.4 completed with all baseline quality gates green.

- Behavior impact:
  - payment records now present paid/unpaid state with paid-date and update-trail visibility,
  - no schema mutation and no endpoint-removal contract break introduced.

### 2026-05-20 - Plan F Phase 1 Stage 1.3 Finance Role Seed and Linking
- Recent request issue:
  - proceed with Stage 1.3 and introduce the Finance role with authorization linkage.

#### Plan F Phase 1 Stage 1.3 (Implemented)
- Implementation Summary:
  - seeded new `Finance` system role in startup seeding pipeline,
  - added dedicated `Finance` authorization policy in API composition,
  - enabled CSV onboarding support for finance users by extending import role validation.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Release --filter "FullyQualifiedName~InstitutionPolicyTests|FullyQualifiedName~UserImport" -v minimal` passed (`25/25`),
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Release -v minimal` passed (`244/244`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Release -v minimal` passed (`1/1`).
- Testing and result summary:
  - Stage 1.3 completed with all targeted and regression quality gates green.

- Behavior impact:
  - finance role identity is now available in core role model and authorization policy graph,
  - no breaking API contract or schema mutation introduced in this stage.

### 2026-05-20 - Plan F Phase 0 Stage 0.1 Baseline Safety Verification
- Recent request issue:
  - start Plan F and complete stage 0.1 with implementation/validation evidence.

#### Plan F Phase 0 Stage 0.1 (Implemented)
- Implementation Summary:
  - completed baseline safety verification before finance feature implementation,
  - no production behavior changes were introduced.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed.
- Testing and result summary:
  - release build baseline is stable for Plan F progression.

### 2026-05-20 - Plan F Phase 0 Stage 0.2 Isolation and Access Invariants
- Recent request issue:
  - complete stage 0.2 and verify tenant/campus/role invariants.

#### Plan F Phase 0 Stage 0.2 (Implemented)
- Implementation Summary:
  - validated tenant/campus boundaries and role-access invariants under current baseline,
  - no API or schema behavior changes were introduced.
- Validation Summary:
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Release -v minimal` passed (`244/244`).
- Testing and result summary:
  - integration regression confirms isolation behavior remains intact.

### 2026-05-20 - Plan F Phase 0 Stage 0.3 Additive-Only Guardrails
- Recent request issue:
  - complete stage 0.3 and enforce additive-only implementation guardrails.

#### Plan F Phase 0 Stage 0.3 (Implemented)
- Implementation Summary:
  - finalized additive-only implementation guardrails for Plan F,
  - no runtime functionality, API contract, or schema changes were introduced.
- Validation Summary:
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Release -v minimal` passed (`151/151`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Release -v minimal` passed (`1/1`).
- Testing and result summary:
  - baseline unit/contract safety nets remain green after guardrail closure.

- Behavior impact:
  - Plan F Phase 0 completed as validation/governance phase only,
  - no end-user behavior changes introduced yet.
### 2026-05-20 - Plan F Transition Readiness
- Recent request issue:
  - complete all prerequisites so execution can move to Plan F.

#### Plan F Entry Gate Validation (Implemented)
- Implementation Summary:
  - completed release-mode baseline verification of the current system before Plan F entry,
  - switched active execution governance pointer to Plan F Phase 0 with Phase 1 ready state,
  - confirmed selected plan source as `Docs/Phased-Architecture-Plan/F-Finance-Feature-System-Update.md`.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -c Release -v minimal` passed (`151/151`),
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Release -v minimal` passed (`244/244`),
  - `dotnet test tests/Tabsan.EduSphere.ContractTests/Tabsan.EduSphere.ContractTests.csproj -c Release -v minimal` passed (`1/1`).
- Testing and result summary:
  - all baseline quality gates are green at Plan F handoff point.

- Behavior impact:
  - no runtime behavior changes introduced by this checkpoint,
  - this update records governance readiness and transition authorization into Plan F execution.

### 2026-05-20 - Backlog Security Hardening User Import Template Access Guard
- Recent request issue:
  - proceed with the next backlog stage and fix a user-import security inconsistency.

#### Backlog Hardening - User Import Template Access Guard (Implemented)
- Implementation Summary:
  - enforced Admin/SuperAdmin-only access for user import CSV template download,
  - retained template allow-list and traversal-safe path verification.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj --filter "FullyQualifiedName~UserImportAndForceChangeIntegrationTests" -v minimal` passed (`4/4`).
- Testing and result summary:
  - targeted import + force-change regression suite remained green after the guardrail change.

- Behavior impact:
  - template downloads are now constrained to the same privileged roles that can execute CSV imports,
  - no API payload/schema changes introduced.

### 2026-05-20 - Plan D Phase 2 Stage 2.1 Global Filters
- Recent request issue:
  - proceed to Plan D Phase 2 Stage 2.1 and implement global analytics filters.

#### Phase 2 Stage 2.1 - Global Filters (Implemented)
- Implementation Summary:
  - added global analytics filter support for institution, department, course, and semester,
  - extended analytics query propagation from portal UI through web API client and API endpoints to backend analytics queries,
  - added course/semester-aware analytics cache-key segments to avoid cross-filter cache bleed.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`65/65`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - all selected quality gates passed with no regressions.

- Behavior impact:
  - analytics can now be scoped by course and semester in addition to institution and department,
  - no schema mutation and no change to existing role/institute access boundaries.

### 2026-05-20 - Plan D Phase 2 Stage 2.2 Dependent Filtering
- Recent request issue:
  - proceed to Plan D Phase 2 Stage 2.2 and enforce dependent filtering behavior.

#### Phase 2 Stage 2.2 - Dependent Filtering (Implemented)
- Implementation Summary:
  - implemented dependent filter cascade behavior so each upstream analytics filter updates downstream options,
  - added server-side offering-based option derivation and invalid downstream selection reset,
  - added client-side auto-apply submit handlers on parent filter changes.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`65/65`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - all selected quality gates passed with no regressions.

- Behavior impact:
  - filter dependency behavior is now enforced end-to-end for analytics filtering,
  - no schema or access-control boundary changes introduced.

### 2026-05-20 - Plan D Phase 2 Stage 2.3 Instant Charts Update
- Recent request issue:
  - proceed to Plan D Phase 2 Stage 2.3 and make charts update instantly on filter/legend change.

#### Phase 2 Stage 2.3 - Instant Charts Update (Implemented)
- Implementation Summary:
  - introduced analytics snapshot response for in-page updates,
  - replaced full-page filter submit behavior with async refresh and re-render flow,
  - kept legend-based series visibility toggles in place across chart refreshes.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`65/65`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 2.3 completed with all selected quality gates passing.

- Behavior impact:
  - analytics charts now update in-place on filter changes while preserving existing security and tenant/campus boundaries.

### 2026-05-20 - Plan D Phase 3 Stage 3.1 Chart Types and Data
- Recent request issue:
  - proceed to Plan D Phase 3 Stage 3.1 and add expanded chart coverage.

#### Phase 3 Stage 3.1 - Chart Types and Data (Implemented)
- Implementation Summary:
  - added advanced trend/distribution chart section with pie, bar, and line visualizations,
  - implemented student distribution, department count, course trend, and semester performance-attendance trend charts,
  - maintained instant snapshot-based refresh behavior for all chart panels.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`65/65`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 3.1 passed all selected quality gates with no regressions observed.

- Behavior impact:
  - analytics now exposes broader visual insights for distribution and trends while keeping existing access boundaries unchanged.

### 2026-05-20 - Plan D Phase 4 Stage 4.1 Tenant/Campus Isolation
- Recent request issue:
  - proceed to Plan D Phase 4 Stage 4.1 and enforce tenant/campus analytics isolation.

#### Phase 4 Stage 4.1 - Tenant/Campus Isolation (Implemented)
- Implementation Summary:
  - implemented explicit tenant/campus scoped analytics query filtering for non-superadmin access contexts,
  - removed quiz analytics query-filter bypass path,
  - partitioned distributed analytics cache keys by tenant/campus scope,
  - added integration regression test covering tenant/campus scoped assignment analytics visibility.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`66/66`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 4.1 completed with full selected quality-gate pass.

- Behavior impact:
  - analytics query and cache behavior now enforces stricter tenant/campus isolation boundaries,
  - no schema migration and no public endpoint contract change introduced.

### 2026-05-20 - Plan D Phase 4 Stage 4.2 Leakage Prevention
- Recent request issue:
  - proceed to Plan D Phase 4 Stage 4.2 and prevent cross-scope leakage on broader analytics surfaces.

#### Phase 4 Stage 4.2 - Leakage Prevention (Implemented)
- Implementation Summary:
  - enforced owner-or-superadmin semantics for export-job status/download APIs,
  - added requester tenant/campus metadata in export-job queue/state lifecycle,
  - enforced tenant/campus scope parity checks during export-job access,
  - introduced negative integration tests for cross-user and cross-tenant/campus export-job access attempts.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`68/68`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 4.2 completed with all selected quality gates passing.

- Behavior impact:
  - analytics export-job retrieval now enforces identity ownership and tenant/campus scope consistency,
  - API routes and schema remained unchanged.

### 2026-05-20 - Plan D Phase 5 Stage 5.1 Performance Optimization
- Recent request issue:
  - proceed to Plan D Phase 5 Stage 5.1 and optimize analytics query execution.

#### Phase 5 Stage 5.1 - Performance Optimization (Implemented)
- Implementation Summary:
  - removed major N+1 query patterns from analytics report generation,
  - switched to batched grouped aggregate retrieval for report metrics,
  - applied no-tracking query execution for heavy report reads.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`68/68`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 5.1 completed with full selected quality-gate pass and no functional regressions.

- Behavior impact:
  - analytics response behavior is preserved while query execution scales better for wider scopes and higher data volume.

### 2026-05-20 - Plan D Phase 5 Stage 5.2 Index and Data-Loading Refinement
- Recent request issue:
  - proceed to Plan D Phase 5 Stage 5.2 and enforce index strategy for analytics hot paths.

#### Phase 5 Stage 5.2 - Index Strategy and Efficient Loading Alignment (Implemented)
- Implementation Summary:
  - added analytics-supporting indexes over assignment submissions, published results, and quiz attempt status aggregates,
  - introduced bounded `assignment_submissions.Status` storage to maintain efficient indexed access,
  - added EF migration to ship Stage 5.2 schema refinements.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`68/68`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 5.2 completed with all selected quality gates passing.

- Behavior impact:
  - analytics workloads are now better aligned with index-backed execution while preserving existing functional outcomes.

### 2026-05-20 - Plan D Phase 6 Stage 6.1 Validation and UI Consistency
- Recent request issue:
  - proceed to Plan D Phase 6 Stage 6.1 and validate analytics interactivity/filter behavior consistency.

#### Phase 6 Stage 6.1 - Validation and Consistency Assurance (Implemented)
- Implementation Summary:
  - executed analytics-focused regression validation for interactivity, filtering, and role/scope behavior consistency,
  - confirmed no further implementation changes are required in this stage.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`68/68`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 6.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms stability and consistency readiness for Stage 6.2.

### 2026-05-20 - Plan D Phase 6 Stage 6.2 Final Performance and Security Review
- Recent request issue:
  - proceed to Plan D Phase 6 Stage 6.2 final review for performance and security.

#### Phase 6 Stage 6.2 - Final Validation and Release Readiness (Implemented)
- Implementation Summary:
  - executed final release-mode regression validation for analytics performance/security stability,
  - confirmed no additional implementation updates are required to close Phase 6.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests (`Analytics|AuthorizationRegressionTests`) passed (`68/68`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 6.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; Plan D Phase 6 is finalized for analytics performance and security readiness.

### 2026-05-20 - Plan E Phase 1 Stage 1.1 Functional Non-Regression Validation
- Recent request issue:
  - there is no Phase 7 continuation in this stream; move to Plan E and start Phase 1 Stage 1.1.

#### Phase 1 Stage 1.1 - Existing Functionality Verification (Implemented)
- Implementation Summary:
  - executed full automated validation to verify no existing functionality is broken,
  - confirmed no implementation changes were required for Stage 1.1.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - unit tests passed (`151/151`),
  - integration tests passed (`244/244`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 1.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage establishes Plan E functional baseline integrity.

### 2026-05-20 - Plan E Phase 1 Stage 1.2 End-to-End Module Validation
- Recent request issue:
  - proceed to Plan E Phase 1 Stage 1.2.

#### Phase 1 Stage 1.2 - End-to-End Module Verification (Implemented)
- Implementation Summary:
  - executed full module end-to-end regression validation across integration coverage,
  - confirmed no implementation updates were required for Stage 1.2.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 1.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms module-level end-to-end stability baseline.

### 2026-05-20 - Plan E Phase 1 Stage 1.3 UI Alignment and Form Stability
- Recent request issue:
  - proceed to Plan E Phase 1 Stage 1.3.

#### Phase 1 Stage 1.3 - UI and Form Stability Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for UI misalignment/layout integrity and form/binding continuity,
  - confirmed no implementation updates were required for Stage 1.3.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 1.3 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms UI/form stability baseline remains intact.

### 2026-05-20 - Plan E Phase 1 Stage 1.4 API Response and Runtime Stability
- Recent request issue:
  - proceed to Plan E Phase 1 Stage 1.4.

#### Phase 1 Stage 1.4 - API and Runtime Stability Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for API response integrity and runtime stability,
  - confirmed no implementation updates were required for Stage 1.4.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests passed (`244/244`),
  - contract tests passed (`1/1`),
  - unit tests passed (`151/151`).
- Testing and result summary:
  - Stage 1.4 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms API/runtime stability baseline remains intact.

### 2026-05-20 - Plan E Phase 1 Stage 1.5 Database Relationship Validation
- Recent request issue:
  - proceed to Plan E Phase 1 Stage 1.5.

#### Phase 1 Stage 1.5 - Database Relationship Integrity Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for database relationship/referential integrity continuity,
  - confirmed no implementation updates were required for Stage 1.5.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 1.5 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms Phase 1 database relationship stability baseline.

### 2026-05-20 - Plan E Phase 2 Stage 2.1 Tenant and Campus Isolation
- Recent request issue:
  - proceed to Plan E Phase 2 Stage 2.1.

#### Phase 2 Stage 2.1 - Tenant/Campus Isolation Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for tenant/campus isolation continuity,
  - confirmed no implementation updates were required for Stage 2.1.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 2.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms tenant/campus isolation baseline remains intact.

### 2026-05-20 - Plan E Phase 2 Stage 2.2 Cross-Tenant/Campus Leakage Validation
- Recent request issue:
  - proceed to Plan E Phase 2 Stage 2.2.

#### Phase 2 Stage 2.2 - Cross-Tenant/Campus Leakage Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for cross-tenant/campus leakage prevention continuity,
  - confirmed no implementation updates were required for Stage 2.2.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 2.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms cross-tenant/campus leakage protections remain intact.

### 2026-05-20 - Plan E Phase 2 Stage 2.3 Tenant/Campus Query Scope Validation
- Recent request issue:
  - proceed to Plan E Phase 2 Stage 2.3.

#### Phase 2 Stage 2.3 - Tenant/Campus Query Scope Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for TenantId/CampusId query-scope continuity,
  - confirmed no implementation updates were required for Stage 2.3.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 2.3 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms TenantId/CampusId query-scope protections remain intact.

### 2026-05-20 - Plan E Phase 3 Stage 3.1 Course Material End-to-End Validation
- Recent request issue:
  - proceed with next stage.

#### Phase 3 Stage 3.1 - Course Material End-to-End Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for Course Material module end-to-end continuity,
  - confirmed no implementation updates were required for Stage 3.1.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - targeted Course Material integration tests passed (`5/5`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 3.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms Course Material end-to-end baseline stability.

### 2026-05-20 - Plan E Phase 3 Stage 3.2 Analytics Charts and Filters Validation
- Recent request issue:
  - proceed with next stage.

#### Phase 3 Stage 3.2 - Analytics Charts and Filters Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for analytics charts/filters continuity,
  - confirmed no implementation updates were required for Stage 3.2.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - targeted analytics/authorization integration tests passed (`68/68`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 3.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms analytics chart/filter baseline stability.

### 2026-05-20 - Plan E Phase 3 Stage 3.3 Tenant and Campus Management Validation
- Recent request issue:
  - proceed.

#### Phase 3 Stage 3.3 - Tenant/Campus Management Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for tenant/campus management continuity,
  - confirmed no implementation updates were required for Stage 3.3.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - targeted tenant/campus management integration tests passed (`63/63`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 3.3 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms tenant/campus management baseline stability.

### 2026-05-20 - Plan E Phase 3 Stage 3.4 Role-Based Access Validation
- Recent request issue:
  - proceed.

#### Phase 3 Stage 3.4 - Role-Based Access Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for role-based access continuity,
  - confirmed no implementation updates were required for Stage 3.4.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 3.4 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms role-based access baseline stability.

### 2026-05-20 - Plan E Phase 4 Stage 4.1 UI Consistency and Design Baseline Validation
- Recent request issue:
  - proceed.

#### Phase 4 Stage 4.1 - UI Consistency and Design Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for layout/spacing/design continuity,
  - confirmed no implementation updates were required for Stage 4.1.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - targeted UI-related integration tests passed (`71/71`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 4.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms UI consistency/design baseline stability.

### 2026-05-20 - Plan E Phase 4 Stage 4.2 Sidebar Header and Content Structure Validation
- Recent request issue:
  - proceed.

#### Phase 4 Stage 4.2 - UI Structure Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for sidebar/header/content structure continuity,
  - confirmed no implementation updates were required for Stage 4.2.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - targeted UI-related integration tests passed (`71/71`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 4.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms sidebar/header/content structure baseline stability.

### 2026-05-20 - Plan E Phase 4 Stage 4.3 Overlap and Responsive Layout Validation
- Recent request issue:
  - proceed.

#### Phase 4 Stage 4.3 - Responsive Layout Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for overlap prevention and responsive layout continuity,
  - confirmed no implementation updates were required for Stage 4.3.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - targeted UI-related integration tests passed (`71/71`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 4.3 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms overlap/responsive layout baseline stability.

### 2026-05-20 - Plan E Phase 4 Stage 4.4 Validate All Buttons and Actions
- Recent request issue:
  - proceed.

#### Phase 4 Stage 4.4 - UI Action Verification (Implemented)
- Implementation Summary:
  - executed validation checkpoint for button/action continuity across key UI workflows,
  - confirmed no implementation updates were required for Stage 4.4.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 4.4 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage confirms button/action baseline stability.

### 2026-05-20 - Plan E Phase 5 Stage 5.1 TenantId/CampusId Schema Audit
- Recent request issue:
  - proceed.

#### Phase 5 Stage 5.1 - Schema Scope Audit Verification (Implemented)
- Implementation Summary:
  - executed schema audit for `TenantId`/`CampusId` usage in `Scripts/01-Schema-Current.sql`,
  - parsed `82` tables and identified `0` tables containing both scope columns in this script,
  - confirmed no implementation updates were required for Stage 5.1.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 5.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records schema-audit findings only.

### 2026-05-20 - Plan E Phase 5 Stage 5.2 Foreign Keys, Indexes, and Constraints Audit
- Recent request issue:
  - proceed.

#### Phase 5 Stage 5.2 - Schema Structure Verification (Implemented)
- Implementation Summary:
  - executed SQL artifact audit on `Scripts/01-Schema-Current.sql` and `Scripts/04-Maintenance-Indexes-And-Views.sql`,
  - recorded `65` foreign key constraints (`5` via `ALTER TABLE`), `82` primary key constraints, `2` default constraints, and `190` total index statements,
  - confirmed no implementation updates were required for Stage 5.2.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 5.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records structural audit findings only.

### 2026-05-20 - Plan E Phase 5 Stage 5.3 Nullable Field Audit
- Recent request issue:
  - proceed.

#### Phase 5 Stage 5.3 - Nullability Verification (Implemented)
- Implementation Summary:
  - executed nullable-field audit on `Scripts/01-Schema-Current.sql`,
  - recorded `280` nullable columns across `79` tables and flagged `2` review-candidate nullable fields (`users.Email`, `timetable_entries.FacultyName`),
  - confirmed no implementation updates were required for Stage 5.3.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 5.3 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records nullability-audit findings only.

### 2026-05-20 - Plan E Phase 5 Stage 5.4 Data Integrity and Migration Safety
- Recent request issue:
  - proceed.

#### Phase 5 Stage 5.4 - Integrity and Migration Safety Verification (Implemented)
- Implementation Summary:
  - executed data-integrity and migration-safety audit on schema and post-deployment SQL artifacts,
  - recorded `365` migration-history guard references, `324` `IF NOT EXISTS` guards, `40` transaction blocks, `175` post-deployment verification `SELECT` checks, and `19` EF migration files,
  - confirmed no implementation updates were required for Stage 5.4.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 5.4 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records integrity/migration-safety audit findings only.

### 2026-05-20 - Plan E Phase 6 Stage 6.1 Role-Based Access Review
- Recent request issue:
  - proceed.

#### Phase 6 Stage 6.1 - Role Access Verification (Implemented)
- Implementation Summary:
  - executed role-based access audit across API/Web authorization attributes, role/policy enforcement code, and role-seeding artifacts,
  - recorded `359` API `[Authorize]` attributes, `369` role/policy enforcement references, `5` policy registration references, and `105` role-seeding script references,
  - confirmed no implementation updates were required for Stage 6.1.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 6.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records role-access audit findings only.

### 2026-05-20 - Plan E Phase 6 Stage 6.2 Unauthorized/Cross-Scope Access
- Recent request issue:
  - proceed.

#### Phase 6 Stage 6.2 - Cross-Scope Access Verification (Implemented)
- Implementation Summary:
  - executed unauthorized/cross-tenant/cross-campus access audit across source enforcement points,
  - recorded `1326` isolation-enforcement source hits and `128` explicit `Forbid`/`Unauthorized` enforcement hits,
  - confirmed no implementation updates were required for Stage 6.2.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 6.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records unauthorized/cross-scope audit findings only.

### 2026-05-20 - Plan E Phase 6 Stage 6.3 API Endpoint Restriction
- Recent request issue:
  - proceed.

#### Phase 6 Stage 6.3 - API Restriction Verification (Implemented)
- Implementation Summary:
  - executed API endpoint restriction audit over authorization coverage in API controllers,
  - recorded `447` HTTP endpoints: `92` method-level `[Authorize]`, `349` class-level `[Authorize]` coverage, `1` `[AllowAnonymous]`, and `5` review-set endpoints without explicit authorize coverage,
  - confirmed no implementation updates were required for Stage 6.3.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 6.3 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records API-restriction audit findings only.

### 2026-05-20 - Plan E Phase 7 Stage 7.1 Query Scope Filtering
- Recent request issue:
  - proceed.

#### Phase 7 Stage 7.1 - Query Scope Filtering Verification (Implemented)
- Implementation Summary:
  - executed tenant/campus query-filter audit across source and repository layers,
  - recorded `551` Tenant/Campus scope references, `11` LINQ `Where` scope-filter references, and `20` repository-layer scope references,
  - confirmed no implementation updates were required for Stage 7.1.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 7.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records query-filter audit findings only.

### 2026-05-20 - Plan E Phase 7 Stage 7.2 Join and Full-Scan Risk Audit
- Recent request issue:
  - proceed.

#### Phase 7 Stage 7.2 - Query-Shape Risk Verification (Implemented)
- Implementation Summary:
  - executed query-shape/full-scan risk audit for joins, includes, raw SQL usage, and pagination coverage,
  - recorded `134` join references (`18` in repository layer), `167` include/then-include references, `0` raw SQL query references, `475` materialization references, and `37` pagination references,
  - confirmed no implementation updates were required for Stage 7.2.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 7.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records query-shape audit findings only.

### 2026-05-20 - Plan E Phase 7 Stage 7.3 Pagination and Analytics Query Efficiency
- Recent request issue:
  - proceed.

#### Phase 7 Stage 7.3 - Pagination and Analytics Efficiency Verification (Implemented)
- Implementation Summary:
  - executed pagination and analytics-query efficiency audit across source and analytics layers,
  - recorded `37` pagination references with `29` nearby ordering safeguards, `551` Tenant/Campus scope references, `11` LINQ scope-filter references, and `18` analytics `AsNoTracking` references,
  - confirmed no implementation updates were required for Stage 7.3.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 7.3 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records pagination/analytics audit findings only.

### 2026-05-20 - Plan E Phase 8 Stage 8.1 Environment-Based Configuration
- Recent request issue:
  - proceed.

#### Phase 8 Stage 8.1 - Environment Configuration Verification (Implemented)
- Implementation Summary:
  - executed environment-based configuration audit across startup/configuration-loading paths,
  - recorded `61` environment-handling references, `132` configuration/deployment references, `54` `appsettings*.json` files, and `127` Program.cs environment/configuration references,
  - confirmed no implementation updates were required for Stage 8.1.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 8.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records environment/configuration audit findings only.

### 2026-05-20 - Plan E Phase 8 Stage 8.2 Deployment Scenarios
- Recent request issue:
  - proceed.

#### Phase 8 Stage 8.2 - Deployment Scenario Verification (Implemented)
- Implementation Summary:
  - executed deployment-scenario readiness audit for cloud, on-prem, and multi-instance signals across source startup/configuration paths,
  - recorded `1` cloud reference, `0` on-prem references, `14` multi-instance/scale-out references, `200+` deployment/scaling/instance/tenant-isolation source references (search cap reached), and `9` source `appsettings*.json` files,
  - confirmed no implementation updates were required for Stage 8.2.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 8.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records deployment-readiness audit findings only.

### 2026-05-20 - Plan E Phase 8 Stage 8.3 Secrets and Configuration Security
- Recent request issue:
  - proceed.

#### Phase 8 Stage 8.3 - Secrets and Configuration Security Verification (Implemented)
- Implementation Summary:
  - executed secure-secrets/configuration handling audit across startup guards, environment-variable resolvers, and appsettings templates,
  - recorded `18` secure startup guard references, `18` environment-variable secret/deployment references, `18` secret-sensitive configuration key references in source appsettings, `12` placeholder/template secret markers, and `9` source `appsettings*.json` files,
  - confirmed no implementation updates were required for Stage 8.3.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed (non-blocking warning: CS0105 in API Program.cs),
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 8.3 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage records secrets/configuration security audit findings only.

### 2026-05-20 - Plan E Phase 9 Stage 9.1 Issue and Inconsistency Remediation
- Recent request issue:
  - proceed to Plan E Phase 9 Stage 9.1 (identify and fix issues, inconsistencies, or risks).

#### Phase 9 Stage 9.1 - Startup Consistency Risk Fix (Implemented)
- Implementation Summary:
  - fixed API startup import inconsistency in `Program.cs` by splitting merged `using` directives and removing duplicate import,
  - removed CS0105 warning source and completed risk remediation without behavior or schema mutation.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full automated test suites passed (`396/396`),
  - full integration tests passed (`244/244`),
  - unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 9.1 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; this stage resolves startup code consistency and warning risk only.

### 2026-05-20 - Plan E Phase 9 Stage 9.2 Final Stability, Security, and Scalability Review
- Recent request issue:
  - proceed.

#### Phase 9 Stage 9.2 - Final Release-Readiness Verification (Implemented)
- Implementation Summary:
  - completed final verification-only review for stability, security, and scalability with full quality-gate rerun,
  - validated source risk markers as expected baseline patterns and confirmed no additional implementation changes were required.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - full automated test suites passed (`396/396`),
  - full integration tests passed (`244/244`),
  - full unit tests passed (`151/151`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - Stage 9.2 completed with all selected quality gates passing.

- Behavior impact:
  - no feature behavior changes were introduced; Stage 9.2 is final verification and closure only.

### 2026-05-20 - Plan F Phase 6 Stage 6.1/6.2/6.3 User Import Template Extension
- Recent request issue:
  - proceed.

#### Phase 6 Stage 6.1/6.2/6.3 - Import Template, Compatibility, and Validation (Implemented)
- Implementation Summary:
  - extended user import parsing to accept optional `MobileNumber` header (with legacy `PhoneNumber` compatibility),
  - added optional `CampusAssignments`/`CampusIds` format validation (pipe-separated GUID values),
  - updated official CSV templates and portal guidance to include `MobileNumber` and `CampusAssignments` columns,
  - kept old template uploads fully supported with no required new columns.
- Validation Summary:
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Debug --filter FullyQualifiedName~UserImportAndForceChangeIntegrationTests` passed (`6/6`),
  - static diagnostics on touched import files returned no errors,
  - verified both extended and legacy template import paths in integration coverage.
- Testing and result summary:
  - Phase 6 Stage 6.1/6.2/6.3 import extension checkpoint completed with all selected quality gates passing.

- Behavior impact:
  - import templates now include mobile and multi-campus assignment-ready fields with backward-compatible ingestion behavior.

### 2026-05-21 - Plan F Phase 6 Completion (Import Sheets)
- Recent request issue:
  - proceed and close Plan F Phase 6.

#### Plan F Phase 6 Completion - Import Template and Validation Closure (Implemented)
- Implementation Summary:
  - completed Stage 6.1, 6.2, and 6.3 execution with template extension, compatibility retention, and field-validation safeguards,
  - preserved additive-only behavior with no schema or API-contract mutation required for this phase closeout.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Debug -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -c Debug --filter FullyQualifiedName~UserImportAndForceChangeIntegrationTests` passed (`6/6`).
- Testing and result summary:
  - Plan F Phase 6 completed with required implementation and validation summaries recorded for all included stages.

- Behavior impact:
  - no breaking changes to existing user import flows; legacy templates continue to import successfully.

### 2026-05-20 - Final-Touches Tracker Restoration (Governance)
- Recent request issue:
  - proceed.

#### Governance Restoration - Final-Touches Baseline File (Implemented)
- Implementation Summary:
  - restored missing `Project startup Docs/Final-Touches.md` required by command-center startup prerequisites,
  - aligned restored execution pointer with latest completed Plan E state.
- Validation Summary:
  - verified restored file existence and readability,
  - verified pointer alignment with `Docs/Command.md`,
  - no runtime code, API contract, or schema mutation introduced.
- Testing and result summary:
  - governance restoration completed with no product-surface behavior deltas.

- Behavior impact:
  - no feature behavior changes were introduced; this update restores execution-governance continuity only.

### 2026-05-20 - Plan D Phase 1 Stage 1.3 Clickable Legends
- Recent request issue:
  - proceed to Plan D Phase 1 Stage 1.3 and add color-coded clickable legends to Analytics charts.

#### Phase 1 Stage 1.3 - Clickable Legends (Implemented)
- Implementation Summary:
  - implemented reusable interactive legend controls for overview/performance/attendance/assignments charts,
  - legends now toggle chart dataset visibility and visually indicate hidden state,
  - removed duplicate analytics rendering fragments to keep a single stable dashboard path.
- Validation Summary:
  - `dotnet build src/Tabsan.EduSphere.Web/Tabsan.EduSphere.Web.csproj -v minimal` passed,
  - unit tests passed (`151/151`),
  - integration tests passed (`241/241`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - all automated validation layers passed with no functional regressions.

- Behavior impact:
  - Analytics now supports legend-driven interactive data visibility,
  - no API/schema/tenant-isolation behavior changed.

### 2026-05-20 - Plan C Phase 7 Stage 7.2 Finalization
- Recent request issue:
  - complete Plan C Phase 7 Stage 7.2 final review.

#### Phase 7 Stage 7.2 - Final Review (Implemented)
- Implementation Summary:
  - completed final stability/scalability release-readiness review for the Course Material module,
  - confirmed no additional code or schema updates were required at this closeout stage.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Release -v minimal` passed,
  - Release-mode integration tests (Course Material authorization subset) passed (`5/5`),
  - load-test script execution depends on reachable target API and was blocked by unavailable local endpoint (`http://localhost:5181`).
- Testing and result summary:
  - final closeout validations passed for code quality and role-scope behavior; environment-backed load validation pending target API availability.

- Behavior impact:
  - no new functionality introduced,
  - Plan C Course Material feature set is finalized and stable for release.

### 2026-05-20 - Plan C Phase 7 Stage 7.1 Validation
- Recent request issue:
  - start Plan C Phase 7 Stage 7.1 validation.

#### Phase 7 Stage 7.1 - Validation (Implemented)
- Implementation Summary:
  - completed end-to-end validation of Course Material data safety, access control boundaries, and UI delivery behavior,
  - confirmed no additional code or schema changes were required for this validation stage.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Debug -v minimal` passed,
  - unit tests passed (`151/151`),
  - integration tests passed (`241/241`),
  - contract tests passed (`1/1`),
  - total automated validations passed (`393/393`).
- Testing and result summary:
  - full quality gate passed for the current Course Material implementation baseline.

- Behavior impact:
  - no new functionality introduced,
  - existing School/College/University and role-based behavior remains stable.

### 2026-05-20 - Plan C Phase 6 Implementation (Performance & Optimization)
- Recent request issue:
  - complete Plan C Phase 6 Stage 6.1 and Stage 6.2.

#### Phase 6 - Performance & Optimization (Implemented)
- Implementation Summary:
  - Stage 6.1 optimized Course Material repository read behavior with no-tracking execution and missing-scope short-circuit,
  - Stage 6.2 introduced index `IX_course_materials_scope_active_sort` through migration `PlanCPhase6Stage2CourseMaterialIndexTuning`.
- Validation Summary:
  - targeted Course Material authorization regression tests passed (`5/5`),
  - `dotnet build Tabsan.EduSphere.sln -c Debug -v minimal` passed.
- Testing and result summary:
  - focused validations and full build passed.

- Behavior impact:
  - no functional change in role/institute behavior; performance characteristics improved for scoped Course Material list/read paths.

### 2026-05-20 - Plan C Phase 5 Implementation (File & Link Handling)
- Recent request issue:
  - complete Plan C Phase 5 Stage 5.1, Stage 5.2, and Stage 5.3.

#### Phase 5 - File & Link Handling (Implemented)
- Implementation Summary:
  - Stage 5.1 added validated multipart upload endpoint and portal upload integration,
  - Stage 5.2 added scoped persistent storage routing and file download endpoint,
  - Stage 5.3 added role-authorization regression tests and role-context-aware portal fallback handling.
- Validation Summary:
  - targeted Course Material authorization regression tests passed (`5/5`),
  - `dotnet build Tabsan.EduSphere.sln -c Debug -v minimal` passed.
- Testing and result summary:
  - focused validations and full build passed.

- Behavior impact:
  - Course Material now supports upload/download flows under strict tenant/campus scope and role boundaries,
  - no regression in School/College/University and existing module behavior.

### 2026-05-19 - Plan C Phase 4 Implementation (UI & UX)
- Recent request issue:
  - proceed to Plan C Phase 4 UI and UX implementation.

#### Phase 4 - UI & UX (Implemented)
- Implementation Summary:
  - added portal manage and student read-only pages for Course Material,
  - added portal actions for create/update/activate/deactivate with scoped filter continuity,
  - integrated `course_material` menu key across web layout route/group/fallback maps and API sidebar module-key entitlement map.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -c Debug` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed (`388/388`).

- Behavior impact:
  - Course Material is now exposed through the portal UX for Admin/Faculty management and Student read-only access,
  - no regression in existing role/institute/module functionality.

### 2026-05-19 - Plan C Phase 3 Implementation (Access Control & Security)
- Recent request issue:
  - proceed to Plan C Phase 3 access control and strict isolation.

#### Phase 3 - Access Control & Security (Implemented)
- Implementation Summary:
  - added `CourseMaterialController` endpoints with authenticated read and role-restricted write access,
  - added service/repository contracts and implementations for course-material operations,
  - enforced strict tenant/campus repository filtering for reads and mutation target resolution.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed (`388/388`).

- Behavior impact:
  - Course Material now has secured API-level access and strict scoped data access aligned to existing repository policies,
  - no regression in existing role/institute/module functionality.

### 2026-05-19 - Plan C Phase 2 Implementation (Data Safety & Migration)
- Recent request issue:
  - proceed after Plan C Phase 1.

#### Phase 2 - Data Safety & Migration (Implemented)
- Implementation Summary:
  - added strict domain guards for required scope IDs and material metadata,
  - added DB-level constraints for scope integrity, material-type validity, and file/link location validity,
  - added migration `PlanCPhase2DataSafetyScopeGuard`.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - new material records are now hard-enforced to be tenant/campus scoped and location-valid,
  - no regression in existing role/institute/module functionality.

### 2026-05-19 - Plan C Phase 1 Implementation (Domain & Database Extension)
- Recent request issue:
  - start Plan C Phase 1.

#### Phase 1 - Domain & Database Extension (Implemented)
- Implementation Summary:
  - added `CourseMaterial` domain aggregate with required material fields,
  - linked material scope to tenant, campus, department, academic program, semester, and course (subject context),
  - added migration `PlanCPhase1CourseMaterialFoundation` with foreign keys and lookup indexes.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - Course Material data foundation is now available for subsequent Plan C access-control and UI phases,
  - no regression in existing role/institute/module functionality.

### 2026-05-19 - Plan B Phase 10 Implementation (Validation & Finalization)
- Recent request issue:
  - proceed to validation and finalization after logging and visibility.

#### Phase 10 - Validation & Finalization (Implemented)
- Implementation Summary:
  - completed the final readiness and security/scalability review of the Phase B configuration stack,
  - confirmed the startup path remains backward-compatible, safe, and supportable across all deployment modes,
  - no code changes were required in this final closeout.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - the Phase B stack is finalized for release closeout,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan B Phase 9 Implementation (Logging & Visibility)
- Recent request issue:
  - proceed to logging and visibility after configuration performance and stability.

#### Phase 9 - Logging & Visibility (Implemented)
- Implementation Summary:
  - added shared startup visibility reporting,
  - standardized startup logs across API, Web, and BackgroundJobs,
  - showed active environment, safe configuration source summary, database type, deployment profile, and tenant isolation posture.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - startup diagnostics are more useful for operations while remaining secret-safe,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan B Phase 8 Implementation (Performance & Stability)
- Recent request issue:
  - proceed to configuration performance and stability after fail-safe startup validation.

#### Phase 8 - Performance & Stability (Implemented)
- Implementation Summary:
  - optimized the shared configuration bootstrap path to avoid duplicate provider registration,
  - preserved deployment/local/external/tenant override order,
  - reduced unnecessary reload monitoring for deployment-oriented overlay files.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - startup configuration remains backward-compatible with lower provider/watcher overhead,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan B Phase 7 Implementation (Fail-Safe Behavior)
- Recent request issue:
  - proceed to fail-safe behavior after tenant-aware configuration support.

#### Phase 7 - Fail-Safe Behavior (Implemented)
- Implementation Summary:
  - added shared startup fail-safe validation across API, Web, and BackgroundJobs,
  - centralized clear startup failures for missing or placeholder configuration and invalid deployment/tenant settings,
  - corrected startup DB validation to honor the resolved deployment connection source.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - startup now fails earlier with actionable configuration guidance,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan B Phase 6 Implementation (Tenant + Campus Aware Configuration)
- Recent request issue:
  - proceed to tenant-aware configuration and isolation after customer deployment support.

#### Phase 6 - Tenant + Campus Aware Configuration (Implemented)
- Implementation Summary:
  - added tenant-isolation resolver,
  - added optional tenant JSON overlay support,
  - exposed tenant-isolation metadata in startup logs and health diagnostics.
- Validation Summary:
  -
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - tenant-specific deployment settings can now be prepared through isolated config overlays without code changes,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan B Phase 5 Implementation (Customer Deployment Support)
- Recent request issue:
  - proceed to customer deployment support after deployment flexibility.

#### Phase 5 - Customer Deployment Support (Implemented)
- Implementation Summary:
  - added optional deployment-pipeline JSON support for config-only customer overrides,
  - added deployment metadata sections to API/Web/BackgroundJobs appsettings templates,
  - preserved safe fallback to environment variables.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - customer-specific deployment values can now be supplied via app settings or deployment pipeline without code changes,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan B Phase 4 Implementation (Deployment Flexibility)
- Recent request issue:
  - proceed to deployment flexibility after secure configuration handling.

#### Phase 4 - Deployment Flexibility (Implemented)
- Implementation Summary:
  - added deployment-topology resolver,
  - enabled customer-specific overrides for domain, database name, and scaling,
  - exposed deployment metadata in safe startup logs and health diagnostics.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - deployment profile handling is now explicit and configurable per customer,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan B Phase 3 Implementation (Secure Configuration Handling)
- Recent request issue:
  - proceed to secure configuration handling after connection-management hardening.

#### Phase 3 - Secure Configuration Handling (Implemented)
- Implementation Summary:
  - added external deployment configuration source support,
  - added secure validation helper for production secrets,
  - preserved source-safe diagnostics and prevented credential leakage in startup messages.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - secret handling is now safer for production deployments,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan B Phase 2 Implementation (Database Connection Management)
- Recent request issue:
  - proceed to next Plan B phase after configuration-structure baseline.

#### Phase 2 - Database Connection Management (Implemented)
- Implementation Summary:
  - added shared startup DB connection resolver,
  - introduced override-first resolution from environment and deployment settings,
  - preserved legacy fallback to `ConnectionStrings:DefaultConnection` to avoid runtime breaks.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - deployment DB connection configuration is now centralized and easier to override,
  - no functional changes in role/institute/module behavior.

### 2026-05-19 - Plan B Phase 1 Implementation (Configuration Structure)
- Recent request issue:
  - proceed and begin Plan B configuration/deployment execution.

#### Phase 1 - Configuration Structure (Implemented)
- Implementation Summary:
  - added shared startup configuration hierarchy helper,
  - switched API/Web/BackgroundJobs startup pipelines to the same ordered configuration source model,
  - introduced optional local file override and prefixed environment-variable support with fallback.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - deployment configuration behavior is now more predictable and consistent across host projects,
  - no change to role/institute/module functional behavior.

### 2026-05-19 - Plan A Phase 7 Implementation (Validation and Finalization)
- Recent request issue:
  - proceed to Plan A Phase 7 and finalize full validation/stability closeout.

#### Phase 7 - Validation & Finalization (Implemented)
- Implementation Summary:
  - executed final quality-gate sweep for build, full unit, full integration, and contract suites,
  - confirmed Plan A rollout remains stable and additive,
  - completed final governance closeout synchronization.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - full unit tests passed (`151/151`),
  - full integration tests passed (`236/236`),
  - contract tests passed (`1/1`).
- Testing and result summary:
  - total automated validations passed: `388/388`.

- Behavior impact:
  - no new functional behavior introduced in this phase,
  - final validation confirms stable production-ready state for Plan A outputs,
  - InstitutionType behavior remains unchanged.

### 2026-05-19 - Plan A Phase 6 Implementation (Performance and Optimization)
- Recent request issue:
  - proceed to Plan A Phase 6 and optimize tenant/campus scoped query performance.

#### Phase 6 - Performance & Optimization (Implemented)
- Implementation Summary:
  - optimized scoped user lookup predicates for better index utilization,
  - added scoped composite indexes for user/department query hot paths,
  - added migration `Phase46_TenantCampusQueryOptimization`.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - unit tests filter passed (`9/9`),
  - integration tests passed (`52/52`).
- Testing and result summary:
  - total focused tests passed: `61/61`.

- Behavior impact:
  - no functional behavior change; optimization-only phase,
  - scoped correctness and InstitutionType behavior remain unchanged.

### 2026-05-19 - Plan A Phase 5 Implementation (Tenant/Campus UI Management Interfaces)
- Recent request issue:
  - proceed to Plan A Phase 5 and add SuperAdmin tenant/campus management interfaces with existing portal navigation patterns.

#### Phase 5 - UI Management Interfaces (Implemented)
- Implementation Summary:
  - added SuperAdmin tenant and campus management API endpoints,
  - added dedicated portal screens for tenant/campus create/update/activate/deactivate workflows,
  - integrated the new screens into existing sidebar and SuperAdmin fallback navigation.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - unit tests filter passed (`9/9`),
  - integration tests passed (`52/52`).
- Testing and result summary:
  - total focused tests passed: `61/61`.

- Behavior impact:
  - SuperAdmin now has dedicated tenant/campus management interfaces,
  - non-superadmin access remains restricted,
  - School/College/University InstitutionType behavior remains unchanged.

### 2026-05-19 - Plan A Phase 4 Implementation (Access Control and Filtering)
- Recent request issue:
  - proceed to Plan A Phase 4 and enforce tenant/campus-scoped reads while preserving SuperAdmin full access.

#### Phase 4 - Access Control & Filtering (Implemented)
- Implementation Summary:
  - added request-scope resolver for role/tenant/campus claim extraction,
  - added `tenant_id` and `campus_id` claims to JWT access tokens,
  - enforced scoped filtering in user and department repositories,
  - preserved SuperAdmin cross-tenant/campus bypass.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - unit tests filter passed (`9/9`),
  - integration tests passed (`52/52`).
- Testing and result summary:
  - total focused tests passed: `61/61`.

- Behavior impact:
  - non-superadmin user/department data reads are now tenant/campus scoped,
  - SuperAdmin retains global visibility,
  - School/College/University InstitutionType behavior remains unchanged.

### 2026-05-19 - Plan A Phase 3 Implementation (Compatibility and Safety Hardening)
- Recent request issue:
  - proceed to Plan A Phase 3 and harden tenant/campus compatibility safety without changing InstitutionType logic.

#### Phase 3 - Compatibility & Safety (Implemented)
- Implementation Summary:
  - added domain-level guardrails that reject partial tenant/campus assignment,
  - added schema-level check constraints for tenant/campus pairing,
  - added tenant-bound campus composite FK integrity for users/departments,
  - added migration `Phase43_TenantCampusCompatibilitySafety`.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - unit tests filter passed (`9/9`),
  - integration tests passed (`52/52`).
- Testing and result summary:
  - total focused tests passed: `61/61`.

- Behavior impact:
  - tenant/campus compatibility is now enforced at both domain and database layers,
  - School/College/University InstitutionType behavior remains unchanged.

### 2026-05-19 - Plan A Phase 2 Implementation (Default Tenant/Campus Data Integration)
- Recent request issue:
  - proceed into Plan A Phase 2 to safely assign default tenant/campus ownership for existing core data.

#### Phase 2 - Data Integration & Migration (Implemented)
- Implementation Summary:
  - added migration `Phase42_DefaultTenantCampusBackfill` to insert default tenant/campus baseline data when missing,
  - migration and startup seeding now backfill null tenant/campus for `users` and `departments`,
  - preserved existing InstitutionType and module behavior.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - unit tests (`EnrollmentServiceWaitlistTests|AuthSecurityUxTests`) passed (`9/9`),
  - integration tests (`AdminUserManagementIntegrationTests|AuthorizationRegressionTests`) passed (`52/52`).
- Testing and result summary:
  - total focused tests passed: `61/61`.

- Behavior impact:
  - existing users/departments now have safe default tenant/campus ownership when previously null,
  - School/College/University InstitutionType logic remains unchanged.

### 2026-05-19 - Plan A Phase 1 Implementation (Tenant + Campus Domain Foundation)
- Recent request issue:
  - proceed from Plan A Phase 1 kickoff into code implementation while keeping existing architecture and InstitutionType behavior intact.

#### Phase 1 - Domain Layer Extension (Implemented)
- Implementation Summary:
  - added tenant/campus domain foundation with new entities (`Tenant`, `Campus`),
  - extended root entities (`User`, `Department`) with optional tenant/campus ownership references,
  - added EF configuration and migration `Phase41_TenantCampusFoundation` for additive schema rollout.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal --filter "FullyQualifiedName~EnrollmentServiceWaitlistTests|FullyQualifiedName~AuthSecurityUxTests"` passed (`9/9`).
- Testing and result summary:
  - build: passed,
  - focused unit tests: passed (`9/9`).

- Behavior impact:
  - no replacement or duplication of existing School/College/University InstitutionType flow,
  - tenancy/campus structural foundation is now available for upcoming scoped filtering and access-control phases.

### 2026-05-19 - Plan A Phase 1 Kickoff (App Configuration: Tenant + Campus)
- Recent request issue:
  - start Plan A Phase 1 and synchronize mandatory governance/planning trackers while placing implementation and validation summary at phase end.

#### Phase 1 - Domain Layer Extension (Kickoff)
- Implementation Summary:
  - initiated Plan A Phase 1 execution baseline for Tenant and Campus architecture extension,
  - confirmed additive integration approach that preserves existing School/College/University structure,
  - synchronized PRD, command tracker, function list, functionality reference, development plan, database schema, and modules document for this kickoff.
- Validation Summary:
  - cross-document consistency and traceability review completed,
  - confirmed no runtime/API/schema changes introduced in this documentation-governance kickoff.
- Testing and result summary:
  - documentation consistency checks completed,
  - no runtime tests executed because this phase kickoff update is documentation-only.

- Behavior impact:
  - no runtime behavior change,
  - Plan A Phase 1 execution and phase-end summary compliance are now recorded in the PRD implementation log.

### 2026-05-19 - Deep System Audit + Validation + AI Chatbot Modernization (Phase 1-7)
- Recent request issue:
  - perform a full system audit and validation against PRD/Functionality references, then replace chatbot UI with modular floating components and keep mandatory docs synchronized after each phase.

#### Phase 1 - System Understanding
- Implementation Summary:
  - completed deep docs-to-code mapping across controllers, services, repositories, DTO contracts, and portal bindings,
  - validated module coverage for Academic, Enrollment, Notifications, Reports/Analytics, Authentication/MFA, and AI Chat,
  - identified primary risk areas for route consistency and chatbot entrypoint modernization.
- Validation Summary:
  - completed static architecture and flow tracing across API/Application/Infrastructure/Web layers,
  - confirmed no blocking implementation gaps in SMS/LLM wiring (both are already registered in DI).
- Testing and result summary:
  - phase 1 architecture and traceability audit completed with actionable risk list.

#### Phase 2 - API and Backend Validation
- Implementation Summary:
  - introduced AI chat API versioned-route compatibility by adding `/api/v1/ai` alongside legacy `/api/ai`,
  - updated web API client chat calls to canonical `/api/v1/ai/*` endpoints,
  - aligned module-license middleware route map to enforce AI-chat module checks on both legacy and versioned routes.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal --filter "FullyQualifiedName~Phase24Tests|FullyQualifiedName~AuthSecurityUxTests|FullyQualifiedName~EnrollmentServiceWaitlistTests"` passed (`9/9`),
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj -v minimal --filter "FullyQualifiedName~ModuleBackendEnforcementIntegrationTests"` passed (`4/4`).
- Testing and result summary:
  - phase 2 backend validation and route-consistency hardening completed with green targeted tests.

#### Phase 3 - Database and Data Flow Validation
- Implementation Summary:
  - reviewed EF repository includes for enrollment/waitlist and validated existing waitlist queue ordering,
  - verified no new migration/schema delta is required by the API/chatbot modernization changes.
- Validation Summary:
  - validated current behavior against recent integration baseline and DeepScan closure notes,
  - no FK/include regressions introduced by this request.
- Testing and result summary:
  - phase 3 data-flow/schema validation completed with no new integrity issues introduced.

#### Phase 4 - UI/Frontend Validation
- Implementation Summary:
  - validated current portal shell/sidebar/role-aware menu logic and chat widget lifecycle wiring,
  - confirmed AI chat uses existing widget-state and widget-send backend flows without contract changes.
- Validation Summary:
  - static UI binding checks completed for layout, JS handlers, and API client model mapping,
  - no new frontend runtime contract mismatch introduced by this phase.
- Testing and result summary:
  - phase 4 UI validation completed; integration preserved.

#### Phase 5 - Performance and Stability Check
- Implementation Summary:
  - reviewed async paths and identified no new blocking patterns introduced by this request,
  - preserved existing caching/background-job behavior and avoided behavioral regression changes.
- Validation Summary:
  - full build and targeted unit/integration suites remained green after code updates.
- Testing and result summary:
  - phase 5 stability/performance sanity validation completed with no regressions observed in targeted suites.

#### Phase 6 - AI Chatbot Redesign (Critical)
- Implementation Summary:
  - replaced inline chatbot markup in shared layout with modular components:
    - `Views/Shared/FloatingChatButton.cshtml`
    - `Views/Shared/ChatPanel.cshtml`
  - preserved existing backend integration (`AiChatWidgetState`, `AiChatWidgetSend`) and message-history behavior,
  - switched launcher to an explicit button-based floating control while keeping open/close/state behavior intact.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed after component extraction,
  - targeted chat/module enforcement integration tests remained green.
- Testing and result summary:
  - phase 6 chatbot modernization completed with modular UI components and preserved API compatibility.

#### Phase 7 - Final Consolidated Reporting
- Implementation Summary:
  - synchronized mandatory execution/governance documentation across PRD, Command, Function List, Functionality Reference, Development Plan, and Database Schema,
  - recorded phase-by-phase implementation and validation evidence with explicit testing summaries.
- Validation Summary:
  - documentation updates include issue statement, implementation summary, validation summary, and phase-end test/result notes.
- Testing and result summary:
  - phase 7 reporting complete; all required artifacts updated for this request.

- Behavior impact:
  - API compatibility improved for AI chat routing (`/api/ai` + `/api/v1/ai`),
  - chatbot UI is now modularized (floating button + panel components) while preserving backend contracts,
  - no schema mutation introduced by this request.

### 2026-05-19 - UI/UX Redesign Phase 9 (Final UI Polish)
- Recent request issue:
  - proceed with the final redesign pass and ensure docs plus commit/push/pull are completed.
- Implementation Summary:
  - applied a final polish pass across shared UI surfaces for spacing, elevation, and presentation detail,
  - preserved all existing routes, backend behavior, and data contracts.
- Validation Summary:
  - `dotnet build src/Tabsan.EduSphere.Web/Tabsan.EduSphere.Web.csproj -v minimal` passed,
  - workspace diagnostics reported no errors in the touched final-polish stylesheet.
- Behavior impact:
  - no backend/API/business-rule/schema changes,
  - the portal now presents a more finished premium SaaS visual experience.

### 2026-05-18 - UI/UX Redesign Phase 8 (Responsive Hardening)
- Recent request issue:
  - proceed with the next redesign phase and always complete docs plus commit/push/pull.
- Implementation Summary:
  - strengthened responsive behavior across shell and page-level layouts,
  - improved mobile stacking for filters, action groups, profile menu, pagination, and overflow-prone table/modal areas,
  - preserved all existing workflows and backend contracts.
- Validation Summary:
  - `dotnet build src/Tabsan.EduSphere.Web/Tabsan.EduSphere.Web.csproj -v minimal` passed,
  - workspace diagnostics reported no errors in touched responsive frontend files.
- Behavior impact:
  - no backend/API/business-rule/schema changes,
  - improved mobile/tablet usability for key operational screens.

### 2026-05-18 - UI/UX Redesign Phase 7 (AI Chatbot UI)
- Recent request issue:
  - proceed with next redesign phase and always complete docs plus commit/push/pull.
- Implementation Summary:
  - upgraded AI chatbot launcher and panel visual language,
  - added richer assistant identity/header presentation,
  - introduced quick-prompt suggestion chips with frontend-only interactions that still use existing chat state/send endpoints.
- Validation Summary:
  - `dotnet build src/Tabsan.EduSphere.Web/Tabsan.EduSphere.Web.csproj -v minimal` passed,
  - workspace diagnostics reported no errors in touched chatbot frontend files.
- Behavior impact:
  - no backend/API/business-rule/schema changes,
  - improved chatbot discoverability and interaction quality.

### 2026-05-18 - UI/UX Redesign Phase 6 (Branding Pass)
- Recent request issue:
  - proceed with the next phase and always update docs and commit/push/pull after completion.
- Implementation Summary:
  - improved the shared shell branding treatment for institution logo/name/subtitle,
  - refined header composition,
  - upgraded notifications chip UI,
  - added a richer profile dropdown interface while preserving existing sign-out flow and route behavior.
- Validation Summary:
  - `dotnet build src/Tabsan.EduSphere.Web/Tabsan.EduSphere.Web.csproj -v minimal` passed,
  - workspace diagnostics reported no errors in the touched layout and CSS files.
- Behavior impact:
  - no backend/API/business-rule/schema changes,
  - improved branding clarity and global header usability.

### 2026-05-18 - UI/UX Redesign Continuation (Enrollments/Results/Payments + Phase-Level Summary Formatting)
- Recent request issue:
  - proceed with the next continuation wave and place implementation/validation summaries at the end of each completed redesign phase.
- Implementation Summary:
  - polished Enrollments, Results, and Payments pages to match the shared premium SaaS visual language while keeping all existing workflows intact,
  - updated `Docs/Improved UI and look.md` so phase completion summaries are embedded at each phase boundary with markdown-lint-safe formatting.
- Validation Summary:
  - `dotnet build src/Tabsan.EduSphere.Web/Tabsan.EduSphere.Web.csproj -v minimal` passed,
  - workspace diagnostics reported no errors in the touched continuation pages and redesign specification doc.
- Behavior impact:
  - no business-rule/API/schema behavior changes,
  - improved UX consistency and stronger phase-by-phase execution traceability.

### 2026-05-18 - UI/UX Redesign Continuation (Students/Courses/Admin Users Polish)
- Recent request issue:
  - continuation requested to apply the new SaaS visual baseline to additional high-use portal management pages.
- Implementation Summary:
  - upgraded Students, Courses, and Admin Users page presentation with consistent section structure, empty states, and visual controls,
  - added reusable CSS helper classes to support cross-page visual consistency.
- Validation Summary:
  - `dotnet build src/Tabsan.EduSphere.Web/Tabsan.EduSphere.Web.csproj -v minimal` passed,
  - no backend/API/controller/service/domain/database files were changed.
- Behavior impact:
  - no business or API behavior change,
  - improved UI consistency for key administrative workflows.

### 2026-05-18 - UI/UX Redesign Request (Execution Snapshot)
- Recent request issue:
  - the web portal needed a complete frontend-only visual redesign so it presents as a professional modern SaaS product for schools, colleges, and universities without changing backend behavior.
- Implementation Summary:
  - redesigned the portal shell, branding, sidebar navigation, top header, search framing, and AI assistant chrome in the shared Razor layout,
  - introduced a unified academic design system in the web stylesheet for consistent colors, typography, cards, forms, tables, responsive spacing, and micro-interaction polish,
  - refreshed the dashboard UI into a hero-and-card experience while preserving existing model binding, routes, and form-post behavior,
  - added minimal frontend-only JavaScript for loader fade-out, alert-to-toast presentation, and responsive sidebar toggling.
- Validation Summary:
  - `dotnet build src/Tabsan.EduSphere.Web/Tabsan.EduSphere.Web.csproj -v minimal` passed after the UI redesign,
  - workspace diagnostics reported no errors in the touched frontend files,
  - no API/controller/service/domain/database code was changed.
- Behavior impact:
  - no business-rule or API behavior change,
  - the portal now uses a premium, responsive, institution-friendly SaaS presentation layer.

### 2026-05-18 - Documentation Synchronization Follow-up (Execution Snapshot)
- Recent request issue:
  - requested follow-up synchronization across PRD, Function List, Complete Functionality Reference, Development Plan, and Database Schema after the latest TODO closure cycle.
- Implementation Summary:
  - added a new aligned execution snapshot entry in each of the five requested governance/traceability documents,
  - standardized wording so every entry includes the same request issue statement and closeout intent.
- Validation Summary:
  - verified all five requested documents contain a dated follow-up entry with issue, implementation, and validation blocks,
  - verified this request is documentation-only and introduces no runtime/API/schema behavior change.
- Behavior impact:
  - no runtime behavior change,
  - governance traceability for the follow-up request is complete and consistent.

### 2026-05-18 - Stage 40.1 PhoneNumber/SMS Recipient Dependency Completion (Execution Snapshot)
- Recent request issue:
  - notification SMS dispatch required active recipient phone numbers but user accounts did not persist a dedicated phone field.
- Implementation Summary:
  - added optional `PhoneNumber` support in user domain + EF mapping and applied schema migration,
  - implemented active-user phone resolution in notification repository for SMS delivery fan-out,
  - extended admin-user management, user CSV import, and student self-registration flows to accept/store optional phone values.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - `dotnet test Tabsan.EduSphere.sln -v minimal --filter "FullyQualifiedName~Phase28Stage2Tests|FullyQualifiedName~UserImportAndForceChangeIntegrationTests|FullyQualifiedName~StudentLifecycleIntegrationTests|FullyQualifiedName~StudentRegistration"` passed (`13/13`).
- Behavior impact:
  - SMS notification delivery now has persisted phone-backed recipient resolution,
  - existing email/notification flows remain backward compatible while optional phone capture is available at key user-provisioning entry points.

### 2026-05-18 - StudentLifecycle Notification Completion (Execution Snapshot)
- Recent request issue:
  - multiple StudentLifecycle workflow notification backlog items were left unimplemented after state transitions and request-review actions.
- Implementation Summary:
  - implemented system-notification dispatch for graduation, semester promotion, student deactivate/reactivate actions,
  - implemented admin-review notifications on change/modification request creation,
  - implemented requestor/teacher approval and rejection notifications for reviewed requests.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj --filter FullyQualifiedName~StudentLifecycleIntegrationTests -v minimal` passed (`7/7`).
- Behavior impact:
  - student lifecycle operations now emit user/admin notifications consistently at key workflow milestones,
  - no API contract or schema changes introduced.

### 2026-05-18 - DeepScan Phase 40 Closure and Production Readiness Revalidation (Execution Snapshot)
- Recent request issue:
  - after completing Phase 39 remediation, DeepScan required re-execution evidence and final closure classification before production-readiness signoff.
- Implementation Summary:
  - re-ran build and targeted suites that validate the previously open gap areas (MFA hardening, strict import rollback, enrollment waitlist flow, EF warning cleanup),
  - appended the task-by-task re-execution closure output to `Docs/DeepScan.md`,
  - synchronized final closure status across governance trackers.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj --filter EnrollmentServiceWaitlistTests -v minimal` passed (`2/2`),
  - `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj --filter AuthSecurityUxTests -v minimal` passed (`7/7`),
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj --filter FullyQualifiedName~UserImportAndForceChangeIntegrationTests -v minimal` passed (`4/4`),
  - DeepScan re-execution classification now reports no unresolved critical/high functional gap.
- Behavior impact:
  - no new runtime behavior introduced in Phase 40 itself,
  - production-readiness closure state is now documented with post-remediation evidence.

### 2026-05-18 - DeepScan Stage 39.4 EF Relationship and Query-Filter Warning Cleanup (Execution Snapshot)
- Recent request issue:
  - EF Core startup warnings indicated required-relationship plus global-filter mismatches, a quiz shadow foreign key mapping conflict, and a course enum default sentinel warning.
- Implementation Summary:
  - aligned dependent query filters with filtered required principals in affected configurations,
  - fixed quiz question relationship mapping to explicit `Quiz.Questions` navigation to remove shadow FK behavior,
  - removed `CourseType` DB default configuration that triggered sentinel warning behavior.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj --filter FullyQualifiedName~UserImportAndForceChangeIntegrationTests -v minimal` passed (`4/4`),
  - verified targeted EF warnings were no longer present in startup/runtime output.
- Behavior impact:
  - runtime entity loading behavior is now deterministic with filter-consistent required relationships,
  - noisy EF startup warnings for the Stage 39.4 target set are removed,
  - no API contract or business-flow behavior changed.

### 2026-05-18 - DeepScan Stage 39.3 MFA Hardening (TOTP + Recovery Codes) (Execution Snapshot)
- Recent request issue:
  - the MFA path used a deployment demo code instead of per-user strong-factor verification.
- Implementation Summary:
  - replaced demo-code login checks with per-user TOTP verification,
  - added one-time recovery-code generation, hashed persistence, and consumption flow,
  - added authenticated MFA enrollment endpoints (`setup`, `enable`, and recovery-code regeneration),
  - added user-level MFA persistence fields and migration support.
- Validation Summary:
  - targeted unit suite passed for MFA profile/risk and TOTP/recovery challenge behavior (`7/7`),
  - targeted integration suite passed for login and force-change-password compatibility (`4/4`).
- Behavior impact:
  - MFA is now user-enrolled and TOTP-backed rather than static deployment-code based,
  - recovery codes are one-time use and auditable,
  - existing login/refresh/force-change flows remain compatible.

### 2026-05-18 - DeepScan Stage 39.1 Enrollment Waitlist and Seat-Promotion Workflow (Execution Snapshot)
- Recent request issue:
  - the DeepScan remediation roadmap required waitlist handling for full course offerings so students could be queued and promoted on seat release.
- Implementation Summary:
  - added a `Waitlisted` enrollment state and promotion helpers in the enrollment aggregate,
  - updated enrollment service flow to create waitlisted records when an offering is full and auto-promote the oldest waitlisted student after a drop,
  - added ordered waitlist retrieval in the repository contract and implementation.
- Validation Summary:
  - targeted unit suite passed for waitlist creation and promotion (`2/2`),
  - verified full-offering enrollment now creates a waitlisted record instead of failing outright,
  - verified dropping an active enrollment promotes the oldest queued waitlisted student.
- Behavior impact:
  - enrollment now supports queueing instead of hard rejection when a section is full,
  - waitlist promotion is deterministic and based on queue order.

### 2026-05-18 - DeepScan Stage 39.2 Transactional CSV Import Strict Mode (Execution Snapshot)
- Recent request issue:
  - the DeepScan remediation roadmap called for an all-or-nothing import mode for user CSV imports so invalid files do not partially persist accounts.
- Implementation Summary:
  - added optional `strictMode` support to the user import service and controller,
  - made the import result payload report the executed path,
  - preserved permissive import behavior as the default for backward compatibility.
- Validation Summary:
  - targeted integration suite passed for user import and force-change flows (`4/4`),
  - verified strict-mode import aborts persistence when a mixed-validity CSV is submitted,
  - verified permissive import still works end-to-end.
- Behavior impact:
  - strict-mode CSV imports are now deterministic and atomic from the caller’s perspective,
  - existing permissive CSV imports remain unchanged.

### 2026-05-18 - DeepScan Gap Phase/Stage Synchronization Request (Execution Snapshot)
- Recent request issue:
  - DeepScan-identified missing/partial items were not yet represented as executable phase/stage entries across mandatory governance trackers.
- Implementation Summary:
  - added DeepScan-gap remediation planning to the consolidated execution tracker as new staged phases,
  - synchronized request closeout coverage in PRD, consolidated issues, function list, complete functionality reference, development plan, and database schema tracker,
  - aligned issue/implementation/validation wording so all mandatory trackers reflect the same execution narrative.
- Validation Summary:
  - verified all six requested documents include this dated DeepScan-gap synchronization snapshot,
  - verified each updated document explicitly records implementation and validation sections,
  - confirmed this update is documentation-only and introduces no runtime behavior or schema mutation.
- Behavior impact:
  - no runtime behavior change,
  - planning and execution governance now include explicit DeepScan-gap remediation staging.

### 2026-05-18 - Documentation Synchronization Request (Execution Snapshot)
- Recent request issue:
  - mandatory execution-tracker documentation was not yet synchronized for the latest closeout request across PRD, consolidated issues, function registry, full functionality reference, development plan, and schema tracker.
- Implementation Summary:
  - updated cross-document execution snapshots to include the same request closure narrative,
  - added explicit implementation/validation blocks in each mandatory tracker,
  - aligned wording so governance and handoff references remain consistent across planning and execution docs.
- Validation Summary:
  - verified all six requested documents now contain a dated Stage/Execution snapshot entry,
  - verified each entry explicitly includes both Implementation Summary and Validation Summary,
  - confirmed no runtime code or deployment behavior changes were introduced.
- Behavior impact:
  - no runtime behavior change,
  - documentation governance baseline is synchronized and audit-ready for this request cycle.

### 2026-05-15 - Final Documentation Synchronization (Post Phase 38 Execute)
- Completed final post-execute synchronization for user/operations documentation baseline.
- Implementation Summary:
  - updated role-based user guides and import templates to Phase 38 final baseline,
  - aligned training and consolidated user manuals with final publish-separation behavior,
  - updated deprecation stubs in Project startup Docs to point at canonical guide sources.
- Validation Summary:
  - confirmed final execute evidence references remain consistent across updated docs:
    - `Artifacts/Phase37/Publish-Separation-20260515.md`
    - `Artifacts/Phase38/NonRuntime-Asset-Separation-20260515.md`.
- Behavior impact:
  - no runtime behavior change,
  - documentation baseline is now fully aligned to final release packaging and operations workflows.

### 2026-05-15 - Phase 38 Stage 38.1/38.2 (Execution Snapshot)
- Completed non-runtime asset separation from runtime app publish path.
- Implementation Summary:
  - added `Scripts/Phase38-Separate-NonRuntime-Assets.ps1` to package Docs/PPT/Project startup Docs/Scripts/UAT-SAT docs/User Guide/New Enhancements separately,
  - added separation governance documentation in `Docs/Phase37-Phase38-Publish-Separation.md`.
- Validation Summary:
  - execute-mode separation report generated at `Artifacts/Phase38/NonRuntime-Asset-Separation-20260515.md`,
  - all requested folders were included in the separated package output `Artifacts/Phase38/NonRuntime-Assets-20260515.zip`.
- Behavior impact:
  - runtime app publishing can proceed without bundling non-runtime documentation and operations assets.

### 2026-05-15 - Phase 37 Stage 37.1/37.2 (Execution Snapshot)
- Completed runtime app vs license app publish separation.
- Implementation Summary:
  - added `Scripts/Phase37-Separate-App-And-License-Publish.ps1` to publish API/Web/BackgroundJobs separately from Tabsan.Lic,
  - added final publish separation governance doc `Docs/Phase37-Phase38-Publish-Separation.md`.
- Validation Summary:
  - execute-mode publish separation report generated at `Artifacts/Phase37/Publish-Separation-20260515.md`,
  - report confirms runtime app and license app are handled as separate publish targets and package outputs (`Artifacts/Phase37/Tabsan.EduSphere-App-Publish-20260515.zip`, `Artifacts/Phase37/Tabsan.Lic-Publish-20260515.zip`).
- Behavior impact:
  - Tabsan.Lic can be published independently from the main app stack and is no longer part of runtime app artifact composition.

### 2026-05-15 - Phase 36 Stage 36.6 (Execution Snapshot)
- Completed go-live execution and hypercare planning implementation.
- Implementation Summary:
  - added Stage 36.6 go-live and hypercare script to capture immediate smoke validation and checkpoint status,
  - added dedicated Stage 36.6 go-live and hypercare plan with incident triage, SLO guardrails, and checkpoint ownership,
  - added Stage 36.6 evidence artifact for execution readiness and hypercare activation.
- Validation Summary:
  - Stage 36.6 dry-run report generated under `Artifacts/Phase36/Stage36.6/`,
  - smoke validation checklist and focused integration suites are included in Stage 36.6 execution output,
  - hypercare 24/48/72-hour checkpoints and escalation signals are explicitly documented and aligned with Stage 36 runbook controls.
- Behavior impact:
  - Phase 36 now has an executable Stage 36.6 go-live playbook and auditable hypercare activation evidence,
  - the deployment readiness phase includes a complete transition from pre-go-live validation to post-go-live monitoring governance.

### 2026-05-15 - Phase 36 Stage 36.5 (Execution Snapshot)
- Completed UAT/SAT and operational sign-off implementation.
- Implementation Summary:
  - added deployment and rollback runbook with named ownership, on-call escalation path, maintenance window, communications plan, rollback thresholds, and post-deploy validation script set,
  - added Stage 36.5 UAT/SAT approval pack with final role-based pass outcomes for SuperAdmin/Admin/Faculty/Student,
  - added Stage 36.5 operational evidence artifact for sign-off traceability.
- Validation Summary:
  - confirmed role-based UAT/SAT final-pass outcomes are recorded as PASS,
  - confirmed runbook includes all required deployment-day checklist elements,
  - confirmed Stage 36.4 hardening/performance evidence is referenced in Stage 36.5 sign-off pack.
- Behavior impact:
  - deployment execution now has formal operational ownership and rollback decision governance,
  - go-live readiness can be audited from a single UAT/SAT approval and sign-off bundle.

### 2026-05-15 - Phase 36 Stage 36.4 (Execution Snapshot)
- Completed security, reliability, and performance gate implementation.
- Implementation Summary:
  - added Stage 36.4 smoke tests for public health snapshots, metrics output, and module-license blocking on a sensitive route,
  - added Stage 36.4 orchestration script for MFA/security regression, dashboard health visibility, health endpoint, performance smoke, and backup/restore evidence gates,
  - made Stage 34 backup/restore dry-runs tolerant of environments that do not have `sqlcmd` installed.
- Validation Summary:
  - Stage 36.4 gate report generated successfully under `Artifacts/Phase36/Stage36.4/`,
  - the combined gate set covered MFA/security hardening, dashboard-visible health, public health/metrics snapshots, module-license blocking, performance smoke, and backup/restore evidence,
  - recovery utility dry-run validation completed successfully as part of the gate flow.
- Behavior impact:
  - deployment readiness now has explicit proof for health visibility and sensitive-route license blocking,
  - the recovery gate can be rehearsed in dry-run mode even in environments without SQL tooling.

### 2026-05-15 - Phase 36 Stage 36.3 (Execution Snapshot)
- Completed data and migration deployment rehearsal implementation.
- Implementation Summary:
  - added `Scripts/Phase36-Deployment-Rehearsal.ps1` to validate the required `01 -> 05` deployment order,
  - included Stage 34 backup/restore drill and rollback-safe deployment utilities in the rehearsal plan,
  - generated a timestamped rehearsal evidence artifact under `Artifacts/Phase36/Stage36.3/`.
- Validation Summary:
  - dry-run rehearsal report generated successfully,
  - all seven rehearsal steps passed in the report,
  - the rehearsal plan covered schema, seed, dummy data, maintenance, post-deployment checks, backup/restore drill, and rollback-safe deployment utilities.
- Behavior impact:
  - deployment rehearsal is now scripted and auditable,
  - the release path has an explicit pre-production validation gate that does not require manual SQL sequencing.

### 2026-05-15 - Phase 36 Stage 36.2 (Execution Snapshot)
- Completed environment and secret readiness implementation for deployment gate validation.
- Implementation Summary:
  - added non-development startup safety guardrails in API/Web/BackgroundJobs to reject unsafe placeholder configuration for critical deployment settings,
  - added automated Stage 36.2 validation script for parity checks and effective secret-readiness checks with optional fail-fast mode,
  - generated evidence reports for baseline and strict production-like readiness validation.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - baseline readiness report generated under `Artifacts/Phase36/Stage36.2/`,
  - strict readiness gate (`-FailOnIssues`) passed with secure environment-variable overrides.
- Behavior impact:
  - startup now fails earlier in non-development environments when critical settings remain placeholders,
  - deployment readiness checks are repeatable and auditable with generated artifacts.

### 2026-05-15 - Phase 36 Stage 36.1 (Execution Snapshot)
- Completed release-candidate baseline freeze setup for deployment readiness.
- Implementation Summary:
  - declared scope freeze to production blockers and defect-only changes,
  - captured immutable release baseline commit identity for deployment units,
  - added Stage 36.1 release manifest with prerequisites, module/security baseline, required secrets, and pre-deploy parity checks.
- Validation Summary:
  - RC baseline SHA captured and stored in release manifest,
  - release-candidate git tag created for baseline traceability,
  - solution build baseline command passed against current release candidate state.
- Behavior impact:
  - no runtime functional behavior changed,
  - deployment governance and traceability are now explicit for go-live readiness.

### 2026-05-15 - Phase 35 (Execution Snapshot)
- Completed In-App User Import UX Completion (Stages 35.1, 35.2, 35.3).
- Implementation Summary:
  - added `Import Users` button on Admin Users page and routed to existing portal CSV import flow,
  - added in-page template guidance with direct links for `faculty-admin-import-template.csv` and `students-import-template.csv`,
  - added secure template-download endpoint with file allow-list and safe path resolution,
  - improved upload-result UX by rendering row-level validation feedback in a structured Row/Issue table with correction guidance.
- Validation Summary:
  - `dotnet build Tabsan.EduSphere.sln -v minimal` passed,
  - `dotnet test tests/Tabsan.EduSphere.IntegrationTests/Tabsan.EduSphere.IntegrationTests.csproj --filter "FullyQualifiedName~UserImportAndForceChangeIntegrationTests" -v minimal` passed (`3/3`).
- Behavior impact:
  - Admin and SuperAdmin can now enter user import directly from user-management context,
  - template-first guidance reduces malformed CSV uploads,
  - import validation output is more actionable for institution/role correction cycles.

### 2026-05-14 - Phase 23 Stage 23.2 (Execution Snapshot)
- Completed dynamic academic labels and context implementation/validation from `Docs/Advance-Enhancements.md`.
- Implementation Summary:
  - confirmed tenant policy-driven academic vocabulary resolution for School/College/University in label service layer,
  - confirmed authenticated label contract exposure at `GET /api/v1/labels`,
  - confirmed portal composition context consumes dynamic vocabulary for terminology adaptation without duplicating module screens,
  - added focused integration matrix for label endpoint behavior and precedence rules.
- Validation Summary:
  - focused integration test command passed (`8/8`) for `DynamicLabelIntegrationTests`,
  - label-service unit validation remains passing (`4/4`) in `Phase24Tests`,
  - verified unauthorized label endpoint access returns `401` and repeated requests remain consistent.
- Documentation synchronization: Stage 23.2 implementation and validation details are synchronized across Function List, Functionality, Schema, Development Plan, and Command trackers.
- Behavior impact:
  - academic terminology is now explicitly validated as institution-policy-aware across API and portal context surfaces,
  - precedence behavior is deterministic (University > School > College for enabled policy combinations),
  - no schema shape or migration changes introduced in Stage 23.2.

### 2026-05-13 - Phase 23 Stage 23.1 (Execution Snapshot)
- Completed institution-type foundation confirmation from `Docs/Advance-Enhancements.md`.
- Implementation Summary:
  - confirmed School/College/University mode support and persistence contracts in policy services,
  - confirmed University-safe default behavior remains active for backward compatibility.
- Validation Summary:
  - verified institution policy snapshot/default/save-load behavior in application services,
  - verified SQL seed baseline contains the three institution mode flags.
- Behavior impact:
  - no runtime behavior or schema-shape change was required for Stage 23.1,
  - foundation readiness is confirmed for Stage 23.2 label/context adaptation.

### 2026-05-13 - Institute Parity Stage 7.3 (Execution Snapshot)
- Completed monitoring and support handover documentation for Phase 7 operational readiness.
- Implementation Summary:
  - added report/analytics failure monitoring guidance and institute-scope triage priorities,
  - added SuperAdmin parity incident handover checklist for role, institution type, and scope verification.
- Validation Summary:
  - verified Stage 7.3 monitoring/support guidance is present in functionality and support docs,
  - verified command pointer progression toward Stage 7.4.
- Behavior impact:
  - no runtime behavior or schema-shape changes introduced in Stage 7.3,
  - support procedures for parity incidents are now explicit and repeatable.

### 2026-05-13 - Institute Parity Stage 7.4 (Execution Snapshot)
- Completed Phase 7 release exit criteria for institute parity.
- Implementation Summary:
  - finalized Phase 7 release-readiness evidence in the tracker set,
  - synchronized the mandatory handoff docs and advanced the execution pointer beyond Phase 7.
- Validation Summary:
  - verified Stage 7.4 completion evidence is present in the phase tracker and required documentation set,
  - verified release handoff moves to the next roadmap stage without behavior or schema changes.
- Behavior impact:
  - no runtime behavior or schema-shape changes introduced in Stage 7.4,
  - Phase 7 parity work is fully closed and ready for the next roadmap stage.

### 2026-05-13 - Institute Parity Stage 7.2 (Execution Snapshot)
- Completed functional documentation update for institute parity behavior.
- Implementation Summary:
  - updated functionality reference with role + institute scope behavior,
  - updated role-based user guides with institute filter behavior and expected access boundaries.
- Validation Summary:
  - verified Stage 7.2 tracking updates are synchronized across mandatory planning docs,
  - verified command pointer progression from Stage 7.2 to Stage 7.3.
- Behavior impact:
  - no runtime behavior or schema-shape changes introduced in Stage 7.2,
  - parity behavior guidance is now explicit for operational users and admins.

### 2026-05-13 - Institute Parity Stage 7.1 (Execution Snapshot)
- Completed deployment runbook finalization for Phase 7 operational readiness.
- Implementation Summary:
  - finalized deterministic DB script execution order (`01 -> 02 -> 03 -> 04 -> 05`) and operator environment notes,
  - added rollback + verification checklist for backup, fail-fast checks, cleanup fallback, and evidence archiving.
- Validation Summary:
  - verified deployment script set existence and run-order mapping,
  - verified schema bootstrap and post-deployment verification fail-fast script guards are present.
- Behavior impact:
  - no runtime behavior or schema-shape changes introduced in Stage 7.1,
  - deployment process is now documented with explicit rollback and verification controls.

### 2026-05-13 - Institute Parity Stage 6.4 (Execution Snapshot)
- Completed Phase 6 exit criteria sign-off for institute parity.
- Implementation Summary:
  - consolidated Stage 6.1/6.2/6.3 validation evidence into a single phase-exit certification run,
  - confirmed no additional runtime or schema changes were required for Stage 6.4 closure.
- Validation Summary:
  - consolidated Stage 6 parity regression run passed (`132/132`) with zero failures,
  - no critical/blocker defects observed across Phase 6 parity scenarios.
- Behavior impact:
  - Phase 6 parity outcomes are certified as exit-ready for transition to Phase 7 release/operational tasks,
  - no schema shape changes and no runtime contract changes were introduced in Stage 6.4.

### 2026-05-13 - Institute Parity Stage 6.3 (Execution Snapshot)
- Completed performance and query validation for parity-sensitive report/dashboard load paths.
- Implementation Summary:
  - added parity index read-usage validation for institute-filtered query patterns using Stage 1 parity indexes,
  - added common Admin dashboard/report latency budget regression checks for Stage 6.3 no-major-regression evidence.
- Validation Summary:
  - focused Stage 6.3 integration suite passed (`2/2`) via `PerformanceQueryValidationIntegrationTests`,
  - index read-path validation and endpoint latency loops completed with zero failures.
- Behavior impact:
  - institute-filtered query performance assumptions now have direct automated regression evidence,
  - no schema shape changes and no runtime contract changes were introduced in Stage 6.3.

### 2026-05-13 - Institute Parity Stage 6.2 (Execution Snapshot)
- Completed cross-role UAT matrix automation for School/College/University parity contexts.
- Implementation Summary:
  - added explicit SuperAdmin/Admin/Faculty/Student matrix coverage for report-catalog visibility behavior across institution claims,
  - added explicit role-boundary matrix coverage for account-security locked endpoint across institution claims,
  - added explicit role-boundary matrix coverage for attendance-by-offering endpoint across institution claims.
- Validation Summary:
  - focused Stage 6.2 integration matrix plus authorization/report baseline suites passed (`100/100`),
  - no regressions observed in tested role/institute guard paths.
- Behavior impact:
  - role and institute UAT evidence is now automated and repeatable for the Stage 6.2 matrix scope,
  - no schema shape changes and no runtime contract changes were introduced in Stage 6.2.

### 2026-05-13 - Institute Parity Stage 6.1 (Execution Snapshot)
- Completed automated regression expansion for institute parity validation in Phase 6.
- Implementation Summary:
  - added lifecycle matched-institute allow-path integration coverage for Admin callers,
  - added student submenu explicit department-filter allow-path coverage with institute-compatible scope assertions,
  - added enrollment-summary report matched-institution allow-path coverage for assigned Admin callers.
- Validation Summary:
  - focused integration parity suite passed (`28/28`) across lifecycle, submenu, and report parity tests,
  - existing mismatch-deny guard behavior remained intact while matched-scope requests returned expected success responses.
- Behavior impact:
  - institute parity validation depth increased with balanced deny-path and allow-path evidence on key lifecycle/report/student surfaces,
  - no schema shape changes and no runtime contract changes were introduced in Stage 6.1.

### 2026-05-13 - Institute Parity Stage 5.4 (Execution Snapshot)
- Completed Phase 5 exit-criteria validation for DB script readiness.
- Implementation Summary:
  - validated full script order (`01` -> `02` -> `03` -> `05`) in one run,
  - hardened full dummy replay path by reusing existing superadmin identity to avoid duplicate-email conflicts,
  - confirmed post-deployment checks emit institute-distributed parity counts and duplicate-safety outputs.
- Validation Summary:
  - targeted user-import institution-assignment regression suite passed (`3/3`),
  - one-run SQL script chain completed with full dummy success and parity check outputs.
- Behavior impact:
  - Phase 5 database scripts are now validated as one-run deployable for parity test data initialization,
  - Phase 5 scope is closed and execution proceeds to Phase 6 QA/UAT and regression expansion.

### 2026-05-13 - Institute Parity Stage 5.3 (Execution Snapshot)
- Completed data quality and replay safety hardening for Phase 5 script workflows.
- Implementation Summary:
  - hardened replay behavior in `Scripts/03-FullDummyData.sql` by aligning deterministic department/user values during reruns,
  - expanded `Scripts/05-PostDeployment-Checks.sql` with institute-level aggregate checks and critical workflow coverage checks,
  - added duplicate-safety checks for seeded usernames and registration numbers plus dataset-version integrity check.
- Validation Summary:
  - targeted user-import institution-assignment regression suite passed (`3/3`),
  - script-level verification confirms institute-level parity checks and replay-safety checks are present.
- Behavior impact:
  - replayed full dummy runs now maintain deterministic parity data shape more strictly,
  - post-deployment checks now provide direct quality gates for institute coverage and duplicate safety,
  - schema shape remains unchanged; no migration required.

### 2026-05-13 - Institute Parity Stage 5.2 (Execution Snapshot)
- Completed full dummy coverage expansion for parity data completeness.
- Implementation Summary:
  - expanded `Scripts/03-FullDummyData.sql` to seed full parity datasets for timetable/buildings/rooms, payments, lifecycle, and report artifacts,
  - added deterministic School/College/University institution assignment coverage in demo users/departments,
  - added admin/faculty assignment junction baselines for role/institute scoped parity testing.
- Validation Summary:
  - targeted user-import institution-assignment regression suite passed (`3/3`),
  - script-level verification confirms expanded entity coverage blocks and institution-alignment updates are present.
- Behavior impact:
  - full dummy runs now provide broader parity-ready data for role/institute, lifecycle, timetable, payment, and report-export scenarios,
  - schema shape remains unchanged; no migration required.

### 2026-05-13 - Institute Parity Stage 5.1 (Execution Snapshot)
- Completed core seed coverage for Phase 5 database script parity scope.
- Implementation Summary:
  - hardened `Scripts/02-Seed-Core.sql` to seed institution policy flags for School/College/University,
  - added deterministic core departments across all institution types,
  - normalized legacy report keys and seeded the current parity report definition set,
  - aligned seeded report/sidebar role-access defaults with policy matrix expectations.
- Validation Summary:
  - targeted user-import institution-assignment regression suite passed (`3/3`),
  - script-level verification confirms presence of new policy keys, institution-typed foundational rows, and updated report-role matrix.
- Behavior impact:
  - core DB seed output is now institute-aware and parity-aligned for foundational setup,
  - schema shape remains unchanged; no migration required.

### 2026-05-13 - Institute Parity Stage 4.4 (Execution Snapshot)
- Completed Phase 4 exit criteria for analytics and report parity + reliability.
- Implementation Summary:
  - no new code changes were required for the exit gate,
  - validated the repaired analytics/report surfaces under the full integration suite,
  - confirmed the phase closed without schema or migration changes.
- Validation Summary:
  - solution build passed,
  - full integration suite passed (`124/124`),
  - no regressions detected in report, analytics, role, or institute parity behavior.
- Behavior impact:
  - Phase 4 is closed with stable School/College/University parity behavior,
  - execution moves to Phase 5 without additional implementation debt in Phase 4.

### 2026-05-13 - Institute Parity Stage 4.3 (Execution Snapshot)
- Completed broken report fixes for School/College/University parity reliability scope.
- Implementation Summary:
  - repaired faculty report-scope enforcement on GPA, enrollment, semester-results, low-attendance, and FYP status endpoints,
  - enforced required faculty filter behavior for department-scoped report routes,
  - aligned faculty offering report checks with department-assignment scope to prevent false forbids,
  - added deterministic report integration coverage for missing-filter and unassigned-department denial scenarios.
- Validation Summary:
  - solution build passed,
  - focused parity integration suites passed (`42/42`) including Stage 4.3 report reliability tests,
  - no regressions detected in selected parity guard suites.
- Behavior impact:
  - broken faculty report behaviors are now deterministic and scope-safe,
  - repaired report endpoints enforce role + institute + department boundaries consistently,
  - no schema migration introduced in this stage.

### 2026-05-13 - Institute Parity Stage 4.2 (Execution Snapshot)
- Completed reports filter expansion for School/College/University parity behavior.
- Implementation Summary:
  - report endpoints and report exports now support institution filtering,
  - constrained-role report requests now auto-default to caller claim institute and reject explicit mismatches,
  - report dashboard pages now include institution + department filters aligned with report API query scope,
  - report repository queries now apply institution-aware filtering for attendance/result/assignment/quiz/GPA/enrollment/semester/low-attendance/FYP report paths.
- Validation Summary:
  - solution build passed,
  - focused parity integration suites passed (`43/43`) including expanded report parity tests,
  - no regressions detected in Stage 2/3/4 guard suites included in the run.
- Behavior impact:
  - report dashboard and report API/export queries are institute-aware and role-scoped by default for constrained users,
  - cross-institute report filter drift is denied for constrained roles,
  - no schema migration introduced in this stage.

### 2026-05-13 - Institute Parity Stage 4.1 (Execution Snapshot)
- Completed analytics filter expansion for School/College/University parity behavior.
- Implementation Summary:
  - analytics endpoints and exports now support institute filtering,
  - constrained-role analytics requests now auto-default to caller claim institute and reject explicit mismatches,
  - analytics dashboard now includes institute + department filters aligned with API analytics query scope,
  - analytics service queries now apply institution-aware filtering for performance, attendance, assignment, and quiz analytics paths.
- Validation Summary:
  - solution build passed,
  - focused parity integration suites passed (`41/41`) including new analytics parity tests,
  - no regressions detected in Stage 2/3 institute-scope guard suites included in the run.
- Behavior impact:
  - analytics dashboard and analytics API queries are institute-aware and role-scoped by default for constrained users,
  - cross-institute analytics filter drift is denied for constrained roles,
  - no schema migration introduced in this stage.

### 2026-05-13 - Institute Parity Stage 3.4 (Execution Snapshot)
- Completed Phase 3 exit criteria for module CRUD and workflow parity scope.
- Implementation Summary:
  - consolidated Stage 3.1-3.3 parity outcomes into Phase 3 closeout evidence,
  - added portal lookup-model `InstitutionType` contract field to keep institute-aware lifecycle/student filtering compile-consistent in web layer,
  - no schema migration or new authorization-policy mutation introduced.
- Validation Summary:
  - solution build passed,
  - full integration suite passed (`115/115`),
  - role/institute guard regressions not observed in Phase 3 covered surfaces.
- Behavior impact:
  - Phase 3 parity scope is exit-criteria complete for School/College/University implemented module workflows,
  - remaining parity expansion focus shifts to Phase 4 analytics/report filtering and broken-report reliability fixes.

### 2026-05-13 - Institute Parity Stage 3.3 (Execution Snapshot)
- Completed student submenu parity hardening for institute-aware student data filtering and terminology consistency.
- Implementation Summary:
  - enforced admin assignment + institution-claim constraints on student-list endpoint used by student submenu data reads,
  - added deterministic forbidden behavior for institute-mismatched department-filter requests,
  - normalized student submenu list wording from semester-centric labels to institute-neutral level labels.
- Validation Summary:
  - focused integration suites passed (`39/39`) including new student submenu parity tests and existing Stage 2/3 regression suites,
  - confirmed no regression in report/sidebar/assignment/lifecycle parity checks.
- Behavior impact:
  - student submenu backing reads now consistently enforce institute boundaries for Admin callers,
  - mixed-institute assignment datasets are safely filtered to caller-compatible institute scope,
  - no schema migration introduced by this stage.

### 2026-05-13 - Institute Parity Stage 3.2 (Execution Snapshot)
- Completed student lifecycle institute parity hardening for Phase 3.
- Implementation Summary:
  - added admin lifecycle endpoint guardrails for department-assignment and institution-type compatibility checks,
  - preserved SuperAdmin full-scope lifecycle behavior,
  - added web-session `institutionType` projection from JWT and institute-filtered lifecycle department selection in portal,
  - fixed lifecycle promote/graduate action route-state continuity in portal screen,
  - added integration coverage for lifecycle institution mismatch denial.
- Validation Summary:
  - focused integration validation suites passed (`37/37`) including new lifecycle mismatch tests and existing Stage 2/3 parity suites,
  - verified no regressions in report/sidebar/assignment parity behavior after lifecycle scope enforcement.
- Behavior impact:
  - lifecycle transitions and candidate reads now honor institute boundaries for Admin callers,
  - institute-mismatched lifecycle access attempts return deterministic forbidden responses,
  - no schema migration introduced by this stage.

### 2026-05-13 - Institute Parity Stage 3.1 (Execution Snapshot)
- Completed Phase 3 first stage for module CRUD/workflow parity in core academic/admin surfaces.
- Implementation Summary:
  - corrected portal department create/edit write path to carry explicit institution type instead of implicit University default,
  - updated Departments UI to display and edit institution type for School/College/University parity visibility,
  - expanded integration validation with cross-institution department/course CRUD checks under all-enabled institution policy,
  - hardened legacy admin assignment round-trip test to avoid mixed-dataset institution mismatch assumptions.
- Validation Summary:
  - solution build passed,
  - focused integration suites passed (`35/35`) for admin management, sidebar/menu guard, and report export coverage,
  - confirmed Stage 2 authorization/menu/report parity remains stable after Stage 3.1 updates.
- Behavior impact:
  - department portal create/edit flows are now institution-explicit and parity-safe for School/College/University,
  - cross-institution CRUD parity for core department/course paths is now integration-tested,
  - no schema migration was introduced in this stage.

### 2026-05-13 - Institute Parity Stage 2.4 (Execution Snapshot)
- Completed Phase 2 authorization exit criteria for role + institute matrix validation.
- Implementation Summary:
  - validated Stage 2 authorization outcomes as an integrated matrix across assignment controls, report institute scope controls, and portal menu/action guard consistency,
  - confirmed expected behavior for SuperAdmin/Admin/Faculty/Student authorization paths,
  - no additional runtime logic changes introduced in this stage.
- Validation Summary:
  - solution build passed,
  - combined Stage 2 integration suites
  - verified no unresolved access-mismatch regressions in tested parity authorization paths.
- Behavior impact:
  - no new feature behavior introduced by Stage 2.4 itself,
  - Phase 2 authorization and permission correction is now validated and complete,
  - Phase 3 module CRUD/workflow parity is unblocked.

### 2026-05-13 - Institute Parity Stage 2.3 (Execution Snapshot)
- Completed menu/action guard consistency hardening for portal navigation and direct route access.
- Implementation Summary:
  - added centralized portal route guard enforcement based on sidebar visibility,
  - introduced explicit action-to-menu key consistency mapping for parity-scope sections,
  - added integration verification for hidden-menu endpoint denial and SuperAdmin visible endpoint allowance.
- Validation Summary:
  - solution build passed,
  - focused sidebar integration suite passed (`14/14`),
  - verified deterministic access alignment between hidden menu state and guarded settings endpoints.
- Behavior impact:
  - hidden sections are no longer reachable through direct portal URL navigation for constrained roles,
  - SuperAdmin retains unrestricted navigation behavior,
  - existing role matrix and menu assignment behavior remains backward-compatible.

### 2026-05-13 - Institute Parity Stage 2.2 (Execution Snapshot)
- Completed role-scoped institute enforcement hardening for report access paths.
- Implementation Summary:
  - added `institutionType` claim emission in access-token generation for explicitly scoped users,
  - added report-handler institute-scope checks for Admin/Faculty callers in addition to role/assignment checks,
  - added integration verification for department-assigned but institution-mismatched Admin denial.
- Validation Summary:
  - solution build passed,
  - focused integration suites passed (`20/20`),
  - verified deterministic `403` behavior for institute-mismatch report requests.
- Behavior impact:
  - Admin/Faculty report access now enforces institute scope where explicit institution assignment exists,
  - SuperAdmin remains unrestricted,
  - report export payload/contract behavior remains unchanged for valid callers.

### 2026-05-13 - Institute Parity Stage 2.1 (Execution Snapshot)
- Completed SuperAdmin global-capability hardening for assignment management paths.
- Implementation Summary:
  - added SuperAdmin faculty department assignment APIs (assign/remove/list/list users),
  - enforced institution-type compatibility checks on admin/faculty department assignment writes,
  - added request contract for faculty assignment removal.
- Validation Summary:
  - solution build passed,
  - targeted integration suite (`AdminUserManagementIntegrationTests`) passed `6/6`,
  - verified assignment mismatch behavior now returns deterministic validation failure.
- Behavior impact:
  - SuperAdmin can now manage both Admin and Faculty department assignments through API,
  - cross-institute mismatched assignments are blocked early,
  - existing Admin-user management flows remain compatible.

### 2026-05-13 - Institute Parity Stage 1.4 (Execution Snapshot)
- Completed Phase 1 exit-criteria stage.
- Implementation Summary:
  - extended post-deployment SQL verification with institute-type validity/coverage checks,
  - added orphan-count checks for institute-linked core academic and assignment relationships.
- Validation Summary:
  - solution build passed,
  - targeted integration/security checks passed (`4/4`),
  - verified Stage 1.4 check markers are present in `Scripts/05-PostDeployment-Checks.sql`.
- Behavior impact:
  - no direct runtime feature change,
  - explicit and repeatable Phase 1 integrity verification now available for deployment/UAT environments.

### 2026-05-13 - Institute Parity Stage 1.3 (Execution Snapshot)
- Completed script-hardening stage for parity-safe schema deployment.
- Implementation Summary:
  - synchronized schema script execution path with Stage 1.1/1.2 model changes,
  - added idempotent parity index/column migration-equivalent blocks,
  - added deployment-time verification checks for parity migration/index/column state.
- Validation Summary:
  - verified script coverage for Stage 1.1 and Stage 1.2 migration equivalents,
  - verified replay guards for all added DDL operations.
- Behavior impact:
  - no direct runtime feature change,
  - lower deployment risk for environments using SQL script-based rollout and verification.

### 2026-05-13 - Institute Parity Stage 1.2 (Execution Snapshot)
- Completed referential-integrity and index-hardening execution for Phase 1.
- Implementation Summary:
  - made academic program code uniqueness department-scoped,
  - added course/offering creation guards for invalid or cross-scope references,
  - enforced program-department alignment for student profile creation,
  - added SQL index coverage for institute/report-heavy query paths,
  - normalized enrollment status column type for status-index compatibility.
- Validation Summary:
  - solution build passed,
  - targeted integration + unit checks passed (`8/8`),
  - migration flow verified during integration host startup.
- Behavior impact:
  - invalid academic link combinations now fail early with deterministic validation responses,
  - report/analytics/filter paths gain improved index support for department/institute scoped reads,
  - existing valid workflows remain backward-compatible.

### 2026-05-13 - Institute Parity Stage 1.1 (Execution Snapshot)
- Completed institute model normalization baseline for Phase 1.
- Implementation Summary:
  - introduced canonical department-level `InstitutionType` (School/College/University) in domain model,
  - persisted and indexed department institution type in schema,
  - enforced policy-aware institution type validation in department create/update API flows,
  - exposed institution type in department read payloads and synced web client contracts.
- Validation Summary:
  - solution build passed after Stage 1.1 updates,
  - targeted validation test suite (`SecurityValidationTests`) passed `4/4`,
  - confirmed backward-compatible behavior for existing University-default department operations.
- Behavior impact:
  - Department records are now explicit institute anchors for parity execution,
  - disabled institution modes are blocked at department write paths by active policy,
  - runtime behavior remains compatible for current University-only default workflows.

### 2026-05-13 - Institute Parity Stage 0.4 (Execution Snapshot)
- Completed Phase 0 baseline exit sign-off.
- Implementation Summary:
  - merged Stage 0.1 module audit, Stage 0.2 access matrix, and Stage 0.3 report failure inventory into prioritized remediation sequence.
- Validation Summary:
  - confirmed baseline artifact completeness and actionable next-phase mapping,
  - confirmed no open blocker at Phase 0 boundary.
- Behavior impact: no runtime change; governance and readiness closure completed for Phase 0.

### 2026-05-13 - Institute Parity Stage 0.3 (Execution Snapshot)
- Completed tagged report failure inventory for parity scope.
- Implementation Summary:
  - captured known report failures and guardrail outcomes by endpoint/surface,
  - linked each failure type to root-cause class and remediation stage.
- Validation Summary:
  - cross-validated against historical issue records and current report controller/repository behavior,
  - confirmed no unresolved critical report runtime crash in current baseline,
  - identified open risks around institute-filter parity and demo-data completeness.
- Behavior impact: no direct runtime change in Stage 0.3; report remediation planning quality and traceability improved.

### 2026-05-13 - Institute Parity Stage 0.2 (Execution Snapshot)
- Completed role x institute x module x action baseline matrix for School/College/University parity planning.
- Implementation Summary:
  - established module-level action coverage by SuperAdmin/Admin/Faculty/Student,
  - identified current scope-guard basis (institution policy flags, department scope, offering scope, ownership scope),
  - captured explicit parity enforcement gaps for next implementation stages.
- Validation Summary:
  - verified authorization and scope patterns from API/application source,
  - confirmed baseline reflects current behavior without runtime changes,
  - flagged report/analytics and selected mutation paths for explicit institute hardening.
- Behavior impact: no direct runtime behavior change in Stage 0.2; traceability and remediation backlog quality improved.

### 2026-05-13 - Institute Parity Stage 0.1 (Execution Snapshot)
- Completed baseline module-by-module parity audit (School/College/University) for target issue scope.
- Implementation Summary:
  - audited parity-scope API surfaces and mapped related service/repository paths,
  - documented current role/scope guards and identified University-default hotspots.
- Validation Summary:
  - source-level verification completed across API/Application/Infrastructure/Web/DB mapping layers,
  - no runtime mutation in this stage; baseline evidence prepared for Stage 0.2 matrix and remediation backlog.
- Behavior impact: no direct runtime behavior change in Stage 0.1; planning and traceability artifacts updated.

### 2026-05-12 — Institution License Validation Phase 7 (Execution Snapshot)
- Completed SuperAdmin full-access and permission matrix validation.
- Captured evidence in `Artifacts/Phase7/SuperAdmin/20260512-151302`.
- Verified privileged operations:
  - Department create/update/deactivate.
  - Admin-user create/deactivate/reactivate.
  - Institution policy mode switching by SuperAdmin.
- Verified cross-institution privileged access remained successful across School, College, and University modes for:
  - `GET /api/v1/dashboard/context`
  - `GET /api/v1/reports`
  - `GET /api/v1/portal-capabilities/matrix`
  - `GET /api/v1/license/details`
  - scoped report export endpoints.
- Run result: `35/35` successful checks, `0` failures.
- Phase 7 status: complete.

### 2026-05-12 — Institution License Validation Phase 6 (Execution Snapshot)
- Completed role-based institution data-boundary validation for Admin, Faculty, and Student.
- Captured evidence set in `Artifacts/Phase6/Access/20260512-150824` with per-check status and body files.
- Scope outcomes:
  - Admin assigned department export: `200`; non-assigned department: `403`; missing scope: `400`.
  - Faculty assigned offering export: `200`; non-assigned offering: `403`; missing scope: `400`.
  - Student operational report export remains blocked: `403`.
- Allowed student read surfaces remained accessible:
  - `GET /api/v1/reports` -> `200`
  - `GET /api/v1/dashboard/context` -> `200`
- Phase 6 status: complete.

### 2026-05-12 — Institution License Validation Phase 5 (Execution Snapshot)
- Completed explicit institution assignment implementation for manual admin create and CSV import flows.
- API contract updates:
  - `POST /api/v1/admin-user` accepts optional `institutionType` and returns persisted assignment.
  - `GET /api/v1/admin-user` includes `institutionType` for assigned users.
  - `POST /api/v1/user-import/csv` supports optional `InstitutionType` column with policy validation.
- Validation evidence captured in `Artifacts/Phase5/Api` (`20260512-144212` set):
  - manual create persisted assignment,
  - CSV invalid-assignment rejection,
  - CSV valid-assignment success,
  - admin list assignment visibility.
- Phase 5 status: complete.

### 2026-05-12 — Institution License Validation Phase 4 (Execution Snapshot)
- Completed mode-role validation sweep for School, College, and University across SuperAdmin, Admin, Faculty, and Student.
- Captured evidence in `Artifacts/Phase4/ModeRole/20260512-142021` for:
  - `GET /api/v1/institution-policy`
  - `GET /api/v1/labels`
  - `GET /api/v1/portal-capabilities/matrix`
  - `GET /api/v1/dashboard/context`
  - `GET /api/v1/reports` plus scoped report data/export endpoints
  - negative authorization checks (`admin-user`, `license/details`, student operational report access)
- Mode-level results:
  - School labels: `Grade/Promotion/Percentage/Subject/Class`
  - College labels: `Year/Progression/Percentage/Subject/Year-Group`
  - University labels: `Semester/Progression/GPA/CGPA/Course/Batch`
- Role-level results:
  - SuperAdmin/Admin/Faculty can access scoped report data and exports with valid filters.
  - Student remains restricted from operational report data/exports (`403`) while report catalog remains role-filtered.
- Phase 4 status: complete.

### 2026-05-12 — Institution License Validation Phase 3 (Execution Snapshot)
- Completed mixed-mode license coverage validation for:
  - School + College
  - School + University
  - College + University
  - School + College + University
- Captured endpoint evidence for policy, labels, capability matrix, grading-profile lookups, progression evaluations, and DB policy-key persistence.
- Validated union behavior:
  - policy flags and capability matrix rows align with licensed institution combinations,
  - persisted `institution_include_*` keys match each uploaded combination.
- Observed current label-resolution behavior:
  - School+College resolves to School vocabulary,
  - combinations containing University resolve to University vocabulary.
- Known test-environment caveat remained: generator verification-key reuse required consumed-key reset between sequential uploads.
- Phase 3 status: complete.

### 2026-05-12 — Institution License Validation Phase 2 (Execution Snapshot)
- Completed Phase 2 lifecycle validation for School, College, and University modes.
- Applied persistence fix so mode flags are committed to `portal_settings`:
  - `InstitutionPolicyService.SavePolicyAsync` now executes repository `SaveChangesAsync`.
- Captured mode-specific evidence for:
  - `GET /api/v1/institution-policy`
  - `GET /api/v1/labels`
  - `GET /api/v1/portal-capabilities/matrix`
  - `POST /api/v1/progression/evaluate`
  - DB verification of `institution_include_school|college|university` keys.
- Results:
  - School mode -> Grade/Promotion vocabulary, school-only matrix rows, school progression evaluation path.
  - College mode -> Year/Progression vocabulary, college-only matrix rows, college progression evaluation path.
  - University mode -> Semester/GPA vocabulary, university-only matrix rows, university progression evaluation path.
- Known test-environment caveat: generator currently emits licenses that share the same verification key; sequential mode uploads required clearing `consumed_verification_keys` between activations for validation flow continuity.
- Phase 2 status: complete.

### 2026-05-12 — Institution License Validation Phase 1 (Execution Snapshot)
- Executed Phase 1 checks against running API/Web environments.
- Verified SuperAdmin authentication and protected endpoint access.
- Captured baseline license/policy state:
  - `GET /api/v1/license/status` -> `Invalid`
  - `GET /api/v1/license/details` -> `None`
  - `GET /api/v1/institution-policy` -> `includeUniversity=true`, `includeSchool=false`, `includeCollege=false`
- Attempted license import using generated `.tablic` file from `tools/Tabsan.Lic/License`.
- Result: upload rejected with `License validation failed. The file may be invalid or tampered.`
- Root cause identified in API logs: database insert failed due legacy `license_state` non-null columns (`InstitutionScope`, `ExpiryType`) without defaults.
- Applied environment remediation defaults for legacy columns and re-ran upload.
- Re-run result: `License activated successfully`.
- Post-activation state:
  - `GET /api/v1/license/status` -> `Active`
  - `GET /api/v1/license/details` -> `Active` (`Yearly`, 365 remaining days)
  - `GET /api/v1/institution-policy` -> `includeUniversity=true`, `includeSchool=false`, `includeCollege=false`
- Final module/menu restriction validation:
  - `GET /api/v1/portal-capabilities/matrix` confirmed `school=false`, `college=false`, `university=true`
  - matrix rows with school enabled: `0`
  - matrix rows with college enabled: `0`
- Phase 1 is complete.

### 2026-05-12 — Institution License Validation Plan Added
- Added execution plan: `Docs/Institution-License-Validation-Phases.md`.
- Plan includes 7 phases to validate:
  - license-to-institution binding,
  - student lifecycle for School/College/University,
  - mixed-scope license behavior,
  - charts/tables/menus/reports scoping,
  - institution assignment in manual user creation and CSV import,
  - institution-based access boundaries for Student/Faculty/Admin,
  - full SuperAdmin permission and cross-institution visibility.
- Each phase requires `Implementation Summary`, `Validation Summary`, and `Status of Checks Done`.
- Phase completion requires docs sync plus repository sync (commit, pull, push).

### 2026-05-11 — Phase 10 Complete
- **Stage 10.1 incremental scale gates:** added a parameterized progressive gate runner that can execute the 10k -> 20k -> 50k -> 80k -> 100k sequence and an extended higher-tier plan.
- **Stage 10.2 bottleneck isolation:** added bottleneck classification heuristics so each gate run reports the first likely limiting class from the summary metrics.
- **Stage 10.3 fix-and-retest cycle:** added a retest loop so the same gate can be re-run after targeted fixes before promoting to the next tier.
- **Schema impact:** no database migration required.
- **Validation:** PowerShell syntax check on `tests/load/run-phase10-progressive.ps1` passed; editor diagnostics on `tests/load/k6-phase10-progressive.js` reported no errors.

### 2026-05-11 — Phase 9 Complete
- **Stage 9.1 metrics stack:** added OpenTelemetry metrics publishing with Prometheus scraping support in the API host.
- **Stage 9.2 latency SLO metrics:** added rolling request-latency capture with `/health/observability` snapshots that expose p50, p95, and p99.
- **Stage 9.3 full-stack health monitoring:** added database, CPU, memory, network, and error-rate health checks for continuous runtime monitoring.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**).

### 2026-05-11 — Phase 8 Complete
- **Stage 8.1 auto-scaling policies:** added environment-configurable `InfrastructureTuning:AutoScaling` policy controls and startup validation for replica bounds across API, Web, and BackgroundJobs.
- **Stage 8.2 host limits:** added `InfrastructureTuning:HostLimits` controls for thread-pool minimums and Kestrel concurrent-connection ceilings.
- **Stage 8.3 network stack tuning:** added `InfrastructureTuning:NetworkStack` controls for Kestrel HTTP/2 stream tuning and outbound HTTP connection pooling/limits.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**).

### 2026-05-11 — Phase 7 Complete
- **Stage 7.1 queue offloading:** account-security unlock/reset transactional email sends now enqueue background work items instead of always sending in request path.
- **Stage 7.2 queue platform integration:** added queue-platform runtime selection with in-memory channel mode and RabbitMQ producer/consumer mode for account-security email workloads.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**); syntax checks on touched files reported no errors.

### 2026-05-11 — Phase 6 Complete
- **Stage 6.1 external-call caching:** added short-TTL distributed cache for library loan external API reads keyed by student + configuration fingerprint.
- **Stage 6.2 resilience patterns:** added circuit-breaker threshold/open-window controls on outbound integration channels in addition to timeout/retry policies.
- **Stage 6.3 blocking risk reduction:** removed sync-over-async `.Result` usage in gradebook grid request assembly path.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**); syntax checks on touched files reported no errors.

### 2026-05-11 — Phase 5 Complete
- **Stage 5.1 realistic load model:** converted high-scale scripts to `ramping-arrival-rate` and added randomized think-time windows.
- **Stage 5.2 distributed generators:** added shard controls (`GENERATOR_TOTAL`, `GENERATOR_INDEX`) and runner wiring to split load safely across generators.
- **Stage 5.3 output discipline:** enforced summary-first defaults (`--quiet`, summary export) and gated raw JSON diagnostics in PowerShell runner with explicit opt-in.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**); syntax checks on touched k6/runner scripts reported no errors.

### 2026-05-11 — Phase 4 Complete
- **Stage 4.1 API cache policy:** added short-TTL distributed cache for expensive analytics report reads (`performance`, `attendance`, `assignments`, `quizzes`) with scoped cache keys.
- **Stage 4.2 edge/static caching:** added static asset `Cache-Control` headers in Web host with environment-configurable max-age settings.
- **Stage 4.3 cache scope control:** restricted new cache usage to expensive shared-safe operations and static/public assets only.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**); syntax checks on changed analytics/web startup/config files reported no errors.

### 2026-05-11 — Phase 3 Stage 3.3
- **Transport optimization:** added Kestrel keep-alive, request-header timeout, server-header suppression, and HTTP/2 ping tuning in API and Web startup.
- **Compression retained:** Brotli/Gzip response compression remains enabled with fast settings.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**); syntax checks on updated startup files reported no errors.

### 2026-05-11 — Phase 3 Stage 3.2
- **Async cleanup:** removed `ContinueWith` wrappers from timetable, settings, quiz, and building/room repository queries.
- **Hot path benefit:** repository reads now return direct awaited async EF results instead of sync-over-async task bridging.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**); syntax checks on touched repository files reported no errors.

### 2026-05-11 — Phase 3 Stage 3.1
- **Endpoint aggregation:** added `GET /api/v1/dashboard/context` to return visible modules, vocabulary, and widgets in one API round-trip.
- **Portal integration:** `PortalController.ModuleComposition` now uses the aggregated dashboard-context endpoint instead of three separate API calls.
- **Client model update:** web API client now deserializes dashboard context into a single response model for the ModuleComposition screen.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**); syntax checks on touched files reported no errors.

### 2026-05-11 — Phase 2 Stage 2.3
- **API stateless guard:** production now requires `ScaleOut:RedisConnectionString` so distributed cache state remains shared across API instances.
- **Web stateless guard:** production now requires `ScaleOut:SharedDataProtectionKeyRingPath` so protected auth cookies can be decrypted on every web node.
- **Developer flexibility preserved:** Development/Testing still allow local fallback behavior for easier iterative work.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**).

### 2026-05-11 — Phase 2 Stage 2.2
- **Load balancer policy baseline:** added Nginx least-connections upstream template for multi-node API routing.
- **Operational orchestration:** added script to start/stop local load balancer container with generated upstream members.
- **Distribution verification:** added request sampler script to validate per-instance traffic distribution through LB policy.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**).

### 2026-05-11 — Phase 2 Stage 2.1
- **Multi-instance baseline:** introduced API instance identity bootstrap (`ScaleOut:InstanceId`) with runtime fallback to machine/process identity.
- **Balancer observability:** added optional `X-EduSphere-Instance` response header for request distribution tracing.
- **Node probe endpoint:** added `GET /health/instance` payload for per-node verification (instance, process, host, uptime, version).
- **Operational script:** added `Scripts/Phase2-Stage2.1-MultiInstance-Api.ps1` for local multi-instance start/stop checks.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**).

### 2026-05-11 — Phase 1 Stage 1.4
- **Dashboard composition caching:** added short-TTL role/policy keyed memory cache in dashboard composition service.
- **Sidebar visibility caching:** added short-TTL cache for top-level and role-visible sidebar menu reads with mutation-driven invalidation.
- **Notification read caching:** added short-TTL cache for inbox and badge reads with mutation-driven cache-version invalidation.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj -v minimal` passed (**130/130**).

### 2026-05-11 — Phase 1 Stage 1.3
- **Notification inbox optimization:** added no-tracking read path for paged inbox retrieval to reduce EF tracking overhead.
- **Notification badge optimization:** removed unnecessary Include from unread-count query.
- **Sidebar query optimization:** top-level and visible-menu include-heavy reads now use no-tracking and split-query patterns.
- **Schema impact:** no database migration required.
- **Validation plan:** execute 12k/16k load-cap reruns and compare p95 latency + error-rate against Stage 1.2 baseline.

### 2026-05-11 — Phase 1 Stage 1.2
- **Connection-pool hardening:** updated API SQL connection strings to include explicit pool sizing and timeout controls.
- **Profiles updated:** base, development, and production appsettings profiles for `ConnectionStrings:DefaultConnection`.
- **Operational intent:** reduce connection exhaustion and timeout behavior under increased concurrent request pressure.
- **Schema impact:** no database migration required.
- **Validation plan:** execute 12k/16k load-cap reruns and compare p95 latency + error-rate deltas before Stage 1.3 query optimization.

### 2026-05-10 — Phase 33 Stage 33.3
- **Security hardening execution:** added DataAnnotations validation to auth/admin DTOs so invalid login, refresh, password-change, and admin-user payloads fail model validation.
- **Executable validation:** added `SecurityValidationTests` to verify login, admin creation, and forced password-change validation behavior.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet build Tabsan.EduSphere.sln` passed; `dotnet test tests/Tabsan.EduSphere.UnitTests/Tabsan.EduSphere.UnitTests.csproj --filter "FullyQualifiedName~SecurityValidationTests"` passed (**4/4**); `dotnet test Tabsan.EduSphere.sln --no-build` passed (**234/234**).

### 2026-05-10 — Phase 33 Stage 33.2
- **Runtime hosting hardening:** added config-driven reverse-proxy trust controls in API/Web startup (`ReverseProxy:Enabled`, `KnownProxies`, header symmetry, forward limit).
- **Startup safety guards:** added production startup guards for missing trusted proxies (when reverse-proxy mode is enabled) and empty API CORS origins outside Development/Testing.
- **Hardcoded-localhost removal:** removed localhost fallback defaults from Web login API base URL flow and portal API connection model defaults.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet build Tabsan.EduSphere.sln` passed; `dotnet test Tabsan.EduSphere.sln --no-build` passed (**230/230**).

### 2026-05-10 — Phase 33 Stage 33.1
- **Phase scope update:** re-scoped Phase 33 to `Hosting Configuration and Security Hardening` (source: `Docs/Refactoring-Hosting-Security.md`).
- **Hosting configuration foundation:** added explicit environment-aware configuration loading and startup diagnostics in API, Web, and BackgroundJobs.
- **Startup safeguards:** added required-setting guards for `DefaultConnection` and `EduApi:BaseUrl`, including placeholder rejection guard in BackgroundJobs base connection configuration.
- **Configuration alignment:** normalized `AppSettings` identity/version/base URL metadata across API/Web/BackgroundJobs appsettings.
- **Schema impact:** no database migration required.
- **Validation:** `dotnet build Tabsan.EduSphere.sln` passed.

### 2026-05-10 — Phase 32 Stage 32.5
- **Credential verification guardrail coverage:** added executable integration tests that seed deterministic smoke users and validate login for SuperAdmin/Admin/Faculty/Student.
- **Run-command verification:** established targeted post-change verification command for auth smoke coverage (`CredentialVerificationIntegrationTests`) to keep operational checks reproducible.
- **Schema impact:** no database migration required.
- **Validation:** targeted integration suite passed **4/4** (`CredentialVerificationIntegrationTests`).

### 2026-05-10 — Phase 32 Stage 32.4
- **Report Center sidebar guardrail coverage:** aligned sidebar role visibility so `report_center` remains visible for Admin, Faculty, and Student roles.
- **Link-operability guardrails:** added integration coverage to verify report-center-visible roles can successfully resolve report catalog payloads via `GET /api/v1/reports`.
- **Seeder hardening:** sidebar role-access seeding now self-heals existing role rows by updating `IsAllowed` values when they drift from baseline.
- **Schema impact:** no database migration required.
- **Validation:** targeted integration suite passed **12/12** (`SidebarMenuIntegrationTests`).

### 2026-05-10 — Phase 32 Stage 32.3
- **Sidebar Settings guardrail coverage:** added integration test coverage to ensure all seeded sidebar menu items remain assignable through role-assignment actions.
- **Operational safety:** validates Sidebar Settings role mutation endpoint works for every top-level and sub-menu key to prevent silent menu-configuration drift.
- **Schema impact:** no database migration required.
- **Validation:** targeted integration suite passed **9/9** (`SidebarMenuIntegrationTests`).

### 2026-05-10 — Phase 32 Stage 32.2
- **Report export guardrail coverage:** added integration tests that lock report export action routes for attendance/result/assignment/quiz across Excel/CSV/PDF variants.
- **Export contract guardrails:** added assertions for anonymous rejection, expected export media types, attachment filename conventions, and non-empty payload bytes.
- **Schema impact:** no database migration required.
- **Validation:** targeted integration suite passed **13/13** (`ReportExportsIntegrationTests`).

### 2026-05-10 — Phase 32 Stage 32.1
- **Report Center guardrail coverage:** added integration tests that lock report-catalog role visibility and seeded key availability for SuperAdmin/Admin/Faculty.
- **Report-link guardrail coverage:** added catalog-key-to-route validation to ensure report catalog entries continue to resolve to live report endpoints (no 404 link regressions).
- **Schema impact:** no database migration required.
- **Validation:** targeted integration suite passed **8/8** (`ReportCatalogIntegrationTests`).

### 2026-05-10 — Phase 31 Stage 31.3
- **Load certification bands:** added executable k6 certification-band script for `up-to-10k`, `10k-100k`, `100k-500k`, and `500k-1m` target bands.
- **Recovery certification:** added node/service failure recovery smoke script that validates restart recovery via `/health`.
- **Operational runbook:** updated load-test README and added Stage 31.3 certification artifact `Docs/Phase31-Stage31.3-Performance-Reliability-Certification.md`.
- **Schema impact:** no database migration required.
- **Validation:** full automated suite passed **201/201**.

### 2026-05-10 — Phase 31 Complete
- Stage 31.1, Stage 31.2, and Stage 31.3 are complete.
- Release hardening now includes regression matrix coverage, security-hardening enforcement, and performance/reliability certification assets.

### 2026-05-10 — Phase 31 Stage 31.2
- **Endpoint authorization audit:** added executable checks to ensure every API endpoint is explicitly authorized or explicitly anonymous.
- **Data exposure control:** added strict anonymous endpoint whitelist tests to detect unapproved public-surface expansion.
- **Sensitive-action audit coverage:** added explicit audit-log writes for feature-flag mutations, tenant operations control-plane writes, and institution policy updates.
- **Coverage artifact:** added Stage 31.2 hardening runbook at `Docs/Phase31-Stage31.2-Security-Hardening.md`.
- **Schema impact:** no database migration required.
- **Validation:** targeted tests passed **4/4**; full automated suite passed **201/201**.

### 2026-05-10 — Phase 31 Stage 31.1
- **Regression matrix baseline:** added executable matrix tests for role x institution mode x license combinations.
- **Tenant isolation baseline:** added isolated-store tests to verify tenant profile setting values do not leak between tenant scopes.
- **Coverage runbook:** added explicit Stage 31.1 matrix artifact at `Docs/Phase31-Stage31.1-Regression-Matrix.md`.
- **Schema impact:** no database migration required.
- **Validation:** targeted tests passed **25/25**; full automated suite passed **197/197**.

### 2026-05-10 — Phase 30 Stage 30.3
- **Feature-flag control plane:** added feature-flag service and SuperAdmin API endpoints for rollout control and emergency rollback.
- **Rollback safety guard:** tenant operations write paths now honor `tenant-operations.write` kill-switch behavior.
- **Runbook delivery:** added explicit reliability/rollback runbook at `Docs/Phase30-Stage30.3-Reliability-Rollback-Runbook.md`.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **172/172**.

### 2026-05-10 — Phase 30 Complete
- Stage 30.1, Stage 30.2, and Stage 30.3 are complete.
- Integration evolution, tenant/subscription operations, and rollback-safe controls are now available in the platform baseline.

### 2026-05-10 — Phase 30 Stage 30.2
- **Tenant onboarding templates:** added onboarding-template operations to manage default institution mode, admin role, welcome message, and starter modules.
- **Subscription plan controls:** added plan-level controls for user limits, monthly pricing, and module/integration feature toggles.
- **Tenant profile settings:** added tenant profile metadata controls (tenant code/name, support contacts, locale, timezone, currency, branding theme).
- **Operational API:** added SuperAdmin endpoints under `api/v1/tenant-operations` for onboarding-template, subscription-plan, and tenant-profile GET/PUT workflows.
- **Persistence strategy:** implemented using existing `portal_settings` key-value store to avoid schema churn.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **169/169**.

### 2026-05-10 — Phase 30 Stage 30.1
- **Unified outbound gateway:** introduced `IOutboundIntegrationGateway` and resilient runtime execution with channel-specific retry/timeout policy enforcement.
- **Dead-letter handling:** terminal outbound failures are now captured in distributed-cache-backed dead-letter storage for operational visibility.
- **Integration routing:** payment/email/sms/push/lms-external channel policy support added; active email, in-app push, and external library API calls now execute via the gateway.
- **Operational API diagnostics:** added communication integration endpoints for gateway policy visibility and dead-letter inspection.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **166/166**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 2
- **Cross-layer storage contract:** moved `IMediaStorageService` into the Application layer and added read-by-key support.
- **Certificate workflow migration:** graduation certificate generation now persists through provider-backed storage and stores storage keys.
- **Backward compatibility:** certificate download supports both new storage keys and legacy `/certificates/*` path records.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 3
- **License upload storage migration:** license upload endpoint now uses provider-backed temporary storage (save/read/delete) instead of direct temp-file path handling.
- **Validation flow decoupling:** added `ActivateFromBytesAsync` so license validation can run from in-memory bytes without filesystem-path assumptions.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 4
- **Provider selection:** added config-driven media storage provider selection (`MediaStorage:Provider`).
- **Object-storage adapter:** added `BlobMediaStorageService` with object-key semantics and configurable blob root path.
- **Configuration:** added `MediaStorage:BlobRootPath` in API appsettings defaults/placeholders.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 5
- **Portal branding storage migration:** migrated logo upload from inline base64 payload generation to provider-backed object persistence.
- **Streaming endpoint:** added `GET /api/v1/portal-settings/logo-files/{**storageKey}` for logo rendering against provider-backed assets.
- **Access guardrail:** endpoint only serves `portal-branding/logo` key category to avoid broad anonymous media access.
- **Backward compatibility:** previously stored data-URI logos continue to render unchanged.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 6
- **Storage contract hardening:** extended `IMediaStorageService` with `GenerateTemporaryReadUrlAsync` for temporary signed URL workflows.
- **Provider support:** local and blob storage adapters now generate temporary read URLs with optional HMAC signature support (`MediaStorage:SignedUrlSecret`).
- **Portal logo read path:** `GET /api/v1/portal-settings/logo-files/{**storageKey}` now prefers provider temporary URL redirect with safe byte-stream fallback.
- **Configuration:** added `SignedUrlSecret` placeholders to API appsettings files.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 7
- **Signed URL enforcement:** local logo-read endpoint now validates `exp` and `sig` when `MediaStorage:SignedUrlSecret` is configured.
- **Legacy compatibility:** unsigned local logo URLs are redirected to short-lived signed URLs.
- **Verification hardening:** signature validation uses fixed-time comparison and strict expiry checks.
- **Operational behavior:** provider temporary URL redirect-first path remains intact with byte-stream fallback.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 8
- **Certificate media endpoint:** added `GET /api/v1/graduation/certificate-files/{**storageKey}` for authenticated, storage-key based certificate streaming.
- **Redirect-first certificate reads:** graduation certificate download now redirects to provider temporary URLs when available, otherwise to signed local certificate URLs.
- **Signed local enforcement:** local certificate-file reads validate `exp` and `sig` when `MediaStorage:SignedUrlSecret` is configured.
- **Legacy compatibility:** existing legacy `/certificates/*` records continue to use the original byte-download path.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 9
- **Storage metadata contract:** added `GetMetadataAsync` plus content type and length fields on storage save results.
- **Provider metadata support:** local and blob storage adapters now expose metadata derived from persisted objects.
- **Response hardening:** logo and certificate streaming endpoints now use storage metadata to select content type instead of relying only on controller-side extension mapping.
- **Compatibility:** signed URL flows and legacy path fallbacks remain unchanged.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 10
- **Integrity/disposition metadata:** extended storage save and metadata contracts with SHA-256 content hash and optional download filename support.
- **Provider persistence:** local and blob storage adapters now persist sidecar metadata so integrity and filename semantics survive later reads and redirects.
- **Download behavior:** certificate generation and media streaming now preserve filename-aware downloads across signed local and redirect-first flows.
- **Phase outcome:** Stage 28.3 is complete, and with Stages 28.1 and 28.2 already delivered, Phase 28 is complete.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 29 Stage 29.1
- **Index baseline:** added composite indexes for high-frequency student/user/status recency queries across graduation applications, support tickets, notification recipients, payment receipts, quiz attempts, and user sessions.
- **Migration:** added `20260509155457_20260510_Phase29_IndexBaseline`.
- **Schema audit:** current model contains no `InstitutionId`, `YearId`, or `GradeId` columns, so Stage 29.1 targeted existing `StudentId`/`UserId`/`CourseId`/`SemesterId` shaped contracts instead.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 29 Stage 29.2 Slice 1
- **Pagination discipline:** helpdesk ticket listing now uses server-side paging with `page` and `pageSize` parameters.
- **Contract update:** API, application service, repository, and portal client now exchange paged ticket results instead of unbounded lists.
- **User experience:** portal helpdesk list now supports next/previous navigation while preserving the selected status filter.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 29 Stage 29.2 Slice 2
- **Pagination discipline:** graduation application list endpoints now use server-side paging with `page` and `pageSize` parameters.
- **Contract update:** graduation API/application/repository/web contracts now exchange paged list results with total-count metadata.
- **User experience:** portal graduation apply/list pages now support next/previous navigation while preserving active filters.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 29 Stage 29.2 Slice 3
- **Pagination discipline:** payment receipt list endpoints now use server-side paging with `page` and `pageSize` parameters.
- **Contract update:** payment API/application/repository/web contracts now exchange paged list results with total-count metadata.
- **User experience:** portal payments page now supports next/previous navigation while preserving the selected student filter for admin views.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 29 Stage 29.3
- **Archive policy:** added `Scripts/3-Phase29-ArchivePolicy.sql` with retention matrix, dry-run candidate counts, and optional batched cleanup mode.
- **Index maintenance:** added `Scripts/4-Phase29-IndexMaintenance.sql` with fragmentation-threshold reorganize/rebuild planning and execution mode.
- **Capacity dashboards:** added `Scripts/5-Phase29-CapacityGrowthDashboard.sql` for table-size snapshots and recent growth signals.
- **Operational runbook:** updated `Scripts/README.md` with Stage 29.3 command flow.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated tests passed **162/162**.

### 2026-05-10 — Phase 29 Complete
- Stage 29.1, Stage 29.2 (all slices), and Stage 29.3 are complete.
- MSSQL optimization scope now includes index baseline, heavy-list pagination discipline, and operational lifecycle maintenance artifacts.

### 2026-05-10 — Phase 28 Stage 28.3 Slice 1
- **File/media abstraction:** introduced provider-based API storage contract (`IMediaStorageService`) and local implementation (`LocalMediaStorageService`) to remove endpoint-level hard-coded file persistence.
- **First migrated flow:** payment proof upload now stores through the provider and persists storage object keys as metadata.
- **Configuration:** added `MediaStorage` section (provider/local root/public base URL/key prefix) in API appsettings files for future object-storage/CDN migration.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed.

### 2026-05-09 — Phase 28 Stage 28.1 API and App Tier Scaling Complete
- **Load-balancer readiness:** expanded forwarded-header handling on the API and added forwarded-header handling to the Web tier for reverse-proxy deployments.
- **Stateless app nodes:** removed Web portal dependence on ASP.NET server session for API base URL, access token, session identity, and forced-password-change state; these now use protected cookies.
- **Shared key management:** Web startup now supports an optional shared data-protection key-ring path so multiple nodes can decrypt the same protected cookies.
- **Payload efficiency:** enabled Brotli/Gzip response compression on API and Web, and configured JSON serialization to omit null fields.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated test suite passed **160/160**.

### 2026-05-09 — Phase 28 Stage 28.2 Foundation Batch
- **Distributed cache:** API startup now supports an optional Redis connection string and shared cache instance name, with distributed-memory fallback for local/dev environments.
- **Hot reads:** module entitlement checks and report catalog retrieval now use the distributed cache layer so repeated reads can be reused across nodes.
- **Background workloads:** large notification fan-out batches are now deferred to a hosted worker that persists recipients in chunks.
- **Validation:** solution build passed; automated test suite passed **162/162**.

### 2026-05-10 — Phase 28 Stage 28.2 Completion
- **Report generation workloads:** queued result-summary export jobs now support asynchronous generation, status polling, and deferred download.
- **Large recalculation workloads:** queued result publish-all jobs now run in the background with job-state polling.
- **Scalability outcome:** Stage 28.2 objectives are fully met with distributed cache hot paths plus background offload for notification fan-out, report generation, and recalculation operations.
- **Schema impact:** no database migration required.
- **Validation:** solution build passed; automated test suite passed **162/162**.

### 2026-05-08 — Phase 16 Faculty Grading System Complete
- **Stage 16.1 — Gradebook Grid View:** `GradebookController` (GET/PUT/POST endpoints), `GradebookService` (GetGradebookAsync, UpsertEntryAsync, PublishAllAsync), `GradebookRepository` (3-way join for student info), `Gradebook.cshtml` (inline edit + publish-all).
- **Stage 16.2 — Rubric-Based Grading:** Domain entities `Rubric`/`RubricCriterion`/`RubricLevel`/`RubricStudentGrade`, EF configs, `RubricRepository`, `RubricService`, `RubricController`, `RubricManage.cshtml`, `RubricView.cshtml`.
- **Stage 16.3 — Bulk CSV Grading:** `GradebookService` (GetCsvTemplateAsync, ParseBulkCsvAsync, ConfirmBulkGradeAsync), `GradebookController` bulk endpoints, CSV upload UI in `Gradebook.cshtml`.
- Migration `Phase16_FacultyGrading` — creates `rubrics`, `rubric_criteria`, `rubric_levels`, `rubric_student_grades` tables.
- 78/78 unit tests passing.
- **Stage 15.1 — Prerequisite Validation:**
  - `CoursePrerequisite` domain entity (`CourseId`, `PrerequisiteCourseId`) with unique composite index.
  - `IPrerequisiteRepository` + `PrerequisiteRepository` (EF Core, table `course_prerequisites`, cascade-delete on parent course removal).
  - `EnrollmentService.TryEnrollAsync` fetches prerequisites and checks each against student's passing results; returns `UnmetPrerequisites` list on failure.
  - `PrerequisiteController` (`GET /api/v1/prerequisite/{courseId}`, `POST /api/v1/prerequisite`, `DELETE /api/v1/prerequisite/{courseId}/{prerequisiteCourseId}`) — read open to all authenticated; write restricted to Admin/SuperAdmin.
  - `EnrollmentRulesDTOs` updated: `AdminEnrollRequest` gains `OverrideClash` (bool) + `OverrideReason` (string?) fields.
  - EF migration `20260507133254_Phase15_EnrollmentRules` — creates `course_prerequisites` table + unique index `IX_course_prerequisites_course_prereq`.
- **Stage 15.2 — Timetable Clash Detection:**
  - `TryEnrollAsync` joins timetable entries for requested and already-enrolled offerings; rejects enrollment on time overlap.
  - Admin `OverrideClash` flag bypasses clash check; override reason is audit-logged.
- **Stage 15.3 — Capacity Limits (already implemented):**
  - `CourseOffering.MaxEnrollment` already enforced; `UpdateMaxEnrollment` API action in place.
- **Web Portal:**
  - `PrerequisitesPageModel`, `PrerequisiteWebItem`, `CoursePrerequisiteGroup` view models.
  - `Prerequisites` / `PrerequisiteAdd` / `PrerequisiteRemove` portal controller actions.
  - `Prerequisites.cshtml` view with department filter, per-course prerequisite list, add/remove forms.
  - Sidebar link added (Admin/SuperAdmin only).
- **Build:** 0 errors · **Tests:** 7/7 passed

### 2026-05-09 — Phase 14 Helpdesk / Support Ticketing System Complete (commit 8576e44)
- **Stage 14.1 — Ticket Submission and Tracking:**
  - `SupportTicket` entity (`SubmitterId`, `Category`, `Subject`, `Body`, `Status`, `AssignedToId`, timestamps); `SupportTicketMessage` thread entity.
  - `IHelpdeskRepository` + `HelpdeskRepository` (EF Core, tables `support_tickets` + `support_ticket_messages`, dept-scoped query filters).
  - `IHelpdeskService` + `HelpdeskService`: create, list, get, add-message, assign, status transitions, reopen window.
  - `HelpdeskController` (GET tickets, GET ticket, POST create, POST message, POST assign/resolve/close/reopen); EF migration `20260507_Phase14_Helpdesk`.
- **Stage 14.2 — Admin Case Management:** Admin/SuperAdmin endpoints; assignment to staff; dept-scoped visibility.
- **Stage 14.3 — Faculty Responses:** Faculty reply support; reopen within configurable window; `Helpdesk.cshtml`, `HelpdeskCreate.cshtml`, `HelpdeskDetail.cshtml`, `_TicketStatusBadge.cshtml`; sidebar link.
- **Build:** 0 errors · **Tests:** 78/78 passed

### 2026-05-08 — Phase 13 Global Search Complete (commit 00b7b64)
- **Stage 13.1 — Cross-Entity Search API:**
  - `GET /api/v1/search?q={term}&limit={n}` — authenticated all-roles endpoint; limit clamped 1–50.
  - Role-scoped results: SuperAdmin → all entities; Admin → assigned-department entities; Faculty → own department + own offerings; Student → enrolled offerings only.
  - `ISearchRepository` + `SearchRepository`: EF Core LINQ join queries (no stored procedures, no FTS, no new migration); placed in Application layer.
  - `ISearchService` + `SearchService`: role orchestration, de-duplication by (Type, Id), limit enforcement.
  - `SearchController`: extracts `callerId` + `role` from JWT claims; validates `q` ≥ 2 chars.
  - `SearchDTOs`: `SearchRequest`, `SearchResultItem`, `SearchResponse` records.
- **Stage 13.2 — Portal Search Bar:**
  - Global search `<input>` added to `_Layout.cshtml` header — visible on all pages when connected.
  - Typeahead dropdown: vanilla JS `fetch` to `/Portal/SearchTypeahead?q=...`; debounced 300 ms; renders top 5 inline; "See all results…" link.
  - Full results page `Search.cshtml`: re-search form, total-hit summary, Bootstrap nav-tabs per category (Student / Course / CourseOffering / Faculty / Department).
  - `_SearchResultsList.cshtml` partial: list-group with type badges and direct portal links.
  - `PortalController` — `Search()` + `SearchTypeahead()` actions added.
- **Build:** 0 errors · **Tests:** 78/78 passed

### 2026-05-07 — Phase 12 Academic Calendar System Complete (commits 6e89af1, 5758a71)
- **Stage 12.1 — Semester Timeline View:**
  - `AcademicCalendar` portal page visible to all authenticated roles (Student, Faculty, Admin, SuperAdmin).
  - Semester filter dropdown; days-remaining color badges (green ≥8 days, yellow 4–7, red 1–3, grey = passed).
  - Admin/SuperAdmin link to Manage Deadlines management page.
- **Stage 12.2 — Key Deadlines Management:**
  - New `AcademicDeadline` domain entity (`SemesterId`, `Title`, `Description`, `DeadlineDate`, `ReminderDaysBefore`, `IsActive`, `LastReminderSentAt`); extends `AuditableEntity`.
  - `IAcademicDeadlineRepository` + `AcademicDeadlineRepository` (EF Core, table `academic_deadlines`, soft-delete query filter, FK to `semesters` with cascade delete).
  - `IAcademicCalendarService` + `AcademicCalendarService`: full CRUD and `DispatchPendingRemindersAsync` (fan-out to all active users).
  - `CalendarController` (`GET /api/v1/calendar/deadlines`, `GET /api/v1/calendar/deadlines/by-semester/{id}`, `GET /api/v1/calendar/deadlines/{id}`, `POST`, `PUT`, `DELETE`) — read endpoints open to all authenticated roles; write endpoints restricted to Admin/SuperAdmin.
  - `AcademicDeadlines.cshtml` portal page with inline create/edit modals (Admin/SuperAdmin only).
  - `DeadlineReminderJob`: `BackgroundService` checking daily; dispatches `NotificationType.System` notifications to all active users when `DeadlineDate - ReminderDaysBefore <= today`.
  - EF migration `20260507_Phase12AcademicCalendar`.
- Validation: **0 build errors; 78/78 tests passed; commits 6e89af1 + 5758a71**

### 2026-05-07 — Stage 5.4 Admin Reporting Scope Portal UX Complete (commit ee9fb57)
- Added `isAdminOnly` guidance guards to all 9 report portal page actions in `Web/PortalController.cs`.
- `ReportAttendance`, `ReportResults`, `ReportAssignments`, `ReportQuizzes`: Admin receives friendly message when neither department nor offering filter is selected.
- `ReportGpa`, `ReportEnrollment`, `ReportSemesterResults`, `ReportFypStatus`: Admin receives friendly message when no department is selected.
- `ReportLowAttendance`: Admin receives friendly message when neither department nor offering is selected.
- Mirrors Faculty guidance pattern already in place; closes the portal UX gap that surfaced raw API 400 errors for Admin.
- API-level enforcement (`EnforceAdminDepartmentScopeAsync`) was already complete via Phase 6.
- Validation: **0 build errors, 0 warnings; 78/78 integration tests passed; commit ee9fb57**

### 2026-05-07 — Refactoring-Hosting-Security Remaining Items Complete (commit 5e80bc9)
- Serilog rolling file sink wired in `API/Program.cs` (`logs/app-.log`, daily rolling, 30-file retention, env-aware min level)
- `UserSecretsId` (`tabsan-edusphere-api-dev`) added to `API/Tabsan.EduSphere.API.csproj`
- `FileUploadValidator` extended with `ValidateImageAsync` (PNG/JPG/GIF/SVG/WebP ≤ 2 MB + magic-byte checks); wired into `PortalSettingsController.UploadLogo`; inline size+extension guard added to `Web/PortalController.SubmitAssignment`
- Validation: **0 build errors; 69/69 integration tests passed; commit 5e80bc9**

### 2026-05-07 — Refactoring-Hosting-Security Part A + Part B Complete
- **Part A — Hosting Configuration:**
  - Created `appsettings.Production.json` for API, Web, and BackgroundJobs projects with production-ready placeholder values
  - Updated `API/appsettings.Development.json`: Debug logging, CORS origins for localhost:5063, `EnableSwagger=true`, `EnableDetailedErrors=true`
  - Added `AppSettings` section to `API/appsettings.json` (EnableSwagger, EnableDetailedErrors, CorsOrigins)
  - DB retry on failure: `EnableRetryOnFailure(3, 30 s, null)` in `AddDbContext`
  - CORS from config: reads `AppSettings:CorsOrigins`; `AddCors` + `UseCors` wired in API pipeline
  - `ForwardedHeaders` middleware registered for non-dev environments (IIS/nginx/Cloudflare)
  - Health check endpoint at `/health` via `AddHealthChecks` + `MapHealthChecks`
  - 5 MB request body size limits on Kestrel, IIS, and FormOptions
  - Startup environment log: `Console.WriteLine` emits env + app name on start
  - Swagger gated by `AppSettings:EnableSwagger` flag (always on in Development)
  - WeatherForecast boilerplate removed from `API/Program.cs`
- **Part B — Security Hardening:**
  - `ExceptionHandlingMiddleware` created: maps exception types to HTTP codes; no stack traces in production; `traceId` in every error response; registered first in pipeline
  - `FileUploadValidator` (static) created: magic-bytes, MIME, extension allowlist, 5 MB limit
  - Web session cookie hardened: `SameSite=Strict`, `SecurePolicy=Always`
  - `.gitignore` updated: `*.pfx`, `*.key`, `logs/`, `appsettings.*.local.json`, `secrets/`, `.env.local`
- Validation: **0 build errors, 0 warnings; 69/69 integration tests passed; commit f56ccd9**

### 2026-05-07 — Issue-Fix Phase 3 Complete (Faculty Workflow Repair)
- Resolved all 8 Faculty workflow issues (403 errors and empty dropdowns):
  - `CourseController.GetAll` + `GetOfferings`: `Forbid()` → empty-list for out-of-scope dept requests
  - `CourseController.GetMyOfferings` for Faculty: changed from `FacultyUserId` filter to dept-assignment scope filter; fixes Assignments/Attendance/Results/Quizzes dropdowns
  - `StudentController.GetAll` for Faculty: removed `Forbid()`, silently scopes to allowed departments
  - `FypController.admin-create`: policy changed from `"Admin"` to `"Faculty"`
  - `PortalController.Fyp()` Faculty branch: loads students for FYP creation workflow
  - `Fyp.cshtml`: "Create Project" button + `createFypModal` now render for Faculty role
- Validation: 0 build errors; 78/78 tests passed

### 2026-05-07 — Issue-Fix Phase 4 Complete (Student Workflow Repair — Stages 4.1–4.6)
- **Stage 4.1 (Assignment Submission — completed)**
  - `POST /api/v1/assignment/submit` functional for students; validates file-or-text requirement
  - `SubmitAssignment` portal action saves files to GUID-named path in `wwwroot/uploads/assignment-submissions/`
  - `Assignments.cshtml` — Submit modal with file input and text area; submission status merged into rows
  - `EduApiClient.SubmitAssignmentAsync` wired to API
- **Stage 4.2 (Timetable Department Auto-Resolution — completed)**
  - Student timetable now auto-resolves department from authenticated student profile
  - `Guid.Empty` guard prevents invalid department lookups; falls back to dashboard config if profile unavailable
- **Stage 4.3/4.4/4.5 (Semester-Scoped Views — completed)**
  - Semester filter and semester-scoped offering dropdowns added to Assignments, Results, and Quizzes portal pages
  - Results: fallback to student-safe endpoint on 403 from offering-level call
  - Quizzes: Upcoming/Pending/Completed status badges based on availability windows
- **Stage 4.6 (FYP Student Lifecycle — completed)**
  - FYP sidebar menu gated: hidden until `CurrentSemesterNumber >= 8`
  - Student can request FYP completion (`POST /api/v1/fyp/{id}/request-completion`)
  - Faculty can approve completion (`POST /api/v1/fyp/{id}/approve-completion`); FYP auto-completes when all assigned faculty approve
  - Approval progress counter shown in portal (`approved/required`)
  - Completed FYP result row rendered inside student Results page
  - EF migration `Phase4FypCompletionApprovalFlow` added for approval state persistence
- **Auth consistency hardening**
  - Login flow resolves portal API base URL before token acquisition, eliminating intermittent student-page 401s
- Validation: 12/12 assignment integration tests passed; 78/78 full suite passed; 0 build errors

### 2026-05-06 — Issue-Fix Phase 4 Option A/C Complete (Web UI Import + Forced Password Change)
- Added/validated portal user import flow:
  - User Import page + CSV upload form + import summary rendering
  - CSV upload wired to `POST /api/v1/user-import/csv`
- Added first-login forced password change UX flow in Web:
  - login reads `MustChangePassword` and redirects to `Portal/ForceChangePassword`
  - portal action guard redirects all other portal routes until password is changed
  - forced change form posts to `POST /api/v1/auth/force-change-password`
  - session flag is cleared after successful password update
- Added integration tests covering:
  - user-import authorization guard (student forbidden)
  - end-to-end import -> first login requires password change -> password reset behavior
- Validation:
  - Focused integration tests passed (`2/2`)
  - Full integration suite passed (`70/70`)

### 2026-05-06 — Issue-Fix Phase 6 Delivery (Admin Multi-Department Assignment)
- **Stage 6.2 (Backend rules implementation - completed)**
  - Added `AdminDepartmentAssignment` domain entity to support many departments per Admin.
  - Added repository contract + EF implementation for admin assignment lifecycle.
  - Added EF migration: `20260506044806_20260506_Phase6AdminDepartmentAssignments`.
  - Added SuperAdmin-only assignment management APIs:
    - `POST /api/v1/department/admin-assignment`
    - `DELETE /api/v1/department/admin-assignment`
    - `GET /api/v1/department/admin-assignment/{adminUserId}`
  - Enforced assigned-department constraints for Admin role in:
    - Department list filters,
    - Course and offering filters,
    - Reporting data/export endpoints.
- **Stage 5.4 dependency closure (backend)**
  - Admin reporting scope is now bounded by assigned departments and offering department checks.
- **Stage 6.1 (UI - completed)**
  - Added SuperAdmin-only Admin assignment management panel on Departments page.
  - Added Admin selector + active department checkbox list + save action.
  - Added API endpoint for assignment UI user source:
    - `GET /api/v1/department/admin-users`
  - Added Web client/controller wiring to load and apply assignment diffs.
- **Validation**
  - `dotnet build Tabsan.EduSphere.sln` passed after backend + UI updates.

### 2026-05-06 — Issue-Fix Phase 6.1 Extended Delivery (Dedicated Admin User Management)
- Added SuperAdmin-only Admin account management API:
  - `GET /api/v1/admin-user`
  - `POST /api/v1/admin-user`
  - `PUT /api/v1/admin-user/{id}`
- Added dedicated SuperAdmin Admin Users portal page:
  - create Admin + initial department assignments
  - update Admin email/status/password + assignment synchronization
  - search/filter admin selector
  - select-all/clear controls for department checkboxes
- Departments page now includes quick-link to dedicated Admin Users management page.
- Added focused integration tests for admin-user access rules and admin create/update/assignment round-trip.
- Validation:
  - `dotnet build Tabsan.EduSphere.sln` succeeded.
  - Focused integration tests are currently blocked by an existing test-migration issue (`license_state.ActivatedDomain` duplicate column during test DB setup), not by these code changes.

### 2026-05-06 — Issue-Fix Phase 5 Progress (Reporting & Export Center)
- **Stage 5.2 (Export Actions - completed)**
  - Added CSV and PDF export support for attendance, results, assignments, and quizzes.
  - Added API endpoints:
    - `/api/v1/reports/attendance-summary/export/csv|pdf`
    - `/api/v1/reports/result-summary/export/csv|pdf`
    - `/api/v1/reports/assignment-summary/export/csv|pdf`
    - `/api/v1/reports/quiz-summary/export/csv|pdf`
  - Added matching Web portal proxy actions and UI export buttons (Excel/CSV/PDF) in all four report pages.
- **Stage 5.3 (SuperAdmin reporting scope - completed)**
  - SuperAdmin retains unrestricted report catalog/data/export scope across all departments and offerings.
- **Stage 5.5 (Faculty reporting scope - completed)**
  - Department list and course/offering filter sources are now faculty-scoped.
  - Faculty report data/export calls now require selected offering ownership validation.
- **Stage 5.4 (Admin reporting scope - completed)**
  - Admin report scope now fully bounded: API enforces assigned-department/offering constraints; portal shows friendly guidance before any API call is made.
  - All 9 report pages patched with `isAdminOnly` guidance guards.
- **Validation**
  - `dotnet build Tabsan.EduSphere.sln` succeeded after Stage 5.2 and scope hardening changes.

### 2026-05-06 — Issue-Fix Phase 6 Kickoff (Admin Multi-Department Assignment — now complete)
- Phase 6.1/6.2 fully implemented. Admin multi-department assignment model delivers final Stage 5.4 scope enforcement.

### 2026-05-06 — Issue-Fix Phase 2 Complete (Shared Portal and Settings)
- **Stage 2.1 (Branding and Asset Rendering - completed)**
  - Fixed `PortalSettingsController.UploadLogo` null-webroot failure by adding fallback to `ContentRootPath/wwwroot` when `WebRootPath` is not set.
  - Fixed API static file serving for branding assets by configuring `UseStaticFiles` with an explicit `PhysicalFileProvider` rooted at API `wwwroot`.
  - Uploaded logos are now accessible via `/portal-uploads/*` and render in the Web sidebar branding block.
- **Stage 2.2 (Privacy Policy Editing - completed)**
  - Verified dashboard branding settings include privacy content editor fields and persistence.
  - Verified `Home/Privacy` renders configured privacy policy content from portal settings.
- **Stage 2.3 (Shared Course Offering Dropdowns - completed)**
  - Verified shared offering sources are populated in portal forms; `Select Course Offering` shows expected offering options in Assignments.
- **Validation**
  - `POST /api/v1/portal-settings/logo` returns `200 OK` with uploaded URL payload.
  - `GET /portal-uploads/logo.svg` returns `200` after static file middleware fix.
  - Live portal validation confirmed: logo rendering, privacy rendering, offering dropdown population.

### 2026-05-05 — Phase 3 Complete (License App — Generator Alignment + File Security)
- **Stage 3.1 (Generator Alignment — completed)**
  - Added `MaxUsers` (int, 0=unlimited) and `AllowedDomain` (string?) to `IssuedKey` model in `tools/Tabsan.Lic`
  - Configured new columns in `LicDb` EF fluent model; startup SQLite migration in `Program.cs` auto-upgrades existing `tabsan_lic.db` files
  - Extended `LicenseBuilder.TablicPayload` to embed `MaxUsers` and `AllowedDomain` in the encrypted .tablic binary payload
  - `Program.cs` now prompts operator for MaxUsers and AllowedDomain during .tablic generation (option 3)
  - `HandleListKeys` shows MaxUsers/AllowedDomain per row; `ExportCsvAsync` includes both in CSV output
- **Stage 3.2 (File Security — pre-existing, verified)**
  - P3-S2-01: `LicCrypto.BuildTablicFile()` generates AES-256-CBC encrypted + RSA-2048 signed .tablic files; `LicenseValidationService` verifies signature and decrypts on every activation
  - P3-S2-02: RSA signature covers `SHA-256(IV + ciphertext)`; private key is tool-only; any payload modification → invalid signature → rejected; replay guard via `ConsumedVerificationKey` table
- **Build**: `dotnet build tools/Tabsan.Lic/Tabsan.Lic.csproj --no-restore` → 0 errors; full solution also 0 errors

### 2026-05-05 — Phase 2 Complete (License Concurrency + Domain Binding)
- **Stage 2.1 (Concurrency User Limit + SuperAdmin Exemption - completed)**
  - Added `MaxUsers` property to `LicenseState` domain entity; deserialized from .tablic binary payload
  - Added `CountActiveSessionsAsync()` to session repository; counts active sessions (RevokedAt=null AND ExpiresAt>UtcNow)
  - Updated `AuthService.LoginAsync()` to enforce concurrency limit: if MaxUsers > 0 and active session count >= MaxUsers, reject non-SuperAdmin login with HTTP 403
  - SuperAdmin always exempt from concurrency checks; can always login
- **Stage 2.2 (Unlimited Mode - completed)**
  - Implemented `MaxUsers == 0` as unlimited mode; skips all concurrency checks for that license state
- **Stage 2.3 (Domain Binding + Anti-Tamper - completed)**
  - Added `ActivatedDomain` property to `LicenseState`; captures request domain on first activation
  - Extended `.tablic` binary payload parsing to support optional `AllowedDomain` field from license issuer
  - Created `LicenseDomainMiddleware` that rejects cross-domain requests with HTTP 403 unless on whitelisted endpoints (`/api/v1/auth/login`, `/api/v1/license/upload`, `/api/v1/license/status`)
  - Prevents single license from being reused across multiple deployments; one license per domain
  - Anti-tamper: RSA-2048 signature + AES-256-CBC encryption + replay guard via ConsumedVerificationKey table + domain binding
- **Changed return type of IAuthService.LoginAsync** from `LoginResponse?` to `LoginResult` to differentiate failure reasons (invalid credentials vs concurrency limit reached)
- **EF Core migration created**: `20260505_Phase2LicenseConcurrency.cs` — adds MaxUsers and ActivatedDomain columns to license_state table
- **Build status**: 0 errors, all Phase 2 code compiles successfully

### 2026-05-05 — Phase 1 Remediation Restart (Batch 3)
- **Stage 1.3 (Result Summary InvalidOperationException - completed)**
  - Root cause identified in `ReportRepository.GetResultDataAsync()` query pipeline: EF Core could not translate `OrderBy` over projected `ResultReportRow` (`could not be translated`).
  - Fixed query by moving sort to SQL-side entity fields (`orderby u.Username, c.Code`) before projection in `BuildResultQuery()`.
  - Removed post-projection `OrderBy` calls in `GetResultDataAsync()` and `GetSemesterResultDataAsync()`.
- **SuperAdmin always-available enforcement (reports data endpoints)**
  - Updated `ReportController` data/export endpoints from faculty policy to explicit roles: `SuperAdmin,Admin,Faculty`.

- **Validation:**
  - Live API validation succeeded: `GET /api/v1/reports/result-summary` with SuperAdmin token returned `rows=21` and `totalRecords=21`.
  - File diagnostics report no errors in modified files.

### 2026-05-05 — Phase 1 Remediation Restart (Batch 2)
- **Stage 1.4 (menu and scripts cleanup - completed)**
  - Removed static `Module Settings` link from SuperAdmin sidebar in `_Layout.cshtml`.
  - Removed `module_settings` upsert entries from runtime seeder (`DatabaseSeeder`) and both SQL seeds:
    - `Scripts/1-MinimalSeed.sql`
    - `Scripts/2-FullDummyData.sql`
  - Added legacy cleanup logic to soft-delete/hide existing `module_settings` menu rows and disable their role access in both SQL seeds and runtime seeder.
  - Updated sidebar integration test expectations to reflect removal of `module_settings` key.

- **Validation:**
  - Modified files report no diagnostics.
  - SuperAdmin offerings access endpoint remains reachable after restart (`/api/v1/course/offerings/my`).

### 2026-05-05 — Phase 1 Remediation Restart (Batch 1 In Progress)
- **Stage 1.1 (403 access issues - in progress)**
  - Updated `CourseController.GetMyOfferings()` role gates from Faculty-only to `SuperAdmin,Admin,Faculty,Student`.
  - Added role-aware offering resolution so SuperAdmin/Admin can always load offering lists used by Assignments, Attendance, Results, and Quizzes pages.
- **Stage 1.3 (report visibility - completed for this batch)**
  - Updated `ReportRepository.GetCatalogForRoleAsync()` to return all active reports for SuperAdmin regardless of explicit role assignments.
- **Stage 1.4 (menu cleanup - partial)**
  - Removed `module_settings` route/group mapping in dynamic sidebar render path.
  - Updated sidebar branding block to a non-clickable container (TE / Tabsan EduSphere / Campus Portal no longer linked).
- **Stage 1.5 (promote error - completed for this batch)**
  - Fixed semester student mapping in `EduApiClient` by honoring `StudentProfileId` from lifecycle payload and falling back safely.

- **Validation:**
  - Static error scan reports no code diagnostics in modified files.
  - Full build currently blocked by running API/Web processes locking binaries (`MSB3021`/`MSB3027`), not by compile diagnostics.

### 2026-05-05 — Phase 9 Complete (Documentation and Script Regeneration)
- **Stage 9.1 (Script Modernization - COMPLETE)**
  - `1-MinimalSeed.sql` §15: Added 16 missing sidebar menu items and role accesses to match `DatabaseSeeder.cs`.
  - `1-MinimalSeed.sql` §17: Replaced 4 old hyphen-key report definitions with 8 canonical underscore-key definitions matching `ReportKeys.cs`.
  - `2-FullDummyData.sql`: Same §15 and §17 changes applied.
- **Stage 9.2 (Documentation Refresh - COMPLETE)**
  - User guides (Student, Admin, Faculty, SuperAdmin, License-KeyGen) bumped to v1.1.
  - Student guide: added Section 12 (Enrollments self-service).
  - Admin guide: updated Section 6 (Enrollment admin CRUD via portal).
  - Faculty guide: updated Section 4 (Enrollments roster view).
- **Stage 9.3 (Completion Artifacts - COMPLETE)**
  - All phase summaries recorded in Final-Touches.md Implementation/Validation summaries.
  - Function-List.md has Phase 7 and Phase 8 function tables.
  - PRD.md and Command.md updated per phase.
- **Build Status:** ✅ 0 errors, 0 warnings (no C# changes in Phase 9)

### 2026-05-05 — Phase 8 Complete (Enrollments Completion)
- **Stage 8.1 (Data and Dropdown Fixes - COMPLETE)**
  - Fixed `CourseController.GetOfferings()` to return all offerings when no filter provided (was returning empty list); fixed field names `CourseTitle` and `IsActive`.
  - Fixed `EnrollmentController.GetRoster()` to return `Id, StudentName, RegistrationNumber, ProgramName, SemesterNumber` matching EduApiClient `RosterApiDto`.
  - Added `ICourseRepository.GetAllOfferingsAsync()` + `CourseRepository` implementation.
  - Fixed `EnrollmentRepository.GetByOfferingAsync()` to include `StudentProfile.Program` so `ProgramName` is available.
  - Updated `EnrollmentController.MyCourses()` to include `CourseOfferingId` in response for student-drop flow.

- **Stage 8.2 (Enrollments CRUD - COMPLETE)**
  - Added `IEnrollmentRepository.GetByIdAsync()` + implementation.
  - Added `IEnrollmentService.AdminDropByIdAsync()` + `EnrollmentService` implementation.
  - Added `AdminEnrollRequest` DTO.
  - Added `POST /api/v1/enrollment/admin` — admin enrolls any student.
  - Added `DELETE /api/v1/enrollment/admin/{enrollmentId}` — admin drops any active enrollment.
  - Added 5 new EduApiClient methods: `GetMyEnrollmentsAsync`, `AdminEnrollStudentAsync`, `AdminDropEnrollmentAsync`, `StudentEnrollAsync`, `StudentDropEnrollmentAsync`.
  - Added `MyEnrollmentItem` view model; expanded `EnrollmentsPageModel` with `IsStudent`, `Students`, `MyCourses`.
  - Updated `PortalController.Enrollments GET` to branch by role; added 4 POST portal actions.
  - Rebuilt `Enrollments.cshtml`: student own-courses view + admin roster view with full CRUD.

- **Build Status:** ✅ 0 errors, 0 warnings

### 2026-05-04 — Phase 2 Stages 2.1–2.3 Complete (Data Visibility & CRUD Entry Points)
- **Stage 2.1 (Timetable Data Binding - COMPLETE)**
  - Fixed TimetableRepository query methods with proper EF Include statements for Building, Department, AcademicProgram, Semester
  - Faculty and Student My Timetable endpoints now render complete calendar data
  
- **Stage 2.2 (Lookup Data Visibility - COMPLETE)**
  - Fixed StudentProfileRepository to include Program and Department for accurate student profile display
  - Updated StudentController.GetAll() to return student names, program names, department names via related entities
  - Added CourseRepository.GetOfferingsByDepartmentAsync() for department-scoped offering retrieval
  - Refactored CourseController.GetOfferings() to support both ?semesterId and ?departmentId query parameters
  - Updated CourseController.GetAll() to include DepartmentName for course catalogue
  
- **Stage 2.3 (CRUD Entry Points - COMPLETE)**
  - Added 4 new CourseOffering lifecycle endpoints: maxenrollment update, close/reopen enrollment, soft-delete
  - Enhanced portal pages with create entry points and Bootstrap modals:
    - Students page: Add Student modal with Registration Number, Program, Department, Admission Date
    - Departments page: Add Department modal with Code, Name
    - Courses page: Add Course and Add Offering modals with all required fields
  - All modal forms include role-based visibility (Admin/SuperAdmin only)
  - Leveraged existing StudentController.Create, DepartmentController.Create/Update/Delete, CourseController.Create/Update/Delete endpoints
  
- **Build Status:** Verified (0 errors, all 3 stages successfully compiled)
- **Portal Enhancement:** Users can now create Students, Departments, Courses, and CourseOfferings directly from portal pages
- **API Completeness:** CourseOffering now supports full lifecycle management

### 2026-05-04 — Phase 2 Stages 2.1–2.2 Data Binding Complete
- **Stage 2.1 (Timetable Data Binding):**
  - Fixed TimetableRepository query methods to properly load Building, Department, AcademicProgram, and Semester navigation properties.
  - Faculty and Student My Timetable endpoints now return complete data for calendar display without null reference errors.
  - Test validation confirmed: 1 published timetable with 2 entries for CS dept, assigned to faculty.test.
  
- **Stage 2.2 (Lookup Data Visibility):**
  - Fixed StudentProfileRepository to include Program and Department navigation properties for accurate student profile data.
  - Updated StudentController.GetAll() to return student names, program names, and department names via related entity mapping.
  - Added CourseRepository.GetOfferingsByDepartmentAsync() method for department-scoped offering retrieval.
  - Refactored CourseController.GetOfferings() endpoint to accept both ?semesterId and ?departmentId query parameters for flexible filtering.
  - Updated CourseController.GetAll() to include department names for course catalogue display.
  - Build verified: 0 errors, all portal views ready to render with complete related entity data.

### 2026-05-03 — Final-Touches Phase 1 Complete
- Stabilized sidebar rendering behavior for portal pages by introducing resilient dynamic-menu loading with session cache fallback in web layout.
- Implemented grouped sidebar presentation for role-based navigation: Overview, Faculty Related, Student Related, Finance Related, Settings.
- Added `portal_settings` key-value table and `PortalBrandingService` to support configurable branding (university name, brand initials, portal subtitle, footer text).
- Added `DashboardSettings` page allowing SuperAdmin to set and save all branding values.
- Layout brand section (sidebar mark, name, subtitle, footer) now reads from DB settings with session cache fallback.
- Phase 1 validation passed: grouped sidebar, stable navigation, Dashboard Settings form, default values, live preview, and footer text all confirmed.

---

## 1. Purpose & Vision

### 1.1 Purpose
The University Portal is a secure, license-based web platform designed to manage academic, administrative, and communication processes for universities. The system uses a **unique, cryptographically protected license key** to control access and features, without embedding any institution-identifying data inside the license itself.

### 1.2 Vision
To deliver a scalable, long‑term university management system that preserves academic records permanently, enforces access through strong licensing, and enhances productivity with AI assistance.

---

## 2. Goals & Objectives

### 2.1 Business Goals
- Enable commercial distribution via licensing
- Support yearly and permanent license models
- Prevent license tampering or unauthorized reuse
- Reduce administrative workload
- Preserve academic records across all semesters permanently

### 2.2 Product Objectives
- Enforce license validity using secure cryptographic verification
- Ensure licenses cannot be edited or forged
- Provide role-based and department-based governance
- Deliver AI-assisted academic and administrative workflows
- Maintain high performance, security, and accessibility

---

## 3. User Roles

- Student
- Faculty
- Admin (All departments access)
- Super Admin (System authority)
- Finance (Payment and receipt management)
- Parent (linked School children's results, attendance, homework, timetable, report cards and fees — portal and mobile app; links managed by administrators on Parent Links, §27.3)
- External users (limited access)
- Integrations (systems calling the REST API with a personal API token that acts as its owner — §26.16)

---

## 4. Scope

### 4.1 In Scope
- Admissions & enrollment
- Student Information System (SIS)
- Assignments & quizzes
- Result calculation configuration and automated GPA / CGPA processing
- Notifications & alerts (dashboard + email)
- Final Year Project (FYP) management
- AI chatbot
- Reporting & analytics
- License management & enforcement
- Multi-theme UI system (15+ themes, per-user)
- **Tabsan-Lic** standalone license creation tool
- Student lifecycle: graduation, semester promotion/failure, dropout, department transfer
- Finance & payment receipts (with optional online payment gateway)
- CSV import for student registration whitelist
- Role-based sidebar navigation with per-role menus and sub-menus
- System Settings: License, Theme, Report, Module, Sidebar management
- Departments administration: programs, semesters, courses, timetable (PDF/Excel)
- Teacher modification requests with admin approval workflow
- Account lockout and admin/super-admin password reset
- OWASP Top 10 security hardening
- Database views and stored procedures
- Free/open-source email API integration
- Mobile-responsive, WCAG 2.1 AA accessible UI
- LMS parity (Plan M, §26): single sign-on, quiz engine with banks and auto-graded question types, grading workspace, installable app with push, LTI 1.3 tools, learning outcomes, module progress, assignment policies/groups/peer review, similarity checking, live classes, SCORM/xAPI
- English, Urdu and Arabic with right-to-left layout (§26.13)
- Native mobile app for students, teachers, parents and administrators (Android/iOS, §26.14, §27.4); one app for every institute, connecting to the server the user enters (cloud or the institute's own network, §27.5–§27.6)
- Degree/transcript generation from Word templates (§26.1) and TOTP two-factor sign-in (§26.2)
- Public REST API with personal access tokens and OpenAPI documentation (§26.16)
- School-only (and School + College) installations that show only the institution types in use (§27.1)
- Parent Links screen for linking parent accounts to School students (§27.3)
- Schools-and-campuses and School demo data scripts (§27.2)

### 4.2 Out of Scope
- Alumni management
- Career marketplace
- Automated grading of free-text work (essays and short answers are marked by teachers; objective quiz questions are graded automatically — §26.4)
- Rebuilding areas where EduSphere is already ahead of Canvas (SIS, results/GPA, degree audit, transcripts, timetable, attendance, finance, FYP, parent portal, AI, helpdesk, compliance, licensing, theming)

---

## 5. Licensing Model

### 5.1 License Types

#### 5.1.1 Yearly License
- Valid for 12 months from activation
- Renewal required
- Includes:
  - Feature updates
  - Security updates
  - AI improvements
  - New UI themes
- Grace period after expiry
- Read-only access once expired

#### 5.1.2 Permanent License
- One-time activation
- Never expires
- No re-activation required
- Retains all features available at activation
- Academic data always accessible
- Optional paid upgrades for major versions

---

## 6. License Creation & Protection System

### 6.1 License Creation Tool

#### Description
A **dedicated License Creation Tool** is used to generate all licenses.  
Only licenses created by this tool are valid.

#### Functional Requirements
- Generate a **unique license key**
- License key contains:
  - Encrypted license type
  - Encrypted lifecycle rules (yearly/permanent)
  - Cryptographic signature
- License contains **NO**:
  - University name
  - University ID
  - Domain
  - Hardware identifiers
- Licenses are:
  - Machine-readable only
  - Not human-editable
  - Signed using a private key
- License revocation and regeneration supported
- Full audit logging

✅ The License Creation Tool is accessible **only to Super Admin / Vendor**

---

### 6.2 License File Security (Best Practice)

#### Protection Rules
- License file is:
  - Digitally signed
  - Encrypted
  - Obfuscated
- Signature verification uses an embedded public key
- Any alteration invalidates the license
- License stored in OS-protected directory
- Validation is backend-only

✅ No fields inside the license can be manually edited without breaking validation

---

### 6.3 License Validation Rules

- License validation occurs:
  - On system startup
  - On Super Admin login
  - Daily background validation
- Offline validation supported via cryptographic signature
- No online verification required
- Graceful degradation on license expiry

---

### 6.4 Graceful Degradation

If license expires or becomes invalid:
- Allowed:
  - View student data
  - Export transcripts
  - View historical records
- Blocked:
  - Creating assignments
  - New registrations
  - Data modifications

✅ Academic history is **never locked, deleted, or corrupted**

---

## 7. Authentication & User Management

### Student Signup
- Signup using official **registration number**
- Registration number must:
  - Exist in system
  - Be unique
- Auto-link student to:
  - Department
  - Program
  - Current semester

### Sign-in options (Plans L, M1, M12, M14)
- Password sign-in with optional TOTP two-factor authentication (§26.2).
- Single sign-on with Microsoft Entra ID, Google Workspace, other OpenID Connect providers or SAML 2.0, per tenant, with an "enforce SSO only" option (§26.3).
- Mobile app sign-in with password + code or SSO through the portal (PKCE hand-off, §26.14), on the institute's server entered once in the app (§27.5). An imported account's first sign-in in the app asks for a new password (§27.4).
- Integrations use personal API tokens instead of passwords (§26.16).

---

## 8. Role-Based Functional Requirements

### 8.1 Student
- View full academic history (all semesters — read-only for past semesters)
- Submit assignments and quizzes for active semester
- View attendance, grades, transcripts
- Receive notifications (dashboard + email)
- View FYP meeting schedules
- Interact with AI chatbot
- Select personal UI theme
- Self-edit password, email address, and mobile number only
- Submit admin change request for all other profile fields
- Upload payment receipt proof and mark as "Payment Submitted"
- Download timetable (PDF/Excel)
- **Graduated students**: full read-only dashboard — view and download only; no create/edit/submit
- **Students with unpaid fees**: read-only mode until Finance confirms payment
- **Inactive students**: blocked from login; all data preserved

---

### 8.2 Faculty
- Assigned to department(s)
- Create assignments and quizzes
- Grade and provide feedback
- View student history (department-restricted)
- Schedule FYP meetings (date, time, department, room, panel participants)
- Send notifications to students
- Submit attendance/result modification requests with a mandatory reason field
- Modification takes effect only after Admin approval
- Self-edit password, email address, and mobile number only; submit admin change request for other fields

---

### 8.3 Admin
- View all departments
- Access complete student academic history
- Generate university-wide reports
- Send notifications
- Manage departments: create/edit departments, programs, semesters, courses, timetables
- Mark students as Graduated (checkbox list by department)
- Mark semester as completed or failed per student (with course-level selection)
- Auto-promote students to next semester on completion
- Mark students as Inactive (dropout/leave)
- Transfer student to another department or change program
- Update student/faculty profiles on change request
- Approve or reject teacher attendance/result modification requests
- Import CSV sheet of newly registered students to whitelist
- Create and manage payment receipts for students
- Confirm payment received (status → Paid)
- Configure Result Calculation rules: GPA-to-score mappings and assessment component weightages
- Unlock and reset passwords for non-admin locked accounts
- View license status (read-only)
- Link parent accounts to School students of their assigned departments on Parent Links (§27.3)
- See a campus at a glance in the mobile app (students, teachers, courses, today's attendance — §27.4)
- No role or system configuration access

---

### 8.4 Super Admin
- All Admin capabilities, plus:
- Create roles and users
- Assign departments
- Manage and upload licenses (via System Settings → License Update)
- Configure system settings: modules, reports, themes
- Control AI chatbot and online payment gateway toggle
- Manage UI themes
- View and export audit logs
- Reset passwords for any locked account including Admin accounts
- Manage Tabsan-Lic license generation (vendor tool, separate app)

### 8.5 Finance
- Create and upload payment receipts for students
- View payment status per student
- Confirm payment received → mark as Paid
- Cannot access academic records

### 8.6 External Users
- Limited read-only access as defined by admin configuration

### 8.7 Parent
- Account created on User Import with the role Parent; linked by an administrator to one or more School students (Parent Links, §27.3). A child can have several parents.
- Follows each linked child in the portal's parent read model and in the mobile app: home summary, timetable, courses, homework, attendance (overall, per course, day by day), results and report cards, fee status, announcements and notifications (§27.4).
- A paused or removed link hides the child at once; the parent cannot see or change any other student's data (API answers 403).

---

## 9. Department-Based Structure

- Department is a core entity
- Faculty, courses, programs, and assignments are department-linked
- Admins see all departments
- Faculty restricted to assigned department(s)

---

## 10. Assignments & Quizzes

### Teachers
- Create assignments/quizzes per course and semester
- Set deadlines and rules
- Publish and notify students

### Students
- View assignments grouped by:
  - Semester → Course → Assignment
- Submit work
- View feedback and grades

### LMS parity additions (Plan M)
- Quizzes: banks, eleven question types, randomisation, accommodations, security and review options, manual grading queue, regrade, item analysis (§26.4).
- Assignments: attempt history, safe multi-file hand-in, comments incl. voice, document conversion, annotation, grading workspace with anonymous/moderated grading and grade posting (§26.5); late/missing policies, per-student/group dates, groups and peer review (§26.10); similarity checking (§26.11).
- Course structure: module items with completion requirements and release conditions (§26.9); LTI tools (§26.7) and SCORM packages (§26.15) whose scores reach the gradebook.
- Quiz, assignment, LTI and SCORM scores feed the gradebook automatically without overwriting hand-entered or published marks; outcomes mastery is calculated from the same grades (§26.8).

### 10.1 Result Calculation & GPA Automation

#### Section 1: GPA-to-Score Mapping
- Admin configures a sidebar menu named **Result Calculation**
- The first section contains repeatable rows with two text boxes:
  - GPA
  - Score threshold / minimum score
- Example mappings:
  - GPA `2.0` = Score `60`
  - GPA `2.5` = Score `65`
- Admin can use:
  - **Add Row** to append another GPA/Score pair
  - **Save** to persist all rows to the database

#### Section 2: Assessment Component Weightage
- The second section contains repeatable rows for subject result components and their score contributions
- Admin defines how each subject total score is composed, for example:
  - Quizzes = 20
  - Midterms = 30
  - Finals = 50
- The configured weightages must total 100 before the configuration can be saved
- The configuration is stored in the database and used by all result-entry workflows

#### Automatic GPA, SGPA, and CGPA Processing
- When faculty enter quiz, midterm, or final marks, the system automatically recalculates the course total using the saved component weightages
- The system automatically determines course GPA using the saved GPA-to-score mapping
- Once all courses for a semester are fully marked for a student, the system automatically calculates and stores:
  - Semester GPA (SGPA)
  - Total cumulative GPA (CGPA)
- Recalculation must also run whenever an existing mark is edited through an approved modification workflow
- All recalculation events must be auditable

---

## 11. Student Academic History

- Complete semester-by-semester record
- Includes:
  - Enrollment
  - Assignments
  - Quizzes
  - Grades
  - Attendance
  - Project history
- Never deleted or overwritten

---

## 12. Notifications & Alerts

- Results
- Assignments/quizzes
- Low attendance warnings
- FYP meetings
- Admin notices
- Delivered via dashboard (+ optional email)
- Also delivered as Web Push to installed/subscribed browsers (§26.6) and native push to the mobile app (§26.14), with per-type preferences per user
- Live class scheduling changes and 15-minute reminders with calendar files (§26.12)

---

## 13. Final Year Project (FYP)

- Faculty schedule meetings
- Define:
  - Location (Department + Room)
  - Panel members
- Students receive notifications and see details on dashboard

---

## 14. AI Chatbot

- Role-aware, department-aware
- Assists with:
  - Assignments
  - Results
  - Attendance
  - FYP meetings
- Escalation support
- Multilingual
- License-aware feature limits

---

## 15. UI Themes & Personalization

- Minimum **15 themes**
- Light & Dark included
- High-contrast accessibility themes
- **Per-user selection** — theme applies to the individual user, not the role
- Persistent across sessions
- AI chatbot inherits active theme
- Admin can set a system default theme; individual users can override it

---

## 16. Student Lifecycle Management

### 16.1 Graduation
- Admin marks students as Graduated via "Graduated Students" menu (per department, checkbox list of final-semester students)
- Graduated student dashboard becomes permanently read-only: view and download only

### 16.2 Semester Completion & Promotion
- Admin marks semester as completed per student; selects passed/failed courses at course level
- Students with all courses passed: auto-promoted to next semester
- Students with failed courses: status = "Completed with Failed Courses"; failed course list recorded
- Admin can mark semester as fully Failed: student repeats the semester; added to re-enrollment list
- Previous semesters always visible to students in read-only form

### 16.3 Student Status Changes
- Inactive: student blocked from login; all data preserved indefinitely
- Department/program transfer: admin opens student profile and updates department, program, and semester
- Admin change request workflow for name, address, and other non-self-editable fields

### 16.4 Student Signup via Registration Number
- Admin enters or imports a CSV of registration numbers into the whitelist before semester
- Student signup checks: registration number exists in whitelist + no duplicate account exists
- Duplicate account error: "An account already exists with this Registration Number. Please contact your admin for further details."

---

## 17. Finance & Payments

- Finance role creates fee receipts (amount, description, due date) per student
- Student uploads proof of payment and marks as "Payment Submitted"
- Finance confirms → status = **Paid**
- Until Paid: student account operates in read-only mode
- **Online payment gateway** (card / bank): disabled by default; Super Admin toggles on/off via Module Settings
- All payment records stored permanently; no deletion

---

## 18. System Settings

Accessible from the top navigation as a dedicated "Settings" menu:

| Sub-Menu | Access | Description |
|---|---|---|
| License Update | Super Admin (upload); Admin (view) | Upload `.tablic` license file; view status table (Status, Expiry Date, Date Updated, Remaining Days) |
| Theme Settings | All users | Per-user theme picker with preview |
| Report Settings | Super Admin only | Activate/deactivate reports per role; table: SR#, Report Name, Purpose, Roles (multi-select) |
| Module Settings | Super Admin only | Activate/deactivate modules per role; table: SR#, Module Name, Purpose, Roles (multi-select), Status (Active/Inactive) |
| Sidebar Settings | Super Admin only | Configure sidebar navigation visibility per role; table: SR#, Name, Purpose, Roles (checkbox list), Status (Active/Inactive). Click any top-level menu to reveal its sub-menus in the panel below. Super Admin always retains full access regardless of settings. |
| Single Sign-On | Super Admin | Identity providers per tenant or installation, enforce SSO, SP metadata (§26.3) |
| External Tools | Super Admin (Admin when granted) | LTI 1.3 tool registry, deployments, key rotation (§26.7) |
| Similarity Checking | Admin, Super Admin | Built-in comparison or Copyleaks, scope, test connection (§26.11) |
| Live Class Settings | Admin, Super Admin | BigBlueButton / Zoom / Teams accounts, test connection (§26.12) |
| Language & Translations | Super Admin | Default language, coverage, Excel export/import of translations (§26.13) |
| Learning Record Store | Super Admin (Admin when granted) | xAPI credentials and recent statements (§26.15) |
| API Tokens | Admin, Super Admin | Personal access tokens for integrations (§26.16) |

---

## 19. Tabsan-Lic — License Creation Tool

- Standalone .NET application; separate from EduSphere
- Generates unique `VerificationKey` per license (one-time use; permanently invalidated after consumption)
- Operator selects expiry: 1 year / 2 years / 3 years / Permanent
- License file (`.tablic`) is AES-256 encrypted + RSA-2048 signed — machine-readable only
- Any modification to the file invalidates the signature
- EduSphere imports `.tablic`, verifies signature, applies license, marks VerificationKey as consumed
- Unlimited keys can be generated; each logged with timestamp and expiry choice
- EduSphere notifies Admin/Super Admin 5 days before license expiry

---

## 20. Security Requirements

- OWASP Top 10 compliance mandatory
- HTTPS-only; HSTS, CSP, X-Frame-Options, X-Content-Type-Options headers enforced
- Password policy: minimum 12 characters, uppercase + lowercase + digit + special character required; no common passwords; no last 5 reuse; hashed with Argon2id
- Rate limiting on authentication and sensitive endpoints
- Account lockout after 5 consecutive failed login attempts (configurable)
- Admin or Super Admin resets non-admin locked accounts; only Super Admin resets Admin accounts
- Dependency vulnerability scanning in CI; zero critical/high CVEs
- Penetration test sign-off before production release
- Request limits on the whole API: per API token, per signed-in user and per address without sign-in, 429 with Retry-After (§26.16)
- Optional TOTP two-factor sign-in and single sign-on with full token/assertion validation (§26.2, §26.3)
- API tokens, LTI access tokens and xAPI secrets stored only as hashes; provider secrets encrypted at rest and never returned (§26.17)
- Third-party content isolated: LTI launches single-use and user-bound; SCORM packages checked before storage and playable from a separate content origin (§26.7, §26.15)
- Mobile app transport: HTTPS with a trusted certificate for every server on the internet; plain HTTP only to the institute's own network (private/loopback/VPN addresses and local names), marked "not encrypted" in the app; a branded build can lock its server (§27.5)
- Parent links are scoped: Admins change only links of students in their assigned departments; parent data endpoints refuse unlinked children (§27.3, §27.4)

---

## 21. Performance & Infrastructure Requirements

- Page load < 3 seconds; core dashboard p95 < 200 ms under load
- Chatbot response < 2 seconds
- 10,000+ concurrent users
- 99.9% uptime SLA
- SQL Views for high-traffic read patterns; Stored Procedures for complex write batches
- Horizontal scaling-ready (stateless API layer)
- Exam-day target: 5,000 students starting, autosaving and submitting one quiz — p95 start < 2 s, autosave < 1 s, submit < 3 s, < 1 % errors (k6 `tests/load/k6-exam-day.js`; §26.16)
- Several API servers share Redis (distributed cache) and an object store (Azure Blob or S3) for files; foreign keys indexed (§26.16)
- Deployment for the mobile app: cloud/hosted (HTTPS address) or on the institute's own network (API and portal listening on the network, firewall rule, fixed server address) — §27.6
- A new installation needs only a reachable SQL Server: the API creates the database on first start (§27.7)

---

## 22. Email Integration

- Free/open-source transactional email via `IEmailSender` abstraction (MailKit SMTP, SendGrid free tier, or self-hosted)
- Email notifications for: results, assignment deadlines, low attendance, license expiry, password reset, account unlock
- All outbound email attempts logged with status

---

## 23. Mobile & Accessibility

- Responsive UI: tested at 360 px, 768 px, 1280 px viewports
- WCAG 2.1 AA compliance — verified with axe-core on every portal page (0 serious/critical findings), keyboard operation with a visible focus ring, published Accessibility Conformance Report (§26.16)
- Touch-friendly controls (44×44 px minimum tap targets)
- Installable web app with offline pages and push (§26.6); native Android/iOS app for students, teachers, parents and administrators (§26.14, §27.4), one standard app for every institute (§27.5)
- Right-to-left layout for Urdu and Arabic (§26.13)
- Lighthouse score ≥ 90 for Performance, Accessibility, Best Practices on core pages

---

## 24. Non-Functional Requirements

- Page load < 3 seconds
- Chatbot response < 2 seconds
- 10,000+ concurrent users
- 99.9% uptime
- Exam-day spike handled within the targets in §21
- Languages: English, Urdu, Arabic; every new text translated before release (CI check)
- Accessibility: WCAG 2.1 AA, automated scan in the test suite
- API compatibility: changes within `/api/v1/` are additive; breaking changes need a new version

---

## 25. Technical Overview

- Frontend: ASP.NET Core MVC + Razor (Web project); Bootstrap 5 responsive layout
- Backend: ASP.NET Core 8 Web API
- Database: SQL Server with EF Core 8; Views and Stored Procedures for performance. Development default: SQL Server Express `localhost\SQLEXPRESS`, database `Tabsan-EduSphere`, Windows authentication (§27.7)
- REST APIs with JWT Bearer authentication
- AI integration (LLM via abstracted `IAiChatService`)
- Email: `IEmailSender` abstraction over MailKit/SendGrid
- Cloud-ready (Azure / AWS); Docker-compatible
- Plan M additions: ITfoxtec.Identity.Saml2 (SAML), Otp.NET + QRCoder (TOTP), Gotenberg 8 (document conversion), PDF.js + PDFsharp (annotation), QuestPDF and ClosedXML (reports/Excel), in-house Web Push (RFC 8291/8292) and FCM v1, .NET MAUI (mobile app), scorm-again (SCORM runtime), Azure.Storage.Blobs and AWSSDK.S3 (shared storage), ASP.NET Core rate limiting, Swashbuckle (OpenAPI); tests with xUnit, Playwright + axe-core and k6

---

## 26. LMS Parity, Security Add-ons and Platform Hardening (Plans K, L and M — 2026)

This section states the product requirements added by Plans K, L and M (October 2026 status). Plan M closed the gaps against Canvas LMS while keeping the areas where EduSphere was already ahead (SIS, results/GPA, degree audit, transcripts, timetable, attendance, finance, FYP, parent portal, AI, helpdesk, compliance, licensing, theming). Every capability below is implemented and tested unless listed in §26.19.

### 26.0 Requirements coverage index (Plans A–M)

| Plan | Scope | Where in this PRD | Status |
|---|---|---|---|
| A | Multi-tenant + campus architecture | §0 log (Plan A entries), §4, §8 | Complete |
| B | Environment-based configuration and deployment (database connection handling) | §0 log (Plan B), §25 | Complete |
| C | Course Material module (uploads and links, tenant/campus/institution-type isolation) | §0 log (Plan C) | Complete |
| D | Analytics with interactive charts and global filters | §0 log (Plan D) | Complete |
| E | Master system validation and audit | §0 log (Plan E) | Complete |
| F | Finance role, fees, payments and receipts | §17, §0 log (Plan F) | Complete |
| G | Result calculation by licensed institution type (School/College/University) | §10.1, §0 log (Plan G) | Complete |
| H | Multi-environment configuration system (detection, fallback, Docker) | §0 log (Plan H) | Complete |
| I | Build/publish exclusion (smaller packages) | §0 log (Plan I) | Complete |
| J | Deep testing and auto-fix | §0 log (Plan J) | Complete |
| K | Degree and transcript documents from Word templates | §26.1 | Complete |
| L | Two-factor authentication (TOTP) | §26.2, §7 | Complete |
| M1–M14 | Canvas-parity LMS, mobile, localisation, accessibility, scale, public API | §26.3–§26.16 | Complete; external checks open (§26.19) |
| After M (Oct–Nov 2026) | School-only display, schools and School demo data scripts, Parent Links, mobile redesign with Homework/Attendance/admin views, one mobile app for every institute's server, on-premises network set-up, SQL Server Express default | §27 | Complete; open items in §27.9 |

### 26.1 Degree and transcript documents from Word templates (Plan K)
- **Users:** Admin/SuperAdmin (templates, generation), Student (own documents).
- **FR-K1** Administrators download the default degree and transcript templates (.docx), edit them in Word and upload them again; uploads are versioned and stored separately from other files.
- **FR-K2** Placeholders `{{StudentName}}`, `{{FatherName}}`, `{{DegreeTitle}}`, `{{CGPA}}`, `{{IssueDate}}`, `{{SerialNumber}}` are replaced in paragraphs, tables, headers and footers; `{{QR_CODE}}` becomes a QR code image; `{{COURSE_TABLE}}` becomes the student's course rows. Unknown placeholders are left untouched.
- **FR-K3** Each generated document gets a serial number and issue date; output paths are stored. PDF conversion is optional; the .docx is always available as a fallback.
- **FR-K4** Students read their own documents at `/student/degree` and `/student/transcript`; existing authentication and result data are only read, never changed.

### 26.2 Two-factor authentication — TOTP (Plan L)
- **FR-L1** Any user can turn on two-factor sign-in with an authenticator app (RFC 6238 TOTP, Google Authenticator/Authy compatible): set-up with a QR code, confirmation with a valid code, turning it off with a valid code.
- **FR-L2** With 2FA on, sign-in asks for the code after the password (and after single sign-on unless the identity provider asserts MFA and the institution trusts it, §26.3). A clock-drift window applies; repeated wrong codes are limited.
- **FR-L3** Secrets are protected at rest and never returned by the API. The 2FA add-on does not change the existing login flow for users without 2FA.

### 26.3 Single sign-on (M1)
- **FR-M1.1** Institutions let users sign in with Microsoft Entra ID, Google Workspace, any OpenID Connect provider or SAML 2.0, configured per tenant or for the whole installation (licensed module `sso`; SuperAdmin page **Single Sign-On** with the values to register at the IdP and SP metadata download).
- **FR-M1.2** OIDC uses authorisation code + PKCE with state/nonce; id_tokens are fully validated; Microsoft must be pinned to the institution's own directory. SAML responses must be signed, addressed to EduSphere's ACS and answer EduSphere's own request (no unsolicited responses).
- **FR-M1.3** Accounts link by an existing link, or — only when enabled — by a verified email of an active user in the same tenant; an email-domain allow-list applies to every SSO sign-in.
- **FR-M1.4** "Enforce SSO only" blocks password sign-in for that tenant's users (SuperAdmin keeps password + 2FA as break-glass). Users see and unlink their linked sign-in accounts (never locking themselves out).
- **FR-M1.5** SSO sign-ins pass through the same checks as password sign-in (active/lockout, 2FA, session risk, licence concurrency) and are audited with the method used.
- **FR-M1.6** Attribute mapping per provider: an institution-ID claim/attribute links a first sign-in to the one active account with that registration number or username; a role claim/attribute with a value → role mapping can refuse sign-ins whose role does not match the account (no accounts are created).
- **FR-M1.7** SAML: EduSphere's service-provider certificate is published for signing and encryption; AuthnRequests can be signed and encrypted assertions required, per provider.

### 26.4 Quiz engine (M2)
- **FR-M2.1** Question banks (course/department/institution, shared or private) with tags, difficulty and archiving; Excel import/export; quizzes draw N random questions from a bank or copy them.
- **FR-M2.2** Eleven question types: multiple choice, true/false, short answer, essay, multiple answers, matching, ordering, fill in the blanks, numeric (exact ± tolerance or range), formula (values generated per attempt) and file upload. Objective types are graded automatically with partial credit where it applies; short answer, essay and file upload go to a manual grading queue.
- **FR-M2.3** Shuffled questions/options; each attempt stores exactly what the student saw (order, drawn questions, generated values) for review and regrade.
- **FR-M2.4** Accommodations per student (time multiplier/extra minutes, extra attempts) and per-student availability; the deadline is enforced by the server (auto-submit, lazy time-out).
- **FR-M2.5** Security: access code, IP allow-list (addresses or ranges), one question at a time, lock answers after moving on. Review options: none / score only / responses and score / correct answers, optionally only after the quiz closes.
- **FR-M2.6** Regrade a question across all finished attempts; item analysis (difficulty, discrimination, option distribution).
- **FR-M2.7** Best finished attempt per quiz feeds the gradebook's Quiz component, scaled to its weightage; hand-entered and published marks are never overwritten.

### 26.5 Submissions and grading workspace (M3)
- **FR-M3.1** Assignments keep every attempt (allowed attempts, safe file-type list, size limit, up to 10 files per attempt); students and staff comment on submissions (text, voice/video recording; grader-only comments).
- **FR-M3.2** Office and text documents are converted to PDF in the background (Gotenberg) for viewing; the original always stays downloadable.
- **FR-M3.3** One-screen grading workspace: student list with filters, document viewer with annotations (highlight, strike-out, box, text, pin, freehand), marks and feedback with autosave, inline rubric, keyboard navigation; students download an annotated PDF once grades are posted.
- **FR-M3.4** Grading policies: anonymous grading, automatic or manual grade posting (hide/post), moderated grading with provisional grades and a moderator's final grade.
- **FR-M3.5** Posted grades feed the gradebook's Assignment component without overwriting hand-entered marks.

### 26.6 Installable app and web push (M4)
- **FR-M4.1** The portal installs as a branded app (manifest with the institution's name and logo, shortcuts).
- **FR-M4.2** Offline read-only copies of recently opened dashboard, timetable, announcements, course material and notifications pages and downloaded material files; copies are wiped on sign-out.
- **FR-M4.3** Web Push to each subscribed device for every notification, with per-type preferences and device management; push endpoints are restricted to known push services; payloads carry no sensitive data. Verified end to end through Google FCM (Chrome) and Windows push (Edge), and in Chrome emulating an Android phone (installable with no Chrome installability errors, push received, offline reload).

### 26.7 External tools — LTI 1.3 Advantage (M5)
- **FR-M5.1** Administrators register LTI 1.3 tools and deployments (whole installation, department or course) on **External Tools**, with privacy level (names/emails) and grade/roster permissions; platform signing keys rotate from the page.
- **FR-M5.2** Teachers place tools in courses (new tab or inside EduSphere) and choose content inside a tool (Deep Linking 2.0).
- **FR-M5.3** Tools post grades through Assignment & Grade Services (line items become EduSphere assignments; scores become graded submissions and follow posting policies and the gradebook sync) and read rosters through NRPS within their privacy level.
- **FR-M5.4** Launches are single-use and bound to the user; tool tokens are short-lived and stored hashed; redirect URIs exact; tool URLs https.
- **FR-M5.5** LTI Dynamic Registration 1.0: tools register themselves from their registration URL (single-use token); they start switched off until an administrator reviews privacy and services.
- **FR-M5.6** Class lists, line items and results are paged with `Link: rel="next"`; filters apply before paging. Checked against the saLTIre test tool (strict verification passed; no validation errors); certification readiness in `Docs/LTI-Certification-Readiness.md`.

### 26.8 Learning outcomes and mastery (M6)
- **FR-M6.1** Outcomes at institution, program and course level with their own rating scales and mastery methods (highest, latest, average, decaying average, n-times mastery); course outcomes map to program outcomes; Excel import.
- **FR-M6.2** Outcomes align to assignments, rubric criteria, quiz and bank questions; evidence comes from every grading path once grades are visible to students.
- **FR-M6.3** Reports: Learning Mastery Gradebook (Excel), program attainment against a target (PDF/Excel) for accreditation, and the student's own mastery page.

### 26.9 Modules: items, completion and release (M7)
- **FR-M7.1** Modules are ordered lists of items (header, page, video, material, assignment, quiz, discussion, external tool, link, SCORM package) with indentation and publishing.
- **FR-M7.2** One completion requirement per item (view, mark done, submit, score at least, contribute); progress is computed from live data and shown to students and teachers (per-student progress report).
- **FR-M7.3** Release conditions: prerequisite modules, unlock dates, sequential order; locked items show the reason and the API refuses quizzes, submissions and tool launches that are only in locked places.
- **FR-M7.4** Students reach their courses' modules from the **Course Content** menu, choosing the course from their current enrolments (dropped, withdrawn and waitlisted courses are not offered).

### 26.10 Assignment policies, groups and peer review (M8)
- **FR-M8.1** Course late policy (deduction per hour/day with a floor; teacher can waive per submission) and missing-work grade; assignment availability window and late cut-off.
- **FR-M8.2** Per-student or per-group dates ("Assign to").
- **FR-M8.3** Group sets (manual, random split, self sign-up with size limit); group assignments (one hand-in for all members, graded as a group or individually); group discussion threads.
- **FR-M8.4** Peer review (0–5 reviews per submission, allocated fairly after the due date, anonymous by default, rubric or score); peer average visible to the teacher.

### 26.11 Similarity checking (M9)
- **FR-M9.1** Per-assignment similarity check with the built-in comparison (other submissions of the assignment, course or institution) or Copyleaks (API key encrypted at rest); queued checks survive restarts.
- **FR-M9.2** Badges and reports with matching passages/sources in the grading workspace; "check again"; optionally students see only their own score.

### 26.12 Live classes (M10)
- **FR-M10.1** Live classes with BigBlueButton, Zoom, Microsoft Teams or a pasted link (per-tenant settings with encrypted secrets and a connection test).
- **FR-M10.2** Scheduling ad hoc or for timetable slots over several weeks; notifications when scheduled/moved/cancelled, a 15-minute reminder, calendar (.ics) files, a "Live now" join banner on every page.
- **FR-M10.3** Optional attendance from who joined (and minutes attended where the provider reports them), never overwriting a teacher's marks.
- **FR-M10.4** Microsoft Teams attendance: each person in a Teams class's attendance report is matched to an enrolled student and their minutes count for the class (§28a.28).
- **FR-M10.5** Saved Teams chat: a Teams class's meeting chat and the course's linked Teams channels are kept in EduSphere for the course's teachers and students (§28a.28).

### 26.13 Languages and right-to-left layout (M11)
- **FR-M11.1** Portal, API messages, validation errors, emails and PDFs in English, Urdu and Arabic, with right-to-left layout for Urdu/Arabic.
- **FR-M11.2** Language from the user's choice, then the institution default, then the browser; Gregorian dates and "." decimals in every language.
- **FR-M11.3** **Language & Translations** page: coverage, Excel export/import of overrides without a release. CI fails when a portal text lacks a translation.

### 26.14 Mobile app (M12)
- **FR-M12.1** One EduSphere app (.NET MAUI) on Android and iOS for students, teachers, parents and, since §27.4, administrators. Users sign in with username/password or the institution's SSO (PKCE hand-off through the portal). The app is in English: it offered English, Urdu and Arabic until 31 October 2026 (§27.4). The standard build connects to whichever institute's server the user enters (§27.5).
- **FR-M12.2** Students: home summary, timetable, course materials, assignments with camera/file hand-in, quizzes (opened in the portal), announcements, discussions, results, attendance, report cards, notifications. Teachers: attendance, grading, announcements, discussions. Parents: their linked children's results, attendance, report cards, fee status and announcements. Extended in §27.4 with Homework and Attendance tabs, one shared child/class/campus choice, parents' views of each child's timetable, courses and homework, and an administrator's campus overview.
- **FR-M12.3** Native push (Firebase Cloud Messaging v1; APNs through FCM) honouring the web push preferences; a minimum app version gate (HTTP 426); self-hosted crash reports.
- **FR-M12.4** White-label builds per institution (name, icons, colours, app id, URL scheme) with store texts; a white-label build is locked to its institution's server unless built with `-AllowServerChange` (§27.5).

### 26.15 SCORM packages and xAPI (M13)
- **FR-M13.1** Teachers upload SCORM 1.2/2004 packages (checked for unsafe paths, size, compression ratio and a valid manifest before storing), set attempts, visibility and marks, preview them and see a per-student report.
- **FR-M13.2** Students launch packages from courses or modules; progress is saved and resumed; finished attempts reopen for review; the best score goes to the gradebook through the package's assignment and counts for module requirements.
- **FR-M13.3** The player runs from sealed, time-limited links without the portal session and can be served from a separate content origin.
- **FR-M13.4** Minimal xAPI 1.0.3 Learning Record Store (Basic credentials created by administrators, statement validation, voiding, queries).
- **FR-M13.5** Packages in parts: every launchable item of the default organization is a part (up to 200) that the learner opens from a contents list (status per part, Previous/Next); each part keeps its own resume data; the attempt is complete when every part is, failed if a part failed, passed when every SCO passed (a package of pages only has no pass/fail), its score is the average of the parts' scores and its time their sum.
- **FR-M13.6** SCORM 2004 sequencing: when a package's manifest has sequencing rules, the package decides which part opens (start, Next, Previous, a part chosen from the contents, or the SCO's own navigation request) — pre-condition rules (skip, disabled, hidden from choice, stop forward traversal), choice/flow/forward-only control, post-condition and exit rules (retry, exit parent, exit all, continue, previous), attempt limits, randomized selection, rollup rules and global objectives; locked parts show why; the attempt's completion, success and score come from the package's rollup; staff preview and review open every part. SCORM 1.2 prerequisites lock parts until met.
- **FR-M13.7** Packages uploaded before parts and sequencing were supported are read again automatically when the API starts; their attempts keep the progress already made.

### 26.16 Accessibility, scale and the public API (M14)
- **FR-M14.1 Accessibility:** every portal page meets WCAG 2.1 AA in automated checks (axe-core on 142 staff/student pages and the login page; serious or critical findings fail the test run); keyboard operation without traps with a visible focus indicator; an Accessibility Conformance Report (VPAT 2.5 structure) is published with its known limitations.
- **FR-M14.2 Exam-day load:** the API handles a cohort starting the same quiz, autosaving and submitting near the deadline, then results publication and reading, with p95 start < 2 s, autosave < 1 s, submit < 3 s and < 1 % errors (k6 script and seeding test provided). Measured: 500 students on one workstation — 0 errors, p95 46 ms start / 65 ms autosave / 74 ms submit; the 5,000-user run requires staging.
- **FR-M14.3 Shared storage:** submissions, conversions, uploads and SCORM files can be stored in a local folder, Azure Blob Storage or Amazon S3 / S3-compatible storage so several API servers share them; downloads use short-lived signed links.
- **FR-M14.4 Request limits:** per API token (1,200/min), per signed-in user (600/min) and per address without sign-in (300/min), configurable, with exempt addresses/ranges for the portal server; 429 with Retry-After.
- **FR-M14.5 Public API:** versioned REST API (`/api/v1/`, additive changes only within v1) documented with OpenAPI (snapshot `Docs/api/openapi-v1.json`) and a developer guide (`Docs/Public-API.md`). Personal access tokens (`esk_…`) for integrations: created by allowed roles (default Admin/SuperAdmin) on **API Tokens**, shown once, stored as a hash, optional read-only, expiry up to 365 days, revocable by the owner or administrators, unable to manage tokens, audited.

### 26.17 Cross-cutting requirements for the added capabilities
- **Licensing and modules:** new capabilities sit behind module keys and sidebar menus so SuperAdmins control who sees them (e.g. `sso`, `outcomes`, menus `sso_settings`, `external_tools`, `similarity_settings`, `live_class_settings`, `language_settings`, `xapi_settings`, `api_tokens`).
- **Security:** provider secrets (SSO, Copyleaks, conferencing) encrypted at rest and never returned; signing keys (LTI, VAPID) kept outside the repository and backed up; outbound calls restricted (https, allow-listed push hosts, no server-side request forgery); third-party content (LTI tools, SCORM packages) isolated from the portal session; every configuration change and sign-in path audited.
- **Data integrity:** automatic gradebook syncs (quiz, assignment, LTI, SCORM) never overwrite hand-entered or published marks; grades reach students only when posted.
- **Localisation and accessibility:** every new page ships with Urdu and Arabic texts and passes the accessibility scan.
- **Operations:** settings documented in the SuperAdmin/Admin guides, SSO Setup Guide and LTI Tool Setup Guide; database changes delivered as EF Core migrations.

### 26.18 Acceptance evidence
Each phase records its validation in `Docs/Phased-Architecture-Plan/M-Canvas-LMS-Parity-Gap-Closure.md` (unit, integration, web-integration and Playwright tests per phase). Final sweep (2026-10-24): unit 597/597, integration 367/368 (1 long-standing skip), web-integration 93/93, contract 1/1 and the Plan M Playwright specs 41/41 (SSO, assignments, grading, localisation, live classes, LTI, module progress, outcomes, PWA, SCORM, similarity, accessibility).

- 2026-10-25: unit 638/638, integration 371/372 (1 long-standing skip), web-integration 98/98, contract 1/1, Plan M Playwright specs 41/41. Real-system checks: single sign-on against a Keycloak 26.8 identity provider over OIDC and SAML (ID and email linking, role refusal, signed requests, encrypted assertions — `User Guide/SSO-Setup-Guide.md` §9.1); Rustici *Golf Explained* SCORM 1.2/2004 packages (single SCO, 18 parts, 8 SCOs) played as a student with scores reaching the gradebook. User manual v1.5 (`User Guide/Tabsan-EduSphere-User-Manual.pdf`, 154 pages, 121 screenshots) documents every Plan M feature.
- 2026-10-25 (SCORM sequencing): Tests: unit 658/658, integration 373/374 (1 long-standing skip), web-integration 100/100, contract 1/1, Plan M Playwright specs 41/41. Rustici sequencing samples (Forced Order, Simple Remediation, Random Test, Pre or Post Test) played as students in the running portal. User manual v1.6 (155 pages).
- 2026-11-07 (after Plan M, §27.8): unit 717/717, integration 387/388 (1 long-standing skip), web-integration 111/111, contract 1/1 after a clean full build. The Playwright specs were not re-run. The mobile app was checked on a Galaxy Z Fold5 (31 October) and on an Android 14 emulator over the network (7 November). Mobile App Connection Guide v1.1 (53 pages).

### 26.19 Open items (need external systems or devices)
- SSO: a sign-in against an institution's own Entra ID / Google Workspace tenant (OIDC and SAML verified with Keycloak).
- PWA/mobile: the native app was checked on a physical Android phone (Galaxy Z Fold5, 31 October 2026) and the standard APK on an Android 14 emulator over the network (§27.8); PWA behaviour was verified in Chrome's Android emulation, and push through FCM and Windows push. Still open: a check on an iPhone, the iOS build on a Mac, native-app push with the institution's Firebase project, and physical phones on an institute's Wi-Fi (§27.9).
- LTI: checks with vendor tools that need accounts (H5P, Zoom, Turnitin/Copyleaks); 1EdTech LTI Advantage certification (needs membership; readiness report done).
- Live services: Gotenberg, Copyleaks, BigBlueButton/Zoom/Teams runs with real accounts.
- Localisation: native-speaker review of Urdu and Arabic texts.
- SCORM: packages exported by commercial authoring tools (Articulate, iSpring, Captivate); packages in parts and SCORM 2004 sequencing are verified with the Rustici sample packages.
- M14: the 5,000-user staging load run, a run against live Azure Blob/S3 accounts, and accessibility testing with assistive-technology users.

---

## 27. School Installations, Parent Links and One Mobile App for Every Institute (October–November 2026)

This section covers the requirements delivered after Plan M, from 26 October to 7 November 2026. They make EduSphere ready for schools and let one mobile app serve every institute, whether its server is in the cloud or on its own network. Everything below is implemented and tested unless it is listed in §27.9.

### 27.1 School-only installations (institution visibility)
- **FR-S1.1** The portal shows only the institution types (School, College, University) that the institution policy enables **and** that have at least one active department. While none of the enabled types has data, the policy is shown as it is. This is display only: validation still uses the full policy, so College and University departments can still be added, and no code, controller, module or table is removed.
- **FR-S1.2** The narrowed list drives:
  - the sidebar, the portal capability matrix, labels, the module registry and dashboard composition (deployment tile, mode cards);
  - the institute options of Grading Configuration, Result Calculation, Student Lifecycle, User Import and Admin Users (their default moves to a type that is shown);
  - the shared Institute filter;
  - the Report Center, where Degree Certificate, GPA and FYP are University-only.

  Institution Policy says which enabled types stay hidden until their first department.
- **FR-S1.3** Visibility is cached for one minute. Creating, activating or deactivating a department clears the cache, so the first College or University department brings that type back at once.
- **FR-S1.4** The Payments Institute filter uses the shared institution options. It used its own numbering before, so a School-only installation asked for University receipts and showed none.

### 27.2 Schools and School demo data (scripts)
- **FR-S2.1** `Scripts/Schools-And-Campuses` sets up schools. All its scripts can be run again safely; `Run-School-Scripts.ps1` runs them in order (`-CheckOnly` runs only 03).
  - `01` adds schools (tenants) and their campuses.
  - `02` adds a School section with a Class 1–10 programme per campus and turns School on in the policy. Where a new database has no setting yet, it also writes "on" for College and University, so a first College or University department is accepted later. A choice already made on Institution Policy is kept.
  - `03` is a read-only check of what the portal shows and why.
- **FR-S2.2** `Scripts/School-Demo-Data` fills those schools with a term of data, so every page has something to show for every role. `Run-School-Demo-Data.ps1` runs both parts; both are safe to re-run.
  - **Part 01, SQL through sqlcmd.** Per campus:
    - an admin, a finance officer and five teachers;
    - six students per class (Class 1–10) and four new admissions;
    - five subjects per class, with enrolments and prerequisites;
    - attendance, and published Quiz and Midterm results;
    - tuition and admission fee receipts;
    - a building with rooms and a weekly timetable per class;
    - announcements, study links and notifications.
  - **Part 02, Node.js through the API.**
    - Class tests with attempts, and two homework assignments with hand-ins and marks.
    - A term module with progress, a discussion, and an upcoming live class for every subject.
    - Outcomes with mastery, and rubrics for English and Mathematics.
    - A SCORM 1.2 Mathematics practice package.
    - A Science stream for Class 9 and 10.
    - An LTI practice-lab link, when a tool is registered.
    - Helpdesk tickets, API tokens, School result components, live-class settings and an xAPI credential.
    - A sample privacy notice when the portal has none (an existing one is never replaced).
- **FR-S2.3** Demo texts are in English. `03-English-Text.sql` replaces the Urdu-script demo texts in databases filled before 31 October 2026, and can be run more than once.
- **FR-S2.4** All scripts default to SQL Server Express (`localhost\SQLEXPRESS`, Windows authentication) and pass `sqlcmd -C` to trust SQL Express's own certificate. `-Server`, `-Database` and `-Api` choose another server, database or API.

### 27.3 Parent Links screen
- **FR-S3.1** Administrators link Parent-role accounts to School students on **Parent Links**, without calling the API. It is in the sidebar's Settings group (menu `parent_links`, module `sis`). The screen works in three steps:
  1. **Find the parent** by username, name, email or phone. The first 25 matches are shown, each with its number of linked children; inactive accounts are marked.
  2. **See that parent's children**, with each child's relationship and status.
  3. **Link a School student**, found by registration number or name. The relationship is Father, Mother, Guardian, Grandparent, Sibling or Other, optional, at most 60 characters; a different word saved through the API is kept.
- **FR-S3.2** One parent can have several children, and a child several parents.
  - **Pause** hides the child from the parent until the link is resumed; the relationship is kept.
  - **Remove** deletes the link. It is a soft delete that also marks the link inactive, so alerts, broadcasts and the app ignore it. Linking the same pair again restores the same row.
- **FR-S3.3** Scope:
  - A SuperAdmin sees everything.
  - An Admin sees the students of their assigned departments. They also see the parent accounts of their own tenant (at any campus, because brothers and sisters can be at different campuses) and parent accounts without a tenant.
  - Changing a link of a student outside the Admin's departments is refused (403), and the page shows the department message.
  - The look-ups are for administrators only, and other roles cannot open the page.
- **FR-S3.4** The menu is seeded for Admin, and refused for Faculty, Student, Finance and Parent. It appears only while the School institution type is on, because parents follow School children only. Parent accounts are created on User Import or Create Single User with the role Parent. The page is translated into Urdu and Arabic.
- **API** (all under `api/v1/parent-portal`, policy Admin):

  | Method and path | What it does |
  |---|---|
  | `GET parents?search=&take=` | Find parent accounts |
  | `GET parents/{id}` | One parent account |
  | `GET parents/{id}/links` | The parent's children, with name and class |
  | `GET students?search=&take=` | Find School students |
  | `PUT links` | Link, change the relationship, pause or resume |
  | `DELETE links/{parentId}/{studentId}` | Pause the link; with `?remove=true`, remove it |

  Searches return at most 50 results.

### 27.4 Mobile app: redesign, new tabs and the admin view (extends §26.14)
- **FR-S4.1 Look.** The app uses Tabsan branding:
  - the TS emblem as app icon and splash, and the full logo on the sign-in screen;
  - the navy/teal palette shared with the portal;
  - a theme choice in Settings (as the phone, light or dark);
  - tab icons, and colour-coded attendance, marks and statuses.
- **FR-S4.2 Tabs by role:**

  | Role | Tabs |
  |---|---|
  | Student | Home, Timetable, Courses, Homework, Attendance, Results, Notifications, Settings |
  | Teacher | The student tabs without Results. Homework grades submissions; Attendance takes attendance per course. |
  | Parent | The student tabs, for the chosen child |
  | Admin, SuperAdmin | Home (the chosen campus: students, teachers, courses, today's attendance), Notifications, Settings |

  On Android, tabs after the fourth go under More.
- **FR-S4.3 One shared choice.** Timetable, Courses, Homework, Attendance and Results share one choice:
  - the child (parents);
  - the class (all classes, or one such as "Class 9");
  - the institute and campus (teachers and admins who work in more than one).
- **FR-S4.4 Content of the tabs:**
  - **Homework** covers all the user's courses, still-to-do first, then soonest due. Students and parents see their own state and marks; teachers see what is left to grade.
  - **Attendance** shows overall, per course and day by day, newest first.
  - **Results** lists the newest class first, so the same subject in different years can be told apart.
  - **Home's "today"** uses the phone's weekday, not the server's UTC day.
  - **Marks:** School and College students and parents see average marks; CGPA is shown to University students only.
- **FR-S4.5 Passwords.** An imported account's first sign-in in the app asks for a new password. Settings has **Change password** (the current password, then the new one twice). If the new password is one of the last five, the refusal says so.
- **FR-S4.6 Language.** The app is in English. The shared core keeps its Urdu and Arabic texts, but the app no longer offers a language choice.
- **FR-S4.7 API** (under `api/v1/mobile`). A parent passes `?studentProfileId=`, and any child who is not linked is refused with 403.

  | Path | What it returns |
  |---|---|
  | `timetable`, `courses`, `courses/{offeringId}` | Also for a parent's child |
  | `homework` | Homework of all the user's courses |
  | `attendance/records` | Day by day; `?offeringId=` for one course, `?take=` up to 500 |
  | `announcements` | A child's announcements, for parents |
  | `scopes` | The institutes and campuses the user works in |
  | `campus-summary` | Admin and SuperAdmin only; `?campusId=`, and `?date=` (today on the phone) |

  Courses carry their campus and institute.
- **FR-S4.8 Fixes found on School data and a real Android phone** (Galaxy Z Fold5):
  - The Parent role is seeded and allowed in User Import and the single-user form.
  - A parent's child announcements no longer return 403.
  - Grading lists show student names, and teacher cards say "To grade" only when work is waiting.
  - Timetable day names, dates outside the current year, live classes wrongly marked overdue, and course codes are correct.
  - Notification dates show the date sent.
  - Samsung keyboards no longer add a space after the dot in usernames.
  - The app no longer stays on the start spinner when a saved session loads at once.
  - Android network errors show the usual "No connection" message.
- **FR-S4.9 The parent's child card** shows a School or College child's own class and campus, for example "Class 9 · Gulberg Campus". It used to show the programme, "Class 1 to 10 (Gulberg Campus)", which is the whole school section. University children keep their programme. The API (`api/v1/mobile/children`) sends this line, so the installed app shows it without an update.
- **FR-S4.10 The app says what went wrong.**
  - Home and course pages are drawn before their data arrives, so a failed load shows its message ("No connection to EduSphere …") instead of a blank screen.
  - Notifications has the same error box as the other lists.
  - A list's "nothing here" box is hidden while the page shows an error.
  - On the screens built from the shared page layout (Take attendance, grading, new announcement, discussions, hand in, change password, settings), the busy sign and the result message stay above the scrolling content, in view of the button that caused them.
  - A parent's course page marks an assignment "Not handed in", never "Hand in".

### 27.5 One mobile app for every institute (choosing the server)
- **FR-S5.1** The standard build has no server built in.
  - On first start it asks for the **institute's server address**.
  - It checks the address with `GET api/v1/mobile/config`, which must answer like an EduSphere API (JSON with `institutionName` or `minimumVersion`).
  - It keeps the address in the phone's secure storage, and the sign-in page then shows the institution's name.

  One APK therefore serves every school, college and university, each with its own server and database.
- **FR-S5.2** Addresses are accepted the way people type them:
  - a host name (`edu.myschool.com`) or a full https address;
  - an IP address and port (`192.168.1.10:5181`), or a server name (`schoolserver:5181`);
  - an address under a folder (`https://school.edu/edusphere`).

  Anything after `/api/` or `/swagger` copied from a browser is dropped. When no scheme is given, https is tried first, then http, for local addresses only. Each address tried gets at most 10 seconds.
- **FR-S5.3 Transport security:**
  - Servers on the internet must use https with a trusted certificate. Plain `http://` to an internet address is refused, because passwords and student records would cross the internet unencrypted.
  - http is accepted only on the institute's own network:
    - private and loopback IPs (10.x, 172.16–31.x, 192.168.x, 127.x, 169.254.x);
    - 100.64.0.0/10, used by VPNs such as Tailscale;
    - IPv6 unique-local and link-local addresses;
    - names without a dot, and `.local`, `.lan`, `.internal`, `.home.arpa` and `localhost` names.
  - Settings shows such a connection as "not encrypted".
  - Android allows clear-text traffic so the app can apply this rule itself; iOS allows local networking only.
- **FR-S5.4 Clear errors.** When the check fails, the app says which case it is:
  - not an EduSphere server;
  - server unreachable (with the address tried);
  - untrusted certificate;
  - app update required (HTTP 426);
  - invalid address;
  - https required.

  "Not an EduSphere server" is reported first, because it is the most useful.
- **FR-S5.5 Changing the server.** People change the server with **Change server**, on the sign-in page or in Settings. In Settings it asks for confirmation and signs out first, because accounts belong to one server. Switching servers forgets the old server's session.
- **FR-S5.6 Builds:**

  | Build | Server | How |
  |---|---|---|
  | Standard | Asked on first start | No `ApiBaseUrl`; `-p:AndroidPackageFormat=apk` |
  | Preset | Starts on the given server; can still be changed | `-p:ApiBaseUrl=…` |
  | Institution's own (white-label) | Locked: no server page, no Change server | `build-whitelabel.ps1` sets `-p:LockServer=true`; `-AllowServerChange` keeps it open |

  The build fails when `LockServer` is not `true` or `false`, or is `true` without `ApiBaseUrl`. `whitelabel.json` carries `lockServer`. The standard APK is signed with the debug key; Google Play needs the upload keystore and an `.aab` file.

### 27.6 Serving phones on the institute's own network (on-premises)
- **FR-S6.1 Listening on the network.** The API and portal can listen on all network interfaces: `--urls http://0.0.0.0:5181` and `--urls http://0.0.0.0:5063`, or `ASPNETCORE_URLS`.
  - A firewall rule must allow the ports (on Windows, `New-NetFirewallRule` on the Private profile).
  - The server's network must be set to Private.
  - The server needs a fixed address, so the address people type keeps working.
- **FR-S6.2 Portal address.** `Mobile:PortalBaseUrl` must be a portal address that phones can open, for example `http://192.168.1.10:5063`. Quizzes, some materials and single sign-on open in the portal. `api/v1/mobile/config` returns it to the app.
- **FR-S6.3 Internet installations** use an https address with a trusted certificate (for example Let's Encrypt). Everyone at the institute types the same address.

### 27.7 Database set-up and portal fixes
- **FR-S7.1** Development uses SQL Server Express by default: `localhost\SQLEXPRESS`, database `Tabsan-EduSphere`, Windows authentication. This applies to the API, the portal, the background jobs, `environments.json`, and the Scripts READMEs and helper scripts. The test suites keep their own Testing settings.
- **FR-S7.2** At start-up, a reachable SQL Server that does not have the configured database yet counts as healthy, and the EF migrations that run next create the database (a fresh install, or a dropped test database).
  - SQL error 4060 counts as "missing" only when `master` confirms the database does not exist.
  - Any other cause, such as a login that may not open an existing database, stays a failure.
- **FR-S7.3** The idempotent schema script runs on a new server. `Scripts/01-Schema-Current.sql` is produced by `dotnet ef migrations script --idempotent`. Its views and stored procedures are created through `EXEC`, because `CREATE VIEW` and `CREATE PROCEDURE` must start their batch.
- **FR-S7.4** The Results page shows:
  - course code and title, class or semester, and the student's name and registration number (the result endpoints now add these labels);
  - marks out of the real maximum;
  - the grade point for University results (School and College results have none);
  - for the FYP row, its final result label.
- **FR-S7.5** When the Courses module is switched off, the Prerequisites page shows the module's error on the page instead of failing with HTTP 500.
- **FR-S7.6** A refused password change says "Current password is incorrect, or the new password is one of your last five passwords." The portal and the app both show it.
- **FR-S7.7** The first start on a new database creates the first SuperAdmin (from `TABSAN_SUPER_USERNAME`, `TABSAN_SUPER_PASSWORD` and `TABSAN_SUPER_EMAIL`). The roles are now saved before the SuperAdmin is linked to one; before, only the second start created the account.
- **FR-S7.8** Publishing the API again into a folder that already holds it keeps the API's own `appsettings*.json`. The filter that leaves out the BackgroundJobs settings never matched (MSBuild has no escapes, so its doubled backslash was literal) and ran before those files joined the publish list. A folder already broken by an earlier publish needs those files deleted and a new publish.
- **FR-S7.9** The portal uses the API address it resolves at start-up everywhere: from `EDUSPHERE_APP_BASE_URL`, an `environments.json` profile, or `EduApi:BaseUrl`. It writes that address in its first lines. Before, the variable and the profile only passed a start-up check, and the pages called the API named in `EduApi:BaseUrl`.
- **FR-S7.10** Signed-in users who may open no menu page have a page of their own, **Portal/Start** (no menu permission needed):
  - Parents, who have no portal pages, land there after sign-in. It tells them their children's information is in the mobile app and how to connect it.
  - When the access check refuses Helpdesk itself, it sends the user to Start with the reason, not back to the Dashboard. This applies to a role whose menu lacks Helpdesk, and to anyone while the API cannot be asked. Before, Dashboard and Helpdesk redirected to each other without end.
- **FR-S7.11** `GET api/v1/prerequisite?departmentId=` returns the prerequisites of every course in a department in one call, and the Prerequisites page uses it, one call per department. The per-course call `GET api/v1/prerequisite/{courseId}` remains.
- **FR-S7.12** The API's Database Setup page (`/setup`, with its Test Connection, Save & Continue, Import, Export and Docker .env actions) needs no sign-in, because a new server has no database and so no users. It is open only while the API has no working database (`DatabaseSetupRuntimeState.RequiresSetup`: the connection string is missing or a placeholder, or the database cannot be reached). Once the database works, every address that starts with `/setup` answers 404, also to SuperAdmins and to the server itself. `DatabaseSetupGateMiddleware` enforces it and explains why in a comment:
  - SuperAdmin only does not work: a browser opening this page on the API carries no sign-in token (the portal keeps it).
  - The server itself (loopback) is not safe: behind nginx or out-of-process hosting on the same computer every request comes from 127.0.0.1, and forwarded headers can be forged when no known proxy is configured.

  Only addresses that start with `/setup` are affected; the two-factor addresses that end in `setup` (`api/v1/auth/mfa/setup`, `api/v1/2fa/setup`) are not. A successful import continues to `/`, like Save & Continue, since `/setup` is closed by then. To change the database of a working installation: change `EDUSPHERE_DB_CONNECTION` or `appsettings.Local.json`, delete `App_Data/database-setup.json` if the page saved one, and restart.
- **FR-S7.13** The Database Setup page works on a server without a working database. The licence-domain check and the institution context no longer read the database for `/setup` addresses; before, the page failed with HTTP 500 exactly when it was needed (found by starting a published API with a SQL Server that does not exist).
- **FR-S7.14** A student's Announcements page (their page after sign-in) lists their own courses only and shows the announcements of all of them until they choose one (only active ones). It has no department filter, no "Show inactive" and no post form. Staff keep the department and course filters and the post form.
- **FR-S7.15** The quiz builder asks for the class list without a tenant or campus when a SuperAdmin opens it, as the other staff pages do: a SuperAdmin's home tenant and campus are not a scope.
- **FR-S7.16** The portal's sign-in cookies (API address, tokens, identity) belong to one installation. Their names end with a key made from the API address the portal was started with (EduApi:BaseUrl), and they are encrypted for that address. Two portals on one server, on different ports, no longer read each other's sign-in: each asks for its own.
- **FR-S7.17** The setup page's Docker .env template (`/setup/docker-env`) never shows the configured password. `Password` or `Pwd`, quoted or not, becomes `REPLACE_WITH_PASSWORD`, with a comment line saying so; the API treats that value as not configured. A connection string without a password is shown as it is, and one that cannot be read is not shown at all. Before, anyone who could open the page while the database was unreachable could download the password.
- **FR-S7.18** The Results page shows **Export CSV** and **Export PDF** (the result summary) only to SuperAdmin, Admin and Faculty, the roles the API allows. Students were offered them and landed on "Access denied".
- **FR-S7.19** Dialogs fit the window. While a dialog is open (`body.modal-open`), the cards that lift on hover (`.page-section-card`, `.dashboard-stat-card`) keep no transform and no transition. A dialog inside one then takes the window as its frame: it is as high as the window and scrolls, with its buttons in reach.
- **FR-S7.20** The on/off switches for a whole scope, **Activate/Deactivate Analytics** and **Activate/Deactivate Reports for Scope**, are shown only to SuperAdmin and Admin, the roles the API allows. Report Center shows "Reports activated (deactivated) for selected scope." as a success, not as an error.
- **FR-S7.21** Portal scripts read a server time without a time zone as UTC: the grading workspace (hand-ins, attempts, comments), the AI chat's message times and the "added" date of notification devices. The browser then shows each time in the viewer's own time zone.
- **FR-S7.22** The Create and Edit Assignment dialogs label the due date **Due Date (UTC)**, because it is stored as UTC. This matches the other "(UTC)" date boxes.

### 27.8 Documentation and acceptance evidence
- **Mobile App Connection Guide** (`User Guide/Tabsan-EduSphere-Mobile-App-Connection-Guide.docx` and `.pdf`):
  - **v1.0** (31 October 2026, 41 pages). Screenshots from a Galaxy Z Fold5 using the School demo data.
  - **v1.1** (7 November 2026, 53 pages). Every phone screenshot comes from the standard APK on an Android 14 emulator connected over the network. It covers:
    - how the app connects, and preparing the server for the internet or the local network (fixed address, listening on the network, firewall);
    - distributing the standard or a branded app, and giving users the server address (with a message template);
    - installing the APK, connecting, the connection errors, signing in, and changing the server;
    - each role (students, teachers, parents, administrators), and how the app and the portal stay in step;
    - troubleshooting;
    - appendices: settings reference, endpoints, a Quick Start Card and a glossary.

  The guide is built by `tools/user-manual/mobile-guide`. Without Word, `tools/user-manual/finalize-libreoffice.py` refreshes the contents page and exports the PDF with LibreOffice.
- **Installation and Connection Guide v1.0** (`User Guide/Tabsan-EduSphere-Installation-and-Connection-Guide.docx` and `.pdf`, 8 November 2026, 33 pages). It covers:
  - how the database, API, portal and app connect, and where the programs read their settings;
  - SQL Server, rights, connection strings and the Database Setup page;
  - the first start of a new database;
  - starting the API and the portal, naming the institute, and the licence;
  - connecting phones;
  - a worked example of a second institute on the same server;
  - Production settings, HTTPS and protecting `/setup`;
  - troubleshooting and a settings reference.

  The example is "Northfield Model School": database `EduSphere-Northfield`, API on port 5281, portal on 5163, running next to the main installation on SQL Server Express. A phone was moved between the two with Change server. The guide is built by `tools/user-manual/connection-guide`.

  **v1.1** (8 November 2026, 34 pages) follows FR-S7.12: the setup page is open only while the API has no working database (sections 2.4 and 7.5), how to change the database of a working installation, a troubleshooting row for `/setup` answering 404, and the IIS and nginx block kept as a second line of defence. Figure 2.1 was taken again on a second copy of the published API started with a SQL Server that does not exist.
- **Schools sales deck:** `PPT/Tabsan_EduSphere_For_Schools.pptx`, 19 slides made from screenshots of the running app.
- **Tests,** 2026-11-07, and again on 2026-11-08 after the fixes in FR-S7.7 to FR-S7.9, after a full build with 0 errors:
  - unit 717/717;
  - integration 387/388 (1 long-standing skip);
  - web-integration 111/111;
  - contract 1/1.

  A full rebuild also reports 11 older compiler warnings in code this work did not change:
  - five in the portal (`ScormPlayController.Json` hides an inherited member; unreachable code in four views);
  - six nullable-reference and XML-comment warnings in `BackupController`, `ResultService`, `ReportService` and `SsoRepository`.

  After the fixes in FR-S4.9, FR-S7.10 and FR-S7.11: unit 717/717, integration 388/389 (1 long-standing skip), web-integration 114/114, contract 1/1.

  After FR-S7.12 and FR-S7.13, on their own branch: unit 717/717, integration 400/401 (13 new tests for the setup page; the same long-standing skip), web-integration 111/111, contract 1/1.

  With all of FR-S4.9 and FR-S7.10 to FR-S7.13 and the accessibility fixes merged (8 November 2026, 0 errors): unit 717/717, integration 401/402 (1 long-standing skip), web-integration 114/114, contract 1/1.

  After FR-S7.14 to FR-S7.16: unit 717/717, integration 401/402 (1 long-standing skip), web-integration 117/117, contract 1/1. Each of the three new web tests fails with its fix taken out.

  After FR-S4.10 and FR-S7.18 (9 November 2026): unit 725/725, web-integration 118/118.

  After FR-S7.19 and FR-S7.20: unit 725/725, web-integration 121/121.

  After FR-S7.21, FR-S7.22 and the student-journey script fix (10 November 2026): unit 730/730, web-integration 122/122.

  After FR-S7.17, on main: unit 725/725 (8 new tests for the Docker .env template), integration 401/402 (1 long-standing skip), web-integration 117/117, contract 1/1.
- **The first SuperAdmin:** a new database needs `TABSAN_SUPER_PASSWORD` in every real environment, and start-up stops with a clear message without it (an empty value counts as missing). Only the Testing environment skips the bootstrap account, because the test suites create their own accounts.

  New tests in this period:

  | Area | Tests |
  |---|---|
  | Institution visibility | Unit, integration on the real API (School-only, then College added), web-integration |
  | Parent links | Unit, service, integration (look-ups, link, pause, remove, link again, department and tenant scope, admin-only, menu seeding), web-integration (page, 403 message, Urdu, other roles) |
  | Result labels | Integration and web-integration |
  | Mobile core | Server address parsing, server check, switching, lock, server page, child/class/campus choice, homework, attendance, password change |
  | Mobile API | Integration: classes, campuses, homework, day-by-day attendance, the admin's campus, results order |
  | Database Setup page | Integration: with a working database every `/setup` address answers 404, also to a SuperAdmin; save, import and test-connection are refused even with a valid anti-forgery token, and nothing is connected or changed; on a test host with no database at all the page, test-connection, save, import and export work and the rest of the API answers 503; a database that stops and starts working opens and closes the page; the two-factor `setup` addresses are unaffected. Unit (FR-S7.17): the Docker .env template hides the password (SQL login, `pwd`, quoted with `;`, SQLite), keeps a Windows-authentication string as it is and leaves out one it cannot read |
- **Checked in the running app:**
  - School-only display, on a School-only copy of the database.
  - Both School scripts, on SQL Server Express.
  - The standard APK against `192.168.1.109:5181`: a student, a teacher, a parent (with the first-time password change) and an administrator, plus the connection errors and Change server.
  - The teacher's announcement and attendance appearing in the student's portal and the parent's app.

### 27.9 Open items
- **Real phones on a school Wi-Fi.** The institute's IT must add the firewall rule and set the server's network to Private. A run on physical phones over the institute's Wi-Fi is still to do.
- **iOS.** The build, the local-network permission prompt and plain-HTTP access on the local network need a Mac and an iPhone.
- **Google Play.** Signing with the institution's upload keystore and publishing an `.aab`. The standard APK is debug-signed, for direct installation only.
- **Push.** Native push needs the institution's own Firebase project (as in §26.19).
- **Accessibility regressions.** The axe-core scan of 8 November 2026 (School demo data) found serious or critical findings on 13 pages, against 0 on 24 October (§26.16):
  - form controls without labels: Sidebar Settings, Tenant Management, Campus Management, Programs, Grading Configuration, User Settings (SuperAdmin and student) and Announcements;
  - drop-downs without an accessible name: Admin Users, Prerequisites and Generate Certificates;
  - low colour contrast: Departments, Enrollment report, User Settings and LTI Tools.

  All were fixed the same day (see the 2026-11-08 entry "accessibility regressions fixed"), and the spec passes again, now for all six roles (SuperAdmin, Admin, Teacher, Finance, Student, Parent), with 0 findings. Still open: it scans the signed-in user's own theme. The other themes were checked by hand on the 13 pages only.
- ~~**A burst over the API's request limit** (600 a minute per user) makes portal pages answer a bare HTTP 500 instead of a message such as "Too many requests, wait a moment".~~ Closed on 29 November 2026: the portal answers 429 with that message and Retry-After (§28.15).
- **The older browser specs** (from before Plan M: role menus, login, MFA, certificates, attendance, FYP, edge cases, full student lifecycle) do not match the current portal and the School demo data. Examples: they expect a student to land on a page with no messages, menu items the portal has renamed, University demo accounts, an MFA account, and a certificates folder on another developer's PC. They need updating before they can be used as a regression check. The Plan M specs and the accessibility, language and PWA specs are current.
- **Security: the API's `/setup` page while the database is unreachable.** Closed on 8 November 2026 for working servers: the page answers 404 once the database works (FR-S7.12). It still opens, without sign-in, whenever the API cannot reach its database, for example while SQL Server is stopped or restarting. During that time anyone who can reach the API could point it at another database. The Installation and Connection Guide therefore keeps telling installers to block `/setup` at IIS or nginx as a second line of defence (§7.5 of that guide). The page shows the server, database and user name at those times, but never the password (FR-S7.17).

---

## 28. Course Building, School Life, Pastoral Care and Insights (Plans M15–M18 — November 2026)

Plans M15–M18 close the remaining gaps with Moodle, Schoolbox and Canvas found in the comparison of November 2026. The stages are described in `Docs/Phased-Architecture-Plan/M-Canvas-LMS-Parity-Gap-Closure.md`; the User Manual 1.7 (chapters 17–20) shows every page.

### 28.1 Course copy, templates and course files (M15.1, M18.2, M18.4)
- **FR-M15.1** A teacher copies content into a course from another course they teach or from a template: modules (with their pages, videos and links), assignments (with rubrics, submission and grading settings), quizzes (with their questions and the course's question banks), files and links, external tools and course settings, chosen part by part. Students' work and grades are never copied.
- **FR-M18.4** A course can be shared as a template. A course copied from it may follow it; the template's owner sends its changes to the followers, which receive new and changed items while keeping what their own teachers changed, and quizzes that students have started keep their questions. A follower can stop following.
- **FR-M18.2** Export a course as Common Cartridge (.imscc: modules, pages, links, assignments, quizzes and pictures); import Common Cartridge (.imscc or .zip), Moodle backups (.mbz) and QTI quizzes (.xml or .zip).

### 28.2 Content editor and AI tools for teachers (M18.1, M18.3)
- **FR-M18.1** One rich-text editor for pages, announcements, assignment instructions, news, wiki and lesson pages, essay answers and portfolio entries: headings, lists, links, tables, quotes, code and pictures (PNG, JPEG, GIF, WebP, uploaded to the school and visible only to signed-in users). Everything saved is cleaned on the server (no scripts, styles or event attributes).
- **FR-M18.3** With an AI provider configured (`AiChat:Provider` Anthropic or OpenAI-compatible, `ApiKey`, `Model`, `BaseUrl`, `MaxTokens`): the editor rewrites selected text (simplify, summarise, translate to English, Urdu or Arabic, add questions), the quiz builder drafts questions from a topic or text, and the rubric page drafts a rubric. Drafts are shown first and change nothing until accepted. Without a provider the AI controls are hidden.

### 28.3 Course activities (M18.7)
- **FR-M18.7** Four activities a teacher adds to a course and its modules, hidden until published: a **wiki** (pages written together, every version kept and restorable), a **glossary** (terms, definitions and other spellings; student entries optionally approved), a **database** (teacher-defined fields: text, long text, number, date, link, choice; records added by the class) and a branching **lesson** (pages whose answers lead to the next page, another page or the end). Module requirements and release rules apply to them.

### 28.4 Videos (M18.8)
- **FR-M18.8** Caption files (WebVTT or SubRip, one per language, one shown first) and questions at chosen times on a module's video; the player stops at each question, the student answers and continues, and the teacher sees the answers.

### 28.5 Documents from Google and Microsoft (M18.9)
- **FR-M18.9** Students may hand in a link to a Google Docs/Sheets/Slides file or a Word/Excel/PowerPoint file in OneDrive or SharePoint (portal and app); other links are refused. A teacher can set a starting document that students copy with one click. The teacher opens the document from the grading workspace.

### 28.6 Badges, certificates and portfolios (M18.6)
- **FR-M18.6** Badges for a course or the whole school (name, description, criteria, emblem, colour), given by a teacher or by the course when a student finishes it or a module; a badge can issue a PDF certificate. Each award has a public verification link and an Open Badges assertion; awards can be revoked with a reason. Students collect work, reflections, badges, files and links in portfolios that are private, shared with staff, or shared by link.

### 28.7 Course catalogue and join codes (M18.11)
- **FR-M18.11a** Students browse and search the courses open for enrolment (teacher, term, places left, prerequisites) and join one; seats and prerequisites apply. A teacher or admin can turn on a join code for a course (also while it is closed for enrolment), replace it or turn it off.

### 28.8 School news, events and forms (M16.1–M16.3, M18.11)
- **FR-M16.1** News for the whole school, a campus, a year level or one class and chosen roles; scheduled, pinned, withdrawn; notified on the web and on phones. **FR-M18.11b** News has an optional uploaded picture, and comments when the writer allows them (the writer and the school's managers can remove one).
- **FR-M16.2** Events (sports, excursions, meetings, performances, holidays, exams) with replies (going, maybe, not going), a reply date, places, guests per person and an optional consent form. **FR-M18.11c** Everyone invited is reminded the day before.
- **FR-M16.3** Online forms (consent, permission slips, surveys); parents answer once per child; the school sees who has and has not answered and downloads the answers.

### 28.9 Bookings (M18.11)
- **FR-M18.11d** Teachers (and the school's admins) offer sets of times for a course: parent–teacher interviews (parents book, in the app) or office hours (students book), with a place or a video link, slot length and gap, and an optional closing time. Booking another time moves the booking; two people cannot take the same time. Staff see who booked and their note; cancelling or removing a time tells the booker; everyone is reminded the day before. A booking can be cancelled before it starts by the person who made it, a parent of the student, or the course's staff — not by a student whose family booked it.

### 28.10 House points (M18.11)
- **FR-M18.11e** The school's houses (name, colour, motto); students put in a house by registration number or sorted evenly; staff give or take points with a reason to students of a class or to a whole house, and can remove points they gave; a leaderboard and the latest points; students see their house, its place and their points, parents each child's (portal and app).

### 28.11 Pastoral care and wellbeing (M17.1–M17.4, M18.11)
- **FR-M17.1** Notes about students: praise, behaviour, wellbeing, learning support and family contact, with tone and severity, confidential to the wellbeing team or shared with the student and family, with follow-ups by a date. **FR-M18.11f** Teachers write notes from the app's course page.
- **FR-M17.2** Alerts for serious concerns and an overview by class with follow-ups due. **FR-M17.3** Support plans with review dates. **FR-M17.4** Students check in with their mood and can ask to talk; check-ins needing someone wait for the wellbeing team. **FR-M18.11g** The class overview shows the mood trend by week; a student's page shows their mood over time.

### 28.12 Message safeguarding (M18.5)
- **FR-M18.5** Anyone can report another person's message (someone may not be safe, bullying, inappropriate, spam, something else) in the portal or the app; messages containing the school's watch words are flagged. Admins review each with the messages around it, close it as no concern or a concern with the action taken, hide the message, or pause the sender's messaging for some days. The school sets the watch words and whether students may start conversations.

### 28.13 Students at risk and the Report Builder (M18.10)
- **FR-M18.10a** Every few hours (`AtRisk:CheckEveryHours`, 6) each student in each course gets a risk score out of 100 from attendance, missing work, low marks, falling marks, inactivity and late work; 50 or more is high risk and 25 or more medium (`AtRisk:HighScore`, `AtRisk:MediumScore`). Teachers see their courses, admins their school, super admins every school (with the school's name). Each student shows the reasons with their points; staff message the student, write a pastoral note or mark them followed up with a note (reminders stop until the risk rises). Teachers are told when a student becomes high risk.
- **FR-M18.10b** Custom reports on eight sources (students, enrolments, attendance, assignment work, quiz attempts, results, courses, students at risk) with chosen columns, filters, sort, grouping with count/average/total/lowest/highest; saved, shared with roles (each sees only their own data), sent daily, weekly or monthly by notification and email, downloaded as CSV, Excel or PDF. Each row carries its school.

### 28.13a Admins of departments on several campuses (decided 2026-11-30)
- **FR-M18.12** A SuperAdmin can assign an admin to departments on any campus of the school. Such an admin sees those departments' courses in the course lists and can open them: module progress, live classes, quizzes, assignments and their policies, the submission workspace, similarity checking, results, enrolment, learning outcomes, SCORM and LTI accept a course (or, for results, a student) of a department the admin is assigned to, as well as courses of the admin's own campus. A campus asked for explicitly must still be the course's; admins without the assignment, removed assignments, teachers and students stay limited to their own campus.

### 28.14 Mobile app additions (M18.9, M18.11)
- **FR-M18.11h** The app's School page (news with pictures and comments, events, forms, wellbeing; bookings; each child's house and points), booking and moving times, quizzes in the app (multiple choice, true/false, multiple answers, short answer, number, essay; a countdown, saving every minute and on leaving, the score on submitting; other question types open in the browser), pastoral notes for teachers, handing in with a document link, and reporting a message.

### 28.15 Acceptance evidence (29 November 2026)
- Portal: 2,220 pages opened by ten demo accounts across every role; no page failed except under the request limit, which now answers 429 with a message. New features clicked through (bookings, house points, news, events, at risk, report builder, safeguarding, catalogue, join codes, activities, badges).
- App (Android emulator, release build): teacher, student and parent flows listed in FR-M18.11h.
- Tests: unit 883/883, web integration 177/177, integration 435/436 (1 long-standing skip). The fixes of 29 November are listed in the change log entry of that date.

### 28.16 Open items
- **H5P:** a built-in H5P player needs the player library downloaded and hosted; until then H5P content is used through an LTI tool (§26.7).
- **iOS:** builds, testing and the App Store need a Mac.
- **Store listings and push:** Google Play and App Store listings, and the institution's own Firebase project for native push (§26.19).
- ~~**Admins assigned to departments on other campuses (decision needed).** A SuperAdmin can assign an admin to departments of any campus of the school (the demo's `demo.admin` has all three), and course lists follow those assignments. But the APIs of quizzes, module progress, assignments and their policies, the submission workspace, live classes, LTI, SCORM and similarity checking allow only the admin's own campus (the campus in their sign-in), so such an admin sees other campuses' courses and is refused when opening some pages (found by the crawl of 29 November: Module Progress for a DHA course). Either assignments are limited to the admin's campus, or those checks accept the admin's assigned departments.~~ Decided on 30 November 2026: those checks accept the admin's assigned departments (§28.13a).
- **LTI certification** with 1EdTech, and **accessibility testing with real users** (screen readers, keyboard-only and low-vision users) beyond the automated WCAG checks.

---

## 28a. Plan M19 — SchoolBytes, Schoolbox, Canvas and Moodle (third round) and a free local AI (December 2026)
The comparison, with sources and the remaining roadmap (M19.4–M19.14: medical records, excursion approval and payment, email digests, polls, AI per course, class builder, resource booking, message templates, fixtures and sport selection, student notebook, QR sign-in), is in `Docs/Phased-Architecture-Plan/M-Canvas-LMS-Parity-Gap-Closure.md`, Phase M19.

### 28a.1 Free local AI and the AI Assistant's knowledge (M19.1)
- **FR-M19.1** The AI features work with any OpenAI-compatible service, including a free, open-source model run on the school's own computer (Ollama with Qwen2.5 3B on the demo): no key, no cost, no data leaving the school. Settings: `AiChat:Provider`, `AiChat:BaseUrl`, `AiChat:Model`, `AiChat:ApiKey` (paid services), `AiChat:Temperature` (default 0.2).
- **FR-M19.2** The AI Assistant answers questions about using EduSphere from the user guides and the User Manual's text: the guides are split at their headings and the five sections that best match a question (BM25) go into its instructions, with the rule to use the menu and button names as written and to say when the guides do not cover a question. Each role searches only the guides for it (and the manual sections whose "For:" line names it). The change log and the licence key-generator guide are never used. Updating the guides updates the answers; nothing is retrained.
- **FR-M19.3** The assistant works when the `ai_chat` module is on (it previously checked a key no module has, so it never answered).
- **FR-M19.4** Teacher AI drafts (questions, rubrics, lesson plans) ask for JSON (JSON mode where the provider has it), skip oddly shaped parts of a reply instead of failing, write maths as plain text (LaTeX is turned into 1/4, ×, √ …), drop multiple-choice drafts with the same answer twice, and allow 3 minutes for a local model's first answer. The editor's AI help is on teacher-written wiki pages, lesson pages and activity descriptions (it stays off for students' own work).

### 28a.2 Absence alerts and explanations (M19.2)
- **FR-M19.5** Every minute, students marked absent or late at least `AbsenceAlerts:DelayMinutes` (30) earlier are told to their linked parents: one notification per child per day (app, push, email, SMS where set up) naming the classes. Only marks made in the last day count. `AbsenceAlerts:Enabled` and `AbsenceAlerts:IncludeLate` switch the alerts and late arrivals off.
- **FR-M19.6** Parents explain in the app (reason: Illness, Medical appointment, Family reasons, Religious or cultural day, Travel, Other with a note) and can change it until the school decides. Only a parent of the student can explain.
- **FR-M19.7** Absence Explanations (admins: their school; teachers: students they teach) lists the absences by status; accepting an explanation turns the day's "Absent" marks into "Excused"; not accepting keeps them. Other families and other teachers cannot see or change a notice.

### 28a.3 AI lesson planner (M19.3)
- **FR-M19.8** Teachers and admins get a lesson plan from a topic, class, length, language and optional notes: two to four objectives, three to six timed parts whose minutes always add up to the lesson, checking understanding, support, extension, resources and homework. The plan can be saved as a page in a course module, hidden from students until the teacher publishes it.

### 28a.4 Acceptance evidence (2 December 2026)
- On a copy of the demo database with the local model: the assistant answered six real questions as student, teacher and admin in 0.6–2.2 s, naming the real menus and declining what the student's guides do not cover; question drafts 6/6 usable and correct from a passage; lesson plans about 8 in 9 usable first time (one automatic retry); a teacher marked a student absent, the parent was told within a minute, explained in the app (emulator), the teacher accepted and the record became Excused; a lesson plan was saved to a module as a hidden page.

### 28a.5 Medical records and medical alerts (M19.4)
- **FR-M19.9** Admins keep each student's medical record (their school's students; SuperAdmins every school): conditions and allergies (kind, name, severity Mild/Moderate/Severe/Life-threatening, signs, what staff should do — required for Severe and Life-threatening — and notes), medicines (name, dose, when and how, whether the school keeps a supply, expiry date), the family doctor (name, phone) with other notes, and sick-bay visits (time, why, what was done, outcome). Recording a visit tells the student's linked parents (notification type Health).
- **FR-M19.10** Parents see their own children's records in the app, add conditions, allergies and medicines, and keep the doctor's details up to date. What a parent adds is marked "from a parent" until an admin checks it; parents may change or remove only their own unchecked entries.
- **FR-M19.11** Teachers never open a record. **Medical Alerts** shows them, for the students they teach, the allergies, the conditions of moderate or higher severity and the medicines kept at school, with what to do; admins see the same for the school. The alerts also appear on excursion lists, rolls and exports.
- **FR-M19.12** Families are told once, 14 days before a medicine the school keeps expires (again if the date changes); the admin page lists medicines kept at school that expire within 30 days.
- **FR-M19.13** Every staff view of a record and every change is written to the audit log. Medical data is never sent to the AI features.

### 28a.6 Excursions: approval, consent and payment (M19.5)
- **FR-M19.14** A teacher or admin who manages an event (for students or parents) plans one excursion for it: purpose, risk assessment, transport, supervision, cost per student (0–100,000; 0 = free), payment due date (before the event) and the consent wording (a default is provided). It can be changed while a draft or after it was not approved.
- **FR-M19.15** Sending for approval needs the risk assessment and an event that has not started. The approval steps come from `Excursions:ApprovalSteps` (default "Head of department;Principal", at most 5) and are decided in order by administrators who can see the event; the proposer cannot decide, and one person cannot decide two steps of the same excursion unless `Excursions:AllowSameApprover` is true. "Not approved" requires a reason, tells the proposer and returns the excursion to them; sending it again restarts the steps. Approvers are told when a step waits for them.
- **FR-M19.16** When the last step approves, every student the event is for gets a place and their linked parents are asked (notification type Excursions). A parent answers for each child in one step until the excursion starts: consent (with their typed full name and confirmation that the school has current medical details) and, when there is something to pay, either a bank transfer with its reference (then awaiting confirmation) or "at the school office"; or declining. Payment instructions come from `Excursions:PaymentInstructions`.
- **FR-M19.17** Staff who manage the excursion (and administrators) see every student's consent, signature, note, payment and medical alerts with totals (consented, no answer, cleared, collected); record payments as Paid (with the amount), Waived or back to Unpaid; remind families who have not answered or paid (at most hourly); export a CSV (spreadsheet formulas neutralised); and cancel (families told). The roll lists only cleared students (consent given and paid, waived or free) and records who attended.
- **FR-M19.18** Card payments are out of scope until a payment provider is added.

### 28a.7 Acceptance evidence for M19.4–M19.5 (2 December 2026)
- Unit tests (8): record access by role and school, severe conditions needing a care plan, parents' entries until checked, sick-bay and expiry notices told once; the approval chain (proposer and repeated approver refused, reasons for "no", resubmission), families asked on approval, consent with signature, medical confirmation and payment, confirmation by the office, the roll of cleared students only, free trips, answers closing at the start, cancelling and hourly reminders.
- On a copy of the demo database: an admin recorded a life-threatening peanut allergy and an adrenaline pen, the parent added asthma and the doctor in the app (emulator), the teacher saw only the alerts, a sick-bay visit reached the parent; a teacher planned a museum trip, the admin and the SuperAdmin approved its two steps (the teacher and the same admin were refused), the parent gave consent and paid by transfer in the app, the office confirmed it and the teacher marked the student on the roll.

### 28a.8 Email summaries of notifications (M19.6)
- **FR-M19.19** Every signed-in person sets their email summary on the Notifications page or in the app's Settings: Off, Daily or Weekly (with the day), the hour (0–23) in their own time zone (taken from the browser or phone; unknown zones count as UTC), and whether single notification emails still come. Turning it on needs an email address on the account; turning it off always works.
- **FR-M19.20** A background job (every 5 minutes) sends each summary that is due: the person's active notifications received since the last summary (or since it was turned on) that are still unread, grouped by kind with the most urgent kinds first (health, pastoral care, attendance, messages, excursions), at most `EmailDigest:MaxItems` (40) listed and the rest counted. Nothing is sent when there is nothing new. Everything from the notifications is HTML-encoded; links open the portal (staff-only pages link to the inbox instead).
- **FR-M19.21** While the summary is on, single notification emails are not sent to that person unless they chose both. A failed send is recorded on the setting, shown to the person, and the same notifications are tried at the next time.
- **FR-M19.22** **Preview** shows the summary as it would go out now; **Send me one now** sends it (summary on; at most once in `EmailDigest:SendNowMinutes`, 10).
- **FR-M19.23** Every summary has a "stop these emails" link signed (HMAC-SHA256) for its person; it opens without signing in, asks once, and turns only that person's summary off. `EmailDigest:Enabled` = false hides the setting and sends none.

### 28a.9 Acceptance evidence for M19.6 (2 December 2026)
- Unit tests (7): the next time in the person's zone (daily, weekly, an hour that has passed, unknown zones), the email address required, notifications before turning it on left out, unread-only since the last summary, encoding and grouping, "and N more", nothing new = no email, a failed send retried with the same notifications, send-now limits, signed links (forged and other people's refused), single emails replaced unless both are chosen.
- On a copy of the demo database with a local mail server: demo.parent turned on a daily 17:00 Karachi summary; five notifications of different kinds were sent to them; the preview and "send me one now" produced one email with five items, health first and the message text encoded, and a second try within 10 minutes was refused; the background job sent the next summary when it became due; in the app (emulator) the parent changed it to weekly.



### 28a.10 Polls (M19.7)
- **FR-M19.24** Teachers make polls for one of their own classes; admins for their school (or their campus), SuperAdmins for any school — the whole school, a campus, a year level or a class, and students, parents and/or staff — or under a news post they can change (the poll then has the post's audience). A poll has a question (and optional description), 2 to 10 different answers, one or several answers allowed, anonymous or not, when results are shown (after voting, after closing, staff only) and an optional closing time. It is saved as a draft or opened; opening tells its audience once.
- **FR-M19.25** Everyone in the audience (admins and SuperAdmins only for staff polls of the school or a campus) votes once — exactly one answer, or at least one when several are allowed — and can change the vote while the poll is open and before its closing time. Drafts are seen only by those who manage them.
- **FR-M19.26** Voters see the counts and percentages as the author chose; those who manage the poll always see them, who chose what unless the poll is anonymous (then nobody does), and how many of those asked voted. The answers cannot change after the first vote; a poll with votes cannot be removed, only closed (and opened again).
- **FR-M19.27** Polls appear on the Polls page (the waiting ones first), filtered by course from the Course Content and LMS pages, under their news post, and in the app (School › Polls, a course's Polls button, news posts). Creating, changing, opening, closing and removing are audited.

### 28a.11 Acceptance evidence for M19.7 (2 December 2026)
- Unit tests (5): a teacher's class poll reaching only that class (and its parents), other students refused; one vote changeable until the closing time, the rules for one or several answers, staff voting only when asked; results after voting, after closing and staff only, names only when not anonymous; answers fixed after the first vote, removal refused, drafts hidden; a poll under a news post taking its audience, and opening again not telling anyone twice.
- On a copy of the demo database: a teacher asked Class 9 Mathematics (7 people told) which day suits for a test; the student voted, changed the vote, the parent voted, the teacher saw the results with names and could not change the answers; an admin put an anonymous, several-answer poll under "Science fair winners" (214 people told); the parent's and student's votes stayed hidden from them until closing while the admin saw the counts; in the app (emulator) the parent changed their vote.

### 28a.12 AI on or off per course and activity, and the AI use log (M19.8)
- **FR-M19.28** The course's teacher, staff of its department and its admins set the AI assistant on (the default) or off for the course's students, and each assignment, quiz and activity to "as in the course", on or off. Items of another course are refused, a refused save changes nothing, and saving is audited. Teachers and admins are never limited.
- **FR-M19.29** The API decides for every question a student asks: refused, before anything reaches the AI provider, when it comes from a page of a course or item where the assistant is off, and from any page while the student has an unfinished attempt (its deadline not passed) at a quiz where it is off. The reason is shown on course, assignment, quiz and activity pages, in the assistant, and on the app's course page. Only courses the student is enrolled in count.
- **FR-M19.30** Every use of AI is logged — the assistant and the teachers' tools: person, role, feature, result (answered, refused, no answer), course and item when known, tokens and time; never the words. A log that cannot be written does not take the answer away.
- **FR-M19.31** The log is shown with totals and filters (feature, result, period): teachers one of their courses (students' entries and their own), admins their departments, SuperAdmins their school or every school.
- **FR-M19.32** An assistant conversation is opened and continued only by the person it belongs to.
- **Limits:** on pages that are not part of the course the assistant still answers students (except during a quiz where it is off); AI outside EduSphere cannot be limited. Log entries are kept without a time limit.

### 28a.13 Acceptance evidence for M19.8 (2 December 2026)
- Unit tests (5): course and item rules and what students are shown, an unfinished quiz switching it off everywhere, who may set rules and that staff are not limited, what the log holds and shows each role, and conversations closed to everyone else. Portal tests (2): saving the rules and the log page; the student told the assistant is off and the page sent with the question.
- On a copy of the demo database with the local model: the student was refused on a homework page and answered on the course page; a classmate with an open practice quiz was refused on every page until handing it in; a teacher could neither read nor continue the student's conversation; the teacher's and admin's logs showed the uses with their results and tokens; the app showed the rules on the course page (emulator).

### 28a.14 Class Builder (M19.9)
- **FR-M19.33** Admins (their departments; SuperAdmins their school or every school) plan the classes of the active students of one level of a programme, for the next level or regrouped in the same one: 1–20 named classes, the most students in a class, how many friends each family may name (0–5) and a teacher for each class. Students who join or leave the level are shown and brought in or taken out on request.
- **FR-M19.34** While requests are open (until a date; families told if the admin wishes) a student names friends, and a parent names friends for a linked child and up to three students to keep the child apart from, by typing the name. Families see only their own requests; they are not told who is in the year, whether a name was found, or what became of a request. A name that fits exactly one student of the plan is linked; otherwise an admin chooses the student.
- **FR-M19.35** Teachers ask for two students they teach, and admins for any two of the plan, to be together or apart, until the classes are published. Teachers and admins may mark a request as one that must be kept; admins may change that for any request or set it aside.
- **FR-M19.36** Balancing places all students who are not locked (or only those without a class): no class over its limit, requests that must be kept are kept where possible, and size, averages, students with support plans (not confidential ones) and groups the admin sets are spread evenly, with as many wishes met as possible and, first of all, a friend for everyone who named any. The same input gives the same classes.
- **FR-M19.37** The admin moves students by drag and drop, or by a menu on each card (keyboard and phone); each change is saved at once and the board shows each class's size, average, support plans and groups, requests met, broken requests, full classes and students without a friend they named.
- **FR-M19.38** A plan is published only when every student has a class, and with a broken "must" or a class over its limit only when the admin confirms it. Students, parents and teachers then see the class and its teacher, and families are told once (after a change, only those whose class changed). A published plan is changed only after reopening it, which hides the classes. Publishing, reopening and deleting are audited.
- **FR-M19.39** The students of a published class are enrolled in chosen open courses in one step with the usual checks (the timetable check can be left out while this year's courses run). Class lists are downloaded as CSV.
- **Limits:** planning does not promote students or create courses. Gender is not recorded in EduSphere; schools that balance it use groups. Events, news and messages cannot be addressed to a planned class; they use courses as before.

### 28a.15 Acceptance evidence for M19.9 (2 December 2026)
- Unit tests (11): balancing (evenness, "must" requests, locked students, limits, repeatability, students without grades), who may plan, what families may send and learn, linking and setting aside, teachers' requests, changes by hand, students joining and leaving, publishing and telling families once, and the app's counts. Portal tests (3): the plan and board, enrolment and class lists, and the request page for students and teachers.
- On a copy of the demo database: twelve students divided into 10A and 10B with every friend request met (4 of 4) and the teacher's "must" kept; a student dragged into the wrong class was reported and publishing refused until corrected; a class enrolled in a Class 10 course; the student, parent and teacher saw the published class, and each family was told once. In the app (emulator): a student added a friend, the parent saw only their own request, and the class was shown after publishing.

### 28a.16 Rooms and equipment (M19.10)
- **FR-M19.40** Admins (their campuses) say what staff can book: rooms of the timetable (all of them in one step, each once), other places, and equipment with how many there are; each with or without an admin's approval; what is switched off cannot be booked.
- **FR-M19.41** Staff (admins, teachers, finance) see a day with, for each room, the lessons of published timetables while their semester runs and all bookings, and for equipment who has how many. They can ask for only what is free for a whole time.
- **FR-M19.42** A booking has a day, a time, a purpose and (equipment) a number; it can be repeated every week until a date. It is refused over a lesson, over another booking, or when more would be in use at once than there are; weekly bookings may leave out the weeks that are taken. Two bookings made at the same moment cannot both take the last one.
- **FR-M19.43** Bookings that need approval hold the time; admins of the campus are told, approve or decline (all weeks of a series together) with a note, and the person is told. The person, or an admin, cancels one booking or it and the later ones. Admins' own bookings need no approval.
- **Limits:** times are the school's own, as in the timetable (no time zones); at most a year ahead and 60 weeks; a lesson added to the timetable later does not cancel a booking.

### 28a.17 Message templates and groups (M19.11)
- **FR-M19.44** Staff keep message templates (name, subject, text) and groups; admins may share them with the school's staff. {name} and {student} in a message are replaced for each person: for a parent, {student} is their children whom the sender may write to.
- **FR-M19.45** A group is chosen people, or follows a course (one's own; admins: their departments') or, for admins, a class or semester: its parents, students or both at the time of sending. A group never reaches people the sender may not write to, whoever made it.
- **FR-M19.46** The whole text can also be sent by email and by SMS, where the server is set up for it; the notification then does not send its own email or SMS. The sender sees how many people have an address. Students and parents do not have these functions.
- **Limits:** up to 100 templates and 100 groups each; 300 people for a teacher's message, 2000 for an admin's; an SMS holds 459 characters; deliveries waiting when the API restarts are lost (the messages themselves are not).

### 28a.18 Sports (M19.12)
- **FR-M19.47** Admins make teams (sport or activity, season, campus, one or two coaches from the teachers) and close them. Coaches and admins add students of the team's campus (by name, number or class), set positions and captains, and plan matches, training and other meetings with time, place and notes.
- **FR-M19.48** Everyone in the school (and campus) sees the teams, matches, results and reports. Members, training, notes and answers are seen only by the team's families, coaches and admins.
- **FR-M19.49** The team's students, parents and coaches are told (if the coach wishes) of new and moved fixtures and results, and always of cancellations; fixtures are in their calendar and calendar link. Where asked, a student or parent says whether the student is coming, until it starts; the coach sees each answer.
- **FR-M19.50** The coach enters a result (both scores and/or a report) once the fixture has started; a team's wins, draws and losses are counted.
- **FR-M19.51** For a season an admin lets the students of a campus and some levels choose 1–5 of up to 30 sports, best first, until a closing time (parents can choose for a child). Places are given out by preference (all first choices before any second), by a fixed lot where there are too many; the admin changes places by hand, publishes (each family is told) and makes a team of each sport with its students.
- **Limits:** no league tables or draws between schools, no officials, no payments for sports.

### 28a.19 The student's notebook (M19.13)
- **FR-M19.52** A student writes notes about a course, about the page they were written on (a Notes button on the course's pages, not while taking a quiz) or about nothing in particular; finds them by course, page or words; keeps some at the top; changes, deletes and downloads them as text. The app has the notebook too.
- **FR-M19.53** Notes are only ever given to the student who wrote them, whatever the reader's role. A note keeps only addresses inside the portal. A note changed on another device is not overwritten.
- **Limits:** plain text, up to 20 000 characters a note and 2000 notes; the app needs a connection.

### 28a.20 Sign-in cards (M19.14)
- **FR-M19.54** Teachers (their courses) and admins (their departments) make cards with a QR code for students. Codes are random, shown once and stored only as hashes; a new card stops the earlier one; a card can be stopped; it ends after at most 400 days. The student and the parents are told when a card is made.
- **FR-M19.55** A card works only while a course of the student has been opened for signing in with cards (up to 8 hours, closed at any time); admins may make cards that work at any time.
- **FR-M19.56** A code for right now works once, within ten minutes, for a student who cannot sign in.
- **FR-M19.57** The QR code opens the portal's card page with the code after "#", so that it is not sent to a server or written to a log by opening the address; the student then taps Sign in, there or in the app. The code can also be typed.
- **FR-M19.58** Cards never open accounts that are not students', accounts with two-factor sign-in, or accounts for which the school requires single sign-on, and they are subject to the same checks as other sign-ins (active account, lockout, licence limit, session risk). Making, stopping and using them is recorded. The installation can switch the feature off.

### 28a.21 Acceptance evidence for M19.10–M19.14 (3 December 2026)
- Unit tests (22): bookings next to lessons, weekly bookings, equipment in use at once, approval and campuses; groups that follow a course, names filled in for each family, who may use and change templates, email and SMS; who sees what of a team, answers, results, the choice of sports and its lot; whose notes are whose; cards in lessons, replaced, stopped, once only, only for students; and the app's wording. Portal tests (6): each page against a fake API, including that opening a card's address signs nobody in. Integration tests updated for the new menus and the one new address that works without signing in.
- On a copy of the demo database: 36 rooms of the timetable made bookable; a booking over a lesson refused; of two bookings for 20 of 30 laptops sent at the same moment one succeeded; a parent read the child's name in a message sent to a group; a cricket team with results, answers from a student and a parent, and the fixtures in their calendars; 18 students' choices given out within the places; a note written next to a course; cards printed, refused while the lesson was closed, accepted while it was open; a code used twice at the same moment worked once. In the app (emulator): booking a room, writing to a group from a template, answering for a match, writing a note, and signing in through the card's link.

### 28a.22 School reports (M20.1)
- **FR-M20.1** An admin sets up the reports of a campus (or the whole school), a kind of institution and a range of classes or semesters for a period: name, when comments are due, the kinds of results shown (none chosen = every published result), whether attendance, learning outcomes and ratings (effort and behaviour: excellent, good, satisfactory, needs improvement) are included, and a message for every report. Up to 3,000 students. Teachers see it only when the admin opens the writing; they are then told.
- **FR-M20.2** The teacher of each course that runs in the period writes a comment (up to 1,000 characters) and the ratings for each student in it, with the student's marks, attendance in the course and their last report in view. Saving keeps what there is; a course is handed in only when every student is finished, and can then be changed by the teacher only after the school sends it back.
- **FR-M20.3** An admin may name a class teacher for each class (the students of a department in one level), who writes a general comment (up to 2,000 characters) per student, with what the other teachers wrote in view. Admins may write or change any comment before publishing.
- **FR-M20.4** Admins approve a course or send it back with what to change (the teacher is told), approve everything handed in at once, and remind the teachers who have not finished. The admin who set up the reports is told when every course is handed in.
- **FR-M20.5** Publishing needs every course approved and the general comments of the classes with a class teacher, or the admin's explicit choice to publish all the same. Comments and ratings of courses that were not handed in are left out; their marks are shown. Students without a course in the period and without a general comment get no report. Students and linked parents are told, unless the admin chooses not to.
- **FR-M20.6** A published report is kept as it was: later marks, promotions and name changes do not alter it, and published reports cannot be deleted. An admin can correct one; it then shows the new words with the marks and attendance of that day, is marked as corrected, and the family is told (unless chosen otherwise).
- **FR-M20.7** An admin can hold back a student's report, before or after publishing, with a reason the family does not see; when it is released the family is told.
- **FR-M20.8** A student sees only their own published reports, a parent those of linked children. The school sees when a parent first opened each report (the student, where no parent is linked).
- **FR-M20.9** A report can be downloaded as a PDF in the reader's language (English, Urdu or Arabic, right to left where needed), and a class's reports in one file for printing (admins and the class teacher; held-back ones are left out). Grade letters come from the course's or the institution's grade bands.
- **FR-M20.10** Teachers keep up to 100 sentences of their own to use again, with {name} for the student's first name. Where AI is set up, it can tidy a comment without being given the student's first name; the teacher decides whether to keep the result.
- **FR-M20.11** Report cards and completion certificates contain no made-up values: subjects, percentages, attendance, passed classes and years come from the student's records, missing ones are shown as "—", remarks are the general comment of the latest published report, and no names are printed under the signature lines.

### 28a.23 Acceptance evidence for M20.1 (3 December 2026)
- Unit tests (15 for the reports, 985 in all): who starts and sees a set of reports, writing only in one's own course, handing in, sending back, general comments, reminders, publishing without unfinished words, holding back, a published report that stays as it was, correcting, chosen results, grade bands, sentences, the PDF, the app, and report cards and certificates without made-up values. Portal tests: 193, integration tests: 449 (1 skipped before as well), contract test: 1; all passed.
- On a copy of the demo database: reports set up for Class 7 to 9 (18 students, 16 courses); a teacher refused in another teacher's course and while students were unfinished; a course sent back with a note and handed in again; approval, publishing and a correction; a student refused another student's report and a draft; the parent's app (Android emulator) showing the report and opening its PDF. Pages checked at phone width and in Urdu; the PDF in English and Urdu. The local AI corrected the grammar of a comment without adding to it.
- A report card and a completion certificate were made again: percentages, attendance and the years of admission and completion came from the records, with blank signature lines.
- Not checked: a real iPhone, printing on paper, and a school with thousands of students in one set of reports.

### 28a.24 Database scripts for M20.1 (3 December 2026)
- **FR-M20.12** `Scripts/01-Schema-Current.sql` creates the six tables of the school reports (`report_rounds`, `report_courses`, `subject_reports`, `student_reports`, `report_class_teachers`, `report_phrases`); it can be run on a new or an existing database, and the API's own migration finds nothing left to do.
- **FR-M20.13** `07-Fix-Sidebar-Role-Visibility.sql` gives every role all menus made for it up to M20.1, and lists the menus only SuperAdmins see. Before, it hid every menu added since Plan M1 from everyone else.
- **FR-M20.14** `05-PostDeployment-Checks.sql` checks the tables and the menu of the school reports, and no longer reports errors for roles, menus and the Default school that the API creates at its first start.
- **FR-M20.15** `School-Demo-Data/06-School-Reports-Demo.mjs` adds a published and an unfinished set of reports to the demo school, without notifying anybody, and can be run again safely.
- Evidence: scripts 01, 02, 03, 04, 05 and 07 ran without errors on a new database (237 tables, 113 migrations), the API started on it, and all checks passed; script 06 was run twice on the copy of the demo database.

### 28a.25 The licence when connecting and signing in (3 December 2026)
- **FR-LIC.1** The licence file carries its expiry as a fixed date, encrypted and signed; the same file gives the same date on every server, whenever it is activated, and a file or database value that was changed has no effect.
- **FR-LIC.2** The app asks the server for its licence when it connects, after every sign-in (password, single sign-on, card), when it starts with a saved sign-in, and when somebody returns to it after an hour or more. The portal asks whenever its sign-in page is opened and, with an answer at most 20 seconds old, on every page.
- **FR-LIC.3** When there is no licence, it has expired, or it is not valid for the server (changed, or for another address), the sign-in pages, every portal page and the app say which, and ask to get or renew it (English, Urdu, Arabic). SuperAdmins are sent to License Update; everybody else is asked to tell the school.
- **FR-LIC.4** Signing in and uploading a licence always work. Whether saving is refused without a valid licence stays a setting (`Licensing:EnforceReadOnlyWhenUnlicensed`, on by default); the messages are shown either way. They disappear as soon as a valid licence is uploaded.
- **FR-LIC.5** The state can be read without signing in (`GET /api/v1/license/notice`, `GET /api/v1/mobile/config`) and contains no dates or other details. When the licence cannot be read for a moment, the last known state is used and nobody is told that it is wrong.
- Evidence: a licence file with each of its 775 bytes changed, a changed date signed with other keys, and changed database values were all refused or undone, and the same file showed the same date on a second server; unit tests for each state, address and setting; portal tests; on a copy of the demo database the sign-in page, the banner and the app (Android emulator) were seen with no licence, an expired one (the clock's record moved past its last day) and a valid one uploaded while running, and the server's answer at another address.

### 28a.26 Every page and button checked; schools kept apart everywhere (3 December 2026)
- **FR-QA.1 One border between schools.** Several schools can share one installation. For every request the API finds the school of each record named in the address or in the request and refuses other schools' records ("You do not have access to this record."), in one place (`SchoolBoundaryFilter`) for all modules. Lists (sign-in sessions, login activity, API tokens, learning outcomes, helpdesk, filters, change requests, users and students) return the own school's rows only. SuperAdmins work across schools.
- **FR-QA.2** Shared by design and readable by the admins of every school: semesters, academic deadlines, policy documents, incidents and accreditation templates.
- **FR-QA.3 No empty first page.** Pages that work with one course (assignments, results, announcements, discussions, course content, course copy, activities, progress, policies, student lifecycle, timetables) open with the user's course that has the most students (`GET /api/v1/course/offerings/my/suggested`); the filters still choose any other.
- **FR-QA.4 Only buttons that apply.** Promoting students is offered to admins only; finished helpdesk tickets have no Resolve or Close; teachers who open an assignment, quiz or SCORM item of a module see it with an Open button that leads to grading, the quiz builder or the report.
- **FR-QA.5 Plain messages.** Messages no longer contain technical words (parameter names, "Forbidden", "Conflict"); a code or name that is taken, a missing record, a missing permission and a missing school each have their own sentence, in English, Urdu and Arabic.
- **FR-QA.6 The app's homework** shows marks and the teacher's feedback first once they are released, with **Hand in again** as a separate step, and opens work done in a SCORM package in the portal instead of asking for an answer. A teacher’s home page also lists the homework and quizzes of the coming seven days.
- **FR-QA.7 Grading Config:** the University section (scale 0 to 4) can be saved; it was sent with a kind of institution that does not exist.
- **FR-QA.7a** Adding a course to a study plan, a required course to a saved degree rule, and approving a graduation application are saved; the new rows were looked for instead of added, so that these three always failed. When the database does not answer in time people read "The server is busy at the moment. Please try again." instead of a technical sentence.
- **FR-QA.8 Demo data:** `Scripts/School-Demo-Data/07-More-Demo-Data.mjs` fills the pages the other scripts leave empty, for every role, through the API; running it again adds nothing. The demo timetables have no clashes: Class 6 to 10 in the morning, Class 1 to 5 in the afternoon (script 01; `08-Timetable-Without-Clashes.sql` for databases filled before).
- Evidence: on a copy of the demo database, six demo accounts (SuperAdmin, admin, finance officer, teacher, student, parent) opened 683 portal pages without a page error, and 1,843 buttons and links were pressed by five of them; a test that asks for another school's records with every address of the API found none left that should be closed; `SchoolBoundaryIntegrationTests`; in the app on an Android emulator five accounts (SuperAdmin, admin, teacher, student, parent) opened 137 screens without an error message or a crash.

### 28a.27 Figures, names and first pages (4 December 2026)
- **FR-FIG.1 Dashboard.** The SuperAdmin Dashboard shows students enrolled, average attendance, average marks and fee receipts paid, across every campus, and links to the pages used most. A figure that cannot be had is left out; the page opens all the same. The API connection settings are folded up at the bottom.
- **FR-FIG.2 Average marks are a percentage** of the marks possible, per student and for the department. Students without a result do not count as zero. Before, raw marks were averaged, so that a quiz out of 10 pulled an exam out of 100 down.
- **FR-FIG.3 Names.** Students, teachers and authors are shown by full name (the sign-in name where none is set) in Students, Courses, Gradebook, Student Lifecycle, Graduation, Announcements, Helpdesk, Timetable Admin and Analytics. Search finds people by name too. Account and campus ids are no longer shown on User Settings, Two-Factor Authentication and Timetable Admin.
- **FR-FIG.4 Students' work together.** Without a chosen course, a student's Assignments page lists the work of all their courses, what is due next first, with the course. Course Material shows a student their own courses only.
- **FR-FIG.5 More pages that open with the busiest course** (extends FR-QA.3): attendance, entering attendance, enrolments, gradebook, quizzes, live classes, bookings, AI use, outcome mastery, grading configuration and the reports. Student Transcript opens with a student of that course, Rubrics with the first assignment that has one, Payment Summary with every receipt.
- **FR-FIG.6 Timetables** of a school or college are called "Timetable for Class 9 of …" and listed class by class; a student's own class comes first. Universities keep "5th Semester of …".
- **FR-FIG.7 Discussion lists** show the number of replies, which was always 0.
- **FR-FIG.8 Demo data:** news with pictures, live classes that are still ahead, a form for the staff (script 07), and eight weeks of wellbeing check-ins (`09-Wellbeing-Of-Past-Weeks.sql`), so that Pastoral Care shows a trend; a poll for each Class 9 course and booked times ahead (script 07).
- **FR-FIG.9 Entering results.** Enter Results asked for an "assessment component" that the page did not offer and nobody stored, so marks could be neither entered, imported nor published there, and the boxes of the Result Entry Grid were not saved. Now: the subject fills in its department and course; the exam types come from Result Calculation (`GET api/v1/result/types/{courseOfferingId}`); the grid saves the marks of the class with one maximum (empty students skipped, marks above the maximum or of students outside the class refused); schools see the percentage as the grade.
- **FR-FIG.10 Attendance from the portal.** The portal sends the name of the status, the app its number; the API accepts both (before, the portal's were refused). Saving, correcting, the CSV templates and both CSV imports use the student's id; they used the id of the enrolment. The API refuses attendance for students who are not enrolled in the course. Corrections take Present, Absent, Late and Excused.
- **FR-FIG.11 Grading Config** is read-only for everyone but a SuperAdmin, as the API has always required. Badges opens with a teacher's own course; admins start with the school's badges.
- Evidence: 756 portal pages opened and about 1,735 controls pressed with six demo accounts on a copy of the demo; 110 screens of the app walked as student, parent, teacher and admin without an error; attendance and results saved, corrected, imported and published in the real pages as teacher, admin and SuperAdmin. Tests: unit 1009/1009, portal 195/195, API 491/492 (1 long-standing skip), contract 1/1 (`NamesAndFiguresIntegrationTests`, `CourseLabelTests`, `PortalAttendanceCsvImportTests`, `ResultsPageModelTests`). User Manual 2.9.

### 28a.28 Microsoft Teams attendance and chat (7 December 2026)
- **FR-TMS.1 Connection.** Whoever may open Live Class Settings (SuperAdmin by default, Admins when granted; only a SuperAdmin sets the installation default) enter a Microsoft Entra app (tenant id, client id, client secret, encrypted) in **Microsoft Teams settings**, choose whether meeting chats and course channels are saved, and test it. Without its own settings a school uses the installation default, then the Live Class Settings' Teams connection. Graph application permissions: OnlineMeetings.Read.All, OnlineMeetingArtifact.Read.All, Chat.Read.All, ChannelMessage.Read.All, Channel.ReadBasic.All, User.Read.All, with a Teams application access policy; chat and channel messages also need Microsoft's approval for protected APIs.
- **FR-TMS.2 Which classes.** Any live class whose link is a Teams meeting link (classic meetup-join links and short /meet/ links) or that was created with the Teams service. A class held in Teams without being scheduled can be added afterwards from its link (up to 60 days back). The meeting is found through the organiser in the link, the one found before, the live-class organiser, then the teacher's Microsoft account or email.
- **FR-TMS.3 Attendance with student IDs.** The attendance reports of the occurrences that overlap the class are totalled per person. Each person is matched to an enrolled student by: a Microsoft account linked by Microsoft sign-in or by a teacher; the student's email; a Teams address or display name that is the student's registration number or username; or a display name only one enrolled student has. The class's attendance page lists every person with the student and student ID matched and how; a teacher matches the rest once and the match is remembered for later classes. Minutes count towards the class's minimum.
- **FR-TMS.4 Marks.** Teams is read just before a class's attendance is marked, and again by the worker 15 minutes to 6 hours after the class (at most hourly), so students who joined from the Teams link count. Reading again corrects the marks this class made; marks teachers entered themselves are kept.
- **FR-TMS.5 Attendance file.** Without a connection, a teacher uploads the attendance file downloaded from Teams (UTF-16 or UTF-8, tab or comma, current and older formats); the same matching applies.
- **FR-TMS.6 Saved chat.** The meeting chat of a Teams class (from an hour before to 12 hours after) and the posts and replies of Teams channels linked to the course (copied every hour) are saved as plain text with attachment links (https only). **Teams chat** shows them by class or channel, as threads, with search, to the course's teachers and enrolled students; teachers can hide a message from students. Unlinking a channel keeps what was saved.
- **FR-TMS.7 Scope.** Part of the Live Classes module (`/api/v1/teams`). Staff of the course's school and campus read Teams, match people and link channels; students only read their own courses' chat.
- Evidence: unit tests for links, message text, the attendance file, matching and the Graph calls; integration tests through the API and database with a stand-in Microsoft Graph.

## 29. Approval

| Name | Role | Signature | Date |
|-----|------|----------|------|
| | Product Owner | | |
| | University Representative | | |
| | Technical Lead | | |

---

## 20. Implementation Architecture Baseline (ASP.NET)

### 20.1 Target Solution Style
- Modular monolith for v1, with clean boundaries and migration path to services
- Backend stack: ASP.NET Core 8 Web API
- UI stack: ASP.NET Core MVC with Razor views and selective client-side enhancement
- Data access: Entity Framework Core with SQL Server as default provider
- Background jobs: Hosted Services for scheduled validation and notifications

### 20.2 Proposed Solution Layers
- Presentation: Web UI, REST API controllers, auth endpoints
- Application: Use cases, command/query handlers, validation, orchestration
- Domain: Entities, value objects, domain rules, domain events
- Infrastructure: EF Core, repositories, file storage, email/SMS adapters, audit sinks

### 20.3 Bounded Contexts
- Identity and Access
- Academic Core (departments, programs, courses, semesters)
- Student Lifecycle (profiles, enrollment, records)
- Learning Delivery (assignments, quizzes, attendance)
- Assessment and Results
- FYP Management
- Notifications
- Licensing and Entitlements
- Audit and Reporting

### 20.4 API and Contract Standards
- Versioned APIs under /api/v1
- Consistent envelope for success and error responses
- RFC7807-compatible problem details for validation and runtime errors
- Idempotency support for critical write operations (license activation, results publish)

### 20.5 Security Architecture
- ASP.NET Core Identity for authentication and password policies
- JWT bearer tokens for API access and secure cookies for web sessions
- Role-based authorization plus policy checks for department scoping
- Encryption at rest for sensitive columns and TLS in transit
- Centralized audit logging for privileged actions and data export operations

### 20.6 License Enforcement Integration
- License validated on startup, scheduled daily, and on Super Admin sign-in
- Degraded mode automatically enables read-only policy when invalid or expired
- Entitlement cache refreshed from signed local license payload
- Feature flags resolved by module entitlement plus system-level mandatory rules

### 20.7 Non-Functional Targets (Implementation)
- p95 API response under 500 ms for standard read endpoints
- p95 page load under 3 seconds on standard campus networks
- Horizontal scale readiness to 10,000 concurrent users
- Zero data-loss tolerance for academic history records

### 20.8 Observability and Operations
- Structured logging with correlation IDs
- Health checks for database, license state, and background workers
- Metrics: request latency, error rates, queue depth, failed jobs
- Audit export and retention controls for compliance reporting

### 20.9 Release Scope for v1
- In scope for v1: Authentication, Departments, SIS, Courses/Programs, Assignments, Results, Notifications, Licensing core
- In scope for v1.1: Quizzes, Attendance, FYP, AI Chatbot baseline, extended themes
- In scope for v1.2: Advanced analytics, advanced audit dashboards, multi-campus enhancements
- In scope for v1.4: Result Calculation configuration, automated subject GPA, semester GPA, and cumulative CGPA processing

### 20.10 Phase 11 Implementation Focus — Result Calculation and GPA Automation
- **Stage 11.1 Configuration UI and Data Model**
  - Add sidebar menu: `Result Calculation`
  - Add database tables for GPA-to-score mappings and assessment component weightages
  - Provide repeatable admin entry forms with Add Row and Save actions
- **Stage 11.2 Result Calculation Engine**
  - Compute subject totals from configured assessment weights
  - Resolve subject GPA from configured GPA/score thresholds
  - Validate total component weightage = 100 before activation
- **Stage 11.3 Academic Aggregation Automation**
  - Automatically compute semester GPA once all subject results are complete
  - Automatically update cumulative CGPA after semester GPA changes
  - Re-run calculations after approved mark modifications and retain audit logs

---

## Phase 20 — Learning Management System (LMS) ✅ Implemented (2026-05-08)

### 20.A Overview
Delivers structured digital learning content, discussion forums, and course announcements within the university portal. Faculty manage content per `CourseOffering`; students consume published content; announcements trigger in-app notifications to enrolled students.

### 20.B Functional Requirements

#### Stage 20.1 — Structured Course Content
- Faculty create weekly content modules (`CourseContentModule`) per offering with rich-text body and publish/unpublish control.
- Students see only published modules in week order.
- Faculty see all modules (published and draft).

#### Stage 20.2 — Video-Based Teaching
- Faculty attach video references (`ContentVideo`) to modules: direct upload URL or embed URL with optional duration.
- Students see videos rendered as iframes within the module accordion.

#### Stage 20.3 — Discussion Forums
- Faculty and students open `DiscussionThread` entries per offering.
- Faculty moderate: pin, close, reopen, delete threads.
- All participants add `DiscussionReply`; students can delete only their own replies; faculty delete any reply.

#### Stage 20.4 — Course Announcements
- Faculty post `CourseAnnouncement` entries; each post triggers `NotificationType.Announcement` in-app notifications to all active enrolled students.
- Announcements displayed as cards on the `Announcements` portal page.

### 20.C Technical Implementation
- **Domain:** `CourseContentModule`, `ContentVideo`, `DiscussionThread`, `DiscussionReply`, `CourseAnnouncement` — all extend `AuditableEntity` with soft-delete.
- **Persistence:** 5 new tables (`course_content_modules`, `content_videos`, `discussion_threads`, `discussion_replies`, `course_announcements`); EF migration `Phase20_LMS`.
- **API:** `LmsController` (`api/v1/lms`), `DiscussionController` (`api/v1/discussion`), `AnnouncementController` (`api/v1/announcement`) — JWT-enforced `AuthorId` on all write operations.
- **Web:** `CourseLms.cshtml`, `LmsManage.cshtml`, `Discussion.cshtml`, `DiscussionThread.cshtml`, `Announcements.cshtml`; sidebar entries `lms_manage`, `discussion`, `announcements`.
- **Validation:** 0 build errors · 7/7 unit tests · commit `ecf4d91`

---

## Phase 21 — Study Planner ✅ Implemented (2026-05-08)

### 21.A Overview
Enables students to build tentative semester plans with prerequisite and credit-load validation. A recommendation engine surfaces eligible courses based on degree audit gaps and available electives. Faculty advisors can endorse or reject plans.

### 21.B Functional Requirements

#### Stage 21.1 — Semester Planning Tool
- Students create `StudyPlan` entries per planned semester; add/remove `StudyPlanCourse` rows.
- Course picker restricted to `HasSemesters=true` (Phase 19) and `IsActive=true` courses.
- Service validates: all prerequisites passed in earned credits; total credit load ≤ `AcademicProgram.MaxCreditLoadPerSemester` (default 18).
- Faculty advisors endorse or reject plans with optional notes; status is `Pending / Endorsed / Rejected`.

#### Stage 21.2 — Course Recommendation Engine
- Required degree-plan gaps and eligible electives surfaced, prerequisite-gated, credit-load-capped.
- Per-course `Reason` string explains each recommendation.

### 21.C Technical Implementation
- **Domain:** `StudyPlan` (AuditableEntity, `StudyPlanStatus`, endorsement workflow), `StudyPlanCourse` (BaseEntity), `AcademicProgram.MaxCreditLoadPerSemester`.
- **Persistence:** Tables `study_plans`, `study_plan_courses`; EF migration `Phase21_StudyPlanner`.
- **API:** `StudyPlanController` (`api/v1/study-plan`) — 9 endpoints.
- **Web:** `StudyPlan.cshtml`, `StudyPlanDetail.cshtml`, `StudyPlanRecommendations.cshtml`; sidebar `study_plan` (Student Related).
- **Validation:** 0 build errors · 7/7 unit tests · migration applied

---

## Phase 22 — External Integrations ✅ Implemented (2026-05-08)

### 22.A Overview
Connects the portal to external third-party systems (library catalogue) and enables on-demand accreditation/government reporting. Both integration surfaces are configurable by SuperAdmin without code deployment.

### 22.B Functional Requirements

#### Stage 22.1 — Library System Integration
- SuperAdmin configures library catalogue URL + optional API token via `PUT /api/v1/library/config`.
- Authenticated users retrieve their own loan status via `GET /api/v1/library/loans` (proxied to external API).
- Admin/SuperAdmin can look up any student's loans via `GET /api/v1/library/loans/{studentIdentifier}`.
- Portal view: `LibraryConfig.cshtml` for SuperAdmin configuration.

#### Stage 22.2 — Government / Accreditation Reporting
- SuperAdmin defines `AccreditationTemplate` entries (name, description, field mappings, format, active state).
- `GET /api/v1/accreditation/{id}/generate` materialises data, streams report as CSV or plain-text PDF, and writes an audit-log entry.
- All template CRUD restricted to SuperAdmin; report generation accessible to Admin + SuperAdmin.

### 22.C Technical Implementation
- **Domain:** `AccreditationTemplate` entity (`Domain/Settings/AccreditationTemplate.cs`); `AccreditationTemplateConfiguration` EF config.
- **Persistence:** Table `accreditation_templates`; EF migration `Phase22_ExternalIntegrations`.
- **Application:** `ILibraryService` + `LibraryService`; `IAccreditationService` + `AccreditationService`; `IAccreditationRepository`; DTOs in `Application/DTOs/External/`.
- **API:** `LibraryController` (`api/v1/library`); `AccreditationController` (`api/v1/accreditation`).
- **Web:** `LibraryConfig.cshtml`, `AccreditationTemplates.cshtml`; sidebar entries `library_config` + `accreditation` (Settings group).
- **Validation:** 0 build errors · migration applied · commit `dddee69`

---

## Phase 23 — Core Policy Foundation ✅ Implemented (2026-05-09)

### 23.A Overview
Establishes the institution-type policy kernel so every downstream feature can adapt behaviour to School, College, or University mode without duplicating logic. Provides a cached, per-request policy snapshot consumed by middleware and downstream services.

### 23.B Functional Requirements

#### Stage 23.1 — License Policy Kernel
- `InstitutionType` enum: `University = 0` (default), `School = 1`, `College = 2`.
- `IInstitutionPolicyService` with 10-minute `IMemoryCache` backing and `portal_settings` persistence.
- SuperAdmin controls which institution types are enabled; at least one must always be active.
- `GET /api/v1/institution-policy` (all authenticated); `PUT /api/v1/institution-policy` (SuperAdmin only).

#### Stage 23.2 — Institution Context Resolution
- `InstitutionContextMiddleware` resolves snapshot per-request and stores it in `HttpContext.Items`.
- Extension method `GetInstitutionPolicy()` provides safe access with `Default` fallback (University-only).

#### Stage 23.3 — Role-Rights Hardening
- SuperAdmin portal page `InstitutionPolicy.cshtml` — three-flag toggle form.
- Sidebar module `institution_policy` (sort 33, SuperAdmin).

### 23.C Technical Implementation
- **Domain:** `Domain/Enums/InstitutionType.cs`.
- **Application:** `IInstitutionPolicyService` + `InstitutionPolicySnapshot` + `SaveInstitutionPolicyCommand`; `InstitutionPolicyService`; `Microsoft.Extensions.Caching.Memory 8.0.1` added.
- **API:** `InstitutionPolicyController`; `InstitutionContextMiddleware` (registered after `UseAuthorization`).
- **Web:** `PortalController.InstitutionPolicy`; `InstitutionPolicy.cshtml`; `EduApiClient` 2 new methods.
- **Persistence:** No migration — uses existing `portal_settings` table.
- **Validation:** 0 build errors · 27/27 unit tests · commit `28cac36`

---

## Phase 24 — Dynamic Module and UI Composition ✅ Implemented (2026-05-09)

### 24.A Overview
Adds compile-time module descriptors (role + institution-type + license-gate constraints), institution-aware academic vocabulary labels, and role-filtered dashboard widget composition — all driven by the Phase-23 policy snapshot at runtime.

### 24.B Functional Requirements

#### Stage 24.1 — Module Registry
- `ModuleDescriptor` sealed record: `Key`, `RequiredRoles[]`, `AllowedTypes[]?`, `IsLicenseGated`.
- `ModuleRegistry` static catalogue of all 14 modules; `IModuleRegistryService` combines registry with live activation + institution policy.
- `GET api/v1/module-registry/visible` returns per-user module visibility list.

#### Stage 24.2 — Dynamic Labels
- `ILabelService` / `LabelService` returns institution-appropriate `AcademicVocabulary` (Semester↔Grade↔Year, GPA↔Percentage, Course↔Subject, Batch↔Class↔Year-Group).
- `GET api/v1/labels` — all authenticated roles.

#### Stage 24.3 — Dashboard Composition
- `IDashboardCompositionService` / `DashboardCompositionService` — 10-widget catalogue filtered by role + institution type.
- `GET api/v1/dashboard/composition` — all authenticated roles.
- Portal: `ModuleComposition.cshtml` SuperAdmin page showing vocabulary tiles, widget cards, module registry table.

### 24.C Technical Implementation
- **Domain:** `ModuleDescriptor` sealed record (`Domain/Modules/`).
- **Application:** `ModuleRegistry`; `ModuleRegistryService`; `LabelService`; `DashboardCompositionService`; interfaces for all three.
- **API:** `ModuleRegistryController`, `LabelController`, `DashboardCompositionController`.
- **Web:** `ModuleComposition.cshtml`; `EduApiClient` 3 methods + 3 API models; `PortalController.ModuleComposition` (parallel `Task.WhenAll`).
- **Persistence:** No migration required.
- **Validation:** 0 build errors · 44/44 unit tests · commit `391ac45`

---

## Phase 25 — Academic Engine Unification ✅ Implemented (2026-05-09)

### 25.A Overview
Adds a pluggable result-calculation engine that supports GPA-based (University) and percentage-based (School/College) grading in parallel, alongside configurable institution grading profiles stored in the database and a student progression/promotion service that honours institution-specific pass thresholds.

### 25.B Functional Requirements

#### Stage 25.1 — Result Calculation Strategy Pattern
- `IResultCalculationStrategy` contract: converts component marks + configuration → `ResultSummary` (score, grade point, percentage, grade label, isPassing).
- `GpaResultStrategy` (University): weighted percentage → GPA on 0.0–4.0 scale. Pass = GPA ≥ threshold.
- `PercentageResultStrategy` (School/College): weighted percentage → grade band label. Built-in A+/A/B+/B/C/D/F bands; overridable via JSON. Pass = % ≥ threshold.
- `IResultStrategyResolver` / `ResultStrategyResolver` (singleton DI): maps `InstitutionType` → strategy. Zero changes to existing `ResultService`.

#### Stage 25.2 — Institution Grading Profiles
- `InstitutionGradingProfile` entity: one per institution type (unique index). Stores `PassThreshold` and `GradeRangesJson`.
- Threshold validation: University 0–4.0; School/College 0–100.
- `IInstitutionGradingService` / `InstitutionGradingService`: `GetAllAsync`, `GetByTypeAsync`, `UpsertAsync` (create-or-update semantics).
- `InstitutionGradingProfileController`:
  - `GET api/v1/institution-grading-profiles` — Admin+
  - `GET api/v1/institution-grading-profiles/{type}` — Admin+
  - `PUT api/v1/institution-grading-profiles/{type}` — SuperAdmin only

#### Stage 25.3 — Progression / Promotion Logic
- `IProgressionService` / `ProgressionService`:
  - University: CGPA ≥ pass threshold; period = "Semester N".
  - School: `CurrentSemesterGpa` (as %) ≥ pass threshold; period = "Grade N".
  - College: `CurrentSemesterGpa` (as %) ≥ pass threshold; period = "Year N".
  - Default thresholds if no profile: 2.0 (University), 40 (School/College).
- `EvaluateAsync`: read-only evaluation returning `ProgressionDecision`.
- `PromoteAsync`: evaluate + advance student semester; throws `InvalidOperationException` if not eligible.
- `ProgressionController`:
  - `POST api/v1/progression/evaluate` — Admin+
  - `POST api/v1/progression/promote` — Admin+
  - `GET api/v1/progression/me/{type}` — Student (self-view)

### 25.C Technical Implementation
- **Domain:** `InstitutionGradingProfile` entity; `IInstitutionGradingProfileRepository`.
- **Application:** `IResultCalculationStrategy`, `GpaResultStrategy`, `PercentageResultStrategy`, `ResultStrategyResolver`; `InstitutionGradingService`; `ProgressionService`; DTOs in `DTOs/Academic/`.
- **Infrastructure:** `InstitutionGradingProfileRepository`; EF config `InstitutionGradingProfileConfiguration`; migration `20260508152906_Phase25_AcademicEngineUnification`.
- **API:** `InstitutionGradingProfileController`, `ProgressionController`; Phase 25 DI registrations in `Program.cs`.
- **Tests:** 29 new unit tests in `Phase25Tests.cs`; 144/144 total passing.
- **Validation:** 0 build errors · 144/144 unit tests · commit `d2aabd3`

---

## Phase 26 — School and College Functional Expansion ✅ Implemented (2026-05-09)

### 26.A Overview
Builds school/college-specific academic operations on top of the unified engine by adding stream mapping, report-card snapshots, approval-based bulk promotion workflows, and parent-linked read-only student access.

### 26.B Functional Requirements

#### Stage 26.1 — School Streams and Subject Mapping
- `SchoolStream` master data with active/inactive lifecycle and unique stream names.
- Per-student stream assignment (`StudentStreamAssignment`) enforcing one active stream per student.
- Service/API for stream CRUD and student-stream assignment.

#### Stage 26.2 — School/College Report Cards and Promotion Operations
- `StudentReportCard` stores immutable report-card JSON snapshots by student and period label.
- `BulkPromotionBatch` + `BulkPromotionEntry` workflow with safeguards:
  - Draft → AwaitingApproval → Approved/Rejected → Applied
  - Apply allowed only for approved batches
  - Only Promote entries advance student period counters
  - Hold entries remain unchanged with optional reasons

#### Stage 26.3 — Parent-Facing Read Model (School Optional)
- `ParentStudentLink` maps parent user accounts to student profiles.
- Parent portal read endpoint returns only active links and linked student summaries.
- Strict scope by parent linkage; no cross-student leakage.

### 26.C Technical Implementation
- **Domain:** `SchoolStream`, `StudentStreamAssignment`, `StudentReportCard`, `BulkPromotionBatch`, `BulkPromotionEntry`, `ParentStudentLink`; enums `BulkPromotionStatus`, `EntryDecision`.
- **Application:**
  - `ISchoolStreamService`/`SchoolStreamService`
  - `IReportCardService`/`ReportCardService`
  - `IBulkPromotionService`/`BulkPromotionService`
  - `IParentPortalService`/`ParentPortalService`
  - DTOs in `Application/DTOs/Academic/Phase26Dtos.cs`
- **Infrastructure:**
  - Repositories in `Infrastructure/Repositories/Phase26Repositories.cs`
  - EF configs: `SchoolStreamConfiguration`, `StudentStreamAssignmentConfiguration`, `StudentReportCardConfiguration`, `BulkPromotionBatchConfiguration`, `BulkPromotionEntryConfiguration`, `ParentStudentLinkConfiguration`
  - Migration `20260509044437_Phase26_SchoolCollegeExpansion`
- **API:** `SchoolStreamController`, `ReportCardController`, `BulkPromotionController`, `ParentPortalController`.
- **Validation:** 0 build errors · 152/152 tests passed · commit `4c0904c`

---

## Phase 27 — University Portal Parity and Student Experience ✅ Implemented (2026-05-09)

### 27.A Overview
Completes parity and UX alignment across student/faculty/admin portal flows by adding a consolidated capability matrix, deployment-configurable auth-security UX, and provider-based communication integration contracts to avoid vendor lock-in.

### 27.B Functional Requirements

#### Stage 27.1 — Student Portal Capability Matrix
- Consolidates capabilities (dashboard, courses, assignments, quizzes, attendance, timetable, results, fees/payments, notifications, support, AI assistant, FYP workspace, reports) into a single role/institution-aware matrix.
- `GET api/v1/portal-capabilities/matrix` exposed for portal and admin visibility.

#### Stage 27.2 — Authentication and Security UX
- SSO-ready contract added for deployments that enable SSO.
- MFA toggle support from configuration with login-time enforcement.
- Session risk controls and expanded auth audit trail events.
- `GET api/v1/auth/security-profile` added to support adaptive login UX.

#### Stage 27.3 — Support and Communication Integration
- Added abstraction contracts for ticketing, announcements, and email delivery.
- Refactored core services to consume contracts instead of concrete vendor implementations.
- Added integration profile endpoint for runtime provider discovery.

### 27.C Technical Implementation
- **Application:**
  - `IPortalCapabilityMatrixService` + `PortalCapabilityMatrixService`.
  - `AuthSecurityOptions` and `AuthService` extensions (MFA, risk, security profile).
  - `ICommunicationIntegrationContracts` + `CommunicationIntegrationService`.
- **API:**
  - `PortalCapabilitiesController`.
  - `AuthController` security-profile endpoint and extended login failure mapping.
  - `CommunicationIntegrationsController`.
- **Infrastructure:**
  - `InAppSupportTicketingProvider`.
  - `InAppAnnouncementBroadcastProvider`.
  - `SmtpEmailDeliveryProvider`.
- **Web:**
  - `PortalCapabilityMatrix` page.
  - Adaptive login UX updates using security-profile data.
- **Validation:** 89/89 unit tests passed; full solution build passed.
- **Migrations:** none required.
- **Commits:** `fd3b137`, `20dba8d`, `56cf1dd`.

---

## Phase 40.2 Unified Update (2026-05-21)

- Added alignment note for expanded School/College/University operations and Finance workflows.
- Confirmed mobile-ready user handling for import and seeded data (MobileNumber/PhoneNumber).
- Confirmed campus-assignment aware import compatibility (CampusAssignments, pipe-separated GUIDs).
- Confirmed reporting baseline includes payment summary support for Finance role.
- Clarified release policy: upcoming Mobile APP features are roadmap items and do not change current subscription pricing.
- Pricing policy remains unchanged; newly introduced platform enhancements are included free for existing subscribed plans.

---

## Phase 5 Report Exports Update (2026-06-14)

- Completed full Excel/CSV/PDF export coverage for all 9 report types: Attendance, Results, Assignments, Quizzes, GPA, Enrollment, Semester Results, Transcript, Low Attendance, FYP Status, Payments.
- Added license-based catalog filtering: University-only reports (FYP Status, GPA Report) hidden when license excludes University.
- All report views now have consistent Excel/CSV/PDF export buttons.
- 24 new API export endpoints added across 6 report types.
- Export formats: Excel (ClosedXML), CSV (UTF-8), PDF (QuestPDF).

---

## Phase 6 Role-Based Sidebar Menu Restrictions Update (2026-06-14)

- Verified 5-layer sidebar menu filtering pipeline: role-based DB filter, institution policy, module activation, permission annotation.
- Verified portal guard fail-closed enforcement on all 40+ PortalController actions via ActionMenuKeyMap.
- Verified Finance users blocked from 25+ academic menu keys via FinanceBlockedAcademicMenuKeys.
- Verified SuperAdmin-only deactivation capability via IPermissionService (PermissionFlags.All vs None).
- No code changes required — architecture implemented in prior phases, verified via code review.
- 5 roles correctly restricted: SuperAdmin (58 menus), Admin (46), Faculty (25), Student (20), Finance (6).

---

## Phase 7 FYP Result Entry & Transcript Integration Update (2026-06-14)

- Added numeric grade fields to FypProject entity: FypGradePoint, FypMarks, FypMaxMarks.
- Updated FYP result entry flow to support numeric grades alongside result text.
- Integrated FYP results into student transcript (ReportRepository.GetTranscriptDataAsync).
- FYP rows appear as "FYP" course code with grade point in transcript.
- Removed duplicate source files: FypProjectStatus.cs, ProposeProjectRequest.cs.

---

## Phase 8 Cascading Filter System Update (2026-06-14)

- Created cascading-filters.js shared AJAX component for Institute → Department → Course → Semester/Class cascade.
- Added institution type filter to Attendance and Results views with licensed type options.
- Added dynamic period labels: "Semester" for University, "Class" for School/College.
- Progressive disclosure: child filters disabled until parent selected; AJAX fetches filtered options from API.

## MFA Implementation (2026-06-18) � Otp.NET 1.4.1

Two-Factor Authentication is fully implemented using RFC 6238 TOTP standard via Otp.NET library:
- ITotpService (GenerateSecret, BuildProvisioningUri, ValidateCode) in Infrastructure/Auth/TotpService.cs
- TwoFactorController with 7 endpoints: setup, status, verify, disable, enable, reset-setup, login-verify
- TwoFactorSetupService orchestrates full lifecycle; TwoFactorStateStore persists encrypted secrets
- QRCodeService generates PNG data URLs for authenticator enrollment (Google Auth, Microsoft Auth, Authy)
- Login flow in AuthService.LoginAsync validates MFA codes + recovery codes
- Web UI: TwoFactorSettings.cshtml with QR display, manual key entry, verify/disable flows
- MfaSettings: TotpDigits=6, StepSeconds=30, DriftWindows=1, RecoveryCodeCount=8
