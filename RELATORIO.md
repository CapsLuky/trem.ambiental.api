# Trem Ambiental 2.0 · Relatório de entrega

Validação local em 26 de dezembro de 2026. As alterações estão na branch `feature/product-evolution` dos três repositórios, sem commit, push, merge ou deploy. A branch `main` foi preservada.

## Demonstração para entrevista

O ambiente local `trem-ambiental-v2` usa portas alternativas para manter a demonstração anterior disponível. As contas e as variáveis das senhas estão no [guia da API](README.md). As senhas ficam no arquivo local privado `.env`. Use sessões de navegador separadas para administrador e operador.

1. Entre como administrador no [painel](http://localhost:5200/dashboard). Compare o período de 30 dias com o anterior e consulte os alertas.
2. Entre como Marina no [portal do consumidor](http://localhost:5201/home). Confira 8 kg e 120 pontos. Em **Recompensas**, escolha a garrafa térmica como meta. A meta chega a 80%. Faltam 30 pontos, equivalentes a 1,5 kg de PET.
3. Como operador, em **Nova pesagem**, procure Marina Costa, escolha Plástico PET e confirme 5 kg. A API credita 100 pontos.
4. Atualize **Início**. Confira 13 kg, 220 pontos e a meta atingida. Resgate uma garrafa por 150 pontos. O saldo passa a 70 e o estoque cai de 10 para 9.
5. Confirme a entrega em **Pedidos**. O estoque permanece em 9. Confira a medalha **Primeira recompensa** em **Meu impacto**.
6. Volte a **Engajamento** como administrador. A meta convertida registra o pedido do produto escolhido. A entrega é contabilizada à parte.

O Playwright executou essa jornada em uma base descartável e conferiu saldo e estoque pela API e pelo MySQL. A base de apresentação foi inicializada separadamente e ficou no estado anterior à primeira ação.

## Escopo técnico

- API .NET 10 com nove operações novas em /api/v1 e uma consulta de perfil para atendimento. As operações pessoais usam a identidade do JWT. O papel de administrador protege as análises gerenciais.
- A [migração](db/03-evolution.sql) preserva o histórico de metas por datas e motivo de encerramento. Um índice exclusivo permite uma meta aberta por usuário. A pesagem aceita um identificador de operação para evitar crédito duplicado em tentativas simultâneas.
- O saldo atual determina o progresso. O primeiro alcance fica no histórico mesmo quando uma pesagem posterior é cancelada. O cancelamento recalcula o progresso e as medalhas. Metas não reservam estoque ou saldo.
- [Dados reproduzíveis](db/04-demo.sql) com 155 consumidores, 8 materiais, 18 produtos com imagens locais geradas, 2.884 pesagens, 333 pedidos e 230 metas em 13 meses de calendário. As datas são relativas à inicialização.
- Os dois portais usam Angular 22, NG-ZORRO 22, Manrope, Inter, Lucide e ECharts carregado sob demanda. A migração para @angular/build abrange produção, servidor de desenvolvimento e Karma.
- As galerias dos portais mantêm a versão anterior em docs/portfolio/v1. A versão atual reúne [22 capturas do operador](../trem.ambiental.operador.web/docs/portfolio/v2/) e [23 do consumidor](../trem.ambiental.consumidor.web/docs/portfolio/v2/). A [seleção da API](docs/portfolio/v2/) contém cópias para visualização independente no GitHub.

## Resultados medidos

| Verificação | Resultado |
| --- | --- |
| Build Release da API | Aprovado, sem erros ou avisos |
| Builds Angular de produção e Docker Compose | Aprovados, quatro serviços saudáveis |
| Testes unitários | 78 de 78, com 5 xUnit, 40 do operador e 33 do consumidor |
| MySQL 8.4 | Integração, primeiro acesso, metas, autorização, concorrência, estoque, saldo, cancelamento e expiração aprovados |
| Conferência do painel | Peso, participantes distintos e créditos conferidos por SQL para 1, 7, 30, 90 e 365 dias. Janela sem movimento também verificada |
| Playwright | Jornada completa, permissões do parceiro, confirmação dupla, entrega e duas exportações XLSX aprovadas |
| axe-core e responsividade | 21 verificações de página com login, administrador, parceiro e consumidor. Zero violações graves ou críticas, erros de execução ou rolagem horizontal da página nos cenários avaliados |
| Dependências | npm audit sem vulnerabilidades nos dois portais e nos testes. NuGet sem vulnerabilidades conhecidas, incluindo transitivas |

| Tela autenticada | Desempenho desktop | Desempenho mobile | Acessibilidade desktop e mobile |
| --- | ---: | ---: | ---: |
| Painel administrativo | 100 | 88 | 100 |
| Início do consumidor | 100 | 92 | 100 |

O Lighthouse foi executado localmente em Chromium com a sessão autenticada preservada. Os valores representam uma rodada por combinação e podem variar com a máquina e a carga. A auditoria de interface usa axe-core em 1440 × 900 e verifica rolagem horizontal em 1920 × 1080, 1440 × 900, 1366 × 768, 768 × 1024, 390 × 844 e 360 × 800.

## Limites e manutenção

Os resultados automáticos não certificam conformidade integral com a WCAG 2.2 AA. Os testes de interface cobrem as rotas principais. Estados transitórios de todos os formulários e combinações de leitor de tela e navegador não foram auditados individualmente. Tabelas largas mantêm rolagem interna em dispositivos pequenos.

O build Angular ainda avisa sobre a dependência CommonJS do Moment. O Karma pode emitir avisos de tradução do seletor de datas do NG-ZORRO. A serialização das escritas mantém a consistência no ambiente de demonstração e limita a vazão sob carga. A validação não incluiu testes de carga.

Em um banco v1 existente, faça backup e aplique somente a migração 03 uma vez antes de iniciar a API atualizada. Os scripts de demonstração são exclusivos de volumes novos. A [documentação em inglês](README.md) detalha os comandos de execução e a interpretação dos indicadores.
