![Trem Ambiental](docs/portfolio/marca.svg)

# Trem Ambiental — Bilingual Recycling & Rewards Management Platform

**Circular rewards API**

Trem Ambiental connects a weigh-in at a recycling desk to a personal reward and a measurable program outcome. Follow the same transaction from a mobile goal through inventory and delivery to the management dashboard.

![Administrator overview in English](docs/portfolio/v3/en/operador/10-dashboard.png)

| A personal goal at 80% | Rewards on mobile |
| --- | --- |
| <img src="docs/portfolio/v3/en/consumidor/10-meta-mobile.png" alt="Marina’s reward goal" width="285"> | <img src="docs/portfolio/v3/en/consumidor/04-catalogo-mobile.png" alt="Reward catalog and point prices" width="285"> |

[Engagement and reward conversion](docs/portfolio/v3/en/operador/11-engajamento.png) · [English gallery](docs/portfolio/v3/en/) · [Brazilian Portuguese gallery](docs/portfolio/v3/pt-BR/) · [Freelancer project profile](docs/FREELANCER.md)

[Translation inventory and glossary](docs/LOCALIZATION.md) · [Delivery report in Portuguese](RELATORIO-V3.md)

## Switching languages

Select **EN** or **PT** at sign-in or in the portal header. Try switching with a weight entered or a reward in your cart. The current route, form and session stay open. Each origin remembers its own choice after sign-out. Without a saved choice, the first supported browser language wins. Other languages default to US English.

The portals load common and validation messages at startup. Feature views request their own JSON files under `src/assets/i18n/{en,pt-BR}`. The shared language service updates Transloco 8.4.1, NG-ZORRO, chart labels, regional formats and the document language. The HTTP interceptor sends `Accept-Language` before and after sign-in. Views refresh localized data without resubmitting the action.

ASP.NET Core uses request localization, `IStringLocalizer` and paired resources. Clients that omit the header receive Brazilian Portuguese. Notifications include a stable `code`. Order lists include the numeric `pedidoStatus` alongside the display label. Dates follow the São Paulo operating calendar. Weights remain in kilograms and addresses use Brazilian postal codes.

Administrators maintain Portuguese source fields and optional English names and descriptions. Missing translations fall back to the original content. New order items capture both product names. Renaming a product leaves previous orders intact.

## From collection to pickup

```mermaid
flowchart LR
    A[Operator portal] -->|Weighing| N[Nginx]
    B[Consumer portal] -->|Goal and cart| N
    N -->|JWT| C[ASP.NET Core 10]
    C --> D[Domain services]
    D --> E[Dapper and MySqlConnector]
    E --> F[(MySQL 8.4)]
    F -->|Valid credits and orders| G[Progress and analytics]
    G --> A
    G --> B
```

A participant chooses a reward. At the desk an operator records weight. The API prices the material and updates goal history in the same transaction. Spending points on the selected item closes the goal at checkout. Delivery counts separately. Cancelling a weighing changes current progress and badges. Choosing a goal never holds stock or points.

The portals use Angular 22, NG-ZORRO 22, local Inter and Manrope fonts, Lucide icons and lazy Apache ECharts 6 visualizations with text alternatives. A same-origin proxy keeps API requests and product images on the portal host.

## Run the local demo

Place these three repositories side by side with their original directory names. Run the following commands in `trem.ambiental.api` with Docker Compose v2 or later, a POSIX shell and OpenSSL.

```sh
./init-demo.sh
docker compose up --build -d --wait
docker compose ps
```

Open [the operator portal](http://localhost:4200), [the consumer portal](http://localhost:4201) or [API health](http://localhost:8080/health). MySQL has no published port. Nginx serves both SPAs, forwards `/api/` and reads the same photo volume as the API. All published ports bind to loopback.

To run a second local demo alongside the default stack, export the following variables before starting Compose or running tests. Use the same variables to stop this project later.

```sh
export COMPOSE_PROJECT_NAME=trem-ambiental-v3 OP_PORT=5300 USER_PORT=5301 API_PORT=9381
docker compose up --build -d --wait
```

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

Start with a fresh demo. Sign in as Marina in the consumer portal and as Caio in a separate operator session. Open **Rewards** and choose **Set as goal** on the thermal bottle. Check the 80% progress. In **Record a Collection**, search for **Marina**, select **PET plastic** and enter **5** kg. Confirm the weighing. Reload the consumer home page. The balance increases from 120 to 220 points. Order one **Insulated bottle** for 150 points. The new balance is 70 and stock drops from 10 to 9. Select the order number in the operator list, choose **Delivered** and finish the order. Check **My Orders**, **My Impact** and the balance again. Return to **Engagement** as the administrator to check conversion and delivery.

## Design and data

The .NET 10 solution uses ASP.NET Core controllers, Domain services, DTO entities and Dapper repositories over MySqlConnector. Newtonsoft.Json preserves the existing wire format. `global.json` selects a stable .NET 10 SDK. MySQL 8.4 runs all six numbered SQL files in order when its data directory is empty. All identities are fictitious. The API initializes null demo passwords with BCrypt and copies missing JPEG files on startup. Photo sources are listed in [demo/photos.txt](demo/photos.txt).

The monthly ranking view reads uncancelled weighings. Available points equal valid credits less orders in states 1, 2 and 3. Status codes are 0 draft, 1 open, 2 legacy reversal, 3 delivered, 4 cancelled and 5 expired. Checkout reduces stock once. Cancellation and expiry restore it. The action filter shares a connection and transaction across repositories and commits only successful operations. A row lock on the draft status serializes mutations across API instances. This deliberately limits write throughput in the demo. Review lock granularity before scaling.

| HTTP contract under /api/v1 | Purpose |
| --- | --- |
| GET Dashboard/resumo, Dashboard/coletas | Staff period totals and time series. Stock is restricted to administrators. |
| GET Dashboard/engajamento, Dashboard/recompensas | Administrator retention, frequency, goals and units delivered |
| GET Impacto/meu, Conquistas/minhas | Authenticated consumer history and derived badges |
| GET Impacto/participantes/{id} | Participant details for desk staff |
| GET, PUT, DELETE Metas/atual | Read, choose with `{"idProduto":1}` or close the caller's goal |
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

## Bilingual browser verification

Use a new disposable Compose project for each language. Run from the API directory. The scripts require Chromium and `unzip`. They create orders, update stock and temporarily remove a demo translation to test fallback. Run the checks below once per project, starting with the English project. For the second run change `DEMO_LANGUAGE` to `pt-BR` and use a different project name and ports.

```sh
export COMPOSE_PROJECT_NAME=trem-v3-en OP_PORT=6100 USER_PORT=6101 API_PORT=9180
docker compose up --build -d --wait
# For the second run use a new volume and a separate origin
# export COMPOSE_PROJECT_NAME=trem-v3-pt OP_PORT=6200 USER_PORT=6201 API_PORT=9280
# docker compose up --build -d --wait
```


Use Node 22.23.2 for the browser and API tests. Run from this directory.

```sh
dotnet build -c Release
dotnet test -c Release
export DEMO_LANGUAGE=en-US
npm ci --prefix tests
(cd tests && npx playwright install chromium)
npm --prefix tests run evolution
npm --prefix tests run portfolio
npm --prefix tests run localization
npm --prefix tests run audit:ui
npm --prefix tests run lighthouse
npm --prefix tests run integration
node --env-file=.env tests/first-access.mjs
```

The integration suite uses Bruno, including two simultaneous checkouts, stock and balance failures, cancellation, expiry and role boundaries. It creates historical orders and runs the expiry job. The first-access test registers a temporary example.test account and removes it afterwards. The Playwright script uses real sessions, checks the API and MySQL and writes desktop and mobile PNGs into both sibling repositories. It consumes the initial demo balance. Run these scripts only on disposable demo data.

Use `docker compose down` to stop while keeping data. To repeat the scenario without deleting existing volumes, stop the original stack and set `COMPOSE_PROJECT_NAME` to a new value for both Compose and test commands. Existing volumes retain passwords and uploads across rebuilds. Changing .env alone does not rotate them.

## Upgrading an existing database

For v2 databases, back up and apply [05-localization.sql](db/05-localization.sql) once before starting v3. The new columns are nullable. Leave existing order names untouched. Only [06-demo.sql](db/06-demo.sql) populates fixture translations by ID and backfills matching historical items. Never run demo scripts against existing data.

```sh
docker compose exec -T mysql sh -c 'MYSQL_PWD="$MYSQL_PASSWORD" mysql -utrem trem' < db/05-localization.sql
```

### Earlier migration from v1


Back up the database and rehearse on a copy of the v1 schema. Apply [03-evolution.sql](db/03-evolution.sql) once before starting v2. MySQL DDL commits implicitly. Keep all demo scripts out of existing databases. Compose only initializes empty volumes. The relative-date generator uses stable numeric sequences and CRC32 for repeatable activity patterns. The fresh fixture contains 155 consumers, eight materials, 18 products with photos, 2,884 weighings, 333 orders and 230 goals. IDs 100 and above separate generated participants from Marina and Bruno.

```sh
docker compose exec -T mysql sh -c 'MYSQL_PWD="$MYSQL_PASSWORD" mysql -utrem trem' < db/03-evolution.sql
```

### Reporting semantics

- Send inclusive local dates as `?inicio=2026-01-01&fim=2026-01-31`. Windows use São Paulo dates and an exclusive next-day boundary. The comparison has the same number of days. No prior activity means there is no percentage baseline.
- Goal rows store creation, first attainment, closure reason and linked checkout. The `MetaEvento` view exposes these transitions. A unique expression index enforces one open goal. Current progress can fall after cancellation. Historical first attainment remains visible.
- Conversion counts goals first reached during the window and checked out by its end. A cancellation does not erase the checkout event. Delivered units use status 3 and closure time. The active count is a snapshot at the end of the window. Stock and open orders reflect the present.
- Retention compares previous calendar month participants with those returning in the final selected month through the end date. Frequency divides valid weighings by distinct participants. These figures describe behavior without proving causation.
- Pass a stable UUID as `operacao` when retrying a weighing. The server deduplicates per operator and returns the authoritative credit in `X-Pontos`. Older clients without an identifier retain the original boolean response.
- Run evolution before portfolio on a fresh fixture. The optional environment variables `OP_PORT`, `USER_PORT` and `DEMO_API` select alternate local ports for browser and HTTP tests. Keep Docker Compose pointed at the same disposable project.

## Three versions

| Release | What changed |
| --- | --- |
| [v1](docs/portfolio/v1/) | Collection recording and storefront |
| [v2](docs/portfolio/v2/) | Personal goals, badges and program reporting |
| [v3](docs/portfolio/v3/) | Live language switching across both portals, localized API responses, historical product names and bilingual exports |

![Engagement dashboard in English](docs/portfolio/v3/en/operador/11-engajamento.png)

### Earlier releases

The original experience focused on recording weight and browsing a store. Version 2 follows a personal target through collection, checkout and delivery. The management view compares participation and redemption across time.

| Original | Version 2 |
| --- | --- |
| ![Original](docs/portfolio/v1/03-pesagem.png) | ![Version 2](docs/portfolio/v2/11-engajamento.png) |

## Version 2 gallery

![Mobile goals](docs/portfolio/v2/10-meta-mobile.png)

![Achievements](docs/portfolio/v2/13-conquistas-mobile.png)

![Catalog](docs/portfolio/v2/04-catalogo.png)

[Original gallery](docs/portfolio/v1/) · [Version 2 desktop and mobile captures](docs/portfolio/v2/)
