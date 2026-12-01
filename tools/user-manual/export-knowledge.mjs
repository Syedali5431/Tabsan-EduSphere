// Writes the user manual's text (content*.js, without the pictures) as Markdown for the AI assistant's knowledge:
// src/Tabsan.EduSphere.API/Knowledge/User-Manual.md. The API searches it with the Markdown guides (HelpKnowledgeBase).
// Run it after changing the manual text: node export-knowledge.mjs
import { createRequire } from 'module';
import fs from 'fs';

const require = createRequire(import.meta.url);
const content = require('./content.js');
const out = new URL('../../src/Tabsan.EduSphere.API/Knowledge/User-Manual.md', import.meta.url);

const lines = ['# Tabsan EduSphere User Manual', ''];
const para = t => { lines.push(t, ''); };
const table = (head, rows) => {
  lines.push('| ' + head.join(' | ') + ' |', '|' + head.map(() => '---').join('|') + '|');
  for (const r of rows) lines.push('| ' + r.map(c => String(c).replace(/\|/g, '/').replace(/\n/g, ' ')).join(' | ') + ' |');
  lines.push('');
};
for (const ch of content) {
  lines.push(`## ${ch.chapter}`, '');
  (ch.intro ?? []).forEach(para);
  for (const s of ch.sections ?? []) {
    lines.push(`### ${s.title}`, '');
    if (s.roles) para(`For: ${s.roles}.`);
    (s.intro ?? []).forEach(para);
    if (s.before?.length) { para('Before you start:'); s.before.forEach(b => lines.push('- ' + b)); lines.push(''); }
    if (s.steps?.length) { s.steps.forEach((st, i) => lines.push(`${i + 1}. ${st}`)); lines.push(''); }
    (s.bullets ?? []).forEach(b => lines.push('- ' + b));
    if (s.bullets?.length) lines.push('');
    if (s.fields?.length) table(['Field', 'Meaning'], s.fields);
    if (s.table) table(s.table.head, s.table.rows);
    for (const t of s.tables ?? []) { if (t.title) para(t.title + ':'); table(t.head, t.rows); }
    (s.outcome ?? []).forEach(o => para('What happens next: ' + o));
    (s.notes ?? []).forEach(([, n]) => para('Note: ' + n));
    (s.tips ?? []).forEach(t => para('Tip: ' + t));
  }
}
fs.mkdirSync(new URL('.', out), { recursive: true });
fs.writeFileSync(out, lines.join('\n'));
console.log(`wrote ${out.pathname} (${Math.round(fs.statSync(out).size / 1024)} KB)`);
