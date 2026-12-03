// Chapters 17-20: course building and activities, school life and pastoral care, insights, and the mobile app
// (Plan M15-M18). Screenshots: school-flows.mjs (school demo accounts) and phone-strips.mjs (the Android app).
module.exports = [
  {
    chapter: 'Course Building, Activities and Achievements',
    intro: [
      'This chapter covers the tools for building courses quickly and making them richer: the content editor and its AI help, copying and templates, course files, activities such as wikis and branching lessons, videos with captions and questions, documents from Google and Microsoft, badges, certificates and portfolios, and the course catalogue.',
      'The screenshots use the Class 9 Mathematics course of Tabsan Model School (Gulberg campus) in the school demonstration data, taught by tmsgul.maths.',
    ],
    sections: [
      {
        title: 'The content editor', roles: 'SuperAdmin, Admin, Faculty (students for essays and portfolio entries)', index: ['Content editor', 'Rich text'],
        intro: [
          'Pages, announcements, assignment instructions, quiz instructions, wiki pages, lesson pages, discussion replies, portfolio entries and essay answers use the same editor (school news posts are plain text, with a paragraph per empty line): headings, bold and italic, lists, links, tables, quotes, code and pictures. Pictures are uploaded to the school (PNG, JPEG, GIF or WebP) and only people signed in can see them. Anything pasted is cleaned, so scripts and hidden content never reach students.',
          'Where the school has set up an AI provider, the editor has an **AI** button for teachers. Select text (or none for all of it) and choose **Simplify** (simpler words for younger readers), **Summarise**, **Translate** into English, Urdu or Arabic, or **Add questions** that check understanding. The result is shown first; nothing changes until you click **Use it**.',
        ],
        tips: ['The AI help is off until a SuperAdmin sets the provider and key (see *AI settings* in the Installation Guide). Without it the button is not shown.', 'Check every AI draft before students see it: it can be wrong.'],
        figs: [['flow:school-teacher/15', 'The content editor on a wiki page, with the AI help open']],
      },
      {
        title: 'AI tools for teachers', roles: 'Faculty, Admin', index: ['AI tools', 'Draft questions', 'Draft rubric'],
        intro: [
          'In the quiz builder, **Draft questions with AI** writes multiple-choice, true/false and short-answer questions from a topic or from text you paste. Tick the drafts you want and click **Add to the quiz**; they are added as normal questions you can change.',
          'On an assignment\'s rubric, **Draft a rubric with AI** writes criteria and levels from the assignment\'s title and instructions. Change it as you like before you save it.',
          'The **AI Assistant** button at the bottom right of every page answers questions about using EduSphere. It answers from the user guides and this manual (each person only from the parts written for their role), so it names the real menus and buttons; when the guides do not cover a question it says so. It also helps with general study questions.',
          'EduSphere can use a free, open-source model running on the school\'s own computer (through Ollama; nothing leaves the school and there is no charge), or a paid service such as Claude or OpenAI. Small local models write good drafts from a passage you paste but can get sums wrong, so always check the answers they mark as correct.',
        ],
        tips: ['Pasting the lesson text under **Text to ask about** gives better questions than a topic alone.', 'Drafts with the same answer twice are left out automatically.'],
        figs: [['flow:school-teacher/14', 'Draft questions with AI from a short passage about fractions'], ['flow:school-teacher/16', 'The AI Assistant answering from the user guides']],
      },
      {
        title: 'The lesson planner', roles: 'Faculty, Admin', index: ['Lesson planner', 'AI lesson plan'],
        intro: [
          'Open **Lesson Planner** (Faculty Related). Type the **Topic**, the **Class or level**, how many **Minutes** the lesson lasts and the language, and paste your notes or the text you want to teach if you have them. Click **Plan the lesson**.',
          'The AI writes objectives, the parts of the lesson with their minutes (they always add up to the lesson\'s length), how to check understanding, support for students who find it hard, an extension for those ready for more, resources and homework.',
          'To keep it, choose the course under **Save it to a course**, click **Show its modules**, choose the module and click **Save as a page**. The plan becomes a page of that module, hidden from students; publish it on **LMS Manage** if you want students to see it. **Discard the plan** starts again.',
        ],
        tips: ['Your notes give the AI the facts to build on, so the plan follows your scheme of work.', 'Read the plan before you teach it: the AI can make mistakes.'],
        figs: [['flow:school-teacher/17', 'A 40-minute lesson plan on equivalent fractions, ready to save to a course']],
      },
      {
        title: 'Copying courses, templates and course files', roles: 'Faculty, Admin', index: ['Course copy', 'Templates', 'Common Cartridge', 'Import course'],
        intro: [
          '**Course Copy** (from the course\'s content pages) copies content from another course you teach, or from a template, into this one: modules with their pages, videos and links, assignments with rubrics and settings, quizzes with their questions and question banks, files and links, external tools and course settings. Tick what to copy. Students\' work and grades are never copied.',
          '**Share as a template** lets other teachers of the school start from your course. When a teacher copies from a template, they can tick **Keep this course up to date with the template**. When the template changes, its owner clicks **Send the template\'s changes to these courses**: each following course gets the new and changed items, keeps what its own teachers changed, and quizzes students have started keep their questions. A course can **Stop following** at any time.',
          'Under **Import or export a course file**, **Download .imscc file** saves the course\'s modules, pages, links, assignments, quizzes and pictures as a Common Cartridge file, which Canvas, Moodle and most other systems import. **Import a course file** reads a Common Cartridge (.imscc or .zip), a Moodle backup (.mbz) or a QTI quiz (.xml or .zip) into this course.',
        ],
        figs: [['flow:school-teacher/1', 'Course Copy: copy from another course, save as a template, and export or import a course file']],
      },
      {
        title: 'Course activities: wiki, glossary, database and branching lessons', roles: 'Faculty (students take part)', index: ['Activities', 'Wiki', 'Glossary', 'Database activity', 'Branching lesson'],
        intro: [
          'Open **Activities** for a course, choose the **Kind** under **New activity**, type a **Title** and click **Make it**. A new activity is hidden from students until you publish it. On its page, set the description, whether students may contribute and whether their contributions need approval. Add an activity to a module like any other item so students find it.',
        ],
        table: {
          head: ['Kind', 'What it is'], widths: [2200, 7100], rows: [
            ['Wiki', 'Pages the class writes together. Every version is kept; anyone who can edit sees the history and can go back to a version.'],
            ['Glossary', 'Terms and their meanings, with other spellings that find them. Entries from students can wait for the teacher\'s approval.'],
            ['Database', 'A shared table: the teacher sets the fields (short or long text, number, date, link, or a choice from a list) and the class adds records, for example a book list or an experiment log.'],
            ['Lesson', 'Pages with a question at the end; each answer leads to the page the teacher chose (the next page, another page or the end), so students who get it wrong see an explanation first.'],
          ],
        },
        figs: [['flow:school-teacher/2', 'Activities of a course'], ['flow:school-teacher/3', 'A class wiki'], ['flow:school-teacher/4', 'A branching lesson page with its answers'], ['flow:school-student/6', 'A glossary as a student sees it']],
      },
      {
        title: 'Videos: captions and questions', roles: 'Faculty; students watch', index: ['Captions', 'Video questions'],
        intro: [
          'On a video item of a module, teachers add **captions** (WebVTT .vtt or SubRip .srt files, one per language, one shown first) and **questions at chosen times**. The video stops at each question; the student answers, sees whether it was right, and carries on. The teacher sees each student\'s answers on the item.',
          'Under **Captions and questions** on the item, choose a caption file, its language and whether it is shown first, and add a question: the time (m:ss), the question, up to four answers with the right ones ticked, and an optional explanation shown after answering. For embedded videos (YouTube, Vimeo), which show their own captions, the questions are listed under the video and students answer them as they watch.',
        ],
        figs: [['flow:school-teacher/12', 'A video item as its teacher sees it: caption files and questions at chosen times'], ['flow:school-student/9', 'The same video as a student sees it, with its questions']],
      },
      {
        title: 'Google and Microsoft documents in assignments', roles: 'Faculty, Student', index: ['Google Docs', 'OneDrive', 'Cloud documents'],
        intro: [
          'When handing in, students can add **a Google or Microsoft document**: the link to their Google Doc, Sheet or Slides, or their Word, Excel or PowerPoint file in OneDrive (in the portal or the app). Other links are refused. The teacher opens the document from the grading workspace.',
          'In the grading workspace a teacher can also set a **Starting document (Google or Microsoft)**: students make their own copy with one click and hand that copy in.',
          'Students must share the document so their teacher can open it (for example, anyone at school with the link can view); the link alone does not give access.',
        ],
        figs: [['flow:school-teacher/13', 'Setting a starting document under Settings in the grading workspace'], ['flow:school-student/10', 'A hand-in with an answer and a Google document']],
      },
      {
        title: 'Badges, certificates and portfolios', roles: 'Faculty, Admin (badges); Student (My Badges, Portfolios)', index: ['Badges', 'Certificates', 'Portfolios', 'Open Badges'],
        intro: [
          '**Badges** for a course or the whole school have a name, a description, what earns them, an emblem and a colour. A badge is given by a teacher, or by the course when the student finishes it or one of its modules. A badge can also issue a **certificate** (a PDF the student downloads).',
          'Each badge and certificate has a public link that checks it is genuine, and the badge follows the Open Badges format, so students can show it elsewhere. Teachers can take a badge back with a reason.',
          'In **Portfolios**, students collect work they handed in, reflections, badges, files and links. A portfolio is private, shared with the school\'s staff, or shared with anyone who has its link.',
        ],
        figs: [['flow:school-teacher/5', 'Badges of a course: who has each badge'], ['flow:school-student/3', 'My Badges'], ['flow:school-student/4', 'Portfolios']],
      },
      {
        title: 'Course Catalogue and join codes', roles: 'Student; Faculty and Admin set join codes', index: ['Course Catalogue', 'Join code', 'Self-enrolment'],
        intro: [
          'The **Course Catalogue** lists the courses open for enrolment with the teacher, the term, the places left and the prerequisites. Students search it and click **Join**; seats and prerequisites still apply.',
          'A teacher (or admin) can turn on a **join code** for a course on **Enrollments**. Students type the code in the catalogue to join, even when the course is not listed. **Make a new code** replaces it; **Turn the code off** stops it.',
        ],
        figs: [['flow:school-student/1', 'The Course Catalogue'], ['flow:school-teacher/10', 'A course\'s join code on Enrollments']],
      },
    ],
  },
  {
    chapter: 'School Life and Pastoral Care',
    intro: [
      'This chapter covers communication with families and the care of students: school news, events, forms, bookings for interviews and office hours, house points, pastoral notes and wellbeing check-ins, and keeping messaging safe.',
    ],
    sections: [
      {
        title: 'School News', roles: 'SuperAdmin, Admin, Faculty (write); everyone reads', index: ['School News', 'News'],
        intro: [
          'News reaches the whole school, a campus, a year level or one class, and chosen roles (students, parents, staff). A post has a title, a summary, the text (in the content editor), an optional picture, and can be scheduled, pinned and taken down when no longer needed. Tick **Let readers comment** to allow comments; the writer and the school\'s managers can remove a comment.',
          'People are told about new posts by notification (and on their phones when the app is installed).',
        ],
        figs: [['flow:school-admin/1', 'School News'], ['flow:school-admin/2', 'Writing a news post'], ['flow:school-student/5', 'A news post with its picture and comments']],
      },
      {
        title: 'Events and Forms', roles: 'SuperAdmin, Admin, Faculty (create); everyone replies', index: ['Events', 'Forms', 'Consent forms'],
        intro: [
          '**Events** (sports days, excursions, parents\' evenings, holidays, exams) have a time, a place and a kind. Turn on replies to ask who is going, with a date replies close, a number of places and guests per person, and an optional consent form. Everyone invited is reminded the day before.',
          '**Forms** are consent forms, permission slips and surveys filled in online. Parents answer once for each child; the school sees who has answered and who has not, and downloads the answers.',
        ],
        figs: [['flow:school-admin/3', 'Events']],
      },
      {
        title: 'Bookings: parent–teacher interviews and office hours', roles: 'Faculty, Admin (offer times); Parent, Student (book)', index: ['Bookings', 'Parent-teacher interviews', 'Office hours'],
        intro: [
          'A teacher offers sets of times for a course: **parent–teacher interviews** (parents book, in the app) or **office hours** (students book, in the portal or the app), with a place or a video meeting link and an optional closing time for booking.',
        ],
        steps: [
          'Open **Bookings**, choose the course, and fill in **Offer new times**: the title, who books, the place or video link and the details. Click **Make it, then add times**.',
          'Under **Add times**, choose the first start, the last end, the minutes each and the minutes between, and click **Add the times**.',
          'The list shows who booked each time and their note. **Cancel booking** frees a time (the family is told); **×** removes a free time.',
        ],
        figs: [['flow:school-teacher/6', 'Bookings of a course'], ['flow:school-teacher/7', 'Interview times with who booked them'], ['flow:school-student/2', 'A student\'s bookings']],
        tips: ['Choosing another time moves a booking. Everyone is reminded the day before.', 'Only the person who booked, a parent of the student or the teacher can cancel; a student cannot cancel an interview their family booked.'],
      },
      {
        title: 'Absence alerts and explanations', roles: 'Admin, Faculty; Parent (in the app)', index: ['Absence alerts', 'Absence explanations', 'Excused absence'],
        intro: [
          'When a student is marked **absent** (or **late**), their parents are told the same day: one message per child per day, in the app, by push notification and by email (and SMS where the school has set it up), naming the classes. EduSphere waits 30 minutes after the mark first, so a teacher can correct a mistake before anyone is told.',
          'Parents explain in the app: **More › Attendance**, choose the child, then **Explain** on the day. They choose a reason (Illness, Medical appointment, Family reasons, Religious or cultural day, Travel or Other) and can add a note; for Other the note is needed. They can change the explanation until the school has decided.',
          'Staff open **Absence Explanations** (Faculty Related). Admins see their school\'s absences, teachers those of the students they teach. **Waiting for you** lists the explained ones. **Accept** makes the day\'s absences count as **excused**, so they no longer lower the student\'s attendance; **Not accepted** keeps them unexcused. A note for the family is optional.',
        ],
        tips: ['A student without a linked parent still appears on the page, marked "No parent is linked, so nobody was told". Link parents on Parent Links.', 'The SuperAdmin can change the wait, leave out late arrivals or turn the alerts off (AbsenceAlerts settings in the Installation Guide).'],
        figs: [['flow:school-admin/10', 'Absence Explanations: a parent\'s reason waiting for the school'], ['flow:school-app/6', 'In the app: a child\'s absence and explaining it']],
      },
      {
        title: 'Medical records and medical alerts', roles: 'Admin (records); Faculty (alerts); Parent (in the app)', index: ['Medical records', 'Medical alerts', 'Allergies', 'Sick bay', 'Medicines'],
        intro: [
          '**Medical Records** keeps what the school needs to know about each student\'s health: **conditions and allergies** (how serious they are, the signs to look out for and what staff should do — needed for anything severe or life-threatening), **medicines** (dose, when and how they are given, whether the school keeps a supply, and the expiry date), the **family doctor**, and **sick-bay visits**.',
          'The list on the left shows the students with medical information; a search finds any student. Entries a parent added in the app are marked **From a parent, not checked yet** and the student shows **To check** until an admin clicks **Mark as checked**. The box below lists medicines the school keeps that expire within 30 days; families are told automatically 14 days before.',
          'Recording a **sick-bay visit** (when, why the student came, what was done and how it ended) tells the parents straight away.',
          'Teachers open **Medical Alerts**: only the allergies, conditions that need attention and medicines kept at school of the students they teach, with what to do — never the full history. The same alerts appear on each excursion\'s families list and roll.',
          'Parents open **Children**, choose the child and tap **Medical details**: they see what the school knows, keep the doctor\'s details up to date and add a condition, allergy or medicine with **Add a condition, allergy or medicine**. They can change what they added until the school checks it.',
        ],
        steps: [
          'Open **Medical Records** and choose a student (or find one by name or registration number).',
          'Use **Add a condition or allergy** or **Add a medicine**; **Change** and **Remove** edit what is there.',
          'Check what parents added with **Mark as checked**.',
          'Record a visit under **Sick-bay visits** and click **Record the visit and tell the family**.',
        ],
        figs: [['flow:school-admin/11', 'Medical Records: a student\'s allergies, conditions, medicines and visits'], ['flow:school-teacher/18', 'Medical Alerts for a teacher'], ['flow:school-app/7', 'In the app: a child\'s medical details and adding an allergy']],
        tips: ['Medical details are sensitive: every look at a record and every change is written to the audit log, and they are never given to the AI features.', 'Teachers cannot open Medical Records; give the nurse or office the Admin role if they keep the records.'],
      },
      {
        title: 'Excursions: approval, consent and payment', roles: 'Faculty (plan); Admin (approve, payments); Parent (consent, in the app)', index: ['Excursions', 'Permission slips', 'Consent', 'Excursion payments', 'Approval steps'],
        intro: [
          'An excursion is planned for an **event** (Events, category Excursion), which gives its date, place and who goes: the students of the class, year level or campus the event is for. The plan adds what students will learn, the **risk assessment**, transport, supervising staff, the **cost per student** and when payment is due, and the words parents agree to.',
          'The plan goes through the school\'s **approval steps** in order (by default Head of department, then Principal). Each step is decided by an administrator — never by the teacher who planned it, and each step by someone different. **Do not approve** needs a reason; the teacher changes the plan and sends it again.',
          'Once the last step says yes, the parents are told. In the app (**School › Excursions**, or **Children › Excursions**) they read the plan and, in one step, give consent (typing their name as a signature and confirming the school has the child\'s current medical details) and say how they pay: **I paid by bank transfer** with the reference, or **I will pay at the school office**. They can change their answer until the excursion starts.',
          'The excursion\'s page shows how many consented, how many have not answered, who is cleared to go and what was collected. The office clicks **Confirm paid** (a transfer), **Mark paid** (cash) or **Waive**. **Remind families who have not answered or paid** sends a reminder (at most once an hour).',
          'On the day, **Roll on the day** lists only the students who are cleared (consent given and nothing left to pay) with their medical alerts and what to do; mark each **Here** or **Not here**. **Download (CSV)** gives the whole list to print or take along.',
        ],
        steps: [
          'Create the event in **Events** for the class going (Excursion category).',
          'Open **Excursions**, click **Plan an excursion**, choose the event, fill in the plan and **Save the plan**.',
          'Click **Send for approval**. Approvers are told; each decides with **Approve** or **Do not approve**.',
          'Follow the families\' answers and payments on the excursion\'s page, then take the roll on the day.',
        ],
        figs: [['flow:school-admin/12', 'Excursions'], ['flow:school-admin/13', 'An excursion waiting for approval'], ['flow:school-admin/14', 'Families\' consent, payments and the roll'], ['flow:school-app/8', 'In the app: excursions, one trip, and consent with the payment']],
        tips: ['Cancelling an approved excursion tells the families; the office refunds payments outside EduSphere.', 'The SuperAdmin sets the approval steps, whether one person may decide two steps, and the payment instructions families see (Excursions settings in the Installation Guide). Card payments need a payment provider, which is not part of EduSphere yet.'],
      },
      {
        title: 'Email summary of notifications', roles: 'Everyone (portal and app)', index: ['Email summary', 'Digest', 'Notifications by email'],
        intro: [
          'Instead of an email for every notification, anyone can get **one email summary**: the notifications they have not read yet, grouped by kind (health first, then pastoral care, attendance, messages, excursions, due dates, homework and results), every day or once a week. Nothing is sent when there is nothing new, and what was already read in the portal or the app is left out.',
          'Open **Notifications** and use the **Email summary** card: choose **Off**, **Daily** or **Weekly**, the day (weekly) and the hour. Times are in your own time zone, taken from the browser (or the phone). While the summary is on, single notification emails stop unless you tick **Also send single notification emails**. The card shows where it is sent, when the next one is due, the last one sent, and how many notifications are waiting.',
          '**Preview** shows the email as it would go out now; **Send me one now** sends it straight away (once every 10 minutes). If an email cannot be sent, the card says so and the same notifications are tried again next time.',
          'Every summary ends with a **stop these emails** link that works without signing in: it asks once and then turns the summary off.',
          'In the app: **More › Settings › Change the email summary**. Parents, who use the app rather than the portal, set it there.',
        ],
        steps: [
          'Open **Notifications** (portal) or **Settings › Change the email summary** (app).',
          'Choose **Daily** or **Weekly**, the day and the hour, and click **Save**.',
          'Use **Preview** to see what the next summary would say.',
        ],
        figs: [['flow:school-summary/1', 'The Email summary card on a teacher\'s Notifications page'], ['flow:school-summary/2', 'The preview of the next summary'], ['flow:school-summary/3', 'Stopping the summary from the link in the email'], ['flow:school-app/9', 'In the app: Settings and the email summary']],
        tips: ['The account needs an email address; the school office adds it.', 'The SuperAdmin can switch summaries off and sets the portal address used in the links (EmailDigest settings in the SuperAdmin Guide). The school\'s email server must be set up.'],
      },
      {
        title: 'Polls', roles: 'Faculty and Admin (make); everyone (vote); Parent (in the app)', index: ['Polls', 'Voting', 'Surveys (quick)'],
        intro: [
          'A **poll** is one question with 2 to 10 answers. Teachers ask one of their classes (its students, their parents, or both); admins ask the whole school, a campus, a year level or a class, and can include staff. A poll can stand on its own or sit **under a news post**, where it is for the same people as the post.',
          'Everyone the poll is for votes once — one answer, or several when the poll allows it — and can change the vote until the poll closes, by hand or at its closing time. The people it is for are told when it opens.',
          'The author chooses who sees the results: **everyone once they have voted**, **everyone when the poll closes**, or **only the people who manage the poll**. Those who manage it always see the counts and, unless the poll is **anonymous**, who chose what, with how many of the people asked have voted.',
          'Open **Polls** to vote (the polls waiting for you come first). A course\'s polls are also behind the **Polls** button on its Course Content page, and a news post shows its polls under the text. In the app: **School › Polls**, a course\'s **Polls** button, and under news posts.',
        ],
        steps: [
          'Open **Polls** and click **New poll** (or **Add a poll** on a news post you wrote).',
          'Write the question and the answers (one per line), choose who sees the results, a closing time if you want one, and who it is for.',
          'Click **Open for voting** (or **Save as draft**). Follow the results on **Polls I manage**; **Close the poll** when you are done.',
        ],
        figs: [['flow:polls-student/1', 'Polls for a student: voting, results after voting, and results when the poll closes'], ['flow:polls-teacher/1', 'A teacher\'s class polls with the results and who voted'], ['flow:polls-teacher/2', 'Making a poll'], ['flow:polls-admin/1', 'A poll under a news post'], ['flow:school-app/10', 'In the app: School › Polls, a poll to vote in, and the results']],
        tips: ['The answers can change until the first vote; after that, close the poll and make a new one. A poll nobody voted in can be removed.', 'Polls are part of the notifications licence, like news, events and forms.'],
      },
      {
        title: 'AI use: where students may use AI, and the log', roles: 'Faculty (their courses); Admin (their departments); Student (sees the rule)', index: ['AI use', 'AI assistant, turning off', 'AI use log'],
        intro: [
          'Teachers decide where students may use the **AI Assistant**. A course is **On** (as it starts) or **Off**, and each of its assignments, quizzes and activities is **As in the course**, **On** or **Off** — for example, off for one piece of homework, or on only for a practice quiz.',
          'Where it is off, students read it on the page and the assistant does not answer them there. While a student has an **unfinished attempt at a quiz** where it is off, the assistant does not answer them on any page; it answers again when they hand the quiz in or its time is up.',
          'Teachers and admins are never limited, and keep their AI tools (quiz questions, rubrics, lesson plans, rewriting).',
          'The **AI use log** shows each use of AI: when, who, which feature, in which course and for what, whether it was **Answered**, **Refused** or got **No answer**, and the tokens used. The questions and answers are not in the log. Teachers see what students did in their own courses and their own use; admins see their departments; filter by feature, result and period.',
          'In the app, a student\'s course page says when the assistant is off in the course, and each assignment or quiz with its own rule says **AI assistant: on** or **off**.',
        ],
        steps: [
          'Open **AI Use** and choose the course (or click **AI use** on the course\'s LMS page).',
          'Choose **On in this course** or **Off in this course**, and change the rule of any assignment, quiz or activity that should differ.',
          'Click **Save**. The last column shows what it comes to for students.',
        ],
        figs: [['flow:ai-teacher/1', 'A course\'s AI settings and its log'], ['flow:ai-student/1', 'Homework where the teacher turned the assistant off'], ['flow:ai-admin/1', 'The AI use log for an admin'], ['flow:school-app/11', 'In the app: one assignment with the assistant off, and a whole course with it off']],
        tips: ['On pages that are not part of the course (such as the dashboard) the assistant still answers students, except during a quiz where it is off. EduSphere cannot limit AI outside EduSphere.', 'A new quiz follows its course: for a test, set the quiz to Off before students start.'],
      },
      {
        title: 'School Reports: teachers\' comments, approval and reports for families', roles: 'Admin (setting up, checking, publishing); Faculty (writing); Student, Parent (reading)', index: ['School reports', 'Reports for families', 'Comments, report', 'Effort and behaviour', 'General comment', 'Class teacher, reports', 'Report card (school report)'],
        intro: [
          '**School Reports** are the reports a school gives its families once or twice a year. Each teacher writes about every student they teach; the marks, the attendance and the learning outcomes are filled in by EduSphere. The school checks the comments, and **publishing gives every family its report** in the portal and the app, also as a PDF to print.',
          'An admin sets up the reports of some classes for one part of the year and chooses what is shown: which results (for example only the midterm), attendance, learning outcomes, ratings for effort and behaviour, and a message on every report. Teachers do not see anything until you click **Let the teachers write**.',
          'A **class teacher** adds a general comment to every student of a class. Choose one for each class if your school has general comments.',
          'A published report stays as it was, even when marks change later. If something is wrong, correct it: the family gets the corrected report and is told.',
        ],
        steps: [
          'Admin: in **School Reports** open **New reports**, choose the campus, the classes, the period and when the comments are due, and click **Set up the reports**. Choose the class teachers, then click **Let the teachers write**.',
          'Teacher: open the reports and click **Write** next to a course. Choose effort and behaviour and write a comment for each student; what you wrote last time is under **Last report**. Click **Save** as often as you like, and **Save and hand in** when all are finished.',
          'Teacher: under **Sentences to use again** keep sentences with **{name}** for the student\'s first name, and put one in with the list under a comment. **Tidy with AI** (when your school has set up AI) corrects spelling and style; read the result before you save.',
          'Class teacher: click **Write** next to the class, open **What the teachers wrote** and add the general comment.',
          'Admin: open each course under **To check**. Click **Approve**, or write what should change and click **Send back**. **Approve all handed in** approves the rest. **Remind who has not finished** tells the teachers who are late.',
          'Admin: click **Publish to families**. The students and their parents are told.',
          'Student: open **School Reports**, then **Read the report** or **Download as PDF**. Parents: in the app open **Results**; the report is at the top.',
          'Admin: to correct a published report, click **Students** next to the class, then the student, and open **Correct this report**.',
        ],
        figs: [['flow:reports-admin/1', 'Setting up the reports of a term'], ['flow:reports-teacher/1', 'A teacher writes about the students of a course'], ['flow:reports-teacher/2', 'The class teacher\'s general comments'],
          ['flow:reports-admin/2', 'What is handed in, and the class teachers'], ['flow:reports-admin/3', 'The school checks a course'], ['flow:reports-student/1', 'A report, as the student reads it'], ['flow:school-app/18', 'In the app: the report in Results, and the report itself']],
        tips: ['**Hold back** next to a student keeps one report from the family for now, for example when you want to talk first. They do not see the reason.',
          'You can publish although something is missing. Courses that were not handed in then show the marks without the teacher\'s words.',
          'Letters such as A or B next to the percentages come from the grade bands in **Grading Configuration**. Without bands only the percentage is shown.',
          'The list of students shows when the parents first opened the report. For a student without a linked parent it is when the student did.',
          'Only published results are in a report: publish the marks before you publish the reports.'],
      },
      {
        title: 'Class Builder: next year\'s classes', roles: 'Admin (their departments); Faculty, Student, Parent (requests, and the published classes)', index: ['Class Builder', 'Class requests', 'Friends, naming for next year', 'Classes, planning next year\'s'],
        intro: [
          'In **Class Builder** an admin plans the classes of one year level: for example, the students who are in Class 9 now, divided into 10A and 10B for next year. (Classes can also be regrouped within the same level.)',
          '**Requests.** While requests are open, students name friends (**Class Requests** in the portal, or **School › Next year\'s class** in the app) and parents name friends for their child, or students to keep their child apart from, in the app. Families **type** the name: they are not shown who is in the year, whether the name was found, what others asked for or what became of a request. A name that fits one student is linked by itself; otherwise the admin chooses the student. Teachers ask for two students they teach to be together or apart in **Class Requests**.',
          'Every request is a **wish** unless it is marked **Must** (teachers and admins can). A request the admin ticks **Set aside** is not used.',
          '**Balance** puts the students into the classes: it keeps the requests marked Must, makes the classes alike in size, averages, support plans and groups, and puts as many friends together as it can. The same students and requests always give the same classes.',
          'Then change the classes by hand: **drag** a student to another class, or use **Change** on the card (also on a phone or with the keyboard). There you can also keep a student in the class when you balance again (a lock is shown), and give them a **group** to spread over the classes, such as Girls and Boys or a first language. EduSphere does not record gender, so groups are yours to set.',
          'The board shows what is wrong: in red, a request marked Must that is not met or a class with too many students; in yellow, students without any of the friends they named.',
          'After **Publish the classes**, students, parents and teachers see the class and its teacher. Use **Change the classes** to open the plan again: families do not see the classes until you publish again, and only those whose class changed are told.',
        ],
        steps: [
          'Open **Class Builder**. Under **New plan** choose the students\' present class, type a name and the classes (10A, 10B), the most students in a class and how many friends each family may name. Click **Create plan**.',
          'Under **1. Ask the families** choose the last day and click **Open requests**.',
          'When the requests are in, tick **Must** or **Set aside** where needed and choose the student for names that were not found.',
          'Click **Balance**, then change the classes by hand.',
          'Under **Settings and teachers** choose each class\'s teacher, and click **Save**.',
          'Click **Publish the classes**.',
          'When next year\'s courses are ready, open the plan again, choose a class and its courses under **Enrol a class in its courses**, and click **Enrol the class**. While this year\'s courses still run, tick **Do not check for timetable clashes**.',
        ],
        figs: [['flow:class-admin/1', 'The plans, and a new plan'], ['flow:class-admin/2', 'A plan: requests, balancing and the classes'], ['flow:class-teacher/1', 'A teacher\'s request'], ['flow:class-student/1', 'A student\'s friends'], ['flow:class-published/1', 'Enrolling a published class in its courses'], ['flow:school-app/12', 'In the app: a student\'s friends, a parent\'s request, and the class once it is published']],
        tips: ['Publishing does not promote the students or change their courses. Promote them in **Student Lifecycle** as before.', 'If students join or leave the class while you plan, the page says so: click **Update the plan**.', '**Download the lists (CSV)** gives the class lists for printing or other programs.', 'Support plans marked confidential are not shown or counted.'],
      },
      {
        title: 'Rooms & Equipment: booking', roles: 'Admin, Faculty and Finance (booking); Admin (what can be booked, approving)', index: ['Rooms, booking', 'Equipment, booking', 'Booking rooms and equipment', 'Laptops, booking'],
        intro: [
          '**Rooms & Equipment** shows one day: every room with the lessons of the timetable (grey) and everybody\'s bookings, so you see at once what is free. Equipment, such as a trolley of 30 laptops, shows how many are taken at each time.',
          'Nothing can be booked over a lesson, over another booking, or over more than there is. Times are the school\'s own, as in the timetable.',
          'Admins choose what can be booked: **Add these rooms** adds all rooms of the timetable at once; equipment and other places (a sports hall, a minibus) are added with a name and how many there are. With **An admin approves each booking**, a teacher\'s booking waits for an admin; the time is held meanwhile, and the teacher is told the answer.',
        ],
        steps: [
          'Open **Rooms & Equipment** and choose the day. To see only what is free for a certain time, enter **From** and **To** and tick **Only what is free then**.',
          'Click a free time in a room\'s row (or the room\'s name), say what it is for, and check the times.',
          'For every week, choose the last day under **Every week until**. Weeks in which it is taken are left out, and you are told how many.',
          'Click **Book it**. Your bookings are under **My bookings**, where you can cancel one, or one and the later weeks.',
          'Admins: bookings that wait are under **To approve**.',
        ],
        figs: [['flow:life-teacher/1', 'A day: lessons and bookings'], ['flow:life-teacher/2', 'Booking a free time'], ['flow:life-admin/1', 'Admins choose what can be booked'], ['flow:school-app/13', 'In the app: rooms, booking one, and the booking']],
        tips: ['In the app, teachers book under **School › Rooms and equipment**.', 'Bookings do not change the timetable, and a lesson moved in the timetable later does not cancel a booking: the day then shows both.'],
      },
      {
        title: 'Message templates and groups; messages by email and SMS', roles: 'Admin, Faculty, Finance', index: ['Templates, message', 'Groups, message', 'Parents, writing to all', 'SMS', 'Email, sending a message by'],
        intro: [
          '**Messages › Templates and groups** keeps the texts you use again and the people you write to often.',
          'In a template, **{name}** becomes the name of the person who reads it and **{student}** the student it is about: for a parent, their child. Every family reads its own names. You can type {name} and {student} in any message, also without a template.',
          'A **group** follows a course (or, for admins, a class or semester): the parents, the students or both, whoever is in it at the time you write. Or it holds people you choose one by one. A group never reaches anybody you could not write to yourself.',
          'Admins can share templates and groups with all staff of the school.',
          'Besides EduSphere, the whole text can go **by email** and **by SMS** at once. This is for urgent messages: people who get an email summary receive it at once too. SMS cost the school money. The two ticks can only be used when the server has been set up for them.',
        ],
        steps: [
          'Open **Messages › New message**. Tick one or more **Groups**, or people in the list.',
          'Choose a template under **Start from a template**, or write your text.',
          'Tick **by email** or **by SMS** if the text should also go that way, and click **Send**. Each family gets a conversation of its own.',
        ],
        figs: [['flow:life-teacher/3', 'Templates and groups'], ['flow:life-teacher/4', 'A message to a group, from a template'], ['flow:school-app/14', 'In the app: a group and a template']],
        tips: ['Teachers write to up to 300 people at once, admins to up to 2000.', 'An SMS holds at most three text messages\' worth of text; the rest is left out. Phone numbers need the country code (+92…).'],
      },
      {
        title: 'Sports: teams, fixtures, results and choosing a sport', roles: 'Admin, Faculty (coaches), Student, Parent', index: ['Sports', 'Teams', 'Fixtures', 'Results, sports', 'Coach', 'Choosing a sport', 'Sport selection'],
        intro: [
          '**Sports** shows the school\'s teams (also a debating or chess club), the matches to come and the results. Everybody in the school sees these. **Who is in a team, its training and its notes are only for the team\'s families, its coaches and the admins.**',
          'An admin makes a team and gives it one or two coaches from the teachers. The coach adds students (search by name, number or class, for example "Class 9"), names captains, plans matches and training, and enters the results.',
          'The team and their parents are told of new fixtures, changes, cancellations and results. Fixtures are in their calendar, also in a calendar linked to a phone. When the coach asks **who is coming**, students or parents answer in the portal or the app, and the coach sees the list.',
          '**Choosing a sport.** For a season an admin can let the students of some classes choose a sport: they name some, best first, until a closing time. **Give out the places** gives everybody\'s first choice before anybody\'s second; where more students want a sport than there are places, a lot decides. The admin can change any place by hand, publishes the result, and makes a team of each sport with one click.',
        ],
        steps: [
          'Admin: in **Sports**, fill in **New team** and choose the coach.',
          'Coach: open the team. Find students and add them. Fill in **Add a fixture**; leave **Ask who is coming** ticked to get answers.',
          'Coach: after the match, enter the score and, if you like, a short report under **Enter the result**.',
          'Student: open the team, and click **I am coming** or **I cannot come**.',
          'Admin: for a choice of sports click **New choice**, enter the classes, the sports with their places and when choosing closes. Click **Let students choose**; when it has closed, **Give out the places**, change what you want, **Publish**, and **Make a team of each sport**.',
        ],
        figs: [['flow:life-student/1', 'Sports: a sport to choose, matches and results'], ['flow:life-teacher/5', 'A team, as its coach sees it'], ['flow:life-admin/2', 'Giving out the places in the sports'], ['flow:school-app/15', 'In the app: choosing a sport, the team, and saying who is coming']],
        tips: ['Close a team at the end of the season by taking away **The team is active**: its results stay.', 'A student without any choice gets no sport; put them in one by hand.', 'A match report is read by the whole school: do not write about injuries or behaviour there.'],
      },
      {
        title: 'My Notebook', roles: 'Student', index: ['Notebook', 'Notes, a student\'s own'],
        intro: [
          'Students keep their own notes in **My Notebook**. **Nobody else can read them**: not teachers, not parents, not admins.',
          'On the pages of a course the **Notes** button opens the notes next to what you read. A note you write there remembers the course and the page, so you find the way back.',
          'In **My Notebook** you find all notes, by course or by words in them; you can change them, keep important ones at the top, delete them and download them as a text file.',
        ],
        steps: [
          'Open a page of a course and click **Notes** at the bottom.',
          'Write your note (a title is optional) and click **Save note**.',
          'Open **My Notebook** in the menu to see all notes.',
        ],
        figs: [['flow:life-student/2', 'Notes next to a course\'s page'], ['flow:life-student/3', 'My Notebook'], ['flow:school-app/16', 'In the app: My notebook and a note']],
        tips: ['In the app: **Courses › My notebook**, or **Notes** on a course.', 'The Notes button is not shown while you take a quiz.', 'If you changed the same note on another device, EduSphere tells you instead of overwriting it.'],
      },
      {
        title: 'Sign-in Cards for young students', roles: 'Admin, Faculty (making cards); Student (signing in)', index: ['Cards, sign-in', 'QR code, signing in with', 'Signing in with a card', 'Password, students too young for one', 'Password, a student who forgot it'],
        intro: [
          'Children who are too young for passwords sign in with a **card**: they hold the camera of a phone or tablet over the QR code, and tap **Sign in**. On a computer they click **Sign in with a card** on the sign-in page and type the code under the picture.',
          '**A card works only while a teacher of one of the student\'s courses has opened signing in with cards**, so a lost card is of no use at home. Admins can also make cards that work at any time; that is less safe.',
          'Codes are shown **once**, when the cards are made. EduSphere keeps only a fingerprint of them, so nobody can look a code up later. A new card replaces the old one. The student and their parents are told when a card is made, and every use is in the login activity.',
          'A student who forgot their password (of any age) can get a **code for now**: it works once, within ten minutes.',
        ],
        steps: [
          'Open **Sign-in Cards** and the course.',
          'Tick the students who need a card (nobody = the whole course), choose how long the cards work, and click **Make the cards and print them**. Print the page and cut the cards out.',
          'When your lesson starts, open the course here and click **Open for 10 minutes** (or longer).',
          'If a card is lost, click **Stop the card**, or make a new one.',
          'For a forgotten password click **Code for now** next to the student, and let them scan the code from your screen.',
        ],
        figs: [['flow:life-cards/1', 'A course: opening signing in, and the students\' cards'], ['flow:life-cards/2', 'The cards to print'], ['flow:life-cards/3', 'What the student sees after scanning the card'], ['flow:school-app/17', 'In the app: Sign in with a card']],
        tips: ['Cards are only for students\' accounts, and not for accounts that use an authenticator code or where the school requires single sign-on.', 'Keep the cards at school, for example in the students\' trays.', 'After scanning, **Open in the EduSphere app** signs the student in to the app on that phone or tablet.'],
      },
      {
        title: 'House points', roles: 'Admin (houses); Faculty (points); Student, Parent (see)', index: ['House points', 'Houses'],
        intro: [
          'Admins add the school\'s houses (name, colour, motto) with **Add the house** and put students in them, by registration number or with **Sort the students without a house evenly**. Staff give or take points with a reason, to students of a class or to a whole house. The page shows the leaderboard and the latest points; a teacher can remove points they gave.',
          'Students see their house, its place and their own points; parents see each child\'s (in the portal and the app).',
        ],
        figs: [['flow:school-teacher/8', 'House points: leaderboard, giving points and the latest points'], ['flow:school-student/7', 'A student\'s house']],
      },
      {
        title: 'Pastoral care and wellbeing', roles: 'Faculty, Admin, wellbeing team; Student (Wellbeing)', index: ['Pastoral care', 'Wellbeing', 'Support plans', 'Check-ins'],
        intro: [
          '**Pastoral Care** keeps notes about students: praise, behaviour and wellbeing concerns, learning support and contact with the family, each with a tone and (for concerns) a severity. A note can be confidential (the wellbeing team only), shared with the student and the family, and have a follow-up for someone by a date. Teachers also write notes from the mobile app.',
          '**Support plans** record what the school does for a student and when it is reviewed. Students check in on **Wellbeing** with how they feel and can ask to talk; check-ins that need someone wait on the Pastoral Care page until a member of the wellbeing team sees them. The class page shows each class\'s mood over the past weeks.',
        ],
        figs: [['flow:school-admin/9', 'Pastoral Care'], ['flow:school-teacher/11', 'A student\'s pastoral page'], ['flow:school-student/8', 'Wellbeing for a student']],
      },
      {
        title: 'Message safeguarding', roles: 'Admin, SuperAdmin; everyone can report', index: ['Message safeguarding', 'Reported messages', 'Watch words'],
        intro: [
          'Anyone can report someone else\'s message (in the portal, or by tapping it in the app): someone may not be safe, bullying, inappropriate, spam or something else. Messages containing the school\'s **watch words** are flagged automatically.',
          '**Message Safeguarding** lists reported and flagged messages with the messages around them. Close each one as no concern or a concern with what was done; hide the message; or pause the sender\'s messaging for some days. Here the school also sets the watch words and whether students may start conversations.',
        ],
        figs: [['flow:school-admin/8', 'Message Safeguarding']],
      },
    ],
  },
  {
    chapter: 'Insights: Students at Risk and the Report Builder',
    intro: ['Two tools turn the data the portal already has into action: a daily list of students who may fail or drop out, and reports you design yourself.'],
    sections: [
      {
        title: 'Students at Risk', roles: 'Faculty (own courses), Admin (the school), SuperAdmin (every school)', index: ['Students at risk', 'Early warning'],
        intro: [
          'Every few hours each course is checked and each student gets a score out of 100 from attendance, missing work, low or falling marks, inactivity and late work. **50 or more is high risk, 25 or more is medium risk.** Teachers are told when a student becomes high risk.',
          '**Students at Risk** lists courses with their high and medium-risk students (super admins see every school, with a School column). Open a course to see each student\'s score, the reasons with their points, and buttons to **Message** the student or write a **Pastoral note**. **Followed up** with a note keeps the student on the list but stops reminders until the risk rises. **How the risk score works** explains every rule.',
        ],
        table: {
          head: ['Signal', 'Points'], widths: [3000, 6300], rows: [
            ['Attendance (from 3 classes)', 'under 60%: 30 · under 75%: 20 · under 85%: 8'],
            ['Missing work', 'half or more of what is due: 30 · a quarter or more: 20 · any: 10'],
            ['Marks (from 2 marked pieces)', 'average under 40%: 25 · under 50%: 18 · under 60%: 8'],
            ['Falling marks (from 4 marked pieces)', 'latest two 15 points or more below the earlier ones: 10'],
            ['Inactivity (after the first week)', '21 days or never active: 20 · 14 days: 12 · 7 days: 5'],
            ['Late work (from 2 handed in)', 'half or more late: 5'],
          ],
        },
        figs: [['flow:school-admin/4', 'Students at Risk for a school admin'], ['flow:school-teacher/9', 'Students at risk in one course']],
        tips: ['The thresholds and how often courses are checked are settings (AtRisk:HighScore, AtRisk:MediumScore, AtRisk:CheckEveryHours) in the API\'s configuration.'],
      },
      {
        title: 'Report Builder', roles: 'Admin, Faculty, SuperAdmin', index: ['Report Builder', 'Custom reports', 'Scheduled reports'],
        intro: [
          'Build your own reports about **students, enrolments, attendance, assignment work, quiz attempts, results, courses or students at risk**. Teachers see their own courses, admins their school, super admins every school.',
        ],
        steps: [
          'Open **Report Builder** and click **New report**. Choose what the report is about.',
          'Give it a **Name**, tick the **Columns**, add **Filters** (only rows that match every filter are shown, for example *Attendance % is less than 75*) and choose **Sort by**. Optionally choose **Group by**: one row per group with how many rows it has, and the average, total, lowest or highest of each number column.',
          'Click **Preview** to see the result, then **Save the report**. **Share with** lets other roles run it; they see only their own data in it (teachers can share with teachers). **Send it to me** every day, week or month, by notification and email.',
          '**Download** any result as CSV, Excel or PDF.',
        ],
        figs: [['flow:school-admin/5', 'Report Builder: saved and shared reports'], ['flow:school-admin/6', 'Building a report'], ['flow:school-admin/7', 'A report\'s results']],
      },
    ],
  },
  {
    chapter: 'The Mobile App',
    intro: [
      'The Tabsan EduSphere app (Android; iPhone builds need a Mac) is for students, parents, teachers and the school\'s admins. Install it, type the server address the school gives you, and sign in with the same username and password as the portal. The *Mobile App Connection Guide* explains the first start in detail.',
      'For students, parents and teachers the tabs are Home, Timetable, Courses, Homework and More (Calendar, Attendance, Results, School, Messages, Notifications and Settings; teachers have no Results, and their Attendance is for taking attendance). A teacher’s Home shows today’s classes and, under **Due**, the live classes, homework and quizzes of the coming seven days. Admins and SuperAdmins have Home (students, teachers, courses and today\'s attendance, for all campuses or one), School, Messages, Notifications and Settings.',
      'The app is in English. It follows the phone\'s light or dark theme unless you choose one under **Settings**.',
    ],
    sections: [
      {
        title: 'School, bookings and house points', roles: 'Student, Parent', index: ['Mobile app: School'],
        intro: ['**More > School** shows news (with pictures and comments), events to reply to, forms waiting to be filled in and, for students and parents, Wellbeing. **Book an interview or appointment** opens the times to book and the bookings already made (with **Join online** for a video meeting). Below it, each child\'s house and points.'],
        figs: [['flow:school-app/1', 'The School page, bookings and booking a time in the app']],
      },
      {
        title: 'Quizzes in the app', roles: 'Student', index: ['Mobile app: quizzes'],
        intro: ['Quizzes with multiple-choice, true/false, multiple-answer, short-answer, number and essay questions are taken in the app; others open in the browser. The time left counts down, answers are saved every minute and when you leave, and **Submit** shows the score straight away when the quiz is marked automatically.'],
        figs: [['flow:school-app/2', 'A quiz in the app: answering and the score']],
      },
      {
        title: 'For teachers', roles: 'Faculty', index: ['Mobile app: teachers'],
        intro: ['A course in the app has **Take attendance**, **New announcement**, **Pastoral note** and **Discussions**, and its assignments with how many are waiting to be graded. A pastoral note is praise, a concern or a note about one student, optionally shared with the student and the family.'],
        figs: [['flow:school-app/3', 'A course for a teacher, a pastoral note, and a news post with its picture']],
      },
      {
        title: 'Handing in work and messages', roles: 'Student, Parent, Faculty', index: ['Mobile app: homework', 'Mobile app: messages'],
        intro: ['Students hand in homework with an answer, photos, files or (when the teacher allows it) a link to a Google or Microsoft document. Work that has marks opens with the marks and the teacher’s feedback; **Hand in again** shows the form once more. Work done in a SCORM package opens in the browser instead. In **Messages**, tap someone else\'s message to report it to the school.'],
        figs: [['flow:school-app/4', 'Handing in with a document link, and a conversation'], ['flow:school-app/20', 'The homework list, and homework with marks and feedback']],
      },
    ],
  },
];
