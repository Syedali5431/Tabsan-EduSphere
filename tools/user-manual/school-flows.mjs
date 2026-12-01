// Screenshots for the chapters on Plan M15–M18 (content-part6.js), taken with the school demo accounts and the data of
// Scripts/School-Demo-Data (01, 02, 04 and 05). Nothing is submitted. usage: node school-flows.mjs [flowName|all]
//   Teacher tmsgul.maths (Class 9 Mathematics, Gulberg), student tmsgul.c9s1, admin demo.admin.
import { chromium } from 'playwright-core';
import fs from 'fs';

const BASE = process.env.EDUSPHERE_WEB ?? 'http://localhost:5063';
const API = process.env.EDUSPHERE_API ?? 'http://localhost:5181/api/v1';
const PASSWORD = process.env.DEMO_PASSWORD ?? 'EduSphere147';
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
  fs.rmSync(dir, { recursive: true, force: true });
  fs.mkdirSync(dir, { recursive: true });
  const { ctx, page } = await session(f.user);
  results[f.name] = { user: f.user, steps: [] };
  let n = 1;
  for (const st of f.steps) {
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
