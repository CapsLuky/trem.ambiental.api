import lighthouse from 'lighthouse';
import desktop from 'lighthouse/core/config/desktop-config.js';
import { chromium } from 'playwright';
for (const [name, port, path] of [
  ['admin', process.env.OP_PORT || 4200, 'dashboard'],
  ['consumidor', process.env.USER_PORT || 4201, 'home'],
]) {
  const debug = 9618;
  const context = await chromium.launchPersistentContext('', {
    executablePath: chromium.executablePath(),
    args: ['--remote-debugging-port=' + debug],
  });
  try {
    const page = context.pages()[0];
    const base = 'http://localhost:' + port + '/';
    await context.addInitScript(lang => localStorage.setItem('trem.language', lang), process.env.DEMO_LANGUAGE === 'en-US' ? 'en' : 'pt-BR');
    await page.goto(base + 'login');
    await page.fill('[name=email]', name + '@example.test');
    await page.fill('[name=senha]', process.env['DEMO_' + name.toUpperCase()]);
    await page.click('#login-buttonLogar');
    await page.waitForURL(base + path);
    await page.waitForLoadState('networkidle');
    for (const config of [desktop, undefined]) {
      const { lhr } = await lighthouse(
        base + path,
        { port: debug, onlyCategories: ['accessibility', 'performance'], disableStorageReset: true },
        config,
      );
      console.log(
        path,
        config ? 'desktop' : 'mobile',
        lhr.finalDisplayedUrl === base + path,
        lhr.categories.performance.score,
        lhr.categories.accessibility.score,
      );
      console.log(
        lhr.categories.accessibility.auditRefs
          .map((a) => lhr.audits[a.id])
          .filter((a) => a.score === 0)
          .map((a) => a.id),
      );
    }
  } finally {
    await context.close();
  }
}
