// Records the sidebar each role sees, with the school demo accounts (Scripts/School-Demo-Data), into out/access/<role>.json.
// build.js adds the menus these show that the older captures in out/<role>/meta.json do not have (Appendix A).
// usage: node sidebar-access.mjs
import { chromium } from 'playwright-core';
import fs from 'fs';

const BASE = process.env.EDUSPHERE_WEB ?? 'http://localhost:5063';
const PASSWORD = process.env.DEMO_PASSWORD ?? 'EduSphere147';
const roles = { superadmin: 'superadmin', admin: 'demo.admin', faculty: 'tmsgul.maths', student: 'tmsgul.c9s1', finance: 'finance.tmsgul' };
const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: false, args: ['--headless=new'] });
fs.mkdirSync('out/access', { recursive: true });
for (const [role, user] of Object.entries(roles)) {
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await ctx.newPage();
  await page.goto(`${BASE}/Login`);
  await page.fill('#username', user);
  await page.fill('#password', PASSWORD);
  await Promise.all([page.waitForNavigation().catch(() => {}), page.click('button[type=submit]')]);
  const sidebar = await page.evaluate(() => {
    const nav = document.querySelector('nav, aside, .sidebar, #sidebar') || document.body;
    const items = [];
    let group = '';
    nav.querySelectorAll('*').forEach(el => {
      const cls = (el.className && el.className.toString()) || '';
      if (/(menu-label|sidebar-heading|nav-header|menu-header|group-title|sidebar-section|collapse-toggle|nav-group)/i.test(cls) && el.children.length <= 3) {
        const t = (el.innerText || '').trim().split('\n')[0];
        if (t && t.length < 40) group = t;
      }
      if (el.tagName === 'A') {
        const href = el.getAttribute('href') || '';
        const m = /^\/Portal\/([A-Za-z]+)/.exec(href);
        if (m) items.push({ group, action: m[1], text: (el.innerText || '').replace(/\s+/g, ' ').trim(), href });
      }
    });
    const seen = new Set();
    return items.filter(i => !seen.has(i.action) && seen.add(i.action));
  });
  fs.writeFileSync(`out/access/${role}.json`, JSON.stringify({ user, sidebar }, null, 2));
  console.log(role, user, sidebar.length);
  await ctx.close();
}
await browser.close();
