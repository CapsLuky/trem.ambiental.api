import assert from 'node:assert/strict';
import { chromium } from 'playwright';
import { client, sql } from './demo.mjs';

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
}

async function shot(page, name, small = false) {
  const portal = new URL(page.url()).port === String(desk) ? 'operador' : 'consumidor';
  const dir = '../trem.ambiental.' + portal + '.web/docs/portfolio/v2/';
  for (const size of small ? [desktop, mobile] : [desktop]) {
    await page.setViewportSize(size);
    if(name==="13-conquistas")await page.getByText("Minhas conquistas").evaluate(el=>el.scrollIntoView());
    if(size===mobile && portal==="operador") await page.locator(".desk:not(.closed) nav").waitFor({state:"hidden"});
    await page.waitForTimeout(450);
    await page.evaluate(() => document.fonts.ready);
    await page.screenshot({
      path: dir + name + (size === mobile ? '-mobile' : '') + '.png',
      animations: 'disabled',
    });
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
  const p = await browser.newPage({ viewport: desktop, locale: 'pt-BR', timezoneId: 'America/Sao_Paulo' });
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
    await p.getByText(/Acesso exclusivo/).waitFor();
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
  await partner.getByText("Ranking mensal").waitFor();
  await visit(partner, '/reciclado', /Histórico/i);
  await partner.close();
  const op = await login('operador', desk, true);
  const admin = await login('admin', desk);
  const user = await login('consumidor', app, true);
  await user
    .getByText(/120 pontos/)
    .first()
    .waitFor();
  await shot(user, '02-saldo', true);

  await admin.getByText('Evolução das coletas').waitFor();
  await shot(admin, '10-dashboard', true);
  await visit(admin, '/relatorios', 'Retenção mensal');
  await shot(admin, '11-engajamento', true);
  await visit(admin, '/cadastro/consumidor', 'Consumidores');
  await admin.getByLabel('Buscar consumidor').fill('Marina');
  await admin.getByText('Marina Costa').click();
  await admin.getByText('Pesagens válidas').waitFor();
  await shot(admin, '12-perfil', true);
  await visit(admin, '/cadastro/consumidor', 'Consumidores');
  await admin.getByRole('button', { name: 'Adicionar', exact: true }).click();
  await admin.fill('[name=nome]', 'Isabela Rocha');
  await admin.fill('[name=email]', 'isabela@example.test');
  await admin.locator('nz-drawer nz-select, .ant-drawer nz-select').first().click();
  await admin.locator('nz-option-item').filter({ hasText: 'Consumidor' }).first().click();
  await shot(admin, '02-cadastro');
  await visit(admin, '/cadastro/produto', 'Adicionar');
  await shot(admin, '06-estoque', true);

  await visit(user, '/loja/prateleira', 'Garrafa térmica');
  await shot(user, '04-catalogo', true);
  const card = user.locator('.tile').filter({ hasText: 'Garrafa térmica' });
  assert.equal(
    await user
      .locator('.tile img')
      .evaluateAll((images) => images.filter((i) => i.complete && i.naturalWidth).length),
    18,
  );
  await card.getByText('Definir como meta').click();
  await user.getByText('80%', { exact: false }).first().waitFor();
  await shot(user, '10-meta', true);
  await visit(op, '/pesagem/coleta', 'Identifique o consumidor');
  await op.getByLabel('Consumidor', { exact: true }).fill('Marina');
  await op.getByRole('button', { name: /Marina Costa/ }).click();
  await op.locator('select').selectOption({ index: 0 });
  await op.fill('input[type=number]', '5');
  await op.getByText('100 pontos', { exact: true }).waitFor();
  await shot(op, '03-pesagem', true);
  await op.getByText('Revisar pesagem').click();
  await op.getByRole('button', { name: 'Confirmar', exact: true }).dblclick();
  await op.getByText('Pesagem registrada').waitFor();
  await shot(op, '13-credito', true);
  await state(220, 10);
  await visit(user, '/home', /220 pontos/);
  await user.getByText('Meta atingida!', { exact: true }).waitFor();
  await shot(user, '03-credito', true);
  await visit(op, '/pesagem/historicopesagem', 'Marina Costa');
  await shot(op, '04-historico');
  await checkExport(op, op.getByText('Exportar XLSX'), 'HistoricoPesagem.xlsx');
  await visit(admin, '/pesagem/ranking', 'Ranking de participantes');
  await shot(admin, '05-ranking');

  await user.getByText('Resgatar agora').click();
  await user.getByText(/10 em estoque/).waitFor();
  await shot(user, '11-detalhes', true);
  await user.getByText('Adicionar ao carrinho').click();
  await user.waitForURL('**/loja/carrinho');
  await user.getByText('Garrafa térmica').waitFor();
  await shot(user, '05-carrinho', true);
  await user.getByText('Revisar resgate').click();
  await user.getByRole('button', { name: 'Confirmar resgate' }).click();
  await user.getByRole('heading', { name: 'Pedido confirmado' }).waitFor();
  await shot(user, '06-resgate');
  await state(70, 9);
  await visit(user, '/loja/pedido', 'Em aberto');
  await shot(user, '07-historico');
  const [order] = await consumer('Carrinho/historicoDePedido/3');
  assert.equal(order.pedidoStatus, 1);
  await visit(op, '/pedido/lista', 'Marina Costa');
  const row = op.locator('tr').filter({ hasText: 'Marina Costa' }).first();
  assert.match(await row.innerText(), /Em aberto/i);
  await shot(op, '07-pedidos', true);
  await checkExport(op, op.getByLabel('Exportar pedidos XLSX'), 'HistoricoPedidos.xlsx');
  await row.getByText(String(order.idPedido), { exact: true }).click();
  await op.getByText(/Garrafa térmica/).waitFor();
  await op.locator('nz-select').click();
  await op.locator('nz-option-item').filter({ hasText: 'Entregue' }).click();
  await shot(op, '08-entrega', true);
  await op.getByRole('button', { name: 'Finalizar Pedido' }).click();
  await op.getByText(/finalizado com sucesso/i).waitFor();
  await state(70, 9);
  assert.equal((await operator('Carrinho/situacaoPedido/' + order.idPedido)).pedidoStatus, 3);
  assert.equal(sql('SELECT PedidoStatus FROM Pedido WHERE Id=' + Number(order.idPedido)), '3');
  await visit(user, '/loja/pedido', 'Entregue');
  await shot(user, '08-entregue', true);
  await visit(user, '/home', /70 pontos/);
  await shot(user, '09-saldo-final');
  await visit(user, '/impacto', 'Primeira recompensa');
  assert.equal((await consumer('Conquistas/minhas'))[7].atual, 1);
  assert.equal(sql('SELECT Motivo FROM Meta WHERE IdUsuario=3 ORDER BY Id DESC LIMIT 1'), 'convertida');
  await shot(user, '12-impacto', true);
  await user.getByText('Primeira recompensa').scrollIntoViewIfNeeded();
  await shot(user, '13-conquistas', true);
  await visit(admin, '/relatorios', 'Retenção mensal');
  await shot(admin, '14-conversao');
  assert.deepEqual(errors, []);
  console.log('Delivered order', order.idPedido);
} finally {
  if (errors.length) console.error(errors);
  await browser.close();
}
