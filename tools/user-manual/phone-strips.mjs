// Puts mobile-app screenshots side by side (two or three phones per figure), so a phone screen fits a manual page.
// usage: node phone-strips.mjs <folder with the phone screenshots> [strip names…]   → flows/school-app/NN-<name>.png
//   With strip names, only those strips are (re)made and the other files in flows/school-app are kept.
import sharp from 'sharp';
import fs from 'fs';
import path from 'path';

const [src, ...only] = process.argv.slice(2);
if (!src) { console.error('usage: node phone-strips.mjs <folder> [strip…]'); process.exit(1); }
const strips = [
  ['school-life', ['s-school2.png', 's-bookings.png', 's-office.png']],
  ['quiz', ['s-quiz2-top.png', 's-quiz2.png', 's-quiz2-done.png']],
  ['teacher-and-news', ['t-course.png', 't-pastoral.png', 'p-news-picture.png']],
  ['homework-and-messages', ['s-submit.png', 's-conversation.png']],
  // Getting Started: signing in, and the home page of a student and of a parent.
  ['sign-in-and-home', ['start.png', 's-home.png', 'p-home.png']],
  // Absence alerts: the parent's list and explaining an absence.
  ['absences', ['p-absences.png', 'p-explain-filled.png']],
  // Medical details: the child's page, what the school knows, and a parent adding an allergy.
  ['medical', ['app-child.png', 'app-medical.png', 'app-add-medical.png']],
  // Excursions: the family's trips, one trip, and consent with the payment in one step.
  ['excursions', ['app-excursions.png', 'app-excursion-answer.png', 'app-excursion-consent.png']],
  // The email summary: Settings, and choosing how often.
  ['email-summary', ['app-settings-summary.png', 'app-email-summary.png', 'app-email-summary-saved.png']],
  // Polls: the School tab's Polls button, the polls, and the results after voting.
  ['polls', ['app-school-polls.png', 'app-polls.png', 'app-poll-results.png']],
  // The teacher's rule on the AI assistant: for one assignment, and for the whole course.
  ['ai-rules', ['app-ai-items.png', 'app-ai-course.png']],
  // Next year's class: a student's friends, a parent's request, and the published class.
  ['next-class', ['app-class-friends.png', 'app-class-parent.png', 'app-class-result.png']],
  // Plan M19.10–M19.14: rooms, a message to a group, sports, the notebook, and signing in with a card.
  ['rooms', ['app-rooms.png', 'app-room-book.png', 'app-room-done.png']],
  ['message-group', ['app-message-groups.png', 'app-message.png']],
  ['sports', ['app-sports.png', 'app-team.png', 'app-team-answer.png']],
  ['notebook', ['app-notebook.png', 'app-note.png']],
  ['card', ['app-signin-card.png', 'app-card-code.png']],
  // A school report: at the top of Results, and the report.
  ['school-report', ['app-results.png', 'app-report.png', 'app-report2.png']],
  // The server's licence: on the sign-in page, for a parent, and for a SuperAdmin.
  ['licence', ['lic-signin.png', 'lic-restored.png', 'lic-missing-sa.png']],
  // Homework: the list, and work that has marks.
  ['homework-marks', ['hw2.png', 'hw1.png']],
];
const out = 'flows/school-app';
if (!only.length) fs.rmSync(out, { recursive: true, force: true });
fs.mkdirSync(out, { recursive: true });
const GAP = 48, PAD = 32, W = 720, H = 1280;
let n = 0;
for (const [name, files] of strips) {
  n++;
  if (only.length && !only.includes(name)) continue;
  const width = PAD * 2 + files.length * W + (files.length - 1) * GAP;
  const phones = await Promise.all(files.map(async (f, i) => ({
    input: await sharp(path.join(src, f)).resize({ width: W, height: H, fit: 'contain', background: '#ffffff' })
      .extend({ top: 2, bottom: 2, left: 2, right: 2, background: '#cbd5e1' }).png().toBuffer(),
    left: PAD + i * (W + GAP) - 2, top: PAD - 2,
  })));
  const file = `${out}/${String(n).padStart(2, '0')}-${name}.png`;
  await sharp({ create: { width, height: H + PAD * 2, channels: 3, background: '#f1f5f9' } }).composite(phones).png().toFile(file);
  console.log(file);
}
