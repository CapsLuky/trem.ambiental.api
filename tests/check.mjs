import { chromium } from 'playwright';
import AxeBuilder from '@axe-core/playwright';
let failures = 0;
const browser = await chromium.launch();
for (const [name, port, routes] of [
  ["parceiro", process.env.USER_PORT || 4201, ["home","reciclado"]],
  [
    'admin',
    process.env.OP_PORT || 4200,
    [
      'dashboard',
      'relatorios',
      'pesagem/coleta',
      'cadastro/produto',
      'cadastro/consumidor',
      'pedido/lista',
      'pedido/status/2',
      'pesagem/historicopesagem',
      'pesagem/ranking',
      'cadastro/reciclavel',
    ],
  ],
  [
    'consumidor',
    process.env.USER_PORT || 4201,
    ['home', 'loja/carrinho', 'impacto', 'loja/prateleira', 'loja/pedido', 'cadastro/dados-pessoais'],
  ],
]) {
  const context = await browser.newContext({ locale: process.env.DEMO_LANGUAGE || 'pt-BR', viewport: { width: 1440, height: 900 } });
  const page = await context.newPage();
  page.on('pageerror', () => {
    failures++;
    console.log('Browser error');
  });
  page.on('response', (r) => {
    if (r.status() >= 400) {
      failures++;
      console.log('http', r.status());
    }
  });
  const base = 'http://localhost:' + port + '/';
  async function check(route) {
    await page.waitForLoadState('networkidle');
    console.log(name, route);
    if (new URL(page.url()).pathname !== '/' + route) failures++;
    const issues = (await new AxeBuilder({ page }).analyze()).violations.filter((i) =>
      ['critical', 'serious'].includes(i.impact),
    );
    failures += issues.length;
    for (const issue of issues) console.log(issue.id, issue.nodes.length, issue.nodes[0].html.slice(0, 130));
    for (const [width, height] of [
      [1920, 1080],
      [1366, 768],
      [768, 1024],
      [390, 844],
      [360, 800],
      [1440, 900],
    ]) {
      await page.setViewportSize({ width, height });
      await page.waitForTimeout(100);
      if (await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)) {
        failures++;
        console.log('overflow', route, width);
      }
    }
  }
  await page.goto(base + 'login');
  await check('login');
  await page.fill('[name=email]', name + '@example.test');
  await page.fill('[name=senha]', process.env['DEMO_' + name.toUpperCase()]);
  await page.click('#login-buttonLogar');
  await page.waitForURL('**/' + routes[0], { timeout: 6000 });
  for (const route of routes) {
    await page.goto(base + route);
    await check(route);
  }
  await context.close();
}
await browser.close();
if (failures) throw Error(failures + ' audit failures');
