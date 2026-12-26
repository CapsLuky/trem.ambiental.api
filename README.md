# Trem Ambiental · recycling rewards API

Trem Ambiental connects the collection desk to a rewards store. An operator weighs recyclable material. A consumer spends the resulting points and collects the order at the desk. Both portals use Brazilian Portuguese.

## Run the local demo

Place these three repositories side by side with their original directory names. Run the following commands in `trem.ambiental.api` with Docker Compose v2 or later, a POSIX shell and OpenSSL.

```sh
./init-demo.sh
docker compose up --build -d --wait
docker compose ps
```

Open [the operator portal](http://localhost:4200), [the consumer portal](http://localhost:4201) or [API health](http://localhost:8080/health). MySQL has no published port. Nginx serves both SPAs, forwards `/api/` and reads the same photo volume as the API. All published ports bind to loopback.

The helper creates a private, ignored `.env` and preserves existing files. Alternatively copy `.env.example` and set every value before the first start. Use random alphanumeric database passwords, at least 32 random bytes for `JWT_SECRET` and distinct demo passwords of at least eight characters. Read the passwords locally from that file.

| Account | Secret variable | Access |
| --- | --- | --- |
| admin@example.test | DEMO_ADMIN | 1 · administration, products, stock, ranking, weighings and orders |
| operador@example.test | DEMO_OPERADOR | 2 · consumer registration, collection and fulfillment |
| consumidor@example.test | DEMO_CONSUMIDOR | 3 · personal account, catalog, cart and order history |
| parceiro@example.test | DEMO_PARCEIRO | 4 · partner portal features, weighing history and existing API order management |
| bruno@example.test | DEMO_BRUNO | 3 · second consumer for ownership and concurrency tests |

Only roles 1 and 2 can sign in to the operator portal. A consumer cannot change another account or finalize an order. The server checks role claims and record ownership independently of route guards.

## Try the exchange

Start with a fresh demo. Sign in as Marina in the consumer portal and as Caio in a separate operator session. Select **Plástico PET**, search for **Marina** and enter **5** kg. Confirm the weighing. Reload the consumer home page. The balance increases from 120 to 220 points. Order one **Garrafa térmica** for 150 points. The new balance is 70 and stock drops from 10 to 9. Select the order number in the operator list, choose **Entregue** and finish the order. Check **Meus pedidos** and the balance again.

## Design and data

The .NET 10 solution uses ASP.NET Core controllers, Domain services, DTO entities and Dapper repositories over MySqlConnector. Newtonsoft.Json preserves the existing wire format. `global.json` selects a stable .NET 10 SDK. MySQL 8.4 runs `db/01-schema.sql` and `db/02-demo.sql` when its data directory is empty. All identities are fictitious. The API initializes null demo passwords with BCrypt and copies missing JPEG files on startup. Photo sources are listed in [demo/photos.txt](demo/photos.txt).

The monthly ranking view reads uncancelled weighings. Available points equal valid credits less orders in states 1, 2 and 3. Status codes are 0 draft, 1 open, 2 legacy reversal, 3 delivered, 4 cancelled and 5 expired. Checkout reduces stock once. Cancellation and expiry restore it. The action filter shares a connection and transaction across repositories and commits only successful operations. A row lock on the draft status serializes mutations across API instances. This deliberately limits write throughput in the demo. Review lock granularity before scaling.

| HTTP contract under /api/v1 | Purpose |
| --- | --- |
| POST Autenticacao/login | Send email and senha. Use payload.accessToken as a Bearer token. |
| POST Cadastro/usuario, PUT Cadastro/usuario/atualizarCadastro | Register and complete an account |
| POST Pesagem/HistoricoPesagem | Send idUsuarioCliente, idReciclavel and peso. The server derives the operator and points. |
| GET Pontuacao/Saldo?idUsuario=3 | Read the available balance |
| GET Catalogo/produto/app | Read active rewards |
| POST Carrinho/enviarItemParaCarrinho | Send idUsuario, idProduto and quantidade |
| POST Carrinho/iniciarPedido?idUsuario=3 | Check out the current draft |
| GET Carrinho/obterTodosOsPedidos, POST Carrinho/finalizarPedido | Inspect orders and submit idPedido and pedidoStatus |
| GET Carrinho/historicoDePedido/3 | Read personal order history |

Inspect `success`, `payload` and `messages`. Business rejection can return a false payload with a warning. Errors include `errors` and the legacy `erro` alias. Authorization failures use HTTP 401 or 403.

## Configuration and safety

Compose maps `MYSQL_PASSWORD` to the application connection string and keeps `MYSQL_ROOT_PASSWORD` in the database service. The API reads `ConnectionStrings__BaseTremAmbiental`, `AppSettings__Secret`, `AppSettings__CaminhoFotos` and `PORTAL_URL`. For a standalone API supply these variables, initialize a private MySQL database with the schema, then run `dotnet run --project API.TrenAmbiental.WebApi`. Compose supplies the demo files and settings automatically.

With `Demo__Enabled=true`, mail stays in the API container under `/mail`. Use `docker compose exec api ls /mail` and open the appropriate .eml privately. First access and recovery send a 20-minute reset link. Changing the password invalidates existing links. Outside demo mode SMTP is opt-in via `Smtp__Host`, `Smtp__Port`, `Smtp__From`, `Smtp__User` and `Smtp__Password`. Without a host mail stays local.

Before any public release, rotate the historical SMTP, JWT and database credentials and review existing Git history, including removed Node diagnostic reports. Deleting a file from the working tree leaves earlier revisions intact. Never publish the local environment, mail, tokens or test database. Configure HTTPS and production secret storage separately.

## Verification

Use Node 22.23.2 for the browser and API tests. Run from this directory.

```sh
dotnet build -c Release
dotnet test -c Release
npm ci --prefix tests
(cd tests && npx playwright install chromium)
npm --prefix tests run portfolio
npm --prefix tests run integration
node --env-file=.env tests/first-access.mjs
```

The integration suite uses Bruno, including two simultaneous checkouts, stock and balance failures, cancellation, expiry and role boundaries. It creates historical orders and runs the expiry job. The first-access test registers a temporary example.test account and removes it afterwards. The Playwright script uses real sessions, checks the API and MySQL and writes desktop and mobile PNGs into both sibling repositories. It consumes the initial demo balance. Run these scripts only on disposable demo data.

Use `docker compose down` to stop while keeping data. To repeat the scenario without deleting existing volumes, stop the original stack and set `COMPOSE_PROJECT_NAME` to a new value for both Compose and test commands. Existing volumes retain passwords and uploads across rebuilds. Changing .env alone does not rotate them.

## Gallery

See the [operator journey](../trem.ambiental.operador.web/docs/portfolio/) and [consumer journey](../trem.ambiental.consumidor.web/docs/portfolio/) in the sibling checkouts.
