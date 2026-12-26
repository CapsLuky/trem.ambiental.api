# Trem Ambiental — Bilingual Recycling & Rewards Management Platform

## Short description

A full-stack recycling and rewards management platform that connects recycling operations, customer engagement and business analytics through a bilingual, responsive experience built with Angular, .NET and MySQL.

## Project description

How much more material does a participant need to recycle to earn a reward? Trem Ambiental answers that question on a phone and connects it to the work of a collection desk.

Marina starts with 120 points and chooses a 150-point insulated bottle. Her goal is 80% complete. A staff member records 5 kg of PET plastic. The server calculates a 100-point credit and updates the goal. Marina redeems the bottle, leaving 70 points in her account and nine bottles in stock. Staff confirm pickup. The management dashboard counts the order and delivery separately.

I built two responsive portals and a transactional API for this workflow. Participants can switch between US English and Brazilian Portuguese while filling out a form or reviewing a cart. Staff can add English catalog content, export localized spreadsheets and inspect the original order history after a product is renamed.

## Features

- Participant accounts, personal goals, recycling history and achievements
- Material selection, collection preview, server-calculated credits and cancellation
- Reward inventory, low stock alerts, checkout, pickup deadlines and delivery tracking
- Period comparisons, retention, participation frequency and goal conversion
- Four access levels with server-side authorization and ownership checks
- Keyboard-accessible language selection, localized email and text alternatives for charts

## Technology

Angular 22, TypeScript, Transloco, NG-ZORRO, Apache ECharts, ASP.NET Core 10, Dapper, MySQL 8.4, Docker Compose, Nginx, Playwright, axe-core and Lighthouse.

## Skills demonstrated

Full-stack development, multilingual UX, responsive design, API design, relational data modeling, transaction management, authentication, role-based access control, dashboard development, automated browser testing and accessibility testing.

## Suggested image sequence

1. [Operations dashboard](portfolio/v3/en/operador/10-dashboard.png)
2. [Personal goal on mobile](portfolio/v3/en/consumidor/10-meta-mobile.png)
3. [Collection and credit preview](portfolio/v3/en/operador/03-pesagem.png)
4. [Reward catalog](portfolio/v3/en/consumidor/04-catalogo.png)
5. [Delivered order](portfolio/v3/en/consumidor/08-entregue-mobile.png)
6. [Engagement analytics](portfolio/v3/en/operador/11-engajamento.png)

All accounts, orders and activity shown here come from a local demonstration dataset.
