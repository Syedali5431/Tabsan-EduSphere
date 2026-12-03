// 06-School-Reports-Demo.mjs — Tabsan EduSphere
// School reports (Plan M20.1) for Tabsan Model School, Gulberg, Class 7 to 9, made through the portal's API as the demo accounts
// would make them (run 01, 02 and 04 first; the API must be running).
//
//   Mid-year report      written in every course, with general comments by the class teacher (tmsgul.maths), and published:
//                        students and parents can read it in the portal and the app. Nobody is notified.
//   End-of-term report   being written: the teacher still has Mathematics (Class 7) and Class 7's general comments to finish,
//                        the other courses wait for the admin to approve them.
//
// usage:  node 06-School-Reports-Demo.mjs [apiBaseUrl]     (default http://localhost:5181/api/v1)
// Safe to re-run: a set of reports that exists (found by its name) is left as it is, whatever its state.
const API = (process.argv[2] ?? process.env.EDUSPHERE_API ?? 'http://localhost:5181/api/v1').replace(/\/$/, '');
const PASSWORD = process.env.DEMO_PASSWORD ?? 'EduSphere147';
const ADMIN = 'demo.admin', TEACHER = 'tmsgul.maths', CAMPUS = 'Gulberg';

const day = offset => new Date(Date.now() + offset * 86400000).toISOString().slice(0, 10);
const YEAR = new Date().getFullYear();
const ROUNDS = [{ name: `Mid-year report ${YEAR}`, publish: true }, { name: `End-of-term report ${YEAR}`, publish: false }];
const MESSAGE = 'Interviews with the teachers are next month. Please book a time in the app.';
const PHRASES = ['{name} asks good questions and helps others.', '{name} works carefully and is ready for harder problems.', '{name} should practise for ten minutes every day.'];
// For marks from 80%, from 68%, and below.
const COMMENTS = {
  Mathematics: ['{name} solves problems with confidence and explains each step clearly.', '{name} has made steady progress with fractions and percentages. Regular practice at home will help.', '{name} understands the ideas but loses marks by rushing. Checking each answer would lift the result.'],
  English: ['{name} writes lively stories and reads widely. The next step is longer, well-ordered paragraphs.', '{name} speaks well in discussions. Please read together at home for a few minutes each day.', '{name} works hard on spelling, and it shows in recent work.'],
  Urdu: ['{name} reads aloud beautifully and knows the poems by heart.', '{name} takes part well. Handwriting still needs care.', '{name} has improved a great deal in composition.'],
  Science: ['{name} asks good questions and records experiments carefully.', '{name} enjoys practical work. Learning the new words would help in tests.', '{name} works well in a group and helps others to understand.'],
  Other: ['{name} is curious and prepares well for lessons.', '{name} does good work when fully focused.', '{name} has taken on more responsibility this term.'],
};
const GENERAL = '{name} has had a good half-year, is friendly to everyone and can be relied on. Coming on time every morning would make a good start to each day.';

// ── API helpers (as in 05-School-Life-Demo.mjs) ───────────────────────────────────────
const tokens = new Map();
const sleep = ms => new Promise(r => setTimeout(r, ms));
async function login(user) {
  if (tokens.has(user)) return tokens.get(user);
  for (let i = 0; ; i++) {
    const r = await fetch(`${API}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ username: user, password: PASSWORD }) });
    if (r.status === 429 && i < 10) { await sleep(2000 * (i + 1)); continue; }
    if (!r.ok) throw new Error(`sign-in ${user}: ${r.status}`);
    const token = (await r.json()).accessToken;
    tokens.set(user, token);
    return token;
  }
}
async function call(user, method, url, body) {
  for (let i = 0; ; i++) {
    const headers = { Authorization: `Bearer ${await login(user)}`, 'Content-Type': 'application/json' };
    const r = await fetch(`${API}/${url}`, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
    if (r.status === 429 && i < 10) { await sleep(1000 * Number(r.headers.get('retry-after') ?? 2)); continue; }
    const text = await r.text();
    if (!r.ok) throw new Error(`${user} ${method} ${url} -> ${r.status} ${text.slice(0, 200)}`);
    return text ? JSON.parse(text) : null;
  }
}
const first = name => name.split(' ')[0];
const rating = p => p == null ? 'Good' : p >= 85 ? 'Excellent' : p >= 70 ? 'Good' : p >= 55 ? 'Satisfactory' : 'NeedsImprovement';
const subject = title => /Physics/.test(title) ? 'Science' : Object.keys(COMMENTS).find(k => title.includes(k) && k !== 'Other' && !/Social|Computer/.test(title)) ?? 'Other';

async function write(id, course, rows, handIn) {
  await call(ADMIN, 'PUT', `school-reports/${id}/courses/${course.offeringId}`, { handIn, students: rows.map((s, i) => ({
    studentProfileId: s.studentProfileId, effort: rating(s.percent), behaviour: i % 3 ? 'Good' : 'Excellent',
    comment: COMMENTS[subject(course.course)][s.percent >= 80 ? 0 : s.percent >= 68 ? 1 : 2].replace('{name}', first(s.name)),
  })) });
}

const list = await call(ADMIN, 'GET', 'school-reports');
const campus = list.campuses.find(c => c.name.includes(CAMPUS));
if (!campus) throw new Error(`No campus called ${CAMPUS}: run the Schools-And-Campuses scripts and 01 and 04 of this folder first.`);
const teacherId = JSON.parse(Buffer.from((await login(TEACHER)).split('.')[1], 'base64url').toString()).sub;
let made = 0;
for (const r of ROUNDS) {
  if (list.rounds.some(x => x.name === r.name)) { console.log(`${r.name}: already there`); continue; }
  const board = await call(ADMIN, 'POST', 'school-reports', { campusId: campus.id, institutionType: 1, levelFrom: 7, levelTo: 9, name: r.name, periodFrom: day(-120), periodTo: day(0),
    dueAt: new Date(Date.now() + 10 * 86400000).toISOString(), resultTypes: [], showsAttendance: true, showsOutcomes: true, asksRatings: true, message: MESSAGE });
  const id = board.round.id;
  for (const c of board.classes) await call(ADMIN, 'PUT', `school-reports/${id}/class-teacher`, { departmentId: c.departmentId, level: c.level, teacherUserId: teacherId });
  await call(ADMIN, 'POST', `school-reports/${id}/open`, { tell: false });
  for (const course of board.courses) {
    const rows = (await call(ADMIN, 'GET', `school-reports/${id}/courses/${course.offeringId}`)).students;
    const leave = !r.publish && course.course === 'Mathematics (Class 7)';
    await write(id, course, leave ? rows.slice(0, 2) : rows, !leave);
  }
  for (const c of board.classes) {
    if (!r.publish && c.level === 7) continue;
    const rows = (await call(TEACHER, 'GET', `school-reports/${id}/general?departmentId=${c.departmentId}&level=${c.level}`)).students;
    await call(TEACHER, 'PUT', `school-reports/${id}/general`, { departmentId: c.departmentId, level: c.level, students: rows.map(s => ({ studentProfileId: s.studentProfileId, comment: GENERAL.replace('{name}', first(s.name)) })) });
  }
  if (r.publish) {
    await call(ADMIN, 'POST', `school-reports/${id}/approve-all`);
    await call(ADMIN, 'POST', `school-reports/${id}/publish`, { tell: false, acceptMissing: false });
  }
  made++;
  console.log(`${r.name}: ${board.round.students} students, ${board.courses.length} courses, ${r.publish ? 'published' : 'being written'}`);
}
for (const text of PHRASES) await call(TEACHER, 'POST', 'school-reports/phrases', { text });
console.log(made ? 'Done.' : 'Nothing new: everything was already there.');
