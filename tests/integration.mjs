import assert from 'node:assert/strict';
import { sql, client } from './demo.mjs';

const [admin, operator, consumer, partner, other] = await Promise.all(
  ['admin','operador','consumidor','parceiro','bruno'].map(name => client(name)));
await admin('Cadastro/perfil');
await operator('Cadastro/perfil', undefined, 403);
await operator('Cadastro/usuario', {idValorPerfil: 1}, 403);
await partner('Pesagem/listaReciclavel', undefined, 403);
await partner('Carrinho/obterTodosOsPedidos');
await consumer('Carrinho/obterTodosOsPedidos', undefined, 403);
await consumer('Pesagem/HistoricoPesagem', {}, 403);
await consumer('Pontuacao/Saldo?idUsuario=5', undefined, 403);
await consumer('Cadastro/usuario/5', undefined, 403);
await consumer('Carrinho/meuCarrinho/5', undefined, 403);
await consumer('Carrinho/adicionarItem', {idUsuario:5,idProduto:1,quantidade:1}, 403);
await consumer('Carrinho/finalizarPedido', {idPedido:2,pedidoStatus:3}, 403);
await other('Carrinho/iniciarPedido?idUsuario=3', null, 403);
console.log('Role and ownership checks passed');

const stock = async () => (await other('Catalogo/produto/3')).quantidadeEstoque;
const balance = () => other('Pontuacao/Saldo?idUsuario=5');
const initial = await balance();
const units = await stock();
const item = {idUsuario:5,idProduto:3,quantidade:1};
const add = quantidade => other('Carrinho/adicionarItem', {...item, quantidade});
const checkout = () => other('Carrinho/iniciarPedido?idUsuario=5',null);
assert.equal(await add(units+1), false);
assert.equal(await add(2), true);
assert.equal(await checkout(), false);
assert.equal(await stock(), units);
assert.equal(await balance(), initial);
assert.equal(await other('Carrinho/atualizarItem',item), true);
for (const status of [4,5]) {
  if (status === 5) assert.equal(await add(1), true);
  const cart = await other('Carrinho/meuCarrinho/5');
  assert.equal(cart.valorTotal,450);
  const results = await Promise.all([checkout(),checkout()]);
  assert.equal(results.filter(Boolean).length,1);
  assert.equal(await stock(),units-1);
  assert.equal(await balance(),initial-450);
  const close = () => operator('Carrinho/finalizarPedido',{idPedido:cart.idPedido,pedidoStatus:4});
  if (status === 4) assert.equal(await close(),true);
  else {
    sql('UPDATE Pedido SET Validade = CURRENT_DATE - INTERVAL 1 DAY WHERE IdUsuario=5 AND Id=' + Number(cart.idPedido));
    assert.equal(await operator('Carrinho/expirarPedidosForaDaValidade',null),1);
  }
  assert.equal(await close(),false);
  assert.equal(await balance(),initial);
  assert.equal(await stock(),units);
  assert.equal(sql('SELECT PedidoStatus FROM Pedido WHERE Id='+Number(cart.idPedido)),String(status));
}
console.log('Stock, balance, concurrent checkout, cancellation, expiry and restocking passed');

const prior = await balance();
assert.equal(await operator('Pesagem/HistoricoPesagem', {
  idUsuarioOperador:1, idUsuarioCliente:5, idReciclavel:1, peso:1.25, ponto:999, cancelado:true
}),true);
const [weighing] = await operator('Pesagem/HistoricoPesagem');
assert.equal(weighing.operador,'Caio Martins');
assert.equal(weighing.ponto,25);
assert.equal(await balance(),prior+25);
const cancel = 'Pesagem/HistoricoPesagemCancelarLancameno';
await operator(cancel,weighing.id,403,'PATCH');
assert.equal(await admin(cancel,weighing.id,200,'PATCH'),true);
assert.equal(await balance(),prior);
assert.equal(sql('SELECT SUM(Pontos) FROM Ranking WHERE IdUsuario=5'),'740');
console.log('Server-calculated weighing, admin cancellation and ranking passed');
