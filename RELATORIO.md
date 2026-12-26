# Trem Ambiental · relatório de modernização

Validação local em 26 de dezembro de 2026. A validação ocorreu na branch `main` dos três repositórios antes dos commits de entrega. As revisões de partida são `d4af45b` na API, `6764fcc` no operador e `edf2667` no consumidor. Não houve deploy, acesso a dados de produção ou alteração de serviços externos.

## Ambiente de demonstração

O [README da API](README.md) descreve como iniciar o Compose com os três diretórios irmãos e localizar as senhas no arquivo privado `.env`. Acesse o [operador](http://localhost:4200), o [consumidor](http://localhost:4201) e a [saúde da API](http://localhost:8080/health). O MySQL 8.4 usa a rede interna. O esquema e os registros fictícios em [db](db/) inicializam volumes novos. Os portais Nginx compartilham as fotos locais com a API.

A API preserva WebApi → Domain → Data.Mysql e os DTOs. Os quatro projetos originais usam .NET 10. O SDK selecionado foi 10.0.404, com política latestFeature dentro da linha 10.0. A solução mantém Dapper, MySqlConnector 2.6.2, JWT, BCrypt e Newtonsoft.Json. Os contratos em `/api/v1` mantêm a grafia legada `erro` e incluem `errors`.

A API calcula preços, créditos e identificação do operador. O saldo e o ranking usam eventos persistidos. A sessão Dapper é compartilhada por requisição. As escritas transacionais usam um bloqueio comum no MySQL para evitar resgates duplicados. Essa decisão simplifica a consistência na demonstração e limita o paralelismo de escrita. Antes de ampliar a carga, medir a contenção e avaliar bloqueios por conta e produto.

## Histórico dos portais

As migrações oficiais foram executadas por versão principal em cada portal, mantendo os módulos e contextos. A sequência usou a [matriz do Angular](https://angular.dev/reference/versions), sem forçar dependências ou ignorar conflitos de pares. As instalações, builds e testes foram exercitados durante a migração. Algumas falhas foram corrigidas na versão seguinte, sem repetir todas as combinações antigas.

| Angular | Node.js | TypeScript | Resultado e adaptações |
| --- | --- | --- | --- |
| 12.2 | 14.21.3 | 4.2 | Referências visuais em cópias isoladas, com ajuste de Jasmine |
| 13.3 | 14.21.3 | 4.6 | RxJS 7.8.2. Build do operador passou. Consumidor exigiu ajuste de Subject. Faltaram dependências nos testes |
| 14.3 | 14.21.3 | 4.8 | Build do consumidor passou. Tipos do drawer no operador e injeção nos testes exigiram ajustes |
| 15.2 | 14.21.3 | 4.9 | Ambos compilaram. Operador passou em 35 testes. Faltava localidade no consumidor |
| 16.2 | 16.20.2 | 5.1 | Após ajuste de tinycolor, ambos compilaram e 65 testes passaram |
| 17.3 | 18.20.8 | 5.4 | Builds e 65 testes passaram |
| 18.2 | 18.20.8 | 5.5 | Builds passaram. Testes exigiram a troca de async por waitForAsync |
| 19.2 | 18.20.8 | 5.8 | 66 testes passaram. O build do consumidor identificou nzBorderless obsoleto |
| 20.3 | 22.23.2 | 5.9 | Builds passaram após ajuste de notificações. Operador passou em 36 testes. Data do consumidor exigiu yyyy |
| 21 | 22.23.2 | 5.9 | Corrigidos template duplicado do carrinho e campo numérico legado. Builds e 66 testes passaram |
| 22.3.4 | 22.23.2 | 6.0.3 | Adaptador de datas registrado. Builds de produção e 70 testes passaram |

Os arquivos de bloqueio registram CLI 22.3.2, CDK 22.3.5, NG-ZORRO 22.2.1, zone.js 0.16.4 e angular-jwt 5.2.0. O consumidor utiliza ngx-mask 22.3.2. No operador, histórico, ranking e pedidos usam nz-table. O pacote xlsx foi substituído por write-excel-file 4.1.23 para eliminar o alerta de segurança mantendo a exportação.

## Evidências de execução

- `dotnet build -c Release` terminou com zero erros e zero avisos. Os cinco testes .NET passaram. A consulta do NuGet incluiu dependências transitivas e não apontou vulnerabilidades conhecidas.
- Em cada portal, `npm ci`, o build de produção e `npm run test:ci -- --progress=false` passaram. Chrome Headless executou 38 testes do operador e 32 do consumidor.
- O Compose construiu e iniciou os quatro serviços em volumes novos. O MySQL executou a versão 8.4.13. O teste [Playwright](tests/portfolio.mjs) usou Chromium e sessões independentes. Administrador e operador entraram no portal operador. Consumidor e parceiro tiveram o login recusado ali e acessaram o portal consumidor.
- O navegador verificou seis fotos locais carregadas e os downloads de HistoricoPesagem.xlsx e HistoricoPedidos.xlsx, incluindo o nome e a presença da planilha no arquivo. A validação não incluiu abertura manual no Excel.
- A [integração com MySQL](tests/integration.mjs) confirmou saldo e estoque insuficientes, apenas um sucesso em duas confirmações simultâneas, cancelamento, expiração, reposição única, proteção de dados de outro consumidor e permissões dos quatro perfis. Uma pesagem de 1,25 kg rendeu 25 pontos calculados no servidor. Somente o administrador conseguiu cancelar o lançamento e o ranking foi recomposto.
- O [teste de primeiro acesso](tests/first-access.mjs) cobriu cadastro, e-mail local, vínculo do link com a conta, recusa de reutilização e conclusão do perfil. A demonstração mantém mensagens em /mail sem envio externo.

### Pedido 4 na base isolada de validação

| Etapa | Resultado observado |
| --- | --- |
| 1 | Marina iniciou com 120 pontos e a loja com 10 garrafas |
| 2 | Caio registrou 5 kg de plástico PET a 20 pontos/kg |
| 3 | A tela do consumidor, a API e o banco indicaram 220 pontos |
| 4 | O carrinho mostrou uma garrafa térmica por 150 pontos. O catálogo indicava 10 unidades |
| 5 | A confirmação deixou 70 pontos e 9 unidades na API e no banco |
| 6 | O operador encontrou o pedido em aberto, código de status 1 |
| 7 | A entrega mudou o status para 3. Saldo e estoque permaneceram em 70 e 9 |
| 8 | O consumidor viu o pedido entregue, o saldo de 70 e o estoque de 9 |

Foram revisadas 26 capturas reais, sendo 17 de 1440 × 900 e 9 de 390 × 844. As referências do Angular 12 foram comparadas visualmente com as páginas migradas. As tabelas largas usam rolagem horizontal no celular. As galerias estão nos repositórios irmãos do [operador](../trem.ambiental.operador.web/README.md) e do [consumidor](../trem.ambiental.consumidor.web/README.md). Os links entre repositórios pressupõem os três diretórios lado a lado.

## Estado local e pendências

O projeto Compose de apresentação usa `COMPOSE_PROJECT_NAME=trem-ambiental-portfolio` no .env local para manter a base inicial separada dos testes. Os volumes anteriores foram preservados. Para repetir as capturas, rode o Playwright antes dos testes de integração em uma base nova. O cenário altera o saldo inicial.

Os três repositórios passaram em `git diff --check`. Foram removidos três diagnósticos Node e configurações sensíveis da árvore de trabalho. Antes de publicar, rotacione credenciais históricas de SMTP, JWT e banco e revise o histórico Git. Nenhuma credencial externa foi rotacionada e o histórico permaneceu intacto.

Em cada portal, `npm audit --omit=dev` retornou zero vulnerabilidades. A auditoria completa ainda aponta dois alertas altos e um moderado na cadeia de desenvolvimento envolvendo @angular-devkit/build-angular, http-proxy-middleware e terser. Os builds também sinalizam a descontinuação dos builders Webpack e Karma do DevKit. Revisar a cadeia antes de expor o servidor de desenvolvimento e planejar a migração dos builders. Os contêineres finais dos portais servem os arquivos estáticos pelo Nginx.
