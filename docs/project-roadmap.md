# RockPedia — Roadmap Mestre

# RockPedia — quadro mestre de fases, entregas, percentuais e fila

> **Painel central do projeto.** Atualizado em 2026-12-20 a partir do estado do branch `master`, PRs merged, arquivos, migrations, endpoints, páginas e documentação do repositório. Percentuais são estimativas de conclusão de escopo funcional, não métricas automáticas de código. Itens em PR Draft não contam como entregues no master.

## Project autonomy and README synchronization

This project owns its scope, architecture, priorities, roadmap, acceptance criteria and releases independently. Other projects are integration partners, not governance authorities. Record cross-project dependencies as versioned contracts, risks and integration status; each owner validates its own deliverables with repository evidence. Contract changes require coordination, not unilateral changes to another project's priorities.

After each completed activity, update this roadmap and its tracking issue. Keep the master README's compact phase/percentage table and roadmap link synchronized with this document; do not duplicate task details there. Update the README through a PR, respecting branch protection. Percentages remain estimates, not production-readiness claims.

## Latest completed delivery

### RP-001.6 — Issue #79: reusable catalog pagination

**Status: Merged in master — PR #94; issue #79 closed.**

- Added reusable `CatalogPagination` and enabled navigation on Artists, Persons, Titles, Songs and Releases.
- Search starts again at page 1; applied search and genre filters remain stable while navigating; total count comes from the paged API response.
- PR exact-head CI run [50792405312](https://github.com/marcosbrandi/RockPedia/actions/runs/50792405312) passed. Squash merge `358350c5a825ac493a102fd290c1d80ff7ff6b11`.
- Post-merge master CI run [50793160964](https://github.com/marcosbrandi/RockPedia/actions/runs/50793160964) is pending. Browser/runtime validation remains pending; RP-001 remains open and phase/global estimates unchanged.

### RP-001.5 — Issue #78: Line-up and member periods

**Status: Merged in master — PR #92; issue #78 closed.**

- Administrative editing of Line-up and member periods delivered, with interval validation and no automatic template propagation.
- PR CI passed; squash merge `086bebfdd7d6bfdddeea452854f5b3df647528f`. Post-merge master CI [50777471522](https://github.com/marcosbrandi/RockPedia/actions/runs/50777471522) succeeded.
- RP-001 audit remains open; phase and global estimates unchanged. Runtime validation remains pending.

### RP-001.4 — Issue #77: bibliographic references for catalog entities

**Status: Merged in master — PR #90; issue #77 closed.**

- Adds the reusable `CatalogReference` resource linking a bibliographic `Source` to exactly one root catalog entity: Artist, Person, Title or Song. Persistence uses four nullable typed foreign keys with a database check constraint enforcing exactly one target; no persisted polymorphic `EntityType + EntityId` pair.
- Adds optional Note and Locator, soft deletion, optimistic concurrency (`xmin`), administrative CRUD/auditing and reusable MudBlazor References sections on the four entity detail pages.
- Keeps general bibliographic references distinct from `Evidence`, which continues to describe provenance for a specific catalog fact or relationship. References remain optional and do not block catalog CRUD or publication.
- Adds the `CatalogReferences` migration and application/API/infrastructure coverage for all four target types, authorization and visibility, active-link uniqueness, soft delete/reuse behavior, database constraints and audit records.
- PR CI run [50687902813](https://github.com/marcosbrandi/RockPedia/actions/runs/50687902813): `dotnet-test`, `dotnet-build` and `docker-build` passed. The test suite reported 286 passed, zero failed and zero skipped, including PostgreSQL-backed integration tests.
- Squash-merged to master as `b7a281acc7a9d47e21335a6a32c427dcda8c85f0`; issue #77 closed.
- Post-merge master CI run [50688320835](https://github.com/marcosbrandi/RockPedia/actions/runs/50688320835): `dotnet-test`, `dotnet-build` and `docker-build` all passed.

Delivery is incorporated in master and post-merge master CI is green. Phase percentages remain unchanged.

### RP-001.3 — Issue #76: administrative recovery and Evidence editing

**Status: Merged in master — PR #88; issue #76 closed.**

- Adds explicit Admin-only `includeDeleted` filters for Genre, Role, TitleType, PersonActivityType, ReleaseFormat, Source and Evidence, including Genre/Role aliases. Default listings continue to hide soft-deleted records.
- Adds deleted-record visibility and restore controls to the corresponding MudBlazor administration editors.
- Exposes Evidence Note/Locator editing and restoration from the Evidence section.
- Validates restore conflicts for canonical names, aliases and catalog codes; Evidence restoration requires its Source and target fact to be live.
- PR CI run [50677809561](https://github.com/marcosbrandi/RockPedia/actions/runs/50677809561): `dotnet-test`, `dotnet-build` and `docker-build` passed on head `5fcb1732e4a0bb7260ec86500903617a2937dce1`.
- Squash-merged to master as `257d6e2d8c102ef37f55ca54692849f8e3f830a0`; issue #76 closed automatically.
- Post-merge master CI run [50678145310](https://github.com/marcosbrandi/RockPedia/actions/runs/50678145310): `dotnet-test`, `dotnet-build` and `docker-build` all passed.
- Application, API and infrastructure tests cover deleted-record visibility, authorization boundaries, restore conflicts and Evidence lifecycle. No migration was required.

Delivery is incorporated in master and post-merge master CI is green. Phase percentages remain unchanged.

## 1. Resumo executivo

| Indicador | Estimativa | Leitura |
|---|---:|---|
| Escopo funcional do produto implementado no master | **~68%** | A maior parte do catálogo, consultas, UI administrativa, proveniência, imagens, ratings, coleção e dashboard base já existe. Faltam refinamentos do catálogo, integrações e fluxos operacionais. |
| Catálogo central (domínio + CRUD + consultas) | **~85%** | Núcleo amplo implementado; ainda é necessário auditar lacunas reais, especialmente localização geográfica e consistência final. |
| Preparação para execução local real | **~55%** | AppHost, Dockerfiles, PostgreSQL, health checks e CI existem; primeiro ciclo completo Aspire/browser/API/DB ainda não está comprovado. |
| Prontidão para produção | **~25%** | Auth-Gateway/roles reais, configuração operacional, topologia HML/PRD, segredos, key management e validação runtime ainda são gates. |
| Próxima atividade recomendada | **RP-001 — auditoria objetiva de fechamento do catálogo** | Não iniciar correções antes de identificar gaps concretos e evitar reimplementar o que já foi entregue. |

**Como interpretar os números:** percentuais arredondados, estimados por entregáveis de cada fase. O percentual global usa pesos por importância/escopo das fases e não é a média simples dos percentuais. Será recalibrado quando cada fase tiver critérios de aceite e subtarefas verificáveis. Não representa “percentual de código escrito”.

## 2. Fases do produto — progresso detalhado

### Fase 0 — Fundação técnica e arquitetura
<badge color="success">85% — majoritariamente implementada</badge>

**Entregue no master**
- .NET 11 / C# 15, Clean Architecture e Vertical Slices.
- Solução modular com Domain, Application, Infrastructure, API, Contracts/UI e AppHost.
- PostgreSQL + EF Core e migrations.
- Blazor WebAssembly + MudBlazor.
- Dockerfiles para API e Web; AppHost Aspire para orquestração de desenvolvimento.
- GitHub Actions com build, testes e Docker build.
- Padrão de auditoria de alterações e concorrência otimista em operações relevantes.
- Padrões de UI e referências visuais documentados (PRs #67–#69).
- Configuração Codespaces aprovada/merged como opção de workspace, sem alegar runtime validado.

**Pendente**
- Executar e registrar o primeiro ciclo completo Aspire: PostgreSQL saudável, API, Web, proxy same-origin, browser e persistência após restart.
- Confirmar a composição definitiva do PostgreSQL e usuários isolados conforme arquitetura compartilhada.
- Resolver os pontos de integração operacional com os serviços externos na fase de segurança/operação.

**Critério para 100%:** runtime local validado com evidência, persistência e fluxos principais testados; não basta CI compilar imagens.

### Fase 1 — Catálogo principal e CRUD administrativo
<badge color="success">85% — núcleo amplo implementado; fechamento pendente</badge>

**Entregue no master**
- Entidades e persistência para Artist, Person, Title, Song, TitleSong, TitleType, Release, ReleaseFormat/Medium, Recording/RecordingVersion e estruturas de créditos/membership/Line-up.
- CRUD administrativo e páginas/editoras MudBlazor para Artist, Person, Title, Song, Release, Recording, Title Types, Release Formats e Sources.
- Estados de publicação e leitura administrativa de registros Draft/Archived.
- Créditos de Person em Title e Song, com papéis explícitos.
- Artist membership e Line-ups, com datas e papéis.
- Associação explícita opcional de Title a um único Line-up, com validação de Artist compatível.
- Merge de registros com prévia/redirect e preservação de referências.
- Regras de domínio, auditoria e testes de integração em slices relevantes.
- Histórico de implementação inclui PRs #10–#18, #20–#21, #25, #45 e #48.

**Pendente / precisa auditoria**
- Verificar lacunas entre decisões finais do Documento da Verdade e implementação efetiva.
- Rever consistência de relações e regras de publicação/arquivamento, incluindo casos de borda.
- Confirmar se todos os campos e relações definidos para o domínio estão expostos nas telas administrativas.
- Localização de Artist/Person por país/região/cidade não aparece como catálogo geográfico implementado no master; precisa de definição e implementação própria.
- Não presumir que a auditoria significa reconstruir CRUDs já existentes.

**Critério para 100%:** checklist de entidades/relações/invariantes aprovado, CRUD administrativo completo e testes cobrindo as regras essenciais.

### Fase 2 — Fontes, evidências e dados de referência
<badge color="success">80% — proveniência implementada; geografia pendente</badge>

**Entregue no master**
- Entidades Source e Evidence, persistência, migration, endpoints e telas administrativas.
- Referências e evidências opcionais associadas a fatos catalográficos, com áreas de referências/evidências nas telas.
- Modelo de proveniência e critérios documentados; manutenção manual não é bloqueada pela ausência de evidência.
- PR #22 implementou Sources/Evidence.

**Pendente**
- Revisar se os vínculos de evidência cobrem todos os fatos/relacionamentos que exigem rastreabilidade.
- Melhorar/confirmar experiência de consulta e edição de evidências nos casos de créditos, membership e datas.
- Criar/normalizar Country, Region e City conforme decisão de domínio, especialmente nascimento/falecimento e origem, com migração, API, UI e dados de referência.
- Definir importação/manutenção do catálogo geográfico e política de aliases/nomes históricos.

**Critério para 100%:** cobertura de proveniência validada e dados geográficos normalizados nas entidades aplicáveis.

### Fase 3 — Imagens e mídia
<badge color="success">90% — funcionalidade principal implementada</badge>

**Entregue no master**
- Entidade CatalogImage, armazenamento em disco local por identidade da entidade, metadados e endpoints.
- Imagem principal para Artist, Person e Title.
- Galeria com múltiplas imagens, ordenação e legendas.
- Componentes de exibição e edição MudBlazor.
- Validações e testes de storage/handlers.
- PRs #24 e #30.

**Pendente**
- Validar runtime real de upload/download e persistência no ambiente Aspire.
- Confirmar política de backup, retenção e operação para armazenamento em HML/PRD.
- Confirmar o fluxo final de imagens sugeridas por ingestão/agent e aprovação administrativa, sem confundir isso com o CRUD manual já entregue.

**Critério para 100%:** upload, leitura, ordenação, substituição e persistência validados em runtime; política de operação documentada.

### Fase 4 — Consulta, busca e navegação
<badge color="success">90% — recursos centrais implementados</badge>

**Entregue no master**
- Listas e detalhes para entidades centrais, com filtros e paginação conforme cada slice.
- Busca global server-side de Artist, Person, Title e Song, incluindo aliases e regras de visibilidade — PR #53.
- Artist Discography e Songbook — PR #39.
- Person Discography e Songbook — PR #45.
- Line-up Discography e Songbook — PR #48.
- Paginação independente e server-side para as consultas acima.
- Filtros multi-genre no Dashboard e rankings — PR #56.
- Regras para canonical Song, deduplicação, créditos explícitos e contexto de aparições em Titles.

**Pendente**
- Auditoria de consistência entre filtros, paginação, ordenação e links de navegação em todas as telas.
- Revisão de UX e validação visual/runtime; CI não substitui teste no browser.
- Corrigir apenas gaps comprovados pela auditoria.

**Critério para 100%:** fluxos de busca e navegação validados no browser, com critérios de aceite e regressões cobertas.

### Fase 5 — Coleção, ratings e participação do usuário
<badge color="success">75% — ratings e coleção implementados; acesso real e comunidade ainda têm gates</badge>

**Entregue no master**
- Rating de Title e Song como identidades independentes, nota inteira 1–5.
- Coleção pessoal de Titles, com página de consulta/manutenção.
- Comentários comunitários e componentes de interação na base do produto.
- Top 10 de Artist/Title/Song, médias e contagem de votos.
- Configuração administrativa de limites de votação e preview de rankings.
- PRs #19 e #62; funcionalidades de ranking e filtros complementadas por #56.

**Pendente**
- Validar experiência completa com identidade real, porque Auth-Gateway e autorização por usuário ainda não estão integrados.
- Auditar observações privadas da coleção e regras de propriedade do usuário.
- Validar que User só altera seus dados pessoais e nunca o catálogo compartilhado.
- Comentários/denúncias e moderação têm trabalho adicional na PR #65, mas essa PR está estacionada e não integra o master.

**Critério para 100%:** fluxos pessoais validados com identidade/roles reais, isolamento por usuário e regras de autorização testadas.

### Fase 6 — Dashboard e estatísticas
<badge color="success">80% — dashboard funcional existente; redesign adiado</badge>

**Entregue no master**
- Dashboard com agregações server-side e rankings — PR #23.
- Atualização em tempo real via SignalR — PR #29.
- Filtros multi-genre e opções OR/AND/incluir subgêneros — PR #56.
- Rankings de Artist, Title e Song e configuração de thresholds — PR #62.

**Pendente / decisão de prioridade**
- Redesign visual adicional, componente de dashboard e perfil conforme Issue #66.
- Validação visual/runtime com dados reais.
- Ajustes de indicadores e drill-down conforme evolução do catálogo.

**Importante:** não é correto dizer que o Dashboard ainda não existe. A base funcional está no master. O redesign da Issue #66 está adiado por decisão do responsável.

### Fase 7 — Ingestão inteligente e agentes
<badge color="warning">45% — fundação técnica existe; fluxo governado incompleto</badge>

**Entregue no master**
- Definições de agentes em Markdown versionadas no repositório.
- Tela administrativa de Agents.
- Arquivos de pesquisa de Artist, Person, Song e Title.
- Botão/fluxo inicial de ingestão com retorno para revisão.
- Estrutura de Source/Evidence que pode sustentar a proveniência das propostas.
- PRs #27 e #28.

**Pendente**
- Fechar workflow completo e auditável de critérios → pesquisa → resolução de identidade/duplicidade → validação → proposta → aprovação → promoção transacional.
- Garantir evidência por afirmação, conflitos explícitos, idempotência e concorrência.
- Integrar e validar a execução real via AI-Gateway.
- Ampliar ingestão de Artist/Person e, depois, Titles/Songs/créditos conforme critérios específicos.
- Garantir que agentes nunca gravem diretamente no catálogo sem aprovação administrativa.

**Dependência:** a implementação avançada só deve avançar depois do fechamento do CRUD e domínio convencional, conforme decisão registrada. A existência da tela e do botão não significa que o workflow RockCatalog-inspired esteja completo.

### Fase 8 — Integrações externas
<badge color="warning">10% — definições e fronteiras documentadas; integração funcional pendente</badge>

**Auth-Gateway**
- Decisão arquitetural e contrato de integração documentados.
- Ainda falta integração runtime, validação de tokens/issuer/subject, mapeamento local e roles Admin/User/Visitor.

**MusicHub**
- Projeto independente e escopo aprovados: descoberta determinística de provedores e links externos por Song.
- RockPedia mantém o catálogo canônico e apresenta ícones/links dos provedores.
- Ainda falta contrato consumidor, associação de IDs externos e UI no RockPedia.
- Não incluir playlists, OAuth de usuário, bibliotecas pessoais ou playback no escopo do MusicHub.

**AI-Gateway**
- Serviço independente que fornece capacidades de IA aos agentes específicos do RockPedia.
- A integração runtime e orquestração ainda precisam ser concluídas.

**Sentinel**
- Direção futura documentada: monitoramento de Title e Release.
- Contrato, sincronização, webhooks, UI e integração ainda não implementados.

### Fase 9 — Segurança, runtime e produção
<badge color="danger">25% — principal gate de disponibilização</badge>

**Entregue**
- CI de build, testes e construção das imagens Docker.
- Health endpoints e scaffold Docker/Aspire.
- Auditoria de alterações e logs de acesso/telas administrativas.
- Política documentada de não usar o scaffold Development como configuração de produção.

**Pendente**
- Integração Auth-Gateway e autorização real por roles/ownership.
- Runtime completo validado em ambiente local.
- Gestão de secrets, Data Protection/key ring durável e compartilhado quando aplicável.
- Definição conjunta de HML/PRD, domínio, TLS, proxy, registry, CI/CD e observabilidade.
- Estratégia de backups, migrations controladas e recuperação.
- Testes E2E/browser e revisão de segurança operacional.
- Nenhuma implantação de produção é presumida ou autorizada.

## 3. Fila priorizada de atividades

| Ordem | ID | Atividade | Fase | Status | Estimativa de esforço |
|---:|---|---|---:|---|---|
| 1 | RP-001 | Auditoria de fechamento do domínio/CRUD: matriz entidade × campos × relações × regras × API × UI × testes | 1 | Em andamento | Média |
| 2 | RP-002 | Normalização geográfica Country/Region/City para Artist/Person e dados biográficos | 2 | Pendente | Média |
| 3 | RP-003 | Fechar gaps de Sources/Evidence e vínculos a fatos/relacionamentos | 2 | Parcial | Média |
| 4 | RP-004 | Validação runtime de imagens/galeria e política de armazenamento | 3 | Parcial | Pequena/média |
| 5 | RP-005 | Auditoria browser de busca, filtros, detalhes, Discography e Songbook | 4 | Parcial | Média |
| 6 | RP-006 | Auditoria da Collection e isolamento de dados pessoais | 5 | Parcial | Média |
| 7 | RP-007 | Contrato RockPedia–MusicHub: IDs externos, consulta e links dos provedores | 8 | Na fila | Média |
| 8 | RP-008 | Fechamento do workflow de ingestão e integração AI-Gateway | 7 | Parcial / condicionado | Grande |
| 9 | RP-009 | Integração Auth-Gateway e autorização real | 9 | Pendente | Grande |
| 10 | RP-010 | Runtime integrado e preparação HML/PRD com arquitetura compartilhada | 9 | Pendente | Grande |
| 11 | RP-011 | Integração futura com Sentinel para Title/Release | 8 | Planejamento | Grande |
| 12 | RP-012 | Redesign visual do Dashboard — Issue #66 | 6 | Adiado | Média |

A ordem acima é a proposta atual. Você pode reordenar por ID, mover atividades para outra fase ou inserir novas entregas.

## 4. Trabalho estacionado ou adiado — não contabilizar como fila ativa

| Item | Estado | Observação |
|---|---|---|
| PR #65 — comentários e denúncias | **Estacionada / Draft / não merged** | Implementação e CI existem na branch da PR, mas não contam como entregues no master. Não retomar sem nova prioridade explícita. |
| Issue #71 — conclusão de moderação | **Backlog / sem execução ativa** | Relacionada à PR #65. Preservar pendências, não puxar para a fila principal. |
| Issue #66 — redesign do Dashboard | **Adiada** | Dashboard funcional já existe; somente a evolução visual adicional está adiada. |
| Codespaces runtime | **Adiado para validação pontual** | Configuração/documentação existe; não afirmar que ambiente foi executado com sucesso. |

## 5. Entregas relevantes já incorporadas ao master

| PR | Entrega | Situação |
|---:|---|---|
| #10–#14 | Domínio, persistência, use cases e API inicial do catálogo | Merged |
| #15–#18 | Person/credits, genres, releases/recordings e UI CRUD | Merged |
| #19 | Ratings, coleção pessoal e comentários — base inicial | Merged |
| #20–#22 | Leituras administrativas, campos descritivos e Sources/Evidence | Merged |
| #23 | Dashboard com agregações server-side | Merged |
| #24–#26 | Imagens, merge de registros, auditoria e logs de acesso | Merged |
| #27–#28 | Definições de agentes e ingestão inicial com revisão | Merged |
| #29–#30 | Dashboard ao vivo e galeria de imagens | Merged |
| #39, #45, #48 | Discography/Songbook de Artist, Person e Line-up | Merged |
| #53 | Busca global de catálogo | Merged |
| #56 | Filtros multi-genre no Dashboard | Merged |
| #62 | Song ratings e configurações de ranking | Merged |
| #64 | Configuração Codespaces | Merged |
| #67–#69 | Padrão e referências de UI MudBlazor | Merged |

PRs documentais não devem ser confundidas com novas features de produto. PR #65 permanece Draft e não está na tabela de entregas incorporadas.

## 6. Regras de medição e governança

1. Percentual só aumenta quando um entregável verificável é concluído; documentação ou CI de build isoladamente não fecha funcionalidade.
2. Funcionalidade em PR aberta/Draft não conta como concluída no master.
3. Cada atividade deve ter critérios de aceite e evidência: merge, testes, CI no SHA exato e, quando aplicável, runtime/browser.
4. **Build verde não significa runtime validado.** Runtime local não significa prontidão de produção.
5. Uma atividade principal por vez; não abrir frentes paralelas sem necessidade.
6. Não retomar PR #65 nem Issue #71 sem nova priorização explícita.
7. Não executar redesign do Dashboard (#66) enquanto estiver adiado.
8. Nenhum merge, deploy, migração de produção ou alteração em Auth-Gateway, AI-Gateway, MusicHub ou Sentinel é autorizado por este quadro.
9. Ao concluir ou reordenar uma atividade, atualizar este Issue antes de iniciar a seguinte.

## 7. Como alterar a fila

Basta orientar em linguagem natural:
- “RP-007 passa para a primeira posição.”
- “Quero concluir a geografia antes de fechar o catálogo.”
- “Adie a integração Sentinel.”
- “Aumente a prioridade da ingestão inteligente.”
- “Divida RP-001 em etapas menores.”

O quadro será atualizado e passará a ser a referência para os próximos passos.

## 8. Referências

- Repositório: https://github.com/marcosbrandi/RockPedia
- Memória do projeto: `PROJECT_MEMORY.md`
- Documento da Verdade: `docs/architecture/domain-closure-proposal.md`
- Arquitetura: `docs/architecture/target-architecture.md`
- Ingestão: `docs/architecture/intelligent-catalog-ingestion.md`
- Fontes e evidências: `docs/architecture/source-evidence-model.md`
- Desenvolvimento local: `docs/development/docker-aspire.md`
- PR #65: https://github.com/marcosbrandi/RockPedia/pull/65
- Issue #66: https://github.com/marcosbrandi/RockPedia/issues/66
- Issue #71: https://github.com/marcosbrandi/RockPedia/issues/71


---

## Histórico de atualização

- 2026-12-19: versão inicial consolidada a partir da Issue #72. Próxima atividade proposta: RP-001. Percentuais são estimativas iniciais e devem ser recalibrados com critérios de aceite e evidências.

- 2026-12-20: RP-001 iniciada; matriz preliminar em [catalog-closure-audit.md](architecture/catalog-closure-audit.md). Auditoria estática parcial, sem validação runtime; demais verificações pendentes.

- 2026-12-20: RP-001, passagem estática adicional: identificado gap no fluxo de criação atômica de solo Artist + Person; paginação de Artists e ausência de tipo em Artist sob avaliação. Invariantes de Recording parcialmente verificadas no código. Auditoria segue em andamento; sem alteração de percentuais.

### RP-001 — atualização da auditoria de associações

Leitura estática adicional registrada em [auditoria do catálogo](architecture/catalog-closure-audit.md). Confirmados o vínculo opcional Title–LineUp com validação de Artist, e operações de TitleSong para posição, exclusão lógica e restauração. Ainda verificar índices EF, testes e editores, além da decisão vigente sobre atribuição de Song. Não houve execução de testes; percentuais mantidos até fechamento da auditoria. RP-001 permanece em andamento.

### RP-001 — persistência e atribuição

A auditoria confirmou índices parciais de unicidade de TitleSong, membros, papéis e créditos, e restrições de posição. Song sem Artist próprio é coerente com o modelo vigente de composição canônica. Resta verificar editores, cobertura de testes e restauração com conflito. Ver [auditoria](architecture/catalog-closure-audit.md). Sem execução de testes; percentuais mantidos.


### RP-001 — passagem 6 (2026-12-20)
A auditoria da tracklist confirmou os controles de edição e os índices únicos parciais no PostgreSQL. A cobertura localizada, porém, é insuficiente para provar os casos de duplicidade, colisão de posição, exclusão lógica e restauração: o teste de fluxo usa EF Core InMemory, que não executa as constraints relacionais, e o teste de metadados apenas inspeciona o modelo. O tratamento de SQLSTATE 23505 existe no UnitOfWork, mas não foi encontrada evidência de teste PostgreSQL para ele. Registrar cobertura relacional como gap da RP-001; sem alterar percentuais ou iniciar RP-002.


### RP-001 — passagem 7 (2026-12-20)
O editor de Artist cobre a manutenção de Line-ups, membros e múltiplos papéis; Person DefaultRoles também tem UI e teste dedicado, mantendo corretamente o caráter de sugestão. Foram observados controles de criação/renomeação/diferenciador de Line-up e adição/exclusão/restauração de membro, mas não controles visíveis para editar períodos já cadastrados. Isso é gap de UI a confirmar contra outros fluxos. O teste de créditos cobre membership duplicado, papéis incompatíveis, Title/Song credits e auditoria, mas usa InMemory e não valida constraints PostgreSQL. O registro de decisões exige criação atômica Person + solo Artist, ausente no fluxo CRUD examinado. “Artist type” continua pendente de esclarecimento: o registro descreve banda/solo/projeto como identidades, mas não fecha claramente um campo persistido Type; nenhuma alteração será inferida.


### RP-001 — passagem 8 (2026-12-20)
O editor Person cobre os campos biográficos, aliases, vínculo com Artist existente, períodos de atividade e múltiplos DefaultRoles. Continua ausente o checkbox para criação atômica Person + solo Artist exigido pela decisão aprovada. A normalização de localização permanece RP-002. Foi ampliado o achado de paginação: páginas e editores de Artists, Persons, Titles, Songs e Releases consultam sempre page=1&pageSize=50, sem navegação de página nos arquivos examinados. Tratar como correção transversal/reutilizável de UX, confirmar no browser. RP-001 segue aberta e sem alteração de percentuais.


### RP-001 — passagem 9 (2026-12-20)
A revisão estática de Release/Recording confirmou aderência ao modelo aprovado e boa cobertura de regras no teste de fluxo, mas esse teste usa EF Core InMemory e não prova constraints PostgreSQL nem cenários de restauração. Foram identificados dois defeitos de UI no ReleasesEditor: possível perda de preenchimento da data ao selecionar Release (referência do componente antes da renderização) e ausência de pré-seleção da Song ao editar Track, obrigando recarregar versões manualmente. Ambos registrados como correções candidatas, ainda sem alteração de código. RP-001 permanece aberta.


### RP-001 — passagem 10 (2026-12-20)
Revisados os editores Title e Song: CRUD, lifecycle/merge, créditos, gêneros, imagem e tracklist estão cobertos; Title respeita o vínculo com exatamente um Artist e aguarda render para preencher a data. Nenhuma nova divergência de domínio foi encontrada. Registrado N+1 no editor Title ao carregar nome de cada Song da tracklist em chamadas sequenciais; melhoria de eficiência, não bloqueio funcional. Permanecem os gaps de paginação, testes PostgreSQL/restore e bugs no ReleasesEditor. Ainda falta consolidar endpoints/contratos e áreas transversais antes de fechar RP-001.


### RP-001 — passagem 11 (2026-12-20)
A revisão de Source/Evidence encontrou implementação já existente (entities/migration/API/UI) com FKs tipadas para cinco fatos, mas a documentação source-evidence-model.md está desatualizada. Há falhas de visibilidade Admin: SourcesEditor e EvidenceSection não enviam includeUnpublished=true, então leem como Visitor em Development e ocultam fontes inativas/evidências ligadas a fatos não publicados. A UI de Evidence não permite editar Note/Locator nem restaurar links. Falta ainda a bibliografia geral prevista para Artist, Person, Title e Song; Evidence de uma afirmação não substitui referência geral da entidade. Registrar reconciliação documental e gaps na fila RP-001.


### RP-001 — passagem 12 (2026-12-20)
Imagens: upload múltiplo, metadados, ordenação, primary e soft-delete estão implementados. Identificado gap consistente de visibilidade: PrimaryImage, PrimaryImageEditor e ImageGallery não enviam includeUnpublished=true nas consultas de metadata/gallery, embora as URLs de conteúdo o façam; Admin não visualiza imagens de entidades Draft/Archived em Development. RecordHistory e explorer/access-log endpoints são Development-only/Admin; não há problema de permissão identificado nessa leitura. Auditoria e roadmap atualizados; RP-001 permanece aberta.


### RP-001 — passagem 13 (2026-12-20)
Auditoria dos catálogos auxiliares: Gêneros, Roles, TitleTypes e PersonActivityTypes têm operações de soft-delete/restauração no editor, mas seus stores sempre excluem `IsDeleted` das listagens, inclusive para Admin. Assim, o botão Restore existe, porém não há como localizar na UI o registro já excluído. Registrar correção transversal: criar visualização administrativa de excluídos ou endpoint de recuperação, mantendo removidos ocultos ao público. ReleaseFormats tem editor CRUD equivalente, mas o comportamento do store ainda precisa de confirmação. Sem execução de testes, sem alteração de código e sem mudança de percentuais. Ver [auditoria RP-001](architecture/catalog-closure-audit.md).



### RP-001 — passagem 14 (2026-12-20)
Confirmação final do catálogo auxiliar: ReleaseFormat também filtra `IsDeleted` em sua listagem administrativa. O gap de recuperação aplica-se aos cinco catálogos Genre, Role, TitleType, PersonActivityType e ReleaseFormat. O `CatalogApiClient` já injeta `includeUnpublished=true` para Admin, então não classificar a ausência explícita do parâmetro nos editores como falha; o problema é que os stores nunca incluem linhas soft-deleted. Aliases de Genre/Role apresentam a mesma limitação de recuperação. Propor uma solução transversal de consulta/restauração administrativa e testes de regressão. Sem código alterado, testes executados ou mudança de percentuais. Ver [auditoria RP-001](architecture/catalog-closure-audit.md).


### RP-001 — passagem 15 (2026-12-20)
Revisão da premissa de visibilidade: `CatalogApiClient` injeta automaticamente `includeUnpublished=true` para Admin nas leituras de Sources, Evidence e imagens (GetListAsync/GetAsync/TryGetAsync). Portanto, os supostos bugs de visibilidade registrados nas passagens 11 e 12 não se confirmam e foram retirados do backlog de bugs. Permanecem as lacunas independentes: documentação Source/Evidence desatualizada, bibliografia geral ausente e UI de Evidence sem edição/restauração (sujeitas a revisão específica). Auditoria e roadmap registram a correção; sem alteração de código, testes executados ou mudança de percentuais.


### RP-001 — passagem 16 (2026-12-20)
Source/Evidence: Source também não pode ser restaurada pela UI após soft-delete, pois `SourceStore.ListSourcesAsync` filtra `IsDeleted`; Evidence removida não aparece na listagem do alvo. A API já oferece update e restore de Evidence, mas `EvidenceSection` só adiciona/exclui, sem editar Note/Locator ou restaurar. Não foram encontrados tabs de bibliografia geral em Artist/Person/Title/Song; Evidence de relações não substitui References genéricas da entidade. `source-evidence-model.md` está materialmente desatualizado e precisa refletir a implementação existente. Registrados quatro itens no backlog RP-001. Sem código alterado/testes executados/percentual alterado.


### RP-001 — passagem 17: backlog consolidado (2026-12-20)
A auditoria estática dos fluxos centrais e catálogos auxiliares foi consolidada em [catalog-closure-audit.md](architecture/catalog-closure-audit.md). Prioridades propostas: fluxo atômico Person + solo Artist; dois bugs em ReleasesEditor; recuperação administrativa de soft-deleted nos catálogos e Source/Evidence; edição/restauração de Evidence; References bibliográficas gerais; edição de períodos de Line-up/membros; paginação reutilizável; testes com PostgreSQL real. Artist Type permanece decisão de domínio aberta e geografia segue RP-002. A documentação Source/Evidence foi reconciliada com a implementação existente. RP-001 continua em andamento; sem testes/runtime executados e sem alteração dos percentuais.


### RP-001 — fila executável (2026-12-20)
A auditoria foi desdobrada em issues independentes, com escopo e critérios de aceite:

- [#74 — Person + Artist solo](https://github.com/marcosbrandi/Rockpedia/issues/74)
- [#75 — Release e Track](https://github.com/marcosbrandi/Rockpedia/issues/75)
- [#76 — Recuperação de catálogos e Evidence](https://github.com/marcosbrandi/Rockpedia/issues/76)
- [#77 — Referências bibliográficas](https://github.com/marcosbrandi/Rockpedia/issues/77)
- [#78 — Períodos de Line-up](https://github.com/marcosbrandi/Rockpedia/issues/78)
- [#79 — Paginação](https://github.com/marcosbrandi/Rockpedia/issues/79)
- [#80 — Integração PostgreSQL](https://github.com/marcosbrandi/Rockpedia/issues/80)
- [#81 — Ciclo de vida e aliases](https://github.com/marcosbrandi/Rockpedia/issues/81)
- [#82 — Performance da tracklist](https://github.com/marcosbrandi/Rockpedia/issues/82)
- [#83 — Decisão Artist Type](https://github.com/marcosbrandi/Rockpedia/issues/83)

Priorizar #74–#77; confirmar #78 antes de implementar; #79–#81 na sequência. #82 depende de medição; #83 é decisão de domínio. RP-002 (geografia) permanece separado. Sem implementação ou validação runtime nesta passagem; percentuais inalterados.


### RP-001.1 — #74 (2026-12-20)
Implementação em `feature/74-person-solo-artist`, merged em `master` pelo PR #84 (squash commit `123dce72e6a624133ab64b36c3ea419b199b4fec`). Criação de Person e Artist solo em uma única unidade de trabalho, com dois eventos de auditoria encadeados; editor oferece opção Solo artist e nome artístico, mantendo o vínculo com Artist existente. Testes de aplicação, persistência e rollback com PostgreSQL 17 real. CI do head final `d1f6d5f6d2dfe344c2923fb8395fc18a1aed99b6` aprovada nos três jobs: `dotnet-test`, `dotnet-build` e `docker-build` (run 50674523579). Issue #74 fechada automaticamente pelo merge. Percentuais globais e de fase mantidos, pois a entrega isolada não justifica recalibração sem reavaliar os critérios da fase.


### RP-001.2 — #75 (2026-12-20)
Correções incorporadas em `master` pelo PR #86 (squash commit `3b58040233e771108fda8c249fe69d815191ec5b`). O editor de Release inicializa a data a partir do registro selecionado; o editor de Track preenche a Song e carrega suas RecordingVersions antes de selecionar a versão existente, limpando/recarregando as opções quando a Song muda. CI do head final `2429737023b394491756e44c080c7946e468e1ca` aprovada nos três jobs: `dotnet-test`, `dotnet-build` e `docker-build` (run 50675569247). Issue #75 fechada automaticamente pelo merge. CI pós-merge da master em execução no run 50675824988; validar antes de marcar a entrega como integralmente confirmada na master. Percentuais globais e de fase mantidos.


### RP-001.4 — #77 (2026-12-20)
Referências bibliográficas gerais incorporadas à `master` pelo PR #90 (squash commit `b7a281acc7a9d47e21335a6a32c427dcda8c85f0`). `CatalogReference` vincula `Source` a exatamente um Artist, Person, Title ou Song por quatro FKs tipadas e check constraint; inclui Note/Locator opcionais, soft delete, concorrência otimista, CRUD administrativo auditado e componente References reutilizado nas quatro páginas de detalhe. Mantida a distinção entre referência bibliográfica geral e `Evidence` de fatos/relacionamentos. Migration `CatalogReferences` adicionada. CI do PR run [50687902813](https://github.com/marcosbrandi/RockPedia/actions/runs/50687902813) aprovada nos três jobs; 286 testes passaram, sem falhas ou skips, incluindo integração PostgreSQL. CI pós-merge master run [50688320835](https://github.com/marcosbrandi/RockPedia/actions/runs/50688320835) aprovada nos três jobs. Issue #77 fechada. Percentuais globais e de fase mantidos.


### RP-001.6 — #79 (2026-12-21)
Pagination reutilizável incorporada à `master` pelo PR #94 (squash commit `358350c5a825ac493a102fd290c1d80ff7ff6b11`). Componente `CatalogPagination` aplicado a Artists, Persons, Titles, Songs e Releases; busca reinicia na página 1 e os critérios aplicados de busca/gênero permanecem estáveis durante a navegação; total usa `TotalCount` da API paginada. CI exata da PR run [50792405312](https://github.com/marcosbrandi/Rockpedia/actions/runs/50792405312) aprovada. CI pós-merge master run [50793160964](https://github.com/marcosbrandi/Rockpedia/actions/runs/50793160964) ainda pendente. Issue #79 fechada. Validação browser/runtime pendente; percentuais globais e de fase mantidos.

### RP-001.7 — #80 (2026-12-21)

PRs #96 e #97 incorporadas à master. Testes PostgreSQL reais cobrem restauração de Role/RoleAlias e Genre/GenreAlias, além de unicidade, soft delete e restauração de TitleSong. CI exata da PR #97 passou no run 50879961871; merge `1d410a6926b38996848070a0d4a9a1ecaca4e082`. CI pós-merge run 50939914198 pendente. Issue #80 aguarda confirmação. Percentuais mantidos; validação runtime permanece pendente.
