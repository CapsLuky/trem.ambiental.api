# Maintaining Trem Ambiental

Work from the API repository with the two web checkouts alongside it. Read [README.md](README.md) for environment setup, account variables, the route table and portfolio links. Use English for technical documentation and pt-BR for UI and business messages.

- Keep the .NET 10 WebApi → Domain → Data.Mysql dependency direction and shared DTOs. Extend migrations and demo fixtures together under db/. MySQL 8.4 executes these scripts only for a new volume.
- Keep /api/v1 verbs, JWT claims, BCrypt verification, enum numbers, JSON casing and both error keys compatible. Enforce identity and role checks at the HTTP boundary. Preserve partner capabilities. Avoid accepting client-calculated points or prices.
- Use scoped DatabaseSession for all Dapper calls. Make failures propagate through CustomResponse so changes roll back. Test concurrent requests, idempotent closing, cancellation, expiry, stock and points together. The balance and monthly ranking derive from persisted events.
- Keep .env private. Use ./init-demo.sh and docker compose up --build -d --wait for the four-service local stack. Never send demo email through SMTP. Do not log request URLs, credentials or recovery tokens.
- Run dotnet build -c Release and dotnet test -c Release. On a disposable stack use npm ci --prefix tests, npm --prefix tests run integration and node --env-file=.env tests/first-access.mjs. Install Chromium from tests/ with npx playwright install chromium before npm --prefix tests run portfolio. Check initial conditions and inspect each sibling docs/portfolio image before sharing.

## Product evolution

- Keep the forest green and lime identity, vector marks, Lucide icons, local photographs and pt-BR interaction text consistent across both portals. Use English for technical documentation and pt-BR for delivery reports.
- Preserve goal history and distinguish attainment, checkout and delivery. Recompute current progress and badges using valid records. Maintain JWT ownership and partner permissions. Keep the weighing UUID stable across retries.
- Keep the v1 gallery intact. Use a fresh disposable Compose project for the evolution and portfolio scripts, in that order. Check the six target viewport sizes, keyboard access, chart text, axe and Lighthouse. Inspect v2 screenshots for clipping and secrets.
- Apply db/03-evolution.sql once to existing v1 databases. Reserve db/02-demo.sql and db/04-demo.sql for disposable initialization. Test SQL changes against MySQL 8.4.
