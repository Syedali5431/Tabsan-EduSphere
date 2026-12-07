// Screenshots for the chapters on Plan M15–M18 (content-part6.js), taken with the school demo accounts and the data of
// Scripts/School-Demo-Data (01, 02, 04 and 05). Nothing is submitted. usage: node school-flows.mjs [flowName|all]
//   Teacher tmsgul.maths (Class 9 Mathematics, Gulberg), student tmsgul.c9s1, admin demo.admin.
import { chromium } from 'playwright-core';
import fs from 'fs';

const BASE = process.env.EDUSPHERE_WEB ?? 'http://localhost:5063';
const API = process.env.EDUSPHERE_API ?? 'http://localhost:5181/api/v1';
const PASSWORD = process.env.DEMO_PASSWORD ?? 'EduSphere147';
const ROOM_DAY = process.env.ROOM_DAY ?? '2026-12-07';
const only = process.argv[2] || 'all';

// Ids of the demo items, looked up through the API by their titles (made by 05-School-Life-Demo.mjs).
const tokens = {};
async function get(user, url) {
  tokens[user] ??= (await (await fetch(`${API}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username: user, password: PASSWORD }) })).json()).accessToken;
  const r = await fetch(`${API}/${url}`, { headers: { Authorization: `Bearer ${tokens[user]}` } });
  return r.ok ? r.json() : null;
}
const ids = {};
{
  const mine = await get('tmsgul.maths', 'course/offerings/my');
  ids.offering = mine.find(o => o.courseTitle === 'Mathematics (Class 9)')?.id;
  const activities = await get('tmsgul.maths', `activities/offerings/${ids.offering}`) ?? [];
  ids.wiki = activities.find(a => a.title === 'Class 9 maths wiki')?.id;
  ids.glossary = activities.find(a => a.title === 'Maths words')?.id;
  ids.lesson = activities.find(a => a.title === 'Solving equations (lesson)')?.id;
  const schedules = await get('tmsgul.maths', `bookings/courses/${ids.offering}`) ?? [];
  ids.interviews = schedules.find(s => s.title.startsWith('Parent–teacher interviews'))?.id;
  const reports = await get('demo.admin', 'report-builder/reports') ?? [];
  ids.report = reports.find(r => r.name === 'Attendance below 75%')?.id;
  const news = await get('demo.admin', 'community/news/manage') ?? [];
  ids.news = news.find(n => n.title === 'Science fair winners')?.id;
  const student = JSON.parse(Buffer.from((tokens['tmsgul.c9s1'] ??= (await (await fetch(`${API}/auth/login`, { method: 'POST',
    headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ username: 'tmsgul.c9s1', password: PASSWORD }) })).json()).accessToken)
    .split('.')[1], 'base64url').toString());
  ids.studentProfile = student.studentProfileId;
  // A video item of the course with captions and questions (added on LMS Manage; the demo data scripts do not add one),
  // and the second homework, for the document screenshots.
  const structure = await get('tmsgul.maths', `lms/offerings/${ids.offering}/structure`) ?? [];
  ids.videoItem = (structure.modules ?? structure).flatMap(m => m.items ?? []).find(i => i.itemType === 'Video')?.id;
  const homework = await get('tmsgul.maths', `assignment/by-offering/${ids.offering}`) ?? [];
  ids.homework2 = (homework.items ?? homework).find(a => a.title === 'Homework 2: Word problems')?.id;
  const quizzes = await get('tmsgul.maths', `quiz/by-offering/${ids.offering}`) ?? [];
  ids.practiceQuiz = (quizzes.items ?? quizzes).find(q => q.title === 'Practice quiz: fractions')?.quizId;
  // Medical records and excursions (made on the demo copy: a museum trip families answered, a planetarium trip waiting for approval).
  const children = await get('demo.parent', 'mobile/children') ?? [];
  ids.fatima = children.find(c => (c.name ?? '').includes('Fatima'))?.studentProfileId;
  const trips = await get('demo.admin', 'excursions') ?? [];
  ids.trip = trips.find(t => t.title === 'Lahore Museum maths trail')?.id;
  ids.tripWaiting = trips.find(t => t.title === 'Planetarium visit')?.id;
  // The email summary (Plan M19.6): the signed stop link from the teacher's own preview.
  const preview = await get('tmsgul.maths', 'email-digest/preview');
  ids.stopLink = (preview?.html.match(/href="([^"]*email-summary\/stop[^"]*)"/) || [])[1]?.replace(/&amp;/g, '&').replace(/^https?:\/\/[^/]+/, '');
  // The class builder (Plan M19.9): Gulberg's Class 9 for next year (class-published needs it published, the others a draft).
  const plans = await get('demo.admin', 'class-plans') ?? [];
  ids.classPlan = plans.find(c => c.name === 'Class 10 for 2027')?.id;
  // Plan M20.1: reports being written (End-of-term) and published ones (Mid-year).
  const rounds = (await get('demo.admin', 'school-reports'))?.rounds ?? [];
  ids.reportsWriting = rounds.find(r => r.status === 'Writing')?.id;
  ids.reportsPublished = rounds.find(r => r.status === 'Published')?.id;
  const board = ids.reportsWriting ? await get('demo.admin', `school-reports/${ids.reportsWriting}`) : null;
  ids.reportCourse = board?.courses.find(c => c.course === 'Mathematics (Class 7)')?.offeringId;
  ids.reportCheck = board?.courses.find(c => c.course === 'Science (Class 7)')?.offeringId;
  ids.reportClass = board?.classes.find(c => c.level === 9);
  // Plan M19.10–M19.14: the cricket team, the choice of sports and the course whose students have cards.
  const sports = await get('demo.admin', 'sports') ?? { teams: [] };
  ids.team = sports.teams.find(t => t.name === 'Under 15 Cricket')?.id;
  ids.sportRound = (await get('demo.admin', 'sports/choices') ?? []).find(r => r.name === 'Spring sport 2027')?.id;
  ids.cardCourse = (await get('tmsgul.maths', 'sign-in-cards') ?? []).find(c => c.name.endsWith('Mathematics (Class 1)'))?.id;
  console.log('ids', ids);
}

const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: false, args: ['--headless=new', '--hide-scrollbars'] });
async function session(user) {
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 }, deviceScaleFactor: 1.5, timezoneId: 'Asia/Karachi' });
  const page = await ctx.newPage();
  await page.goto(`${BASE}/Login`);
  await page.fill('#username', user);
  await page.fill('#password', PASSWORD);
  await Promise.all([page.waitForNavigation().catch(() => {}), page.click('button[type=submit]')]);
  return { ctx, page };
}
const go = path => async p => { await p.goto(BASE + (typeof path === 'function' ? path(ids) : path)); };
const top = text => async p => {
  const loc = text.startsWith('#') ? p.locator(text).first() : p.getByText(text, { exact: false }).first();
  await loc.evaluate(e => { const box = e.closest('.card, section') || e; window.scrollTo(0, box.getBoundingClientRect().top + window.scrollY - 16); });
  await p.waitForTimeout(400);
};
const wait = ms => async p => { await p.waitForTimeout(ms); };
const flow = (name, user, steps) => ({ name, user, steps });

const flows = [
  flow('school-teacher', 'tmsgul.maths', [
    { do: [go(i => `/Portal/CourseCopy?offeringId=${i.offering}`)], shot: 'course-copy', caption: 'Course Copy: copy content from another course, save the course as a template, and export or import a course file.' },
    { do: [go(i => `/Portal/Activities?offeringId=${i.offering}`)], shot: 'activities', caption: 'Course activities: a class wiki, a glossary and a branching lesson.' },
    { do: [go(i => `/Portal/Activity/${i.wiki}`)], shot: 'wiki', caption: 'A class wiki: pages the teacher and students write together, with every version kept.' },
    { do: [go(i => `/Portal/Activity/${i.lesson}`)], shot: 'lesson', caption: 'A branching lesson: each answer leads to the page the teacher chose.' },
    { do: [go(i => `/Portal/Badges?offeringId=${i.offering}`)], shot: 'badges', caption: 'Badges for a course: given by hand, or by the course when a student finishes it or one of its modules.' },
    { do: [go(i => `/Portal/Bookings?offeringId=${i.offering}`)], shot: 'bookings', caption: 'Bookings: the times a teacher offers for parent–teacher interviews and office hours.' },
    { do: [go(i => `/Portal/BookingSchedule/${i.interviews}`)], shot: 'booking-schedule', caption: 'Interview times: who booked each time and their note; add more times or cancel a booking.', full: true },
    { do: [go('/Portal/HousePoints')], shot: 'house-points', caption: 'House points: the leaderboard, points for students of a class or a whole house, and the latest points.', full: true },
    { do: [go(i => `/Portal/AtRiskCourse?offeringId=${i.offering}`)], shot: 'at-risk-course', caption: 'Students at risk in one course: each student\'s score out of 100, the reasons and the follow-up.', full: true },
    { do: [go(i => `/Portal/Enrollments?offeringId=${i.offering}`)], shot: 'join-code', caption: "A course's enrolments with its join code: students type the code in the Course Catalogue to join.", full: true },
    { do: [go(i => `/Portal/PastoralStudent/${i.studentProfile}`)], shot: 'pastoral-student', caption: 'A student\'s pastoral page: notes, follow-ups, support plans and wellbeing check-ins.', full: true },
    { do: [go(i => `/Portal/ModuleItem/${i.videoItem}`), top('#video-extras')], shot: 'video-extras', caption: 'A video item as its teacher sees it: caption files by language, and questions at chosen times.', full: true },
    { do: [go(i => `/Portal/GradingWorkspace?assignmentId=${i.homework2}`), async p => { await p.click('[data-bs-target="#ws-settings"]'); await p.waitForTimeout(600); }, top('#starter-url')], shot: 'starting-document', caption: 'The grading workspace: a starting document (Google or Microsoft) that students copy and hand in.' },
    // The AI pages need an AI provider (AiChat settings; the demo uses a local open model through Ollama).
    { do: [go(i => `/Portal/QuizBuilder?quizId=${i.practiceQuiz}`), async p => {
        // From a passage: small local models ask about a text far more reliably than they do sums of their own.
        await p.fill('#ai-topic', 'Fraction words'); await p.fill('#ai-level', 'Class 9'); await p.fill('#ai-count', '3');
        await p.fill('#ai-source', 'A fraction has two parts. The numerator is the number on top: it says how many parts you have. '
          + 'The denominator is the number at the bottom: it says how many equal parts the whole is cut into. '
          + 'Fractions that show the same amount, such as 1/2 and 2/4, are called equivalent fractions.');
        await Promise.all([p.waitForNavigation({ timeout: 180000 }), p.getByRole('button', { name: 'Draft questions', exact: true }).click()]);
      }, top('#ai-questions')], shot: 'ai-questions', caption: 'Draft questions with AI: tick the drafts to keep and add them to the quiz.', full: true },
    { do: [go(i => `/Portal/Activity/${i.wiki}`), async p => {
        await p.locator('a[href*="WikiPage"]').first().click(); await p.waitForLoadState('networkidle');
        const edit = p.getByRole('button', { name: /^Edit/ }).or(p.getByRole('link', { name: /^Edit/ }));
        if (await edit.count()) { await edit.first().click(); await p.waitForTimeout(600); }
        await p.locator('[aria-label="AI help"]').first().click(); await p.waitForTimeout(600);
        await p.locator('[aria-label="AI help"]').first().evaluate(e => window.scrollTo(0, e.getBoundingClientRect().top + window.scrollY - 140)); await p.waitForTimeout(400);
      }], shot: 'editor-ai', caption: 'The editor\'s AI help: simplify, summarise, translate or add questions; nothing changes until you choose Use it.' },
    { do: [go('/Portal/HousePoints'), async p => {
        await p.click('[data-ai-chat-toggle]'); await p.waitForTimeout(800);
        const replies = () => document.querySelectorAll('.ai-chat-message.is-assistant:not(.is-typing)').length;
        const before = await p.evaluate(replies);
        await p.fill('[data-ai-chat-input]', 'How do I add captions and questions to a video?');
        await p.click('[data-ai-chat-submit]');
        await p.waitForFunction(n => document.querySelectorAll('.ai-chat-message.is-assistant:not(.is-typing)').length > n
          && !document.querySelector('[data-ai-chat-typing]'), before, { timeout: 180000 });
        await p.waitForTimeout(1500);
      }], shot: 'ai-assistant', caption: 'The AI Assistant answers from the user guides.' },
    { do: [go('/Portal/LessonPlanner'), async p => {
        await p.fill('#plan-topic', 'Equivalent fractions'); await p.fill('#plan-level', 'Class 5'); await p.fill('#plan-minutes', '40');
        await p.fill('#plan-notes', 'Fractions that show the same amount, such as 1/2, 2/4 and 3/6, are equivalent. Multiply or divide the top and bottom by the same number to find one.');
        await Promise.all([p.waitForNavigation({ timeout: 180000 }), p.getByRole('button', { name: 'Plan the lesson' }).click()]);
        await p.selectOption('#plan-offering', { label: 'Mathematics (Class 9)' }).catch(() => {});
        await p.waitForLoadState('networkidle');
      }, top('#plan-topic')], shot: 'lesson-planner', caption: 'The lesson planner: a timed plan from a topic and notes, ready to save as a page in a course module.', full: true },
    { do: [go('/Portal/MedicalAlerts')], shot: 'medical-alerts', caption: 'Medical Alerts: what a teacher needs to know about the students they teach, and what to do.' },
    { do: [go(i => `/Portal/Excursions?id=${i.trip}`), top('#roll')], shot: 'excursion-roll', caption: 'The roll on the day: students cleared to go, with their medical alerts.' },
  ]),
  flow('school-admin', 'demo.admin', [
    { do: [go('/Portal/News')], shot: 'news', caption: 'School News: posts for the whole school, a campus, a year level or one class.' },
    { do: [go(i => `/Portal/EditNews/${i.news}`)], shot: 'edit-news', caption: 'Writing a news post: the content editor, a picture, who sees it, and whether people may comment.', full: true },
    { do: [go('/Portal/SchoolEvents')], shot: 'events', caption: 'Events: replies, places, guests and an optional consent form.' },
    { do: [go('/Portal/AtRisk')], shot: 'at-risk', caption: 'Students at Risk: every course with its students at high and medium risk.' },
    { do: [go('/Portal/ReportBuilder')], shot: 'report-builder', caption: 'Report Builder: saved reports, the ones shared with you, and when each is emailed.' },
    { do: [go(i => `/Portal/ReportBuilderEdit/${i.report}`)], shot: 'report-edit', caption: 'Building a report: the source, columns, filters, sorting, grouping, sharing and schedule.', full: true },
    { do: [go(i => `/Portal/ReportBuilderRun/${i.report}`), wait(1500)], shot: 'report-run', caption: 'A report\'s results, ready to download as CSV, Excel or PDF.' },
    { do: [go('/Portal/MessageSafeguarding')], shot: 'safeguarding', caption: 'Message Safeguarding: reported and flagged messages, the watch words, and paused messaging.' },
    { do: [go('/Portal/Pastoral')], shot: 'pastoral', caption: 'Pastoral Care: notes by class, follow-ups due, and check-ins waiting for someone.' },
    { do: [go('/Portal/Absences?status=Explained')], shot: 'absences', caption: 'Absence Explanations: the families\' reasons, waiting for the school to accept them (the day then counts as excused) or not.', full: true },
    { do: [go(i => `/Portal/MedicalRecords?student=${i.fatima}`)], shot: 'medical-records', caption: 'Medical Records: a student\'s conditions, allergies, medicines and sick-bay visits.', full: true },
    { do: [go('/Portal/Excursions')], shot: 'excursions', caption: 'Excursions: each trip\'s approval and how many families have answered and paid.' },
    { do: [go(i => `/Portal/Excursions?id=${i.tripWaiting}`)], shot: 'excursion-approve', caption: 'An excursion waiting for approval: the plan, the steps, and the decision.', full: true },
    { do: [go(i => `/Portal/Excursions?id=${i.trip}`), top('#families')], shot: 'excursion-families', caption: 'Families\' consent and payments, with the office confirming a bank transfer.', full: true },
  ]),
  flow('school-summary', 'tmsgul.maths', [
    { do: [go('/Portal/Notifications'), async p => { await p.locator('#email-summary').evaluate(e => window.scrollTo(0, e.getBoundingClientRect().top + window.scrollY - 280)); await p.waitForTimeout(400); }], shot: 'email-summary', caption: 'The email summary on the Notifications page: how often, the day and the hour, and what is waiting.' },
    { do: [go('/Portal/EmailSummaryPreview')], shot: 'email-summary-preview', caption: 'The preview: the email as it would go out now, grouped by kind.', full: true },
    { do: [go(i => i.stopLink)], shot: 'email-summary-stop', caption: 'The link at the bottom of every summary: stop these emails without signing in.' },
  ]),
  // Polls (Plan M19.7): a student votes, the teacher follows the class's polls and writes one, a poll under a news post.
  flow('polls-student', 'tmsgul.c9s1', [
    { do: [go('/Portal/Polls')], shot: 'polls', caption: 'Polls for a student: one to vote in, the results of one already voted in, and a school poll whose results come when it closes.', full: true },
  ]),
  flow('polls-teacher', 'tmsgul.maths', [
    { do: [go(i => `/Portal/Polls?tab=manage&offeringId=${i.offering}`)], shot: 'polls-manage', caption: 'A teacher\'s class polls: the results with who voted (unless anonymous), closing and changing them.', full: true },
    { do: [go(i => `/Portal/EditPoll?offeringId=${i.offering}`), async p => {
        await p.fill('#poll-question', 'Which revision session would help most?');
        await p.fill('#poll-answers', 'Fractions\nAlgebra\nGeometry\nWord problems');
        await p.check('#poll-multiple');
      }], shot: 'poll-editor', caption: 'A new poll: the question, the answers, who sees the results, when it closes, and who it is for.', full: true },
  ]),
  flow('polls-admin', 'demo.admin', [
    { do: [go(i => `/Portal/NewsPost/${i.news}`), top('#polls')], shot: 'news-poll', caption: 'A poll under a news post, with its results for the school (anonymous: counts only).' },
  ]),
  // AI use (Plan M19.8): a teacher's settings and log, the assistant where it is off, and the school's log.
  flow('ai-teacher', 'tmsgul.maths', [
    { do: [go(i => `/Portal/AiUse?offeringId=${i.offering}`)], shot: 'ai-use', caption: 'AI Use for a course: where students may use the assistant, and the log.', full: true },
  ]),
  flow('ai-student', 'tmsgul.c9s1', [
    { do: [go(i => `/Portal/AssignmentSubmission?assignmentId=${i.homework2}`), async p => { await p.click('[data-ai-chat-toggle]'); await p.waitForSelector('[data-ai-blocked]', { timeout: 20000 }); await p.waitForTimeout(600); }],
      shot: 'ai-off', caption: 'Homework where the teacher turned the assistant off: the note on the page, and the assistant itself.' },
  ]),
  flow('ai-admin', 'demo.admin', [
    { do: [go('/Portal/AiUse')], shot: 'ai-log', caption: 'The AI use log of an admin\'s departments: who used AI, where, when and how it went.' },
  ]),
  // The class builder (Plan M19.9).
  flow('class-admin', 'demo.admin', [
    { do: [go('/Portal/ClassBuilder')], shot: 'class-plans', caption: 'Class Builder: the plans, and a new plan for the students of one class.', full: true },
    { do: [go(i => `/Portal/ClassBuilder/${i.classPlan}`), p => p.locator('.class-cards').evaluateAll(l => l.forEach(e => { e.style.maxHeight = 'none'; }))],
      shot: 'class-board', caption: 'A plan: asking the families, balancing, and the classes to change by drag and drop.', full: true },
  ]),
  flow('class-teacher', 'tmsgul.maths', [
    { do: [go('/Portal/ClassRequests')], shot: 'class-teacher', caption: 'A teacher asks for two students to be in different classes.' },
  ]),
  flow('class-student', 'tmsgul.c9s1', [
    { do: [go('/Portal/ClassRequests')], shot: 'class-friends', caption: 'A student names friends to be in a class with.' },
  ]),
  flow('class-published', 'demo.admin', [
    { do: [go(i => `/Portal/ClassBuilder/${i.classPlan}`), top('Enrol a class in its courses')], shot: 'class-enrol', caption: 'Published classes: enrolling a class in next year\'s courses.' },
  ]),
  // Plan M19.10–M19.14: rooms, messages, sports, the notebook and sign-in cards. ROOM_DAY is a school day with bookings.
  flow('life-teacher', 'tmsgul.maths', [
    { do: [go(() => `/Portal/RoomBookings?date=${ROOM_DAY}`)], shot: 'rooms', caption: 'Rooms & Equipment: a day with the timetable\'s lessons and the bookings.', full: true },
    { do: [async p => { const l = p.locator('[data-room="Room 2"] [data-line]'), b = await l.boundingBox(); await l.click({ position: { x: b.width * 0.66, y: 20 } }); await p.waitForTimeout(600); await p.fill('#bk-purpose', 'Parents of Class 9'); }],
      shot: 'book-room', caption: 'Booking a free time, once or every week.' },
    { do: [go('/Portal/MessageTools')], shot: 'message-tools', caption: 'Templates and groups for messages.', full: true },
    { do: [go('/Portal/NewMessage'), p => p.locator('[name=groupIds]').first().check(), p => p.selectOption('[data-message-template]', { label: 'Homework missing' })], shot: 'message-group', caption: 'A message to a group, started from a template.', full: true },
    { do: [go(i => `/Portal/SportsTeam/${i.team}`)], shot: 'team-coach', caption: 'A team as its coach sees it: fixtures, results, members and a new fixture.', full: true },
  ]),
  flow('life-admin', 'demo.admin', [
    { do: [go('/Portal/RoomBookings?tab=manage')], shot: 'rooms-manage', caption: 'What can be booked: rooms of the timetable, other places and equipment.' },
    { do: [go(i => `/Portal/SportChoice/${i.sportRound}`)], shot: 'sport-choice', caption: 'A choice of sports: the students\' choices and the places given out.' },
  ]),
  flow('reports-admin', 'demo.admin', [
    { do: [go('/Portal/SchoolReports'), p => p.click('[data-new-round] summary'), p => p.fill('#rs-name', 'End-of-year report 2027')], shot: 'reports', caption: 'School Reports: what is being written, and setting up new reports.', full: true },
    { do: [go(i => `/Portal/ReportRound/${i.reportsWriting}`)], shot: 'round', caption: 'A set of reports: what is handed in, approving, reminding and publishing.', full: true },
    { do: [go(i => `/Portal/ReportCourse/${i.reportsWriting}?offeringId=${i.reportCheck}`)], shot: 'check', caption: 'Checking a course: approve it, or send it back with what to change.', full: true },
  ]),
  flow('reports-teacher', 'tmsgul.maths', [
    { do: [go(i => `/Portal/ReportCourse/${i.reportsWriting}?offeringId=${i.reportCourse}`), p => p.click('[data-phrases] summary')], shot: 'write', caption: 'Writing about each student, with the marks and attendance in view.', full: true },
    { do: [go(i => `/Portal/ReportClass/${i.reportsWriting}?departmentId=${i.reportClass.departmentId}&level=9`), p => p.locator('summary:has-text("What the teachers wrote")').first().click()], shot: 'general', caption: 'General comments: what the teachers wrote, and the class teacher\'s comment.', full: true },
  ]),
  flow('reports-student', 'tmsgul.c9s1', [
    { do: [go('/Portal/SchoolReports'), async p => { await p.click('[data-my-reports] .btn-primary'); await p.waitForSelector('[data-school-report]'); }], shot: 'report', caption: 'A school report in the portal.', full: true },
  ]),
  flow('life-student', 'tmsgul.c9s1', [
    { do: [go('/Portal/Sports')], shot: 'sports', caption: 'Sports: choosing a sport, the matches to come, results and teams.', full: true },
    { do: [go(i => `/Portal/CourseLms?offeringId=${i.offering}`), p => p.click('[data-notebook-open]'), p => p.waitForSelector('.note-card'), p => p.click('.note-card summary')], shot: 'notes-panel', caption: 'The Notes button opens the student\'s notes next to the course.' },
    { do: [go('/Portal/Notebook'), p => p.click('.note-card summary')], shot: 'notebook', caption: 'My Notebook: all notes, by course or by words.' },
  ]),
  flow('life-cards', 'tmsgul.maths', [
    { do: [go(i => `/Portal/SignInCards/${i.cardCourse}`)], shot: 'cards-course', caption: 'A course\'s cards: opening signing in for a lesson, and who has a card.', full: true },
    // Makes new cards: take it on a copy of the demo data only.
    { do: [p => Promise.all([p.waitForNavigation(), p.click('[data-make-cards] .btn-primary')])], shot: 'cards-print', caption: 'The cards to print; the codes are shown only once.' },
    { do: [async p => { const code = (await p.locator('[data-code]').first().textContent()).trim(); await p.goto(BASE + '/Login/Card#' + code); await p.waitForTimeout(400); }], shot: 'card-scanned', caption: 'After scanning the card: one tap signs the student in.' },
  ]),
  flow('school-student', 'tmsgul.c9s1', [
    { do: [go('/Portal/CourseCatalog')], shot: 'catalogue', caption: 'The Course Catalogue: courses open for enrolment, and joining with a code.' },
    { do: [go('/Portal/Bookings')], shot: 'bookings', caption: 'A student\'s bookings: office hours to book, and the times already booked.' },
    { do: [go('/Portal/MyBadges')], shot: 'my-badges', caption: 'My Badges: badges and certificates, each with a link anyone can use to check it.' },
    { do: [go('/Portal/Portfolios')], shot: 'portfolios', caption: 'Portfolios: work, reflections and badges collected and shared.' },
    { do: [go(i => `/Portal/NewsPost/${i.news}`)], shot: 'news-post', caption: 'A news post with its picture and comments.', full: true },
    { do: [go(i => `/Portal/Activity/${i.glossary}`)], shot: 'glossary', caption: 'A glossary: students add terms, and the teacher approves them.' },
    { do: [go('/Portal/HousePoints')], shot: 'my-house', caption: 'A student\'s house, its place on the leaderboard and their own points.' },
    { do: [go('/Portal/Wellbeing')], shot: 'wellbeing', caption: 'Wellbeing: checking in, and the notes the school shared.' },
    { do: [go(i => `/Portal/ModuleItem/${i.videoItem}`)], shot: 'video', caption: 'A video with captions; it stops at each question.', full: true },
    { do: [go(i => `/Portal/AssignmentSubmission?assignmentId=${i.homework2}`)], shot: 'hand-in-document', caption: 'Handing in: an answer, files, and a link to a Google or Microsoft document.', full: true },
  ]),
];

const results = {};
for (const f of flows) {
  if (only !== 'all' && only !== f.name) continue;
  const dir = `flows/${f.name}`;
  // FROM_STEP=n retakes only steps n and later of one flow, keeping the earlier screenshots.
  const from = Number(process.env.FROM_STEP ?? 1);
  if (from <= 1) fs.rmSync(dir, { recursive: true, force: true });
  fs.mkdirSync(dir, { recursive: true });
  const { ctx, page } = await session(f.user);
  results[f.name] = { user: f.user, steps: [] };
  let n = 1;
  for (const st of f.steps) {
    if (n < from) { const file = `${dir}/${String(n++).padStart(2, '0')}-${st.shot}.png`; results[f.name].steps.push({ file, caption: st.caption, error: null, kept: true }); continue; }
    let error = null;
    for (const a of st.do) { try { await a(page); } catch (e) { error = String(e).split('\n')[0]; break; } }
    await page.waitForLoadState('networkidle').catch(() => {});
    await page.waitForTimeout(600);
    const file = `${dir}/${String(n++).padStart(2, '0')}-${st.shot}.png`;
    if (st.full) {
      const h = await page.evaluate(() => document.documentElement.scrollHeight);
      await page.setViewportSize({ width: 1440, height: Math.max(900, Math.min(h, 1900)) });
      await page.waitForTimeout(400);
    }
    await page.screenshot({ path: file });
    await page.setViewportSize({ width: 1440, height: 900 });
    const status = await page.evaluate(() => document.title);
    results[f.name].steps.push({ file, caption: st.caption, error, url: page.url().replace(BASE, ''), title: status });
    console.log(f.name, st.shot, error || 'ok', '|', status);
  }
  await ctx.close();
}
fs.writeFileSync(`flows/flows-school${only === 'all' ? '' : '-' + only}.json`, JSON.stringify(results, null, 2));
await browser.close();
