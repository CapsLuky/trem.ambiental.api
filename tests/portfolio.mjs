import { mkdirSync, writeFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import assert from 'node:assert/strict';
import { chromium } from 'playwright';
import { client, sql } from './demo.mjs';

const english = process.env.DEMO_LANGUAGE === 'en-US';
const locale = english ? 'en-US' : 'pt-BR';
const lang = english ? 'en' : 'pt-BR';
const label = (pt, en) => (english ? en : pt);
const desk = Number(process.env.OP_PORT || 4200);
const app = Number(process.env.USER_PORT || 4201);
const desktop = { width: 1440, height: 900 };
const mobile = { width: 390, height: 844 };
const browser = await chromium.launch();
const errors = [];
const consumer = await client('consumidor');
const operator = await client('operador');
const balance = () => consumer('Pontuacao/Saldo?idUsuario=3');
const stock = async () => (await consumer('Catalogo/produto/1')).quantidadeEstoque;

async function state(points, units) {
  assert.equal(await balance(), points);
  assert.equal(await stock(), units);
  assert.equal(
    sql(`SELECT
    (SELECT SUM(Ponto) FROM PesagemHistorico WHERE IdUsuarioCliente=3 AND Cancelado=0)
    - (SELECT COALESCE(SUM(ValorTotal),0) FROM Pedido WHERE IdUsuario=3 AND PedidoStatus IN (1,2,3)),
    QuantidadeEstoque FROM Produto WHERE Id=1`),
    points + '\t' + units,
  );
  console.log('API + MySQL', points, 'points,', units, 'in stock');
}

async function checkExport(page, control, filename) {
  const pending = page.waitForEvent('download');
  await control.click();
  const file = await pending;
  assert.equal(file.suggestedFilename(), filename);
  const stream = await file.createReadStream();
  const chunks = [];
  for await (const chunk of stream) chunks.push(chunk);
  const archive = Buffer.concat(chunks);
  assert.ok(archive.includes('xl/worksheets/sheet1.xml'));
  const xml = execFileSync('unzip', ['-p', await file.path(), 'xl/*.xml'], {
    encoding: 'utf8',
    maxBuffer: 16 * 1024 * 1024,
  });
  assert.ok(
    xml.includes(
      filename.includes('Pedido') || filename.includes('Orders')
        ? english
          ? 'Order date'
          : 'Data pedido'
        : english
          ? 'Collection date'
          : 'Data lançamento',
    ),
  );
}

async function shot(page, name, small = false) {
  const portal = new URL(page.url()).port === String(desk) ? 'operador' : 'consumidor';
  const gallery = 'docs/portfolio/v3/' + lang + '/';
  const dirs = [
    gallery + portal,
    ...['operador', 'consumidor'].map(
      (repo) => '../trem.ambiental.' + repo + '.web/' + gallery + (repo === portal ? '' : portal),
    ),
  ];
  for (const size of small ? [desktop, mobile] : [desktop]) {
    await page.setViewportSize(size);
    if (name === '13-conquistas')
      await page
        .getByText(label('Minhas conquistas', 'My Achievements'))
        .evaluate((el) => el.scrollIntoView());
    if (size === mobile && portal === 'operador')
      await page.locator('.desk:not(.closed) nav').waitFor({ state: 'hidden' });
    await page.waitForTimeout(450);
    await page.evaluate(() => document.fonts.ready);
    assert.equal(await page.locator('html').getAttribute('lang'), locale);
    assert.doesNotMatch(
      await page.locator('body').innerText(),
      /{{|(?:common|orders|rewards|authentication)\.[a-z]+/i,
    );
    const image = await page.screenshot({ animations: 'disabled' });
    for (const dir of dirs) {
      mkdirSync(dir, { recursive: true });
      writeFileSync(dir + '/' + name + (size === mobile ? '-mobile' : '') + '.png', image);
    }
  }
  await page.setViewportSize(desktop);
  console.log(portal, name);
}

async function visit(page, path, match) {
  await page.goto(new URL(path, page.url()).href);
  await page.getByText(match).first().waitFor();
  await page.waitForLoadState('networkidle');
}

async function login(user, port, capture = false, denied = false) {
  const p = await browser.newPage({ viewport: desktop, locale, timezoneId: 'America/Sao_Paulo' });
  p.setDefaultTimeout(12000);
  p.on('pageerror', (e) => errors.push(e.message));
  p.on('response', (r) => {
    if (r.status() >= 400) errors.push(r.status() + ' ' + new URL(r.url()).pathname);
  });
  await p.goto('http://localhost:' + port + '/login');
  await p.locator('[name=email]').waitFor();
  if (capture) await shot(p, '01-login', true);
  await p.fill('[name=email]', user + '@example.test');
  await p.fill('[name=senha]', process.env['DEMO_' + user.toUpperCase()]);
  await p.click('#login-buttonLogar');
  if (denied) {
    await p.getByText(label(/Acesso exclusivo/, /Access restricted/)).waitFor();
    assert.equal(await p.evaluate(() => localStorage.getItem('token')), null);
    await p.close();
    return;
  }
  await p.waitForURL(port === desk ? '**/dashboard' : '**/home');
  return p;
}

try {
  await state(120, 10);
  await login('parceiro', desk, false, true);
  await login('consumidor', desk, false, true);
  const partner = await login('parceiro', app);
  await partner.getByText(label('Ranking mensal', 'Monthly leaderboard')).waitFor();
  await visit(partner, '/reciclado', label(/Histórico/i, /History/i));
  await shot(partner, '14-parceiro', true);
  await partner.close();
  const op = await login('operador', desk, true);
  const admin = await login('admin', desk);
  const user = await login('consumidor', app, true);
  await user
    .getByText(label(/120 pontos/, /120 points/))
    .first()
    .waitFor();
  await shot(user, '02-saldo', true);

  await admin.getByText(label('Evolução das coletas', 'Collection trends')).waitFor();
  await shot(admin, '10-dashboard', true);
  await visit(admin, '/relatorios', label('Retenção mensal', 'Monthly retention'));
  await shot(admin, '11-engajamento', true);
  await visit(admin, '/cadastro/consumidor', label('Consumidores', 'Consumers'));
  await admin.getByLabel(label('Buscar consumidor', 'Find a consumer')).fill('Marina');
  await admin.getByText('Marina Costa').click();
  await admin.getByText(label('Pesagens válidas', 'Valid collections')).waitFor();
  await shot(admin, '12-perfil', true);
  await visit(admin, '/cadastro/consumidor', label('Consumidores', 'Consumers'));
  await admin.getByRole('button', { name: label('Adicionar', 'Add'), exact: true }).click();
  await admin.fill('[name=nome]', 'Isabela Rocha');
  await admin.fill('[name=email]', 'isabela@example.test');
  await admin.locator('nz-drawer nz-select, .ant-drawer nz-select').first().click();
  await admin
    .locator('nz-option-item')
    .filter({ hasText: label('Consumidor', 'Consumer') })
    .first()
    .click();
  await shot(admin, '02-cadastro');
  await visit(admin, '/cadastro/produto', label('Adicionar', 'Add'));
  await shot(admin, '06-estoque', true);

  await visit(user, '/loja/prateleira', label('Garrafa térmica', 'Insulated bottle'));
  await shot(user, '04-catalogo', true);
  const card = user.locator('.tile').filter({ hasText: label('Garrafa térmica', 'Insulated bottle') });
  assert.equal(
    await user
      .locator('.tile img')
      .evaluateAll((images) => images.filter((i) => i.complete && i.naturalWidth).length),
    18,
  );
  await card.getByText(label('Definir como meta', 'Set as goal')).click();
  await user.getByText('80%', { exact: false }).first().waitFor();
  await shot(user, '10-meta', true);
  assert.equal((await consumer('Metas/atual')).meta.progresso, 80);
  await visit(op, '/pesagem/coleta', label('Identifique o consumidor', 'Identify the consumer'));
  await op.getByLabel(label('Consumidor', 'Consumer'), { exact: true }).fill('Marina');
  await op.getByRole('button', { name: /Marina Costa/ }).click();
  await op.locator('select[name=material]').selectOption({ index: 0 });
  await op.fill('input[type=number]', '5');
  await op.getByText(label('100 pontos', '100 points'), { exact: true }).waitFor();
  assert.match(await op.locator('select[name=material] option:checked').innerText(), /PET/);
  await shot(op, '03-pesagem', true);
  await op.getByText(label('Revisar pesagem', 'Review collection')).click();
  await op.getByRole('button', { name: label('Confirmar', 'Confirm'), exact: true }).dblclick();
  await op.getByText(label('Pesagem registrada', 'Collection recorded')).waitFor();
  await shot(op, '13-credito', true);
  await state(220, 10);
  await visit(user, '/home', label(/220 pontos/, /220 points/));
  await user.getByText(label('Meta atingida!', 'Goal Achieved!'), { exact: true }).waitFor();
  await shot(user, '03-credito', true);
  await visit(op, '/pesagem/historicopesagem', 'Marina Costa');
  await shot(op, '04-historico', true);
  await checkExport(
    op,
    op.getByText(label('Exportar XLSX', 'Export XLSX')),
    label('HistoricoPesagem.xlsx', 'Collections.xlsx'),
  );
  await visit(admin, '/pesagem/ranking', label('Ranking de participantes', 'Participant leaderboard'));
  await shot(admin, '05-ranking', true);

  await user.getByText(label('Resgatar agora', 'Redeem Now')).click();
  await user.getByText(label(/10 em estoque/, /10 in stock/)).waitFor();
  await shot(user, '11-detalhes', true);
  await user.getByText(label('Adicionar ao carrinho', 'Add to cart')).click();
  await user.waitForURL('**/loja/carrinho');
  await user.getByText(label('Garrafa térmica', 'Insulated bottle')).waitFor();
  await shot(user, '05-carrinho', true);
  await user.locator('ta-language select').selectOption(english ? 'pt-BR' : 'en');
  await user.getByText(label('Insulated bottle', 'Garrafa térmica')).waitFor();
  await user.locator('ta-language select').selectOption(lang);
  await user.getByText(label('Garrafa térmica', 'Insulated bottle')).waitFor();
  await state(220, 10);
  await user.getByText(label('Revisar resgate', 'Review redemption')).click();
  await user.getByRole('button', { name: label('Confirmar resgate', 'Confirm redemption') }).click();
  await user.getByRole('heading', { name: label('Pedido confirmado', 'Order confirmed') }).waitFor();
  await shot(user, '06-resgate', true);
  assert.equal((await consumer('Carrinho/historicoDePedido/3'))[0].valorTotal, 150);
  await state(70, 9);
  await visit(user, '/loja/pedido', label('Em aberto', 'Ready for Pickup'));
  await shot(user, '07-historico', true);
  const [order] = await consumer('Carrinho/historicoDePedido/3');
  assert.equal(order.pedidoStatus, 1);
  await visit(op, '/pedido/lista', 'Marina Costa');
  const row = op.locator('tr').filter({ hasText: 'Marina Costa' }).first();
  assert.match(await row.innerText(), label(/Em aberto/i, /Ready for Pickup/i));
  await shot(op, '07-pedidos', true);
  await checkExport(
    op,
    op.getByLabel(label('Exportar pedidos XLSX', 'Export orders to XLSX')),
    label('HistoricoPedidos.xlsx', 'Orders.xlsx'),
  );
  await row.getByText(String(order.idPedido), { exact: true }).click();
  await op.getByText(label(/Garrafa térmica/, /Insulated bottle/)).waitFor();
  await op.locator('nz-select').click();
  await op
    .locator('nz-option-item')
    .filter({ hasText: label('Entregue', 'Delivered') })
    .click();
  await shot(op, '08-entrega', true);
  await op.getByRole('button', { name: label('Finalizar Pedido', 'Complete order') }).click();
  await op.getByText(label(/finalizado com sucesso/i, /completed successfully/i)).waitFor();
  await state(70, 9);
  assert.equal((await operator('Carrinho/situacaoPedido/' + order.idPedido)).pedidoStatus, 3);
  assert.equal(sql('SELECT PedidoStatus FROM Pedido WHERE Id=' + Number(order.idPedido)), '3');
  await visit(user, '/loja/pedido', label('Entregue', 'Delivered'));
  await shot(user, '08-entregue', true);
  await visit(user, '/home', label(/70 pontos/, /70 points/));
  await shot(user, '09-saldo-final');
  await visit(user, '/impacto', label('Primeira recompensa', 'First reward'));
  assert.equal((await consumer('Conquistas/minhas'))[7].atual, 1);
  assert.equal(sql('SELECT Motivo FROM Meta WHERE IdUsuario=3 ORDER BY Id DESC LIMIT 1'), 'convertida');
  await shot(user, '12-impacto', true);
  await user.getByText(label('Primeira recompensa', 'First reward')).scrollIntoViewIfNeeded();
  await shot(user, '13-conquistas', true);
  await visit(admin, '/relatorios', label('Retenção mensal', 'Monthly retention'));
  await shot(admin, '14-conversao');
  assert.deepEqual(errors, []);
  console.log('Delivered order', order.idPedido);
} finally {
  if (errors.length) console.error(errors);
  await browser.close();
}
