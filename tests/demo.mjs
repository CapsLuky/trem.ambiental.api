import { execFileSync } from 'node:child_process';
import assert from 'node:assert/strict';

export function sql(query) {
  return execFileSync(
    'docker',
    ['compose', 'exec', '-T', 'mysql', 'sh', '-c', 'MYSQL_PWD="$MYSQL_PASSWORD" mysql -N -utrem trem'],
    { input: query, encoding: 'utf8' },
  ).trim();
}

export async function client(name, language = process.env.DEMO_LANGUAGE || 'pt-BR') {
  const headers = { 'Content-Type': 'application/json', 'Accept-Language': language };
  const base = (process.env.DEMO_API || 'http://127.0.0.1:' + (process.env.API_PORT || 8080)) + '/api/v1/';
  const login = await fetch(base + 'Autenticacao/login', {
    method: 'POST',
    headers,
    body: JSON.stringify({ email: name + '@example.test', senha: process.env['DEMO_' + name.toUpperCase()] }),
  });
  const account = (await login.json()).payload;
  assert.ok(account?.accessToken, 'Demo login failed for ' + name);
  return async (route, data, status = 200, method = data === undefined ? 'GET' : 'POST') => {
    const res = await fetch(base + route, {
      method,
      body: JSON.stringify(data),
      headers: { ...headers, Authorization: 'Bearer ' + account.accessToken },
    });
    assert.equal(res.status, status, route);
    if (status !== 200) return;
    const value = await res.json();
    assert.equal(value.success, true, route + ' ' + JSON.stringify(value.errors));
    return value.payload;
  };
}
