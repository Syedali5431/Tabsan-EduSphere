// 07-More-Demo-Data.mjs — Tabsan EduSphere
// Fills the pages the other scripts leave empty, for every role, in Tabsan Model School, Gulberg, through the portal's API as the
// demo accounts would (run 01, 02, 04 and 05 first; the API must be running).
//
// usage:  node 07-More-Demo-Data.mjs [apiBaseUrl]     (default http://localhost:5181/api/v1)
// Safe to re-run: everything is found by its title or name first. Dates are set from today; nobody is notified by the script itself.
import fs from 'node:fs';

const API = (process.argv[2] ?? process.env.EDUSPHERE_API ?? 'http://localhost:5181/api/v1').replace(/\/$/, '');
const PASSWORD = process.env.DEMO_PASSWORD ?? 'EduSphere147';
const SUPER = 'superadmin', ADMIN = 'demo.admin', FINANCE = 'finance.tmsgul', TEACHER = 'tmsgul.maths', STUDENT = 'tmsgul.c9s1', CLASSMATE = 'tmsgul.c9s2', PARENT = 'demo.parent';
const YEAR = new Date().getFullYear();

// ── API helpers (as in 05-School-Life-Demo.mjs) ───────────────────────────────────────
const tokens = new Map();
const sleep = ms => new Promise(r => setTimeout(r, ms));
function login(user) {
  if (!tokens.has(user)) tokens.set(user, (async () => {
    for (let i = 0; ; i++) {
      const r = await fetch(`${API}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ username: user, password: PASSWORD }) });
      if (r.status === 429 && i < 10) { await sleep(2000 * (i + 1)); continue; }
      if (!r.ok) throw new Error(`sign-in ${user}: ${r.status}`);
      return (await r.json()).accessToken;
    }
  })());
  return tokens.get(user);
}
async function call(user, method, url, body) {
  for (let i = 0; ; i++) {
    const form = body instanceof FormData;
    const headers = { Authorization: `Bearer ${await login(user)}` };
    if (body !== undefined && !form) headers['Content-Type'] = 'application/json';
    const r = await fetch(`${API}/${url}`, { method, headers, body: body === undefined ? undefined : form ? body : JSON.stringify(body) });
    if (r.status === 429 && i < 10) { await sleep(1000 * Number(r.headers.get('retry-after') ?? 2)); continue; }
    const text = await r.text();
    if (!r.ok) throw new Error(`${user} ${method} ${url} -> ${r.status} ${text.slice(0, 200)}`);
    try { return text ? JSON.parse(text) : null; } catch { return text; }
  }
}
const get = (u, url) => call(u, 'GET', url);
const post = (u, url, body) => call(u, 'POST', url, body ?? {});
const put = (u, url, body) => call(u, 'PUT', url, body);
const claims = async user => JSON.parse(Buffer.from((await login(user)).split('.')[1], 'base64url').toString());
const idOf = async user => { const c = await claims(user); return c.sub ?? c['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier']; };
const at = (days, hourUtc = 5, minute = 0) => { const d = new Date(Date.now() + days * 86400000); d.setUTCHours(hourUtc, minute, 0, 0); return d.toISOString(); };
// The next school day (Monday to Friday) at least `days` from now.
const schoolDay = days => { for (let d = days; ; d++) { const x = new Date(Date.now() + d * 86400000); if (x.getUTCDay() >= 1 && x.getUTCDay() <= 5) return x.toISOString().slice(0, 10); } };
const items = x => Array.isArray(x) ? x : x?.items ?? x?.results ?? x?.data ?? [];

const counts = {}, failures = [];
const count = (key, n = 1) => { counts[key] = (counts[key] ?? 0) + n; };
const attempt = async (label, fn) => { try { return await fn(); } catch (e) { failures.push(`${label}: ${e.message}`); return null; } };

// ── The class of the demo student, and the campus ─────────────────────────────────────
const me = (await claims(STUDENT)).studentProfileId;
let course = null, roster = [];
for (const o of [...await get(TEACHER, 'course/offerings/my')].sort((a, b) => Number(/^math/i.test(b.courseTitle)) - Number(/^math/i.test(a.courseTitle)))) {
  const r = await get(TEACHER, `enrollment/roster/${o.id}`).catch(() => []);
  if (r.some(s => s.studentProfileId === me)) { course = o; roster = r; break; }
}
if (!course) { console.error(`No course of ${TEACHER} has ${STUDENT} in it: run 01 and 02 first.`); process.exit(1); }
const others = roster.filter(s => s.studentProfileId !== me);
const classmate = (await claims(CLASSMATE)).studentProfileId;
const teacherId = await idOf(TEACHER), adminId = await idOf(ADMIN);
const facilities = await get(ADMIN, 'facilities/resources');
const campus = facilities.campuses.find(c => /Gulberg/.test(c.name)) ?? facilities.campuses[0];
console.log(`Class: ${course.courseTitle} (${roster.length} students), campus: ${campus.name}`);

// ── Messages: each of the accounts has a conversation; templates and groups ───────────
await attempt('messages', async () => {
  const write = async (from, to, toId, subject, body, reply) => {
    if (items(await get(from, 'messages/conversations')).some(c => c.subject === subject)) return;
    const made = await post(from, 'messages/conversations', { recipientIds: [toId], subject, body, courseOfferingId: null, groupIds: [], email: false, sms: false });
    count('conversations');
    const id = made.conversationIds?.[0] ?? made.id;
    if (reply && id) await post(to, `messages/conversations/${id}/messages`, { body: reply });
  };
  await write(ADMIN, TEACHER, teacherId, 'Timetable for the exam week', 'Please check the room for the Class 9 paper and tell me if it suits you.', 'Room 9-A suits us. Thank you.');
  await write(FINANCE, ADMIN, adminId, 'Fee receipts of this month', 'Four proofs of payment are waiting to be checked. I will finish them today.', 'Thank you. Please send the reminder on Monday.');
  await write(SUPER, ADMIN, adminId, 'New school year', 'Please open the next academic year when the dates are decided.', 'We meet on Thursday and will let you know.');
  await write(PARENT, TEACHER, teacherId, 'Extra practice for the holidays', 'Could you suggest some exercises for the winter holidays?', 'Of course: exercises 4 and 5 of the geometry chapter are a good start.');
});
await attempt('message templates and groups', async () => {
  const add = async (user, name, subject, body, isShared = false) => {
    if ((await get(user, 'messages/tools')).templates.some(t => t.name === name)) return;
    await post(user, 'messages/templates', { name, subject, body, isShared }); count('message templates');
  };
  await add(ADMIN, 'School closed', 'School is closed tomorrow', 'Dear {name},\nthe school is closed tomorrow. {student} does not need to come.', true);
  await add(ADMIN, 'Parents’ evening', 'Parents’ evening', 'Dear {name},\nwe look forward to seeing you at the parents’ evening. Please book a time in the app.', true);
  await add(TEACHER, 'Homework missing', 'Homework of {student}', 'Dear {name},\n{student} has not handed in the maths homework yet. Please help them to finish it by Friday.');
  await add(FINANCE, 'Fee reminder', 'Tuition fee of {student}', 'Dear {name},\nthe tuition fee of {student} is due this week. You can send the proof of payment in the app.');
  const group = async (user, name, pick) => {
    if ((await get(user, 'messages/tools')).groups.some(g => g.name === name)) return;
    const body = pick(await get(user, 'messages/groups/options')); if (!body) return;
    await post(user, 'messages/groups', { name, ...body }); count('message groups');
  };
  await group(TEACHER, 'Parents of Class 9 maths', o => { const c = o.courses.find(c => c.id === course.id) ?? o.courses[0]; return c && { kind: 'Course', who: 'Parents', courseOfferingId: c.id }; });
  for (const user of [ADMIN, FINANCE]) await group(user, 'Parents of Class 9', o => {
    const l = o.levels.find(l => /^Class 9 .*Gulberg/.test(l.name)) ?? o.levels[0];
    return l && { kind: 'Level', who: 'Parents', programId: l.programId, level: l.level };
  });
});

// ── Health: medical record, medicine at school, sick bay ──────────────────────────────
await attempt('medical records', async () => {
  const add = async (id, conditions, medicines, visits, profile, admin = ADMIN) => {
    const known = JSON.stringify(await get(admin, `medical/students/${id}`));
    if (profile && !known.includes(profile.doctorName)) await put(admin, `medical/students/${id}/profile`, profile);
    for (const c of conditions) if (!known.includes(c.name)) { await post(admin, `medical/students/${id}/conditions`, c); count('medical conditions'); }
    for (const c of medicines) if (!known.includes(c.name)) { await post(admin, `medical/students/${id}/medications`, c); count('medicines'); }
    for (const c of visits) if (!known.includes(c.complaint)) { await post(admin, `medical/students/${id}/visits`, c); count('sick bay visits'); }
  };
  await add(me, [{ kind: 'Allergy', name: 'Peanut allergy', severity: 'LifeThreatening', symptoms: 'Swelling of the lips, hives, wheezing', carePlan: 'Give the adrenaline pen in the outer thigh, call 1122, then the parents.' }],
    [{ name: 'Adrenaline pen', dosage: '0.3 mg', instructions: 'In the outer thigh at the first signs', heldAtSchool: true, expiresOn: at(25) }],
    [{ complaint: 'Headache after sports', treatment: 'Water and a rest in the shade', outcome: 'ReturnedToClass' }], { doctorName: 'Dr Saima Qureshi', doctorPhone: '042-3571-2200', notes: null });
  if (others[0]) await add(others[0].studentProfileId, [{ kind: 'Condition', name: 'Asthma', severity: 'Severe', symptoms: 'Short of breath after running', carePlan: 'Two puffs of the blue inhaler, sit upright.' }],
    [{ name: 'Blue inhaler', dosage: '2 puffs', instructions: 'When short of breath', heldAtSchool: true, expiresOn: at(200) }], [{ complaint: 'Grazed knee at break', treatment: 'Cleaned, and a plaster', outcome: 'ReturnedToClass' }]);
  // The demo parent's other child, at the Johar Town campus.
  const other = items(await get(PARENT, 'mobile/children')).find(c => c.studentProfileId !== me);
  if (other) await add(other.studentProfileId, [{ kind: 'Allergy', name: 'Dust allergy', severity: 'Mild', symptoms: 'Sneezing, itchy eyes', carePlan: 'Wash the face; sit away from the open window.' }], [],
    [{ complaint: 'Nosebleed in the break', treatment: 'Ten minutes of pressure, head forward', outcome: 'ReturnedToClass' }], { doctorName: 'Dr Imran Aslam', doctorPhone: '042-3588-1100', notes: null }, 'admin.tmsjt');
});

// ── Excursions: one approved with an answer from the family, one waiting ──────────────
await attempt('excursions', async () => {
  const known = JSON.stringify(await get(TEACHER, 'excursions'));
  const plan = async (title, description, location, days, body) => {
    if (known.includes(title)) return null;
    const ev = await post(TEACHER, 'community/events', { title, description, location, category: 'Excursion', startsAt: at(days, 4), endsAt: at(days, 10), allDay: false,
      audience: { courseOfferingId: course.id, roles: ['Students', 'Parents'] }, repliesOpen: false, maxGuests: 0, publish: true });
    const made = await post(TEACHER, 'excursions', { eventId: ev.id, paymentDueAt: at(days - 3), consentText: null, ...body });
    await post(TEACHER, `excursions/${made.excursion.id}/submit`); count('excursions');
    return made.excursion.id;
  };
  const museum = await plan('Lahore Museum maths trail', 'Measuring and mapping the museum galleries.', 'Lahore Museum, The Mall', 14, {
    purpose: 'Use scale, area and angles to map two galleries, linking to our geometry unit.', cost: 500,
    riskAssessment: 'Road travel: licensed school coach with seat belts. Crowds: groups of 5 with a named adult. Allergies and asthma: medicines carried by the first-aider.',
    transport: 'School coach, leaving 9:00, back 15:00', supervision: '1 adult per 8 students' });
  if (museum) {
    await post(ADMIN, `excursions/${museum}/decide`, { approve: true, note: 'Good plan.' });
    await post(SUPER, `excursions/${museum}/decide`, { approve: true, note: 'Approved.' }).catch(() => null); // only when the school asks for a second approval
    await post(PARENT, `excursions/${museum}/answer`, { studentProfileId: me, consent: true, signedName: 'Ayesha Khan', note: 'The adrenaline pen is in the school bag.', medicalConfirmed: true, payMethod: 'BankTransfer', reference: 'HBL-88213' });
  }
  await plan('Planetarium visit', 'A show about the solar system.', 'PIA Planetarium, Lahore', 24, { purpose: 'Distances and scale in the solar system: standard form in a real setting.', cost: 400,
    riskAssessment: 'Coach travel with seat belts; students stay seated in the dome; 1 adult per 10.', transport: 'School coach', supervision: '1 adult per 10 students' });
});

// ── Polls ─────────────────────────────────────────────────────────────────────────────
await attempt('polls', async () => {
  const add = async (user, question, body, votes) => {
    if (JSON.stringify(await get(user, 'polls')).includes(question)) return;
    const p = await post(user, 'polls', { question, closesAt: at(12), allowMultiple: false, anonymous: false, results: 'AfterVoting', newsPostId: null, open: true, ...body }); count('polls');
    for (const [who, n] of votes) await attempt(`vote of ${who}`, () => post(who, `polls/${p.id}/vote`, { optionIds: [p.options[n].id] }));
  };
  await add(TEACHER, 'Which day suits you for the algebra test?', { description: 'We will hold it in the usual maths period.', options: ['Monday', 'Wednesday', 'Friday'], audience: { courseOfferingId: course.id, roles: ['Students', 'Parents'] } },
    [[STUDENT, 2], [CLASSMATE, 2], ['tmsgul.c9s3', 1], [PARENT, 2]]);
  await add(ADMIN, 'Which club should we start next term?', { description: 'For students, families and staff.', options: ['Chess', 'Coding', 'Drama', 'Gardening'], audience: { roles: ['Students', 'Parents', 'Staff'] } },
    [['tmsgul.c9s3', 1], [CLASSMATE, 0], ['tmsgul.c8s1', 1], ['tmsgul.c10s2', 2], ['tmsgul.english', 2], ['tmsgul.science', 3]]);
  // one for each of the class's other courses, left for the student to answer
  for (const [teacher, subject, question, options] of [
    ['tmsgul.social', /^Computer/, 'What should we build in the last two weeks?', ['A quiz game', 'A calculator', 'A web page about our school']],
    ['tmsgul.english', /^English/, 'Which book do we read next?', ['A detective story', 'A travel diary', 'Short stories']],
    ['tmsgul.urdu', /^Urdu/, 'Which poet do we read at the next poetry hour?', ['Allama Iqbal', 'Faiz Ahmed Faiz', 'Parveen Shakir']],
    ['tmsgul.science', /^Physics/, 'Which experiment do we repeat before the test?', ['Pendulum', 'Friction on a slope', 'Density of liquids']]])
    await attempt(`poll of ${teacher}`, async () => {
      const own = (await get(teacher, 'course/offerings/my')).find(o => subject.test(o.courseTitle) && /Class 9/.test(o.courseTitle));
      if (own) await add(teacher, question, { description: 'Your answer helps me plan.', options, audience: { courseOfferingId: own.id, roles: ['Students', 'Parents'] } }, [[CLASSMATE, 0], ['tmsgul.c9s3', 1]]);
    });
});

// ── Forms students fill in themselves (05 has the ones for families) ──────────────────
await attempt('forms', async () => {
  const title = 'Choose your project for the science fair';
  let form = items(await get(ADMIN, 'community/forms/manage')).find(f => f.title === title);
  if (!form) {
    form = await post(ADMIN, 'community/forms', { title, description: 'Tell us what you would like to show in January.', dueAt: at(20), audience: { roles: ['Students'] }, open: true,
      fields: [{ type: 'SingleChoice', label: 'Subject', help: null, required: true, options: ['Physics', 'Chemistry', 'Biology', 'Computer Science'] },
        { type: 'ShortText', label: 'Your idea in a few words', help: 'For example: a water filter', required: true, options: [] }] });
    count('forms');
    const full = await get(CLASSMATE, `community/forms/${form.id}`);
    await post(CLASSMATE, `community/forms/${form.id}/responses`, { studentProfileId: full.studentProfileId, answers: { [full.fields[0].id]: 'Physics', [full.fields[1].id]: 'A small wind turbine' } });
  }
});

// ── Sports: a team with results and matches, and choosing a sport ─────────────────────
await attempt('sports', async () => {
  if (!(await get(ADMIN, 'sports')).teams.some(t => t.name === 'Under 15 Cricket')) {
    const { team } = await post(ADMIN, 'sports/teams', { campusId: campus.id, name: 'Under 15 Cricket', sport: 'Cricket', season: `${YEAR}`, details: 'Training on Wednesdays.', coachUserId: teacherId, assistantUserId: null, isActive: true });
    const id = team.id; count('sports teams');
    await post(TEACHER, `sports/teams/${id}/members`, { studentProfileIds: roster.map(r => r.studentProfileId) });
    await put(TEACHER, `sports/teams/${id}/members/${me}`, { position: 'Wicket-keeper', isCaptain: true });
    const fixture = (kind, title, day, hours, extra = {}) => post(TEACHER, `sports/teams/${id}/fixtures`, { kind, title, isHome: true, startsAt: at(day, 4), endsAt: at(day, 4 + hours), place: 'Main ground', notes: null, asksWhoIsComing: false, tell: false, ...extra });
    for (const [title, us, them, days] of [['Beaconhouse Gulberg', 184, 171, 9], ['Lahore Model School', 142, 158, 23]]) {
      const x = await fixture('Match', title, -days, 4, { isHome: days === 9 });
      await post(TEACHER, `sports/fixtures/${x.fixtures.find(f => f.title === title).id}/result`, { ourScore: us, theirScore: them, report: days === 9 ? 'A close match, decided in the last over.' : null, tell: false });
    }
    await fixture('Training', null, 5, 2, { place: 'Nets' });
    const next = await fixture('Match', 'City Grammar School', 8, 4, { notes: 'White kit. The bus leaves at 8.', asksWhoIsComing: true });
    const match = next.fixtures.find(f => f.title === 'City Grammar School');
    await post(STUDENT, `sports/fixtures/${match.id}/reply`, { coming: true });
    await post(CLASSMATE, `sports/fixtures/${match.id}/reply`, { coming: false, note: 'At a wedding' });
    count('fixtures', 4);
  }
  const name = `Spring sport ${YEAR + 1}`;
  if (!JSON.stringify(await get(ADMIN, 'sports/choices')).includes(name)) {
    const r = await post(ADMIN, 'sports/choices', { campusId: campus.id, name, details: 'Everybody in Classes 8 to 10 does a sport on Wednesday afternoons.', levelFrom: 8, levelTo: 10, choicesEach: 2, closesAt: at(10),
      options: [['Cricket', 'Main ground', 6], ['Football', 'Lower field', 8], ['Badminton', 'Sports hall', 6], ['Table tennis', 'Sports hall', 4]].map(([n, details, places]) => ({ name: n, details, places })) });
    await post(ADMIN, `sports/choices/${r.round.id}/open`, { tell: false });
    for (const c of [8, 9, 10]) for (let i = 2; i <= 5; i++) await attempt('sport choice', () => post(`tmsgul.c${c}s${i}`, `sports/choices/${r.round.id}/choose`, { optionIds: [r.options[(i + c) % 4].id, r.options[(i + c + 1) % 4].id] }));
    count('sport choice rounds');
  }
});

// ── Rooms and equipment with bookings ─────────────────────────────────────────────────
await attempt('rooms and equipment', async () => {
  if (facilities.otherRooms?.length) await post(ADMIN, 'facilities/resources/timetable-rooms', { campusId: campus.id, needsApproval: false });
  const known = JSON.stringify(facilities.resources);
  const add = async (name, kind, details, quantity, needsApproval) => { if (!known.includes(`"${name}"`)) { await post(ADMIN, 'facilities/resources', { kind, campusId: campus.id, name, details, quantity, needsApproval, isActive: true }); count('rooms and equipment'); } };
  await add('Laptops', 'Equipment', 'In the trolley, Computer Lab', 30, false);
  await add('Sports hall', 'Room', 'Ground floor', 1, true);
  await add('Projector', 'Equipment', 'At the office', 3, false);
  const mine = JSON.stringify(await get(TEACHER, 'facilities/bookings/mine'));
  const book = async (resource, date, start, end, quantity, purpose, more = {}) => {
    if (mine.includes(purpose)) return;
    const r = (await get(TEACHER, `facilities/day?date=${date}`)).resources.find(x => x.resource.name === resource); if (!r) return;
    await post(TEACHER, 'facilities/bookings', { resourceId: r.resource.id, date, start, end, quantity, purpose, skipTaken: true, ...more }); count('room and equipment bookings');
  };
  await book('Laptops', schoolDay(2), '09:00:00', '10:00:00', 20, 'Geometry software');
  await book('Sports hall', schoolDay(6), '14:00:00', '16:00:00', 1, 'Maths quiz evening');
  const maths = schoolDay(3);
  await book('Projector', maths, '15:00:00', '16:00:00', 1, 'Maths club', { repeatUntil: new Date(new Date(maths).getTime() + 21 * 86400000).toISOString().slice(0, 10) });
});

// ── Notebook, portfolios, study plan ──────────────────────────────────────────────────
await attempt('notebook', async () => {
  const add = async (user, title, body, courseOfferingId, isPinned = false) => { if ((await get(user, 'notebook')).notes.some(n => n.title === title)) return; await post(user, 'notebook', { title, body, courseOfferingId, isPinned }); count('notes'); };
  await add(STUDENT, 'Pythagoras', 'a² + b² = c²\nOnly for right-angled triangles. Draw it first!', course.id, true);
  await add(STUDENT, 'Questions for the next lesson', 'How do I know which side is the longest?', course.id);
  await add(STUDENT, 'Packing list for the museum', 'Pencil, ruler, water, sandwiches', null);
});
await attempt('portfolios', async () => {
  const make = async (user, title, summary, entries) => {
    if (JSON.stringify(await get(user, 'achievements/my/portfolios')).includes(title)) return;
    const p = await post(user, 'achievements/portfolios', { title, summary, visibility: 'School' });
    const id = p.id ?? p.portfolio?.id; count('portfolios');
    for (const e of entries) await post(user, `achievements/portfolios/${id}/entries`, e);
    const add = await get(user, 'achievements/my/addable');
    if (add.work?.[0]) await post(user, `achievements/portfolios/${id}/entries`, { kind: 'Work', title: add.work[0].assignmentTitle, body: 'I am proud of how clearly I explained each step.', submissionId: add.work[0].submissionId });
    const badge = add.badges?.[0];
    if (badge) await post(user, `achievements/portfolios/${id}/entries`, { kind: 'Badge', title: badge.name ?? badge.badge?.name, body: null, badgeAwardId: badge.awardId ?? badge.id });
  };
  await make(STUDENT, 'My year in mathematics', 'The work I learned most from this year.', [
    { kind: 'Reflection', title: 'About me', body: '<p>I am in Class 9 and I like problems that can be solved in more than one way.</p>' },
    { kind: 'Link', title: 'A website I use to practise', body: 'Short videos and exercises.', url: 'https://www.khanacademy.org/math' }]);
  await make(CLASSMATE, 'Science projects', 'Models and experiments from Class 9.', [{ kind: 'Reflection', title: 'Solar oven', body: '<p>We baked biscuits with the sun in four hours.</p>' }]);
});
await attempt('study plan', async () => {
  const had = items(await get(STUDENT, `study-plan/plans/${me}`))[0];
  if (had?.courses?.length) return;
  const plan = had ?? await post(STUDENT, 'study-plan/plan', { studentProfileId: me, plannedSemesterName: `Class 10, ${YEAR + 1}`, notes: 'I would like to keep the science subjects.' }); if (!had) count('study plans');
  // Class 10 subjects that do not need Class 9 to be finished first.
  const next = items(await get(ADMIN, 'course')).filter(c => /^TMS-GUL-(PHY|CSC|URD)10$/.test(c.code));
  for (const c of next) await call(STUDENT, 'POST', `study-plan/plan/${plan.id}/course`, c.id).then(() => count('courses in the study plan')).catch(() => null);
  await post(TEACHER, `study-plan/plan/${plan.id}/advise`, { planId: plan.id, isEndorsed: true, advisorNotes: 'A good choice.' });
});

// ── The course: late policy, groups, question bank, survey, video, comments on homework, template ──
await attempt('late policy and groups', async () => {
  await put(TEACHER, `assignment/offerings/${course.id}/late-policy`, { lateDeductionEnabled: true, deductionPercent: 10, interval: 'Day', lowestGradePercent: 40, missingEnabled: false, missingGradePercent: 0 });
  if (items(await get(TEACHER, `assignment/offerings/${course.id}/group-sets`)).some(s => s.name === 'Project groups')) return;
  const set = await post(TEACHER, `assignment/offerings/${course.id}/group-sets`, { name: 'Project groups', selfSignup: false, maxSize: 3 });
  await post(TEACHER, `assignment/group-sets/${set.id ?? set.setId}/random-split`, { groupCount: 2, groupSize: null }); count('group sets');
});
await attempt('question bank', async () => {
  if (items(await get(TEACHER, 'quiz/banks')).some(b => b.title === 'Algebra questions')) return;
  const bank = await post(TEACHER, 'quiz/banks', { title: 'Algebra questions', description: 'For class tests and practice quizzes.', courseOfferingId: course.id, departmentId: null, isShared: true });
  const id = bank.id ?? bank.bankId; count('question banks');
  const questions = [['Solve x + 5 = 12.', 'MultipleChoice', [['7', true], ['17', false], ['5', false], ['12', false]], 1], ['3(x + 2) is the same as 3x + 6.', 'TrueFalse', [['True', true], ['False', false]], 1],
    ['Which expressions equal 2x + 2x?', 'MultipleAnswers', [['4x', true], ['2 × 2x', true], ['4x²', false], ['x⁴', false]], 2], ['Solve 2x − 3 = 9.', 'MultipleChoice', [['6', true], ['3', false], ['12', false], ['4', false]], 2]];
  for (const [text, type, options, difficulty] of questions) await post(TEACHER, `quiz/banks/${id}/questions`, { text, type, marks: 2, options: options.map(([t, c], i) => ({ text: t, isCorrect: c, orderIndex: i + 1 })), configJson: null, tags: 'algebra', difficulty });
  count('bank questions', questions.length);
});
await attempt('activities', async () => {
  const list = await get(TEACHER, `activities/offerings/${course.id}`);
  let data = list.find(a => a.title === 'Survey: how we travel to school');
  if (!data) {
    data = await post(TEACHER, `activities/offerings/${course.id}`, { kind: 'Database', title: 'Survey: how we travel to school', description: 'Everybody adds one row; we draw the graph in class.', studentsContribute: true, needsApproval: false, isPublished: true });
    count('activities');
  }
  if (!((await get(TEACHER, `activities/${data.id}`)).fields ?? []).length) {
    await post(TEACHER, `activities/${data.id}/fields`, { name: 'How', type: 'Choice', options: 'Walking\nBicycle\nBus\nCar', required: true });
    await post(TEACHER, `activities/${data.id}/fields`, { name: 'Minutes', type: 'Number', options: null, required: true });
  }
  const full = await get(TEACHER, `activities/${data.id}`);
  if (!(full.records ?? []).length) {
    const [how, minutes] = full.fields;
    for (const [u, a, b] of [[STUDENT, 'Walking', '12'], [CLASSMATE, 'Bus', '25'], ['tmsgul.c9s3', 'Car', '15'], ['tmsgul.c9s4', 'Bicycle', '10']]) { await post(u, `activities/${data.id}/records`, { values: { [how.id]: a, [minutes.id]: b } }); count('survey rows'); }
  }
  const glossary = list.find(a => a.kind === 'Glossary');
  if (glossary && !JSON.stringify(await get(TEACHER, `activities/${glossary.id}`)).includes('Constant')) { await post(STUDENT, `activities/${glossary.id}/glossary`, { term: 'Constant', definition: 'A number that does not change, such as the 3 in 2x + 3.', aliases: null }); count('glossary entries to approve'); }
});
await attempt('video with questions', async () => {
  const modules = await get(TEACHER, `lms/modules/${course.id}`);
  if (!modules.length || modules.some(m => (m.videos ?? []).length)) return;
  const video = await post(TEACHER, 'lms/video', { moduleId: modules[0].id, title: 'What is algebra?', storageUrl: null, embedUrl: 'https://www.youtube.com/watch?v=NybHckSEQBI', durationSeconds: 720 });
  await post(TEACHER, `videos/${video.id}/questions`, { atSeconds: 60, question: 'What does a letter stand for in algebra?', choices: [{ text: 'A number we do not know yet', correct: true }, { text: 'Always 10', correct: false }], explanation: 'The letter is a place for a number.' });
  count('videos');
});
await attempt('comments on homework', async () => {
  for (const a of items(await get(TEACHER, `assignment/by-offering/${course.id}`))) {
    const view = await get(STUDENT, `assignment/${a.id}/student-view`).catch(() => null);
    const id = view?.submission?.submissionId; if (!id) continue;
    if (((await get(TEACHER, `assignment/submissions/${id}`)).comments ?? []).length) return;
    for (const [u, t] of [[TEACHER, 'Very clear. Look at question 3 again: what happens when you multiply both sides?'], [STUDENT, 'Thank you, I see it now.']]) { const f = new FormData(); f.append('body', t); await call(u, 'POST', `assignment/submissions/${id}/comments`, f); count('homework comments'); }
    return;
  }
});
await attempt('announcements', async () => {
  if (items(await get(TEACHER, `announcement/${course.id}`)).some(a => a.title === 'Algebra test next week')) return;
  await post(TEACHER, 'announcement', { offeringId: course.id, authorId: teacherId, title: 'Algebra test next week', body: 'The test covers linear equations. Practise with the quiz and the lesson in the course.' }); count('announcements');
});
await attempt('course template', async () => {
  const name = 'Maths course, Class 9';
  if (JSON.stringify(await get(ADMIN, `course-copy/offerings/${course.id}/template`)).includes(name)) return;
  await put(ADMIN, `course-copy/offerings/${course.id}/template`, { name, description: 'Modules, homework and class tests for a whole term.', scope: 'Institution' });
  count('course templates');
});
await attempt('copied study link', async () => {
  const target = (await get(TEACHER, 'course/offerings/my')).find(o => /^Math.*Class 10/.test(o.courseTitle));
  if (!target || items(await get(TEACHER, `course-copy/offerings/${target.id}/history`)).length) return;
  const files = (await get(TEACHER, `course-copy/offerings/${target.id}/preview?sourceId=${course.id}`)).parts.find(p => p.part === 'files');
  if (files?.items.length) { await post(TEACHER, `course-copy/offerings/${target.id}/copy`, { sourceOfferingId: course.id, parts: ['files'], itemIds: files.items.map(i => i.id), shiftDays: 0, keepPublished: true, followTemplate: false }); count('course copies'); }
});
await attempt('sign-in cards', async () => {
  const c = (await get(TEACHER, 'sign-in-cards')).find(x => x.id === course.id);
  if (c && !c.withCard) { await post(TEACHER, `sign-in-cards/${course.id}`, { studentProfileIds: [], days: 120, anyTime: false }); count('sign-in cards'); }
});

// ── Next year's classes with wishes ───────────────────────────────────────────────────
await attempt('class builder', async () => {
  const name = `Class 10 for ${YEAR + 1}`;
  if (JSON.stringify(await get(ADMIN, 'class-plans')).includes(name)) return;
  const level = (await get(ADMIN, 'class-plans/levels')).find(l => l.department.startsWith('Gulberg') && l.level === 9); if (!level) return;
  const made = await post(ADMIN, 'class-plans', { programId: level.programId, level: 9, moveUp: true, name, classes: ['10A', '10B'], maxSize: 8, friendsEach: 3 });
  const id = made.plan.id; count('class plans');
  await post(ADMIN, `class-plans/${id}/requests/open`, { until: at(14, 18), tell: false });
  const [friend, other] = made.withoutClass.filter(n => n.studentProfileId !== me);
  if (friend) await post(STUDENT, `class-plans/${id}/requests`, { studentProfileId: me, otherName: friend.name, kind: 'Together' });
  if (other) await post(PARENT, `class-plans/${id}/requests`, { studentProfileId: me, otherName: other.name, kind: 'Apart', note: 'They have had arguments this year.' });
  const taught = (await get(TEACHER, 'class-plans/teaching'))[0]?.students ?? [];
  if (taught.length > 4) await post(TEACHER, `class-plans/${id}/requests`, { studentProfileId: taught[3].studentProfileId, otherStudentProfileId: taught[4].studentProfileId, kind: 'Apart', note: 'They distract each other.', must: true });
  await post(ADMIN, `class-plans/${id}/balance`, { keepPlaced: false });
});

// ── Dates, a badge of the school, helpdesk ────────────────────────────────────────────
await attempt('deadlines', async () => {
  const known = JSON.stringify(await get(ADMIN, 'calendar/deadlines'));
  const terms = items(await get(ADMIN, 'semester')), term = terms.find(t => t.name === course.semesterName) ?? terms[0];
  for (const [title, days, description] of [['Admissions close', 30, 'Last day for new admissions.'], ['Examination fee due', 18, 'Pay at the office or send the proof in the app.'], ['Project week', 40, 'No homework in this week.']])
    if (!known.includes(title)) { await post(ADMIN, 'calendar/deadlines', { semesterId: term.id, title, deadlineDate: at(days, 12), reminderDaysBefore: 5, description }); count('academic deadlines'); }
});
await attempt('school badges', async () => {
  if (((await get(ADMIN, 'achievements/badges')).badges ?? []).some(b => b.name === 'Helping hand')) return;
  const b = await post(ADMIN, 'achievements/badges', { offeringId: null, name: 'Helping hand', description: 'For students who help others.', criteria: 'Named by a teacher.', emblem: 'heart', color: '#DC2626', rule: 'Manual', moduleId: null, issuesCertificate: false }); count('badges');
  const awards = await get(ADMIN, `achievements/badges/${b.id}/awards`);
  const userIds = awards.candidates.filter(c => [me, classmate].includes(c.studentProfileId)).map(c => c.userId);
  if (userIds.length) { await post(ADMIN, `achievements/badges/${b.id}/awards`, { userIds, note: 'Thank you for helping at the science fair.' }); count('badge awards', userIds.length); }
});
await attempt('helpdesk', async () => {
  for (const [u, category, subject, body] of [[FINANCE, 2, 'Receipt printer', 'The printer at the fee counter prints very faintly.'], [TEACHER, 2, 'Projector in Room 9-A', 'The picture is green on one side.'], [PARENT, 1, 'New phone number', 'Please use my new number for absence messages.']]) {
    if (JSON.stringify(await get(u, 'helpdesk/tickets')).includes(subject)) continue;
    const made = await post(u, 'helpdesk/tickets', { departmentId: null, category, subject, body }); count('helpdesk tickets');
    if (u !== PARENT) await post(ADMIN, `helpdesk/tickets/${made.id}/messages`, { body: 'Thank you. We are looking at it today.', isInternalNote: false });
  }
});

// ── Administration: policies, incidents, data classification, requests, grading bands, accreditation ──
await attempt('policies', async () => {
  const known = JSON.stringify(await get(ADMIN, 'policy-documents'));
  for (const [title, category, content] of [['Homework policy', 'Academic', 'Homework is set at most three times a week in each subject and returned within a week.'], ['Use of phones', 'Conduct', 'Phones stay in bags during lessons. Teachers may allow them for an exercise.'], ['Data protection', 'Security', 'Records of students are seen only by the people who need them for their work.']]) {
    if (known.includes(title)) continue;
    const d = await post(ADMIN, 'policy-documents', { title, content, category, accessLevel: 'Internal', description: content.split('.')[0] }); count('policy documents');
    if (title !== 'Use of phones') await post(ADMIN, `policy-documents/${d.id}/publish`);
  }
});
await attempt('incidents', async () => {
  const known = JSON.stringify(await get(ADMIN, 'incidents'));
  for (const [title, severity, category, description] of [['Unknown device on the office network', 'Medium', 'Security', 'A laptop that is not ours was connected for ten minutes.'], ['Internet down in the computer lab', 'Low', 'Availability', 'The switch was restarted.']])
    if (!known.includes(title)) { await post(ADMIN, 'incidents', { title, severity, category, description }); count('incidents'); }
});
await attempt('data classification', async () => {
  const known = JSON.stringify(await get(SUPER, 'data-protection/classifications'));
  for (const [entityName, classificationLevel, justification] of [['MedicalCondition', 'Restricted', 'Health information of children.'], ['PaymentReceipt', 'Confidential', 'Payments of families.'], ['NewsPost', 'Public', 'Written to be read by everybody.']])
    if (!known.includes(entityName)) { await post(SUPER, 'data-protection/classifications', { entityName, entityId: null, classificationLevel, justification }); count('data classifications'); }
});
await attempt('change requests', async () => {
  if (items(await get(STUDENT, 'change-requests/my')).length) return;
  await post(STUDENT, 'change-requests', { changeDescription: 'Address', newData: 'House 14, Street 7, Gulberg III, Lahore', reason: 'We have moved.' }); count('change requests');
});
await attempt('grading bands', async () => {
  if (items(await get(SUPER, 'institution-grading-profiles')).length) return;
  const bands = [['A+', 90, 100], ['A', 80, 89], ['B', 70, 79], ['C', 60, 69], ['D', 50, 59], ['E', 33, 49], ['F', 0, 32]].map(([grade, from, to]) => ({ grade, from, to }));
  for (const [type, pass] of [['School', 33], ['College', 33]]) { await put(SUPER, `institution-grading-profiles/${type}`, { passThreshold: pass, gradeRangesJson: JSON.stringify(bands), isActive: true }); count('grading profiles'); }
});
await attempt('accreditation', async () => {
  if (JSON.stringify(await get(SUPER, 'accreditation')).includes('Board registration')) return;
  await post(SUPER, 'accreditation', { name: 'Board registration', description: 'Students and results for the examination board.', format: 'CSV', fieldMappingsJson: JSON.stringify({ RegistrationNumber: 'Reg No', StudentName: 'Name', ProgramName: 'Class' }) }); count('accreditation templates');
});

// ── Times to book that are still ahead, work marked missing, an external tool, a report of the head office, AI use ──
await attempt('times to book', async () => {
  for (const s of await get(TEACHER, `bookings/courses/${course.id}`)) {
    if (!/interviews|office hours/i.test(s.title) || new Date(s.lastEnd + 'Z') > new Date(Date.now() + 2 * 86400000)) continue;
    const families = s.audience === 'Families';
    let day = 2;
    for (let i = 0; i < 4; i++, day++) { // four school days ahead
      const date = schoolDay(day); day = Math.round((new Date(date) - new Date(new Date().toISOString().slice(0, 10))) / 86400000);
      await post(TEACHER, `bookings/schedules/${s.id}/slots`, { from: `${date}T${families ? '10' : '09'}:00:00Z`, until: `${date}T${families ? '11' : '10'}:00:00Z`, minutes: families ? 10 : 15, gapMinutes: families ? 5 : 0 });
    }
    count('booking days', 4);
  }
  // The student and the parent each have a time ahead: the bookings of script 05 are over after two weeks.
  for (const [who, note] of [[PARENT, 'We would like to talk about algebra.'], [STUDENT, 'Question 4 of the homework'], [CLASSMATE, 'Help with fractions']]) {
    const open = await get(who, 'bookings/open');
    if (open.myBookings.some(b => new Date(/Z$/.test(b.startsAt) ? b.startsAt : b.startsAt + 'Z') > new Date())) continue;
    for (const s of open.schedules) {
      const slot = (await get(who, `bookings/schedules/${s.id}`)).slots.find(x => x.bookable);
      if (!slot) continue;
      await post(who, `bookings/slots/${slot.id}/book`, { studentProfileId: s.for?.find(f => !f.booking)?.studentProfileId ?? null, note }); count('bookings');
      break;
    }
  }
});
await attempt('work marked missing', async () => {
  const policy = await get(TEACHER, `assignment/offerings/${course.id}/late-policy`);
  if (policy.missingEnabled) return;
  const overdue = items(await get(TEACHER, `assignment/by-offering/${course.id}`)).find(a => a.isPublished && new Date(a.dueDate + 'Z') < new Date() && a.submissionCount >= roster.length - 2 && a.submissionCount < roster.length);
  if (!overdue) return;
  await put(TEACHER, `assignment/offerings/${course.id}/late-policy`, { ...policy, missingEnabled: true, missingGradePercent: 0 });
  count('work marked missing', (await post(TEACHER, `assignment/offerings/${course.id}/apply-missing?assignmentId=${overdue.id}`))?.graded ?? 0);
});
await attempt('external tool', async () => {
  if (items(await get(SUPER, 'lti/tools')).some(t => /Virtual laboratory/.test(t.name))) return;
  const base = 'https://virtual-lab.example.org'; // an address that belongs to nobody: the tool shows how a registration looks
  const made = await post(SUPER, 'lti/tools', { name: 'Virtual laboratory (sample)', description: 'Shows how a tool of another company is registered. It opens nothing.', oidcInitiationUrl: `${base}/lti/login`, targetLinkUri: `${base}/lti/launch`,
    redirectUris: [`${base}/lti/launch`], jwksUrl: `${base}/lti/keys`, privacyLevel: 'Anonymous', allowGradeService: true, allowRosterService: false });
  await post(SUPER, `lti/tools/${made.id}/deployments`, { scope: 'CourseOffering', scopeId: course.id });
  count('external tools');
});
await attempt('report of the head office', async () => {
  if (items(await get(SUPER, 'report-builder/reports')).some(r => r.isOwner)) return;
  await post(SUPER, 'report-builder/reports', { name: 'Students by class', description: 'How many students each class has.', source: 'students', columns: ['Name', 'RegistrationNumber', 'Program', 'Status'], filters: [], sortColumn: 'Name', sortDescending: false, groupBy: 'Program', aggregate: 'avg', sharedWithRoles: ['Admin'], schedule: 'None' });
  count('saved reports');
});
await attempt('AI use', async () => {
  if (!(await get(TEACHER, 'ai/teacher/status')).available || (await get(SUPER, 'ai/log')).total) return; // only where the AI assistant is set up
  for (const [u, url, body] of [[TEACHER, 'ai/teacher/rewrite', { html: '<p>Do exercise 4 until Friday and bring your compass.</p>', action: 'simplify' }], [STUDENT, 'ai/message', { message: 'Where do I see my homework?' }]])
    try { await post(u, url, body); count('questions to the AI'); } catch (e) { console.log(`  (the AI did not answer: ${e.message.slice(0, 90)})`); }
});

// ── News with pictures, live classes that are still ahead, forms for the staff ─────────
await attempt('news with pictures', async () => {
  const managed = items(await get(ADMIN, 'community/news/manage'));
  const picture = async name => {
    const form = new FormData();
    form.append('file', new Blob([fs.readFileSync(new URL(`./pictures/${name}.png`, import.meta.url))], { type: 'image/png' }), `${name}.png`);
    return (await post(ADMIN, 'editor/images', form)).url;
  };
  const audience = { roles: ['Students', 'Parents', 'Staff'] };
  const news = [
    ['Sports day is next week', 'Races, relays and the inter-house tug of war. Families are welcome.', 'Please come in your house colours and bring water and a cap.\n\nThe gates open at 2:30 pm. Tell us in Events how many of you are coming.', 'sports-day', true],
    ['Library week: read ten pages a day', 'Every class has its own shelf, and every book you finish earns house points.', 'Choose a book from your class shelf, read ten pages a day and tell your teacher about it on Friday.\n\nThe class that reads the most chooses the new books for the library.', 'library-week', false],
    ['Our new computer lab is open', 'Thirty new computers for Classes 6 to 10.', 'Computer Science lessons take place in the new lab from this week.\n\nTeachers can book it for their own lessons under Rooms & Equipment.', 'computer-lab', false]
  ];
  for (const [title, summary, body, file, pinned] of news) {
    if (managed.some(n => n.title === title)) continue;
    await post(ADMIN, 'community/news', { title, summary, body, imageUrl: await picture(file), audience, pinned, publish: true, allowComments: true });
    count('news with pictures');
  }
  // Databases filled before December 2026 have three coloured stripes (800 bytes) as the picture of the science fair.
  const fair = managed.find(n => n.title === 'Science fair winners');
  const full = fair && await get(ADMIN, `community/news/${fair.id}`);
  const old = full?.imageUrl && await fetch(`${API}/editor/images/${full.imageUrl.split('/').pop()}`, { headers: { Authorization: `Bearer ${await login(ADMIN)}` } });
  if (old?.ok && (await old.arrayBuffer()).byteLength < 2000 || old?.status === 404) {
    await put(ADMIN, `community/news/${fair.id}`, { title: full.title, summary: full.summary, body: full.body, imageUrl: await picture('science-fair'), audience, pinned: full.isPinned ?? false, publish: true, allowComments: true });
    count('picture of the science fair');
  }
});
await attempt('live classes ahead', async () => {
  for (const [title, description, day, hour] of [['Online help: word problems', 'Bring the questions of Homework 2 you are stuck on.', 2, 11], ['Revision before the algebra test', 'We solve last year\'s test together.', 5, 11]]) {
    const all = items(await get(TEACHER, `live/offerings/${course.id}/sessions`));
    if (all.some(x => x.title === title && new Date(/Z$/.test(x.startsAt) ? x.startsAt : x.startsAt + 'Z') > new Date())) continue;
    await post(TEACHER, `live/offerings/${course.id}/sessions`, { title, description, startsAt: `${schoolDay(day)}T${hour}:00:00Z`, durationMinutes: 40, autoAttendance: true, minimumMinutes: 20, meetingUrl: 'https://meet.example.org/tabsan-maths-9' });
    count('live classes ahead');
  }
});
await attempt('form for the staff', async () => {
  const title = 'Which training would help you most?';
  if (items(await get(ADMIN, 'community/forms/manage')).some(f => f.title === title)) return;
  await post(ADMIN, 'community/forms', { title, description: 'For the staff training day in January.', dueAt: at(25), audience: { roles: ['Staff'] }, open: true,
    fields: [{ type: 'SingleChoice', label: 'Topic', help: null, required: true, options: ['First aid', 'Using AI in lessons', 'Working with parents', 'Excel for teachers'] },
      { type: 'ShortText', label: 'Anything else?', help: null, required: false, options: [] }] });
  count('forms for the staff');
});

console.log(Object.keys(counts).length ? '\nCreated:' : '\nNothing new: everything was already there.');
for (const [k, v] of Object.entries(counts)) console.log(`  ${k}: ${v}`);
if (failures.length) { console.log(`\n${failures.length} problem(s):`); for (const f of failures) console.log('  ' + f); process.exitCode = 1; }
