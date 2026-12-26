import { execFileSync } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import assert from 'node:assert/strict';
import { client, sql } from './demo.mjs';

const language = process.env.DEMO_LANGUAGE || 'pt-BR';
const operator = await client('operador');
const name = 'cadastro-' + randomBytes(8).toString('hex');
const email = name + '@example.test';
const user = { email, nome: 'Isabela Rocha', idValorPerfil: 3 };
const password = randomBytes(16).toString('hex');
const base =
  (process.env.DEMO_API || 'http://127.0.0.1:' + (process.env.API_PORT || 8080)) +
  '/api/v1/Autenticacao/login';
const api = async (route, data) => {
  const response = await fetch(base + route, {
    headers: { 'Accept-Language': language },
    ...(data && {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'Accept-Language': language },
      body: JSON.stringify(data),
    }),
  });
  assert.equal(response.status, 200);
  return response.json();
};
await operator('Cadastro/usuario', user);
const id = Number(sql("SELECT Id FROM Usuario WHERE Email='" + email + "'"));
assert.ok(id > 8);
try {
  await api('/recriarSenha/' + email);
  const mail = execFileSync(
    'docker',
    [
      'compose',
      'exec',
      '-T',
      'api',
      'sh',
      '-c',
      'grep -l -F "$1" /mail/*.eml | head -1 | xargs cat',
      'sh',
      email,
    ],
    { encoding: 'utf8' },
  );
  const content = mail
    .split(/\r?\n\r?\n/)
    .slice(1)
    .join('');
  const body = /transfer-encoding: base64/i.test(mail)
    ? Buffer.from(content, 'base64').toString()
    : content.replace(/=\r?\n/g, '');
  assert.ok(
    body.startsWith(
      language === 'en-US' ? 'To reset your password, visit ' : 'Para redefinir sua senha, acesse ',
    ),
    'Wrong email language',
  );
  const token = body.match(/resetar-senha\/([\w.-]+)/)?.[1];
  assert.ok(token);
  assert.equal((await api('/validarToken/' + token)).payload, email);
  const reset = { email, senhaNova: password, tokenRedefinirSenha: token };
  assert.equal((await api('/redefinirSenha', { ...reset, email: 'bruno@example.test' })).payload, false);
  assert.equal((await api('/redefinirSenha', reset)).payload, true);
  assert.equal((await api('/redefinirSenha', reset)).payload, false);
  process.env['DEMO_' + name.toUpperCase()] = password;
  const account = await client(name);
  const completed = () => account('Cadastro/usuario/completarCadastro/' + id);
  assert.equal(await completed(), false);
  await account(
    'Cadastro/usuario/atualizarCadastro',
    { ...user, idUsuario: id, apelido: 'Isa', idade: 29, idGenero: 2 },
    200,
    'PUT',
  );
  await account('Cadastro/endereco', { idUsuario: id, cep: '00000000', condominio: 'Jardim' }, 200, 'PATCH');
  await account(
    'Cadastro/usuario/atualizarParametro',
    { idUsuario: id, parametro: 'PCA', valor: true },
    200,
    'PATCH',
  );
  assert.equal(await completed(), true);
  assert.equal((await account('Cadastro/usuario/BuscarDadosAtualizacaoCadastro/' + id)).apelido, 'Isa');
  console.log('Registration, local mail, reset ownership, replay and first access passed');
} finally {
  sql(`START TRANSACTION;
    DELETE FROM UsuarioParametro WHERE IdUsuario=${id};
    DELETE FROM Endereco WHERE IdUsuario=${id};
    DELETE FROM Usuario WHERE Id=${id} AND Email='${email}';
    COMMIT;`);
}
