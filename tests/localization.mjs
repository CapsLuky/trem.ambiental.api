import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { chromium } from 'playwright';
import { client, sql } from './demo.mjs';

for (const portal of ['operador', 'consumidor']) {
  const dir = '../trem.ambiental.' + portal + '.web/src/assets/i18n/';
  const files = readdirSync(dir + 'en').sort();
  assert.deepEqual(files, readdirSync(dir + 'pt-BR').sort());
  assert.equal(files.length, 9);
  const keys = new Set();
  for (const file of files) {
    const admin = await client('admin', 'en-US');
    const [en, pt] = ['en', 'pt-BR'].map((lang) => JSON.parse(readFileSync(dir + lang + '/' + file)));
    assert.deepEqual(Object.keys(en).sort(), Object.keys(pt).sort());
    for (const key of Object.keys(en)) {
      assert.ok(!keys.has(key) && en[key].trim() && pt[key].trim(), key);
      keys.add(key);
      assert.deepEqual(en[key].match(/{{\w+}}/g), pt[key].match(/{{\w+}}/g));
    }
  }
  console.log(portal, keys.size, 'paired messages');
}

const base = 'http://127.0.0.1:' + (process.env.API_PORT || 8080) + '/api/v1/';
const browser = await chromium.launch();
try {
  const api = await browser.newContext();
  const codes = new Set();
  for (const lang of ['en-US', 'pt-BR', null]) {
    const response = await api.request.post(base + 'Autenticacao/login', {
      headers: lang ? { 'Accept-Language': lang } : {},
      data: { email: 'invalid@example.test', senha: 'invalid' },
    });
    const missing = await api.request.post(base + 'Autenticacao/login', {
      headers: lang ? { 'Accept-Language': lang } : {},
      data: {},
    });
    const invalid = await missing.json();
    assert.ok(
      invalid.errors.some(
        (m) => m.mensagem === (lang === 'en-US' ? 'Password is required.' : 'O campo Senha é obrigatório'),
      ),
    );
    const result = await response.json();
    assert.deepEqual(result.errors, result.erro);
    const message = result.errors[0];
    assert.equal(
      message.mensagem,
      lang === 'en-US' ? 'Incorrect email or password' : 'Email ou senha incorretos',
    );
    assert.match(message.code, /^TA\d+$/);
    codes.add(message.code);
  }
  assert.equal(codes.size, 1);

  const admin = await client('admin', 'en-US');
  const [en, pt] = await Promise.all(['en-US', 'pt-BR'].map((lang) => client('consumidor', lang)));
  const product = async (request) => (await request('Catalogo/produto/app')).find((p) => p.id === 1);
  assert.equal((await product(pt)).nome, 'Garrafa térmica');
  assert.equal((await product(en)).nome, 'Insulated bottle');
  assert.equal(sql('SELECT COUNT(*) FROM Reciclavel WHERE NomeEn IS NOT NULL'), '8');
  assert.equal(
    sql('SELECT COUNT(*) FROM Produto WHERE NomeEn IS NOT NULL AND DescricaoEn IS NOT NULL'),
    '18',
  );
  assert.equal(sql('SELECT COUNT(*) FROM PedidoItem WHERE ProdutoNomeEn IS NULL'), '0');
  // Only run against a fresh disposable fixture, after the portfolio journey.
  const captured = (await en('Impacto/meu')).pedidos[0];
  assert.match(captured.itens, /Insulated bottle/);
  const original = (await admin('Catalogo/produto/operador')).find((p) => p.id === 1);
  const update = (fields) =>
    admin('Catalogo/produto', { ...original, tipo: original.tipo.valor, ...fields }, 200, 'PUT');
  try {
    await update({ nomeEn: null, descricaoEn: null });
    assert.equal((await product(en)).nome, 'Garrafa térmica');
    assert.equal((await product(en)).descricao, original.descricao);
    assert.equal((await en('Impacto/meu')).pedidos[0].itens, captured.itens);
  } finally {
    await update({});
  }
  assert.equal((await product(en)).nome, 'Insulated bottle');
  const material = await admin('Cadastro/reciclavel/1');
  try {
    await admin('Cadastro/reciclavel', { ...material, nomeEn: 'PET sample' }, 200, 'PUT');
    assert.equal((await admin('Cadastro/reciclavel/1')).nomeEn, 'PET sample');
  } finally {
    await admin('Cadastro/reciclavel', material, 200, 'PUT');
  }

  for (const [port, user, route] of [
    [process.env.OP_PORT || 4200, 'admin', 'dashboard'],
    [process.env.USER_PORT || 4201, 'consumidor', 'home'],
  ]) {
    const page = await browser.newPage({ locale: 'fr-FR' });
    page.setDefaultTimeout(8000);
    const url = 'http://localhost:' + port + '/';
    const errors = [];
    const writes = [];
    page.on('pageerror', (error) => errors.push(error.message));
    page.on('request', (req) => {
      if (req.url().includes('/api/') && req.method() !== 'GET') writes.push(req.method());
    });
    const change = async (lang) => {
      await page.locator('ta-language select').selectOption(lang);
      await page.locator(lang === 'en' ? 'html[lang="en-US"]' : 'html[lang="pt-BR"]').waitFor();
      await page.waitForLoadState('networkidle');
    };
    const email = page.locator('[name=email]');
    const login = async () => {
      await email.fill(user + '@example.test');
      await page.fill('[name=senha]', process.env['DEMO_' + user.toUpperCase()]);
      const pending = page.waitForRequest(
        (r) =>
          r.url().endsWith('/Autenticacao/login') || r.url().toLowerCase().endsWith('/autenticacao/login'),
      );
      await page.click('#login-buttonLogar');
      assert.equal((await pending).headers()['accept-language'], 'pt-BR');
      await page.waitForURL(url + route);
      await page.waitForLoadState('networkidle');
    };
    await page.goto(url + 'login');
    await page.getByText('Welcome', { exact: true }).waitFor();
    await email.fill('draft@example.test');
    const selector = page.getByRole('combobox', { name: 'Language' });
    await selector.focus();
    await selector.press('End');
    await page.locator('html[lang="pt-BR"]').waitFor();
    assert.equal(await email.inputValue(), 'draft@example.test');
    await page.reload();
    await page.getByText('Boas-vindas').waitFor();
    await login();
    await page.getByRole('button', { name: 'Sair', exact: true }).click();
    await page.waitForURL(url + 'login');
    assert.equal(await page.evaluate(() => localStorage.getItem('trem.language')), 'pt-BR');
    await login();
    await page.goto(url + (user === 'admin' ? 'cadastro/consumidor' : 'loja/prateleira'));
    const search = page.locator('input[type=search]').first();
    await search.fill(user === 'admin' ? 'Marina' : '500');
    await page.waitForLoadState('networkidle');
    writes.length = 0;
    await change('en');
    assert.equal(await search.inputValue(), user === 'admin' ? 'Marina' : '500');
    if (user === 'admin') {
      await page.getByText('Marina Costa').waitFor();
      await page.goto(url + 'dashboard');
      await page.getByLabel('Period', { exact: true }).selectOption('7');
      await page.waitForLoadState('networkidle');
      await change('pt-BR');
      assert.equal(await page.getByLabel('Período', { exact: true }).inputValue(), '7');
      await page.locator('ta-chart').first().getByText('Ver dados de coletas').waitFor();
      await change('en');

      await page.goto(url + 'pesagem/coleta');
      await page.locator('select[name=material]').selectOption({ index: 0 });
      await page.fill('input[type=number]', '5');
      await change('pt-BR');
      await page.getByText('100 pontos', { exact: true }).waitFor();
      assert.equal(await page.locator('input[type=number]').inputValue(), '5');
      assert.match(await page.locator('select[name=material] option:checked').innerText(), /Plástico PET/);
    }
    assert.deepEqual(writes, []);
    assert.deepEqual(errors, []);
    await page.route('**/assets/i18n/en/authentication.json', (route) => route.abort());
    await page.evaluate(() => localStorage.setItem('trem.language', 'en'));
    await page.getByRole('button', { name: /^(Sign out|Sair)$/ }).click();
    await page.waitForURL(url + 'login');
    await page.reload({ waitUntil: 'networkidle' });
    await page.getByText('Boas-vindas', { exact: true }).waitFor();
    assert.doesNotMatch(await page.locator('body').innerText(), /{{|authentication\./);
    await page.close();
  }
  console.log('Localization, persistence, read-only switching and historical snapshots passed');
} finally {
  await browser.close();
}
