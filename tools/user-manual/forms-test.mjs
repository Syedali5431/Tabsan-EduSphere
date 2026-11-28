// Submits every kind of portal form, as each role, on a TEST COPY of the database (never the live one): opens every page
// the menus link to (and the pages they link to), collects the forms that save, change or delete something, and sends one of
// each kind with the values the page gives it (empty required fields get a plausible value). Forms that delete or switch
// something off get an id that does not exist, so the "not found" path is tested without removing data other forms need.
// usage: node forms-test.mjs <portal of the test copy> <out.csv> [user ...]
import { chromium } from 'playwright-core';
import fs from 'fs';

const BASE = process.argv[2];
const OUT = process.argv[3];
if (!BASE || !OUT || /:5063\b/.test(BASE)) { console.error('usage: node forms-test.mjs <TEST portal, not :5063> <out.csv> [users]'); process.exit(1); }
const PASSWORD = process.env.DEMO_PASSWORD ?? 'EduSphere147';
const USERS = process.argv.slice(4).length ? process.argv.slice(4) : ['superadmin', 'demo.admin', 'tmsgul.maths', 'tmsgul.c9s1', 'finance.tmsgul', 'demo.parent'];
const MAX_PAGES = Number(process.env.MAX_PAGES ?? 400);

// Never sent: they end the session, change sign-in, the portal's connection, menus/modules for later tests, or server files.
const SKIP = /Logout|SignOut|Language|Password|TwoFactor|Mfa|License|Licence|ApiConnection|SaveConnection|ConfigureApi|ModuleComposition|SidebarSettings|SaveSidebar|MenuAccess|RoleAccess|ToggleModule|Backup|Restore|DatabaseSetup|UserImportSheets|Impersonat|SwitchRole|Theme/i;
// Sent with a made-up id: deleting, removing or switching off.
const DESTRUCTIVE = /Delete|Remove|Retire|Revoke|Cancel|Deactivate|Withdraw|Drop|Archive|End[A-Z]|Lift|Disable|Unpublish|TurnOff|Clear|Lock|Unenrol|Unenroll|Reject|Close|Stop/;
const SKIP_LINKS = /^\/(css|js|lib|img|images|fonts|icons|favicon|manifest|sw\.js|Language|Home\/Logout|Portal\/Logout|Logout|Home\/Login|Login|Account\/Logout|Pwa|Portal\/Export|Portal\/Download|Portal\/EditorImage|Portal\/SubmissionFile|Portal\/ScormPlay|verify|shared-portfolio)/i;
const GUID = /[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/ig;
const fakeGuid = () => '0000dead-' + Math.random().toString(16).slice(2, 6) + '-4000-8000-' + Math.random().toString(16).slice(2, 14).padEnd(12, '0');

const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true });
const rows = [];
const csv = v => `"${String(v ?? '').replace(/"/g, '""').replace(/\s+/g, ' ').slice(0, 300)}"`;

for (const user of USERS) {
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await ctx.newPage();
  page.on('dialog', d => d.accept().catch(() => {}));
  await page.goto(`${BASE}/Login`);
  await page.fill('#username', user);
  await page.fill('#password', PASSWORD);
  await Promise.all([page.waitForNavigation().catch(() => {}), page.click('button[type=submit]')]);
  const landing = new URL(page.url()).pathname;
  if (/Login/i.test(landing)) { rows.push([user, '(sign-in)', '', 'FAIL', '', '']); continue; }

  // Pages: the landing page's links, then the links of those pages (two levels).
  const links = async () => page.evaluate(() => [...document.querySelectorAll('a[href^="/"]')].map(a => a.getAttribute('href').split('#')[0]));
  const seen = new Set([landing]);
  const queue = (await links()).filter(h => !SKIP_LINKS.test(h)).map(h => [h, 1]);
  const pages = [landing];
  while (queue.length && pages.length < MAX_PAGES) {
    const [href, level] = queue.shift();
    if (seen.has(href)) continue;
    seen.add(href);
    pages.push(href);
    if (level < 2) {
      try { await page.goto(BASE + href, { timeout: 60000 }); for (const h of await links()) if (!SKIP_LINKS.test(h) && !seen.has(h)) queue.push([h, level + 1]); } catch { /* reported below */ }
    }
  }

  // Forms on those pages, one of each kind (the action with ids taken out).
  const kinds = new Map();
  for (const href of pages) {
    try { await page.goto(BASE + href, { timeout: 60000 }); } catch { continue; }
    const forms = await page.evaluate(() => [...document.querySelectorAll('form')].map(f => ({
      method: (f.getAttribute('method') || 'get').toLowerCase(),
      action: f.action || location.href,
      multipart: (f.enctype || '').includes('multipart'),
      fields: [...f.elements].filter(e => e.name).map(e => ({
        name: e.name, tag: e.tagName.toLowerCase(), type: (e.type || '').toLowerCase(), value: e.value, checked: !!e.checked,
        required: !!e.required, options: e.tagName === 'SELECT' ? [...e.options].map(o => o.value) : null, selected: e.tagName === 'SELECT' ? e.value : null,
      })),
    })));
    for (const f of forms) {
      if (f.method !== 'post') continue;
      const path = new URL(f.action).pathname;
      if (SKIP.test(path)) continue;
      const kind = path.replace(GUID, '{id}');
      if (!kinds.has(kind)) kinds.set(kind, { page: href, form: f });
    }
  }

  for (const [kind, { page: from, form }] of kinds) {
    const destructive = DESTRUCTIVE.test(kind.split('/').pop());
    const data = {};
    const today = new Date().toISOString().slice(0, 10);
    for (const fl of form.fields) {
      if (fl.type === 'file' || fl.type === 'submit' || fl.type === 'button') continue;
      if ((fl.type === 'checkbox' || fl.type === 'radio') && !fl.checked) continue;
      let v = fl.tag === 'select' ? (fl.selected || fl.options.find(o => o) || '') : fl.value;
      if (!v && fl.name !== '__RequestVerificationToken') {
        v = fl.type === 'number' ? '1' : fl.type === 'date' ? today : fl.type === 'datetime-local' ? `${today}T10:00` : fl.type === 'email' ? 'qa@example.test'
          : fl.type === 'url' ? 'https://example.test/qa' : fl.type === 'time' ? '10:00' : fl.tag === 'select' ? '' : fl.required ? 'QA test' : '';
      }
      if (destructive && GUID.test(v) && fl.name !== '__RequestVerificationToken') v = v.replace(GUID, fakeGuid);
      GUID.lastIndex = 0;
      if (data[fl.name] === undefined) data[fl.name] = v; // the first of same-named fields
    }
    let url = form.action;
    if (destructive) url = url.replace(GUID, fakeGuid);
    let status = '', final = '', message = '';
    try {
      const res = await ctx.request.post(url, form.multipart ? { multipart: data, maxRedirects: 5, timeout: 90000 } : { form: data, maxRedirects: 5, timeout: 90000 });
      status = res.status();
      final = new URL(res.url()).pathname;
      const body = await res.text();
      const alert = body.match(/class="[^"]*alert[^"]*(?:danger|success|warning|info)[^"]*"[^>]*>([\s\S]{0,400}?)<\/div>/i);
      message = alert ? alert[1].replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ').trim() : '';
      if (/An unhandled exception|Exception:|<title>Error/i.test(body)) message = 'ERROR PAGE ' + message;
      if (!message) { const t = body.match(/data-portal-message[^>]*>([^<]{1,200})/); if (t) message = t[1].trim(); }
    } catch (e) { status = 'EXC'; message = String(e).split('\n')[0]; }
    rows.push([user, from, kind, status, final, (destructive ? '[made-up id] ' : '') + message]);
    console.log(user, status, kind, '|', message.slice(0, 110));
  }
  console.log(`${user}: ${pages.length} pages, ${kinds.size} kinds of form`);
  await ctx.close();
}
await browser.close();
fs.writeFileSync(OUT, ['user,page,form,status,final,message', ...rows.map(r => r.map(csv).join(','))].join('\n'));
