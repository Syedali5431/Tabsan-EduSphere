// 05-School-Life-Demo.mjs — Tabsan EduSphere
// Demo content for the features added in Plan M18 (and school news from M16, pastoral care from M17), created through the
// portal's API as the demo accounts would create it (run 01, 02 and 04 first; the API must be running).
//
//   demo.admin (Tabsan Model School)   four houses with every student sorted into one; a news post with a picture and
//                                      comments; Sports day (replies open); two saved reports shared with teachers; a
//                                      students-at-risk check of every course
//   tmsgul.maths (Class 9 Mathematics) house points for the class; parent–teacher interviews and office hours with times;
//                                      a badge given to three students and a course certificate badge; a wiki, a glossary and a
//                                      branching lesson; a join code; a praise note shared with the family; a follow-up of a
//                                      high-risk student; a saved report
//   tmsgul.c9s1 / demo.parent          an office-hours booking; an interview booking for the child; comments on the news post;
//                                      a reply to Sports day
//
// usage:  node 05-School-Life-Demo.mjs [apiBaseUrl]     (default http://localhost:5181/api/v1)
// Safe to re-run: what already exists (found by its title or name) is left as it is.
import zlib from 'node:zlib';
const API = (process.argv[2] ?? process.env.EDUSPHERE_API ?? 'http://localhost:5181/api/v1').replace(/\/$/, '');
const PASSWORD = process.env.DEMO_PASSWORD ?? 'EduSphere147';
const ADMIN = 'demo.admin', TEACHER = 'tmsgul.maths', STUDENT = 'tmsgul.c9s1', PARENT = 'demo.parent';

// ── API helpers (as in 02-Learning-Activity.mjs) ──────────────────────────────────────
const tokens = new Map();
const sleep = ms => new Promise(r => setTimeout(r, ms));
async function login(user) {
  if (tokens.has(user)) return tokens.get(user);
  const p = (async () => {
    for (let i = 0; ; i++) {
      const r = await fetch(`${API}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ username: user, password: PASSWORD }) });
      if (r.status === 429 && i < 10) { await sleep(2000 * (i + 1)); continue; }
      if (!r.ok) throw new Error(`sign-in ${user}: ${r.status}`);
      return (await r.json()).accessToken;
    }
  })();
  tokens.set(user, p);
  return p;
}
async function call(user, method, url, body) {
  for (let i = 0; ; i++) {
    const headers = { Authorization: `Bearer ${await login(user)}` };
    if (body !== undefined) headers['Content-Type'] = 'application/json';
    const r = await fetch(`${API}/${url}`, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
    if (r.status === 429 && i < 10) { await sleep(1000 * Number(r.headers.get('retry-after') ?? 2)); continue; }
    const text = await r.text();
    if (!r.ok) throw new Error(`${user} ${method} ${url} -> ${r.status} ${text.slice(0, 200)}`);
    return text ? JSON.parse(text) : null;
  }
}
async function upload(user, url, form) {
  const r = await fetch(`${API}/${url}`, { method: 'POST', headers: { Authorization: `Bearer ${await login(user)}` }, body: form });
  const text = await r.text();
  if (!r.ok) throw new Error(`${user} POST ${url} -> ${r.status} ${text.slice(0, 200)}`);
  return text ? JSON.parse(text) : null;
}
const get = (u, url) => call(u, 'GET', url);
const post = (u, url, body) => call(u, 'POST', url, body ?? {});
const put = (u, url, body) => call(u, 'PUT', url, body);
const claim = async (user, name) => JSON.parse(Buffer.from((await login(user)).split('.')[1], 'base64url').toString())[name];
const at = (daysAhead, hourUtc, minute = 0) => { const d = new Date(Date.now() + daysAhead * 86400000); d.setUTCHours(hourUtc, minute, 0, 0); return d.toISOString(); };

const counts = {};
const failures = [];
const count = (key, n = 1) => { counts[key] = (counts[key] ?? 0) + n; };
async function attempt(label, fn) {
  try { return await fn(); } catch (e) { failures.push(`${label}: ${e.message}`); return null; }
}

// A small banner picture (PNG) for the news post: three stripes in the school's colours.
function banner(width = 480, height = 200) {
  const crcTable = Array.from({ length: 256 }, (_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xEDB88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; });
  const crc = buf => { let c = 0xFFFFFFFF; for (const b of buf) c = crcTable[(c ^ b) & 0xFF] ^ (c >>> 8); return (c ^ 0xFFFFFFFF) >>> 0; };
  const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
  const rows = [];
  for (let y = 0; y < height; y++) {
    const row = Buffer.alloc(1 + width * 3);
    const [r, g, b] = y < height / 3 ? [37, 99, 235] : y < (2 * height) / 3 ? [16, 185, 129] : [245, 158, 11];
    for (let x = 0; x < width; x++) { row[1 + x * 3] = r; row[2 + x * 3] = g; row[3 + x * 3] = b; }
    rows.push(row);
  }
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0); ihdr.writeUInt32BE(height, 4); ihdr[8] = 8; ihdr[9] = 2;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(Buffer.concat(rows))), chunk('IEND', Buffer.alloc(0))]);
}

// ── The class: the teacher's course that the demo student is in ───────────────────────
const studentProfile = await claim(STUDENT, 'studentProfileId');
const myCourses = await get(TEACHER, 'course/offerings/my');
let course = null, roster = [];
// The student's Mathematics class if the teacher has one, else any class of the teacher's that the student is in.
for (const o of [...myCourses].sort((a, b) => Number(/^math/i.test(b.courseTitle)) - Number(/^math/i.test(a.courseTitle)))) {
  const r = await get(TEACHER, `enrollment/roster/${o.id}`).catch(() => []);
  if (r.some(s => s.studentProfileId === studentProfile)) { course = o; roster = r; break; }
}
if (!course) { console.error(`No course of ${TEACHER} has ${STUDENT} in it: run 01 and 02 first.`); process.exit(1); }
console.log(`Class: ${course.courseTitle} (${roster.length} students)`);
const others = roster.filter(s => s.studentProfileId !== studentProfile);

// ── House points ──────────────────────────────────────────────────────────────────────
await attempt('houses', async () => {
  let board = await get(ADMIN, 'house-points');
  const houses = [['Iqbal', '#16A34A', 'Rise with knowledge'], ['Jinnah', '#2563EB', 'Unity, faith, discipline'],
                  ['Fatima', '#DC2626', 'Courage and kindness'], ['Sir Syed', '#F59E0B', 'Learning lights the way']];
  for (const [name, colour, motto] of houses) {
    if (board.houses.some(h => h.name === name)) continue;
    await post(ADMIN, 'house-points/houses', { name, colour, motto, isActive: true });
    count('houses');
  }
  const sorted = await post(ADMIN, 'house-points/sort');
  if (sorted) count('students sorted into houses', sorted);
  board = await get(ADMIN, 'house-points');
  const given = new Set(board.recent.map(a => a.reason));
  // Points for the class (the last student loses two), and a prize for a house.
  const groups = [[[studentProfile, ...others.slice(0, 2).map(s => s.studentProfileId)], 5, 'Helping a classmate with fractions'],
                  [others.slice(2, -1).map(s => s.studentProfileId), 3, 'Excellent homework'],
                  [others.slice(-1).map(s => s.studentProfileId), -2, 'Homework not handed in twice']];
  for (const [ids, points, reason] of groups) {
    if (ids.length === 0 || given.has(reason)) continue;
    await post(TEACHER, 'house-points/awards', { studentProfileIds: ids, points, reason, offeringId: course.id });
    count('house point awards');
  }
  if (!given.has('Won the inter-house maths quiz')) {
    await post(ADMIN, 'house-points/awards', { houseId: board.houses.find(h => h.name === 'Iqbal').id, points: 20, reason: 'Won the inter-house maths quiz' });
    count('house point awards');
  }
});

// ── Bookings: parent–teacher interviews and office hours ──────────────────────────────
await attempt('bookings', async () => {
  const existing = await get(TEACHER, `bookings/courses/${course.id}`);
  async function schedule(title, audience, details, location, meetingLink, from, until, minutes, gap) {
    let s = existing.find(x => x.title === title);
    if (s) return s.id;
    const made = await post(TEACHER, 'bookings/schedules', { offeringId: course.id, title, details, audience, location, meetingLink, isOpen: true });
    await post(TEACHER, `bookings/schedules/${made.id}/slots`, { from, until, minutes, gapMinutes: gap });
    count('booking schedules');
    return made.id;
  }
  const interviews = await schedule('Parent–teacher interviews (Term 2)', 'Families', 'Ten minutes to talk about progress in Mathematics. Please bring the report card.',
    'Room 9-A, Gulberg campus', null, at(4, 10), at(4, 12), 10, 5);
  const office = await schedule('Maths office hours', 'Students', 'Bring your questions about this week\'s homework.', null, 'https://meet.example.org/maths-office-hours',
    at(2, 9), at(2, 10), 15, 0);
  const open = await get(PARENT, 'bookings/open');
  const forChild = open.schedules.find(s => s.id === interviews)?.for.find(f => f.studentProfileId === studentProfile);
  if (forChild && !forChild.booking) {
    const slot = (await get(PARENT, `bookings/schedules/${interviews}`)).slots.find(x => x.bookable);
    if (slot) { await post(PARENT, `bookings/slots/${slot.id}/book`, { studentProfileId: studentProfile, note: 'We would like to talk about algebra.' }); count('bookings'); }
  }
  const mine = await get(STUDENT, 'bookings/open');
  if (!mine.myBookings.some(b => b.scheduleId === office)) {
    const slot = (await get(STUDENT, `bookings/schedules/${office}`)).slots.find(x => x.bookable);
    if (slot) { await post(STUDENT, `bookings/slots/${slot.id}/book`, { note: 'Question 4 of the homework' }); count('bookings'); }
  }
});

// ── News with a picture and comments; an event with replies ──────────────────────────
await attempt('news', async () => {
  const title = 'Science fair winners';
  const managed = await get(ADMIN, 'community/news/manage');
  let post_ = managed.find(p => p.title === title);
  if (!post_) {
    const form = new FormData();
    form.append('file', new Blob([banner()], { type: 'image/png' }), 'science-fair.png');
    const picture = await upload(ADMIN, 'editor/images', form);
    post_ = await post(ADMIN, 'community/news', {
      title, summary: 'Congratulations to everyone who took part in this year\'s science fair.',
      body: 'Our science fair filled the hall with experiments, models and a lot of curiosity.\n\nWell done to the winners from Class 9 and Class 10, and thank you to the families who came to see the projects.',
      imageUrl: picture.url, audience: { roles: ['Students', 'Parents', 'Staff'] }, pinned: false, publish: true, allowComments: true
    });
    count('news posts');
  }
  const detail = await get(STUDENT, `community/news/${post_.id}`);
  if ((detail.comments ?? []).length === 0) {
    await post(STUDENT, `community/news/${post_.id}/comments`, { body: 'Our class model of the solar system came second!' });
    await post(PARENT, `community/news/${post_.id}/comments`, { body: 'Thank you to the teachers for organising it.' });
    count('news comments', 2);
  }
});
await attempt('event', async () => {
  const events = await get(ADMIN, 'community/events/manage').catch(() => get(ADMIN, 'community/events'));
  const list = Array.isArray(events) ? events : events.events ?? [];
  let ev = list.find(e => e.title === 'Sports day');
  if (!ev) {
    ev = await post(ADMIN, 'community/events', {
      title: 'Sports day', description: 'Races, relays and the inter-house tug of war. Families are welcome.', location: 'Main field, Gulberg campus', category: 'Sports',
      startsAt: at(9, 4), endsAt: at(9, 9), allDay: false, repliesOpen: true, replyBy: at(8, 12), capacity: null, maxGuests: 2, formId: null,
      audience: { roles: ['Students', 'Parents', 'Staff'] }, publish: true
    });
    count('events');
  }
  await post(PARENT, `community/events/${ev.id}/reply`, { answer: 'Going', guests: 1, note: 'Grandfather is coming too.' }).catch(() => null);
});

// ── Badges and a course certificate ───────────────────────────────────────────────────
await attempt('badges', async () => {
  const badges = (await get(TEACHER, `achievements/badges?offeringId=${course.id}`)).badges ?? [];
  let star = badges.find(b => b.name === 'Maths star');
  if (!star) {
    star = await post(TEACHER, 'achievements/badges', { offeringId: course.id, name: 'Maths star', description: 'For outstanding work in Mathematics.',
      criteria: 'Top marks in a class test, or helping the class understand a hard topic.', emblem: 'star', color: '#F59E0B', rule: 'Manual', moduleId: null, issuesCertificate: false });
    count('badges');
  }
  if (!badges.some(b => b.name === 'Mathematics course complete')) {
    await post(TEACHER, 'achievements/badges', { offeringId: course.id, name: 'Mathematics course complete', description: 'Every part of the course finished.',
      criteria: 'Complete every module requirement.', emblem: 'trophy', color: '#2563EB', rule: 'CourseCompletion', moduleId: null, issuesCertificate: true });
    count('badges');
  }
  const awards = await get(TEACHER, `achievements/badges/${star.id}/awards`);
  if (awards.awards.length === 0) {
    const userIds = awards.candidates.filter(c => c.studentProfileId === studentProfile).concat(awards.candidates.filter(c => c.studentProfileId !== studentProfile).slice(0, 2)).map(c => c.userId);
    await post(TEACHER, `achievements/badges/${star.id}/awards`, { userIds, note: 'Well done on the algebra test!' });
    count('badge awards', userIds.length);
  }
});

// ── Course activities: a wiki, a glossary and a branching lesson ──────────────────────
await attempt('activities', async () => {
  const activities = await get(TEACHER, `activities/offerings/${course.id}`);
  const has = title => activities.some(a => a.title === title);
  if (!has('Class 9 maths wiki')) {
    const wiki = await post(TEACHER, `activities/offerings/${course.id}`, { kind: 'Wiki', title: 'Class 9 maths wiki', description: 'Our class notes, written together.', studentsContribute: true, needsApproval: false, isPublished: true });
    await post(TEACHER, `activities/${wiki.id}/wiki`, { title: 'Linear equations', body: '<p>A <strong>linear equation</strong> has the unknown to the first power, such as 2x + 3 = 11.</p><p>Do the same thing to both sides until x is on its own.</p>', version: 0 });
    count('activities');
  }
  if (!has('Maths words')) {
    const glossary = await post(TEACHER, `activities/offerings/${course.id}`, { kind: 'Glossary', title: 'Maths words', description: 'Words we use in class, with what they mean.', studentsContribute: true, needsApproval: true, isPublished: true });
    for (const [term, definition] of [['Coefficient', 'The number in front of a letter: in 5x the coefficient is 5.'], ['Variable', 'A letter that stands for a number we do not know yet.'],
                                       ['Expression', 'Numbers and letters joined by + − × ÷, without an equals sign.'], ['Equation', 'Two expressions that are equal, joined by =.']])
      await post(TEACHER, `activities/${glossary.id}/glossary`, { term, definition, aliases: null });
    count('activities');
  }
  // A branching lesson: the right answer goes to "Well done", the wrong one to "Not quite", which leads back to the question.
  // An answer can only lead to a page that is already there, and a question needs two answers, so the first page gets its
  // question last.
  let lesson = activities.find(a => a.title === 'Solving equations (lesson)');
  if (!lesson) {
    lesson = await post(TEACHER, `activities/offerings/${course.id}`, { kind: 'Lesson', title: 'Solving equations (lesson)', description: 'A short lesson: the next page depends on your answer.', studentsContribute: false, needsApproval: false, isPublished: true });
    count('activities');
  }
  if ((await get(TEACHER, `activities/${lesson.id}`)).lessonPages.length === 0) {
    const question = { title: 'Start', body: '<p>Solve 2x + 3 = 11.</p>', question: 'What is x?' };
    const start = await post(TEACHER, `activities/${lesson.id}/lesson-pages`, { title: question.title, body: question.body, question: null, choices: [] });
    const again = await post(TEACHER, `activities/${lesson.id}/lesson-pages`, { title: 'Not quite', body: '<p>Take 3 from both sides first: 2x = 8. What do you do next?</p>', question: 'What would you like to do?',
      choices: [{ text: 'Try the question again', correct: true, next: start.id }, { text: 'Show me the answer', correct: false, next: 'next' }] });
    const done = await post(TEACHER, `activities/${lesson.id}/lesson-pages`, { title: 'Well done', body: '<p>Subtract 3 from both sides (2x = 8), then divide by 2: x = 4.</p>', question: null, choices: [] });
    await put(TEACHER, `activities/lesson-pages/${start.id}`, { ...question, choices: [{ text: '4', correct: true, next: done.id }, { text: '7', correct: false, next: again.id }] });
    count('lesson pages', 3);
  }
});

// ── A practice quiz with three attempts (so the app's quiz screen can be tried more than once) ──
await attempt('practice quiz', async () => {
  const title = 'Practice quiz: fractions';
  const existing = await get(TEACHER, `quiz/by-offering/${course.id}`);
  if ((Array.isArray(existing) ? existing : existing.items ?? []).some(q => q.title === title)) return;
  const { quizId } = await post(TEACHER, 'quiz', { courseOfferingId: course.id, title, instructions: 'Practise before the class test. You can try three times; your best mark counts.',
    timeLimitMinutes: 15, maxAttempts: 3, availableFrom: null, availableUntil: at(60, 18) });
  const questions = [
    ['What is 1/2 + 1/4?', 'MultipleChoice', [['3/4', true], ['2/6', false], ['1/6', false], ['2/4', false]]],
    ['2/4 is the same as 1/2.', 'TrueFalse', [['True', true], ['False', false]]],
    ['Which of these are equal to 0.5?', 'MultipleAnswers', [['1/2', true], ['50%', true], ['5/100', false], ['3/6', true]]]
  ];
  let order = 1;
  for (const [text, type, options] of questions)
    await post(TEACHER, 'quiz/question', { quizId, text, type, marks: 2, orderIndex: order++, options: options.map(([t, c], i) => ({ text: t, isCorrect: c, orderIndex: i + 1 })) });
  await post(TEACHER, `quiz/${quizId}/publish`);
  count('quizzes');
});

// ── Students at risk, a follow-up and a pastoral note; a join code; saved reports ──────
await attempt('at risk', async () => {
  await post(ADMIN, 'at-risk/refresh');
  const checked = await get(TEACHER, `at-risk/offerings/${course.id}`);
  const high = checked.students.find(s => s.level !== 'Low' && !s.acknowledgedAt);
  if (high && !checked.students.some(s => s.acknowledgedAt)) {
    await post(TEACHER, `at-risk/offerings/${course.id}/students/${high.studentProfileId}/acknowledge`, { note: 'Spoke to the student after class; a call home is booked for Thursday.' });
    count('risk follow-ups');
  }
});
await attempt('pastoral note', async () => {
  const page = await get(TEACHER, `pastoral/students/${studentProfile}`);
  if ((page.records ?? []).some(r => r.summary === 'Helped two classmates with fractions')) return;
  await post(TEACHER, 'pastoral/records', { studentProfileIds: [studentProfile], courseOfferingId: course.id, kind: 'General', tone: 'Positive', severity: 'Low',
    summary: 'Helped two classmates with fractions', details: 'Explained equivalent fractions patiently during group work.', confidential: false,
    shareWithStudent: true, shareWithParents: true });
  count('pastoral notes');
});
await attempt('join code', async () => {
  const current = await get(TEACHER, `courses/${course.id}/join-code`);
  if (!current?.joinCode) { await post(TEACHER, `courses/${course.id}/join-code`); count('join codes'); }
});
await attempt('reports', async () => {
  async function save(user, name, body) {
    const mine = await get(user, 'report-builder/reports');
    if (mine.some(r => r.name === name && r.isOwner)) return;
    await post(user, 'report-builder/reports', { name, ...body });
    count('saved reports');
  }
  await save(ADMIN, 'Attendance below 75%', { description: 'Students who attend less than three classes in four, worst first.', source: 'enrolments',
    columns: ['Student', 'RegistrationNumber', 'CourseTitle', 'AttendancePercent', 'Teacher'], filters: [{ column: 'AttendancePercent', op: 'lt', value: '75' }],
    sortColumn: 'AttendancePercent', sortDescending: false, aggregate: 'avg', sharedWithRoles: ['Faculty'], schedule: 'Weekly' });
  await save(ADMIN, 'Average marks by class', { description: 'Marked homework, averaged per course.', source: 'submissions',
    columns: ['CourseCode', 'Percent', 'Marks'], filters: [], groupBy: 'CourseCode', sortColumn: null, sortDescending: false, aggregate: 'avg', sharedWithRoles: [], schedule: 'None' });
  await save(TEACHER, 'Missing homework', { description: 'Work marked missing in my classes.', source: 'submissions',
    columns: ['Student', 'CourseCode', 'Assignment', 'DueDate'], filters: [{ column: 'Missing', op: 'yes', value: null }],
    sortColumn: 'DueDate', sortDescending: true, aggregate: 'avg', sharedWithRoles: [], schedule: 'None' });
});

console.log(Object.keys(counts).length ? '\nCreated:' : '\nNothing new: everything was already there.');
for (const [k, v] of Object.entries(counts)) console.log(`  ${k}: ${v}`);
if (failures.length) { console.log(`\n${failures.length} problem(s):`); for (const f of failures) console.log('  ' + f); process.exitCode = 1; }
