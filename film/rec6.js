const { chromium } = require('playwright');
(async () => {
  const dir = process.argv[2];
  const b = await chromium.launch();
  const tc = Date.now();
  const ctx = await b.newContext({ viewport: { width: 1920, height: 1080 }, recordVideo: { dir, size: { width: 1920, height: 1080 } } });
  const p = await ctx.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.goto('file:///mnt/project-files/designs/nagwag/nagwag-film-6-af.html');
  await p.waitForTimeout(1500);
  const t0 = Date.now();
  await p.evaluate(() => window.start());
  console.log('lead', (t0 - tc) / 1000);
  for (const t of [66,70,74,79,84,87]) {
    await p.waitForTimeout(Math.max(0, t*1000 - (Date.now() - t0)));
    await p.screenshot({ path: `${dir}/s${String(t).replace('.','_')}.png` });
  }
  await p.waitForFunction(() => document.title === 'done', null, { timeout: 120000 });
  const v = p.video();
  await ctx.close();
  console.log(await v.path());
  await b.close();
})();
