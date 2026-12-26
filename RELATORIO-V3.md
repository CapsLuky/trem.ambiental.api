# Trem Ambiental 3.0 — Relatório de entrega

Validação local em 26 de dezembro de 2026. A branch `feature/internationalization` foi criada nos três repositórios a partir das respectivas branches `main`, conferidas com a origem. A validação ocorreu antes da integração dos PRs, sem deploy.

## Demonstração

Os dois portais oferecem inglês americano e português brasileiro. O seletor EN/PT funciona no login e no cabeçalho. A preferência salva prevalece sobre a lista de idiomas do navegador. Sem uma combinação compatível, o portal inicia em inglês. O logout preserva a escolha em cada origem. Clientes antigos da API sem `Accept-Language` continuam recebendo respostas em português.

| Ambiente local | Operador | Consumidor | API |
| --- | --- | --- | --- |
| trem-v3-english | [6300](http://localhost:6300) | [6301](http://localhost:6301) | [9380](http://localhost:9380/health) |
| trem-v3-brasil | [6400](http://localhost:6400) | [6401](http://localhost:6401) | [9480](http://localhost:9480/health) |

Os nomes dos projetos identificam os bancos independentes usados nos testes. É possível alternar o idioma em qualquer um deles. Os dois já contêm a jornada concluída. A demonstração v2 foi preservada. As contas e os nomes das variáveis de acesso estão no [README](README.md#run-the-local-demo). As senhas permanecem no arquivo local privado.

## Jornada de Marina

O Playwright realizou a mesma sequência nos dois idiomas, com conferência na API e no MySQL 8.4.

| Etapa | Inglês | Português |
| --- | --- | --- |
| Saldo inicial | 120 pontos | 120 pontos |
| Meta da garrafa térmica | 80% | 80% |
| Pesagem de PET | 5 kg | 5 kg |
| Crédito calculado pela API | 100 pontos | 100 pontos |
| Saldo antes do resgate | 220 pontos | 220 pontos |
| Resgate | 150 pontos | 150 pontos |
| Saldo final | 70 pontos | 70 pontos |
| Estoque final | 9 unidades | 9 unidades |
| Pedido nº 430 | Delivered | Entregue |

A troca de idioma no carrinho manteve o produto e o saldo. Os testes também cobriram a troca durante a pesagem, o filtro de período, a pesquisa, a navegação por teclado, a atualização do navegador, o logout e o novo login.

## Verificações

- 86 testes unitários aprovados, incluindo os 78 originais. Foram 42 no operador, 35 no consumidor e 9 na API.
- Builds de produção dos dois portais e compilação Release da API concluídos. O Angular mantém o aviso sobre o uso de Moment em CommonJS.
- 458 pares de mensagens por portal em nove contextos. Os testes verificaram paridade, interpolação, ausência de valores vazios e o comportamento quando um arquivo de tradução falha. A API verificou 128 recursos com códigos distintos.
- Traduções para 18 produtos e oito materiais. Testes de atualização administrativa, ausência de tradução e preservação do nome gravado no pedido.
- Permissões dos quatro perfis, propriedade dos dados, concorrência, repetição de pesagem, cancelamento, expiração e reposição de estoque aprovados.
- Recuperação e primeiro acesso validados com e-mails locais nos dois idiomas. Não houve envio por SMTP. As exportações XLSX foram abertas como arquivos ZIP para validar os cabeçalhos e os nomes dos arquivos.
- Nenhum erro de execução detectado nos fluxos auditados. O axe-core não apontou violações graves ou críticas nas páginas avaliadas em desktop. A verificação de largura não detectou transbordamento da página em 1920×1080, 1440×900, 1366×768, 768×1024, 390×844 e 360×800.
- As auditorias do npm e do NuGet não identificaram vulnerabilidades conhecidas nas dependências verificadas.

### Lighthouse

A primeira rodada do painel móvel ficou abaixo de 80. Após a ativação da compressão gzip dos arquivos estáticos nos dois servidores Nginx, a medição local apresentou os resultados abaixo. Os valores de desempenho variam com a carga da máquina.

| Idioma e tela | Desempenho desktop | Desempenho móvel | Acessibilidade desktop e móvel |
| --- | --- | --- | --- |
| Inglês, painel administrativo | 100 | 89 | 100 |
| Inglês, início do consumidor | 100 | 94 | 100 |
| Português, painel administrativo | 100 | 82 | 100 |
| Português, início do consumidor | 100 | 91 | 100 |

## Materiais e atualização

A [galeria em inglês](docs/portfolio/v3/en/) e a [galeria em português](docs/portfolio/v3/pt-BR/) contêm 51 capturas distintas cada, distribuídas pelos dois portais. Cada repositório contém as duas galerias completas e mantém as versões anteriores. Os três READMEs apresentam a evolução do produto. O [texto comercial](docs/FREELANCER.md) e o [inventário e glossário](docs/LOCALIZATION.md) estão em inglês.

Para uma base v2 existente, faça backup e aplique apenas [05-localization.sql](db/05-localization.sql) uma vez antes da atualização. O script [06-demo.sql](db/06-demo.sql) é exclusivo de bases descartáveis. Nenhuma migração foi aplicada aos ambientes anteriores.
