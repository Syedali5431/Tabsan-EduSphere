// Puts mobile-app screenshots side by side (two or three phones per figure), so a phone screen fits a manual page.
// usage: node phone-strips.mjs <folder with the phone screenshots>   → flows/school-app/NN-<name>.png
import sharp from 'sharp';
import fs from 'fs';
import path from 'path';

const src = process.argv[2];
if (!src) { console.error('usage: node phone-strips.mjs <folder>'); process.exit(1); }
const strips = [
  ['school-life', ['s-school2.png', 's-bookings.png', 's-office.png']],
  ['quiz', ['s-quiz2-top.png', 's-quiz2.png', 's-quiz2-done.png']],
  ['teacher-and-news', ['t-course.png', 't-pastoral.png', 'p-news-picture.png']],
  ['homework-and-messages', ['s-submit.png', 's-conversation.png']],
];
const out = 'flows/school-app';
fs.rmSync(out, { recursive: true, force: true });
fs.mkdirSync(out, { recursive: true });
const GAP = 48, PAD = 32, W = 720, H = 1280;
let n = 1;
for (const [name, files] of strips) {
  const width = PAD * 2 + files.length * W + (files.length - 1) * GAP;
  const phones = await Promise.all(files.map(async (f, i) => ({
    input: await sharp(path.join(src, f)).resize({ width: W, height: H, fit: 'contain', background: '#ffffff' })
      .extend({ top: 2, bottom: 2, left: 2, right: 2, background: '#cbd5e1' }).png().toBuffer(),
    left: PAD + i * (W + GAP) - 2, top: PAD - 2,
  })));
  const file = `${out}/${String(n++).padStart(2, '0')}-${name}.png`;
  await sharp({ create: { width, height: H + PAD * 2, channels: 3, background: '#f1f5f9' } }).composite(phones).png().toFile(file);
  console.log(file);
}
