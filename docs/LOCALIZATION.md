# Translation inventory and terminology

Both clients use the same nine JSON files in each locale. A Portuguese source phrase is the lookup key. If a file fails to load, the client renders readable source text and still substitutes variables. Keep the two locales in sync, including interpolation names. The UI must never translate personal names, email addresses, address values or arbitrary catalog entries as message keys.

| File | Content |
| --- | --- |
| common | Shared controls, profile labels, navigation, units and plural forms |
| authentication | Account access, recovery, password reset and validation hints |
| dashboard | Period comparisons, retention, activity, operations and chart descriptions |
| collections | Materials, weighing, confirmation and history |
| participants | Personal details, Brazilian postal addresses, registration and leaderboard |
| rewards | Catalog, product editing, inventory, availability and goal selection |
| orders | Cart, pickup, delivery, expiry, cancellation and spreadsheet labels |
| achievements | Goal progress, milestones, badges and personal impact |
| validation | Invalid input, access restrictions and failed requests |

## Product glossary

| Brazilian Portuguese | US English |
| --- | --- |
| Visão geral | Overview |
| Nova pesagem | Record a Collection |
| Materiais coletados | Materials Collected |
| Participantes ativos | Active Participants |
| Pontos distribuídos | Points Awarded |
| Recompensas | Rewards |
| Resgatar agora | Redeem Now |
| Meu impacto | My Impact |
| Meta atingida | Goal Achieved |
| Aguardando retirada / Em aberto | Ready for Pickup |
| Estoque crítico | Low Stock |
| Engajamento | Engagement |
| Conquistas | Achievements |
| Ranking mensal | Monthly leaderboard |

## Maintaining a translation

Keep the same source key in both JSON files and register each message in one context. Use the numeric status, role or period ID in application logic. Place reads that depend on the language in the view’s refresh callback. Keep writes, form initialization and event subscriptions outside that callback.

Add server messages to both [Portuguese](../API.TrenAmbiental.DTO/Messages.resx) and [English](../API.TrenAmbiental.DTO/Messages.en.resx) resources. Preserve the existing [notification codes](../API.TrenAmbiental.DTO/Messages.cs) and use numbered format arguments for names and quantities. HTTP clients should read the numeric order status and the notification code independently of translated labels.

The management catalog returns editable source and English fields. The consumer catalog resolves them at read time. Weighing and reporting queries localize material names. Order history reads the two names captured when the item was added. Never backfill arbitrary old orders from a current product name.

Run the unit suites and the disposable [browser verification](../README.md#bilingual-browser-verification) after editing resources. The localization test checks both dictionaries, placeholders, fallback, the API contract and language changes within an active session.
