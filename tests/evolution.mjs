import { client, sql } from './demo.mjs';
import assert from 'node:assert/strict';

const [admin, operator, user, partner] = await Promise.all(
  ['admin', 'operador', 'consumidor', 'parceiro'].map(name => client(name)),
);
const goal = 'Metas/atual';
const choose = (idProduto) => user(goal, { idProduto }, 200, 'PUT');
const remove = () => user(goal, undefined, 200, 'DELETE');
await operator('Dashboard/engajamento', undefined, 403);
await user('Dashboard/resumo', undefined, 403);
await partner(goal, undefined, 403);
await partner('Carrinho/obterTodosOsPedidos');
assert.equal((await user('Impacto/meu?id=5')).perfil.nome, 'Marina Costa');
const summary = await admin('Dashboard/resumo');
assert.equal(
  summary.atual.kg,
  Number(
    sql(
      'SELECT SUM(Peso) FROM PesagemHistorico WHERE Cancelado=0 AND DataLancamento>=CURRENT_DATE-INTERVAL 29 DAY',
    ),
  ),
);
assert.equal((await operator('Dashboard/resumo')).estoque, null);
const empty = await admin('Dashboard/resumo?inicio=2000-01-01&fim=2000-01-02');
assert.deepEqual(empty.atual, empty.anterior);
assert.equal(empty.atual.kg, 0);
assert.equal((await user(goal)).meta, null);
assert.equal((await choose(2)).meta.progresso, 100);
assert.equal((await choose(1)).meta.progresso, 80);
assert.equal((await remove()).meta, null);
assert.equal((await choose(1)).materiais[0].kg, 1.5);
const units = Number(sql('SELECT QuantidadeEstoque FROM Produto WHERE Id=1'));
try {
  sql('UPDATE Produto SET QuantidadeEstoque=0 WHERE Id=1');
  assert.equal((await user(goal)).meta.estoque, 0);
} finally {
  sql('UPDATE Produto SET QuantidadeEstoque=' + units + ' WHERE Id=1');
}
const badges = () => user('Conquistas/minhas');
assert.equal(
  await operator('Pesagem/HistoricoPesagem', { idUsuarioCliente: 3, idReciclavel: 2, peso: 17 }),
  true,
);
const id = Number(sql('SELECT MAX(Id) FROM PesagemHistorico WHERE IdUsuarioCliente=3'));
try {
  assert.equal((await user(goal)).meta.faltam, 0);
  assert.equal((await badges())[2].atual, 25);
  assert.equal((await badges())[5].atual, 3);
} finally {
  await admin('Pesagem/HistoricoPesagemCancelarLancameno', id, 200, 'PATCH');
}
assert.equal((await badges())[2].atual, 8);
assert.equal((await user(goal)).meta.faltam, 30);
await remove();
console.log('Goals, stock, badge recomputation, access, periods and totals passed');
const payload = { idUsuarioCliente: 5, idReciclavel: 1, peso: 1, operacao: crypto.randomUUID() };
const post = () => operator('Pesagem/HistoricoPesagem', payload);
const previous = (await admin('Impacto/participantes/5')).objetivo.saldo;
await Promise.all([post(), post()]);
assert.equal((await admin('Impacto/participantes/5')).objetivo.saldo, previous + 20);
const replayId = Number(sql("SELECT Id FROM PesagemHistorico WHERE Operacao='" + payload.operacao + "'"));
await admin('Pesagem/HistoricoPesagemCancelarLancameno', replayId, 200, 'PATCH');
console.log('Concurrent weighing replay passed');
