# RP-001 — Auditoria de fechamento do catálogo


> **Current-state reconciliation (2026-12-27):** Passes 1–17 below are historical observations and must not be treated as the current implementation inventory without reconciliation. See the [RP-001 current-state reconciliation](catalog-closure-audit-reconciliation.md) for merged/validated corrections and the remaining verified gaps at master SHA `256812754aebb7d72cd7351dd43ef6ee85a4172f`.

Base examinada: master e registro de decisões em docs/architecture/domain-closure-proposal.md. Auditoria estática em andamento; não equivale a validação de runtime.

## Evidências iniciais

| Entidade | Domínio | API/UI/testes | Resultado |
|---|---|---|---|
| Artist | Name, origem, datas parciais, biografia, merge | endpoints, páginas e testes identificados | Parcial: conferir tipo, aliases e regras ponta a ponta |
| Person | BirthName, ArtistId opcional, datas, locais, biografia | endpoints, páginas e testes identificados | Parcial: conferir vínculo solo e ciclo de vida |
| Title | ArtistId, TitleTypeId, LineUpId opcional, data original | endpoints e páginas identificados | Parcial: conferir créditos e invariantes |
| Song | composição canônica, nome, descrição | endpoints e páginas identificados | Parcial: conferir associações e nomes alternativos |
| LineUp | ArtistId, nome, diferenciador, período; membros por Person | endpoints e detalhe identificados | Parcial: conferir papéis e aplicação de templates |
| Recording | SongId, nome opcional, data e local; versões e artistas | endpoints, páginas e testes identificados | Parcial: conferir publicação e versão padrão |
| Release | títulos, formatos, mídias e faixas | endpoints, páginas e testes identificados | Parcial: conferir cardinalidades e validações |
| TitleSong | vínculo e posição padrão | entidade e configuração identificadas | Parcial: conferir fluxo de edição e unicidade |

## Observações

- O modelo vigente é o registro de decisões do proprietário, não as seções históricas superseded.
- A presença de classes, páginas e testes não comprova cobertura integral dos fluxos.
- Artist e Person ainda armazenam parte da localização em campos textuais/código de país; normalização geográfica é RP-002.
- Não foram executados testes nem validação visual nesta auditoria inicial.

## Próximas verificações de RP-001

1. Completar matriz de campos, relações e regras por entidade.
2. Confrontar handlers, endpoints, configuração EF e editores Razor com as decisões vigentes.
3. Registrar testes existentes, lacunas e evidências por SHA.
4. Separar correções necessárias de itens já previstos em RP-002 e seguintes.
5. Atualizar roadmap e Issue #72 antes de iniciar outra atividade.

## Passagem 2 — confronto estático de domínio, contratos e UI

Base: master e registro de decisões do proprietário. Evidências abaixo são leitura de código, não execução.

| Área | Evidência | Avaliação |
|---|---|---|
| Artist | Domain/Catalog/Artist.cs; Application/Artists/ArtistContracts.cs; Web/Components/Editors/ArtistsEditor.razor | Nome, origem, datas parciais e biografia no domínio/contrato. Não há campo de tipo no Artist examinado: confrontar decisão vigente antes de propor alteração. |
| Person | Domain/Catalog/Person.cs; Application/Persons/PersonUseCases.cs; Web/Components/Editors/PersonsEditor.razor | Vínculo opcional com Artist; comandos de link/unlink/replace. UI de criação oferece seleção de artista existente. Validar separadamente criação atômica do solo. |
| Title | Domain/Catalog/Title.cs; Web/Components/Editors/TitlesEditor.razor | Um Artist e um TitleType; LineUp opcional do mesmo Artist; data original distinta da edição. |
| Song | Domain/Catalog/Song.cs; Application/Songs/SongUseCases.cs; Web/Components/Editors/SongsEditor.razor | Composição independente, descrição, ciclo de vida; não confundir com Recording. |
| TitleSong | Domain/Catalog/TitleSong.cs | Associação com posição padrão; unicidade de par e posição atribuída a persistência/use case. Não equivale a tracklist de Release. |
| Recording/Release | Domain/Catalog/ReleaseRecording.cs; Application/ReleaseRecording/ReleaseRecordingUseCases.cs; Api/Endpoints/Catalog/CatalogReleaseRecordingEndpoints.cs | Classes Recording, RecordingArtist, RecordingVersion, RecordingCredit, ReleaseFormat, Release, ReleaseTitle, ReleaseMedium, Track e TrackArtist; comandos de versões e créditos identificados. |
| LineUp | Domain/Catalog/LineUp.cs; Domain/Catalog/Credits.cs | Formação por artista e membros com períodos; membro oficial não equivale a crédito. |
| TitleType | Domain/Catalog/TitleType.cs | Catálogo administrado com elegibilidade de coleção e rating, desativação em vez de lifecycle de publicação. |

### Lacunas a verificar antes de encerrar
- Conferir o contrato de tipo de Artist com o registro de decisões; ausência de propriedade no domínio examinado é evidência de implementação, não autorização para mudar o modelo.
- Conferir criação atômica de Person + solo Artist, inclusive UI e rollback.
- Conferir invariantes de publicação de Recording, versão padrão e restrições de unicidade no banco.
- Conferir cobertura dos testes de API, persistência e UI para os fluxos de catálogo e listar lacunas por prioridade.
- Verificar filtros e paginação: a página Artists examinada solicita page=1&pageSize=50; verificar se existe navegação para demais páginas.
- Validar runtime e experiência visual em atividade própria; não inferir sucesso a partir da leitura.

## Passagem 3 — invariantes verificadas e gaps

- **Person/solo — gap de fluxo a confirmar no conjunto da UI:** CreatePersonCommand recebe ArtistId opcional e cria somente Person; o editor examinado oferece seleção de Artist existente, não criação conjunta de solo. Não foi identificado nesse caminho o checkbox de criação atômica exigido pelo registro de decisões. Não confundir link existente com criação conjunta. Prioridade alta para fechamento do CRUD.
- **Artist/Type — gap de modelagem a reconciliar:** Artist e seu contrato de criação examinados não possuem tipo. Confirmar a decisão vigente no registro antes de definir enum ou catálogo; não implementar por inferência.
- **Recording — evidência positiva:** CreateRecording cria versão padrão na mesma transação; publicação e republicação exigem pelo menos um artista. Configuração EF define índice único filtrado para no máximo uma versão padrão ativa. A garantia de pelo menos uma versão depende dos casos de uso. Ainda falta execução dos testes.
- **Geografia — encaminhar para RP-002:** Artist usa código de país e cidade textual; Person usa locais textuais. Não duplicar a implementação na RP-001.
- **Listagem — gap de UX observado:** Artists.razor carrega page=1 e pageSize=50, exibe total e não apresenta controle de paginação nesse arquivo. Verificar demais listagens e filtros antes de definir correção.
- **Autorização — limite:** handlers examinados verificam Actor.IsAdmin; isso não comprova integração real de identidade ou segurança de ponta a ponta (RP-009).
- **Testes:** existem projetos de domínio, aplicação, API e infraestrutura, inclusive ReleaseRecordingTests e ReleaseRecordingIntegrationTests. Existência de arquivos não comprova execução nem cobertura integral.

### Próxima passagem
Confrontar os fluxos de associação/edição, testes e decisões vigentes; consolidar gaps em tarefas priorizadas, sem alterar o domínio por inferência. Auditoria continua aberta.

## Passagem 4 — associações e edição

Leitura estática adicional do master; não houve execução de testes.

| Fluxo | Evidência | Resultado |
|---|---|---|
| Title → LineUp | src/Rockpedia.Application/Titles/TitleUseCases.cs, SetTitleLineUpCommand | Admin pode associar ou limpar; rejeita LineUp inexistente ou de outro Artist. Operação auditada. |
| Title → Song | src/Rockpedia.Application/TitleSongs/TitleSongUseCases.cs; src/Rockpedia.Domain/Catalog/TitleSong.cs | Inclusão, alteração de posição, soft-delete e restauração. Posição positiva, lacunas permitidas. Leitura pública condicionada a Title Published. Unicidade de par e posição deve ser confirmada na configuração EF e nos testes. |
| LineUp | src/Rockpedia.Domain/Catalog/LineUp.cs; src/Rockpedia.Domain/Catalog/Credits.cs | Formação tem período e diferenciador; membro tem período próprio e múltiplas associações de papel. Inconsistência cronológica definitiva é aviso, não bloqueio. |
| Person → Artist | src/Rockpedia.Application/Persons/PersonUseCases.cs | Comandos distintos para vincular, desvincular e substituir vínculo; não equivalem à criação conjunta do solo. |
| Song | src/Rockpedia.Application/Songs/SongUseCases.cs | Composição independente, sem Artist próprio no contrato examinado. Confrontar com decisão vigente de atribuição autoral antes de propor alteração. |

### Próximo passo da auditoria
Verificar configurações EF e testes de unicidade/restore de TitleSong, membros e créditos; confrontar a atribuição de Song com a decisão vigente e examinar os editores das associações. Não marcar RP-001 concluída antes dessa verificação.

## Passagem 5 — persistência e atribuição

- TitleSongConfiguration: FK restritivas, check de posição positiva e índices únicos parciais para (TitleId, SongId) e (TitleId, DefaultPosition), apenas linhas não excluídas. Restauração pode conflitar com outra associação ativa; verificar tradução de conflito em teste.
- PersonCreditConfigurations: índices únicos parciais para membro por LineUp/Person, papel por membro, papel padrão por Person e Role, aliases por proprietário; vínculo Person/Artist único entre registros ativos. Créditos de Title e Song possuem índices únicos parciais por alvo/pessoa/papel/detalhe.
- Song sem Artist próprio no contrato examinado é coerente com o modelo vigente de composição canônica; a referência histórica a Artist original não deve ser aplicada automaticamente. Créditos de pessoas e papéis pertencem a SongCredit; performances e artistas são tratados em Recording/Track. Não propor ArtistId obrigatório em Song por inferência.
- PersonCreditIntegrationTests contém cenários nomeados para fluxo de créditos e visibilidade, colisão de aliases, períodos/papéis padrão e vínculo Person/Artist um-para-um. Os nomes dos testes não comprovam execução nem cobertura de todas as restrições.
- Próximo: examinar testes de associação e editores Razor, confirmar conflitos de restauração e cobertura de autorização, consolidar backlog de correções. Nenhum teste executado nesta passagem.


## Passagem 6 — tracklist: fluxo de edição, persistência e cobertura de testes

Base: leitura estática do master em 2026-12-20; nenhuma execução de testes ou banco real nesta passagem.

- **Editor:** `TitlesEditor.razor` expõe inclusão de Song, alteração da posição padrão, exclusão lógica e restauração. A listagem carrega até 50 Titles, mas essa observação não é generalizada para outras telas.
- **Use cases:** `TitleSongUseCases.cs` verifica Admin, existência de Title/Song na inclusão, posição positiva via domínio e registra auditoria. Alteração, exclusão e restauração passam pelo mesmo fluxo de commit; conflitos de unicidade são convertidos em `UseCaseResult.Conflict` pelo suporte compartilhado.
- **Banco:** `TitleSongConfiguration.cs` declara FKs restritivas, check de posição positiva e índices únicos parciais para (TitleId, SongId) e (TitleId, DefaultPosition), considerando apenas registros ativos. A migration inicial contém o índice de posição correspondente.
- **Testes encontrados:** `CatalogReplicationIntegrationTests.FullCatalogFlow_PublishesAndListsWithVisibility` cobre criação/leitura de uma associação; `CatalogDbContextTests` verifica metadados dos índices. Não foram encontrados cenários específicos de TitleSong para duplicidade, colisão de posição, soft-delete, restore ou conflito ao restaurar.
- **Limitação relevante:** o projeto `Rockpedia.Infrastructure.Tests` referencia EF Core InMemory, e `CatalogReplicationIntegrationTests` usa `UseInMemoryDatabase`. Esse provider não executa as constraints/índices relacionais do PostgreSQL; portanto, tais testes não validam a aplicação real das unicidades. A tradução de SQLSTATE 23505 para `CatalogConflictException` está implementada no `CatalogUnitOfWork`, mas não foi exercitada por um teste PostgreSQL identificado.
- **Conclusão parcial:** a implementação contém mecanismos coerentes para impedir colisões no PostgreSQL e devolver conflito tipado, mas falta evidência de integração relacional para as operações críticas. O caminho de restauração pode colidir com outra linha ativa e deve ser testado explicitamente. Não alterar o código apenas com base nessa lacuna documental; classificar como backlog de testes/cobertura.
- **Próximas verificações:** concluir o exame dos editores de LineUp/membros e créditos; confirmar testes de invariantes de papéis/períodos; conferir as decisões vigentes para tipo de Artist e criação atômica Person + solo Artist; consolidar backlog final da RP-001 com prioridades. RP-001 permanece aberta.


## Passagem 7 — Line-up, membros, papéis e Person DefaultRoles

Base: leitura estática de editores, handlers/testes e registro de decisões do master; sem execução.

- **Artist/Line-up editor:** `ArtistsEditor.razor` oferece criar Line-up, renomear, alterar diferenciador, adicionar membro, excluir/restaurar membro e adicionar/remover papéis do membro. O editor de membro mostra período, mas no fluxo examinado não apresenta controles para editar o período de um membro já existente. A criação do Line-up recebe datas; a edição visível expõe nome/diferenciador, mas não os campos de início/fim. Registrar como gap de completude da UI, sujeito a confirmar se há outra tela/fluxo específico.
- **Person DefaultRoles:** `PersonsEditor.razor` tem seção explícita “Default roles (suggestions only)”; página Person também carrega os dados. O teste `ActivityPeriodsAndDefaultRoles_FollowP1D` cobre período de atividade, rejeição de combinação inválida ongoing/end date e leitura de papel padrão. Isso corresponde ao princípio aprovado: múltiplos papéis são sugestões, não fatos ou herança automática.
- **LineUpMember/credits:** `PersonCreditIntegrationTests.FullPersonCreditFlow_PublishesAndListsWithVisibility` cobre associação de membro, duplicidade detectada como conflito, adição de papel permitido, rejeição de papel incompatível, créditos de Title/Song e auditoria. `ActivityPeriodsAndDefaultRoles_FollowP1D` cobre os templates de Person. Esses testes usam EF Core InMemory, portanto não exercitam índices/constraints PostgreSQL.
- **Artist type:** o registro vigente descreve Artist como identidade musical pública (banda, identidade solo ou projeto) e especifica o fluxo opcional Person→Artist com checkbox “Solo Artist?” atômico. Não encontrei no trecho decisório uma exigência inequívoca de propriedade persistida `Artist.Type` nem um catálogo/enum fechado de tipos. A ausência do campo no modelo não deve ser classificada como bug até o responsável esclarecer se “band/project/solo/group/trio” é atributo obrigatório ou apenas classificação conceitual. Manter como decisão de domínio a reconciliar, sem inferir implementação.
- **Person + solo Artist:** permanece gap confirmado no caminho CRUD examinado: o fluxo de criação de Person aceita ArtistId existente, mas não executa a criação atômica dos dois registros pelo checkbox aprovado.
- **Próximo:** verificar demais editores e endpoints para campos biográficos, aliases, créditos e paginação; depois consolidar a matriz final RP-001, separar bugs de UX de decisões abertas e propor tarefas ordenadas. Auditoria permanece aberta.


## Passagem 8 — Person CRUD e paginação das listas

- **Person editor:** os campos de BirthName, datas e locais de nascimento/falecimento, biografia, aliases com validade, vínculo solo existente (link/replace/unlink), períodos de atividade (adicionar/excluir/restaurar) e múltiplos DefaultRoles estão presentes. A seção de DefaultRoles está corretamente rotulada como “suggestions only”. O formulário de criação permite selecionar um Artist existente, mas não oferece o checkbox “Solo Artist?” para criar Person + Artist atomicamente — lacuna confirmada em relação ao registro aprovado.
- **Biografia/localização:** o editor mostra local textual e o contrato examinado anteriormente usa campos textuais/código; não há seleção normalizada de Country/Region/City. A normalização pertence à RP-002, sem duplicar implementação na RP-001.
- **Paginação:** busca estática encontrou páginas Artists, Persons, Titles, Songs e Releases — além dos respectivos editores — solicitando explicitamente page=1&pageSize=50. Nos arquivos examinados, a consulta não avança página; os resultados além dos primeiros 50 ficam inacessíveis por navegação nessa listagem. Tratar como gap transversal de UX/listagem, confirmar em runtime/browser e corrigir de forma reutilizável, não cinco implementações divergentes.
- **Escopo da conclusão:** o CRUD de Person tem cobertura ampla de campos e operações, mas não está fechado por causa da criação atômica solo e paginação. A tela de Artist também mantém origem em texto/código e não tem tipo explícito no modelo examinado; geografia é RP-002 e Artist Type permanece decisão a reconciliar.
- **Próxima verificação:** examinar API/contratos dos campos biográficos e operações de período/Line-up, revisar Release/Recording e os fluxos de crédito restantes; depois gerar backlog final priorizado da RP-001. Não marcar concluída nesta passagem.


## Passagem 9 — Release, Recording, RecordingVersion e Track

Base: leitura estática dos editores, handlers, endpoints, entidades, configuração EF e testes no master em 2026-12-20. Nenhum teste foi executado nesta passagem.

- **Modelo e fluxo:** a implementação segue o modelo aprovado: Song é composição; Recording é performance; RecordingVersion é variante; Release pode conter vários Titles; ReleaseMedium contém Tracks; Track referencia Title + RecordingVersion e possui associações explícitas de Artist. RecordingArtist e TrackArtist são independentes. A criação automática da versão default e a regra de pelo menos um Artist para publicação estão presentes.
- **Recording editor:** suporta criar/editar Recording, data/local, artistas, versões, troca de default, exclusão/restauração de versões e créditos. A criação inicial permite informar apenas um Artist, mas a tela permite acrescentar outros depois; isso não impede o modelo de colaboração. A busca por Recording é feita por Song, coerente com a relação.
- **Release editor:** cobre metadados de edição, múltiplos Titles, formatos e mídias, Tracks, artistas de Track e exclusão/restauração de Medium/Track. As operações de associação ReleaseTitle e TrackArtist são tratadas como joins explícitos; a remoção é física conforme a decisão P1-A, com auditoria.
- **Bug UI — data da edição:** `ReleasesEditor.SelectAsync` atribui `_selected` e imediatamente chama `_editReleaseDate?.Set(release.ReleaseDate)`. Como o componente de data é renderizado condicionalmente dentro de `_selected is not null`, na primeira seleção a referência pode ainda ser null; ao contrário dos editores Person/Recording, não há `StateHasChanged` + `Task.Yield` antes de preencher. Resultado provável: a data da edição existente não aparece no formulário ao selecionar Release. Corrigir e adicionar teste de componente/browser.
- **Bug UX — edição de Track:** `EditTrack` preenche TitleId, RecordingVersionId e Position, mas não preenche `_trackSongId` com `track.SongId`; também zera `_trackVersions`. O usuário precisa selecionar manualmente a Song e carregar as versões para que a versão já associada apareça na lista. Pré-selecionar a Song da Track e carregar suas versões ao entrar em edição; confirmar comportamento no browser.
- **Cobertura de testes:** `ReleaseRecordingIntegrationTests.RecordingAndRelease_FullFlowWithInvariants` é abrangente em regras de domínio/aplicação: versão default, troca de default, Artist obrigatório para publicar Recording/Release, Title pertencente ao Release, posição por Medium, bonus track e visibilidade pública. Porém usa EF Core InMemory, assim como os outros testes de integração já citados. Não prova constraints/índices compostos, FKs, unicidades nem tratamento de conflitos do PostgreSQL real. O teste não cobre ainda restauração de Medium/Track/RecordingVersion nem colisões após restore.
- **Conclusão parcial:** sem divergência semântica grave detectada no modelo Release/Recording; registrar os dois bugs de UI e a falta de testes PostgreSQL/restore. RP-001 permanece aberta até consolidar todos os domínios CRUD, revisar rotas/contratos e classificar backlog.


## Passagem 10 — Title e Song CRUD/editor

- **Song:** o editor cobre criação, rename, descrição, lifecycle, merge, SongCredit e SongGenre. Song permanece composição canônica; não há ArtistId direto no Song, coerente com a reconciliação atual Recording/RecordingArtist e com créditos de composição em Song. A lista consulta apenas a primeira página de 50 itens, já contabilizada no gap transversal de paginação.
- **Title:** o editor cobre criação com exatamente um Artist e TitleType, rename, alteração de tipo, Line-up explícito, lifecycle/merge, imagem, data original/descrição, TitleSong (incluir, alterar posição, soft-delete e restore), TitleCredit e TitleGenre. O fluxo de seleção do Title aguarda render antes de preencher o componente de data, evitando o defeito observado em ReleasesEditor.
- **Tracklist TitleSong:** os controles da UI correspondem aos use cases já examinados e às constraints parciais de unicidade. A cobertura de teste de integração ainda usa EF Core InMemory; os casos relacionais PostgreSQL/restore continuam no gap anotado na passagem 6.
- **Eficiência de carregamento:** `ReloadTracklistAsync` faz uma chamada de detalhe por Song associada para resolver o nome, em sequência. Com tracklists maiores, isso gera padrão N+1 no editor. Registrar como melhoria de eficiência; preferir DTO de listagem já trazer SongName ou endpoint agregado, sem multiplicar chamadas.
- **Conclusão:** nenhum novo desvio de regra de domínio foi identificado nos editores Title/Song nesta leitura estática. Persistem os gaps transversais já registrados: paginação, testes PostgreSQL e correções de UI no ReleasesEditor. RP-001 ainda não está pronta para encerramento: falta consolidar endpoints/contratos e demais áreas administrativas transversais (auditoria, referências/fontes, imagens e lifecycle).


## Passagem 11 — Sources, Evidence e referências nas páginas

- **Implementação existente:** Source/Evidence já possui entidades, migration, handlers, endpoints e editor administrativo. Source CRUD contempla create/update/activate/deactivate/restore/soft-delete; Evidence tem create/update/restore/soft-delete na API. Evidence usa FKs tipadas para LineUpMember, TitleCredit, SongCredit, RecordingCredit e PersonActivityPeriod, sem associação polimórfica livre; a regra de exatamente um alvo é validada no domínio e banco. Isso é mais avançado que o status ainda aberto no antigo `source-evidence-model.md`; atualizar a documentação de arquitetura em tarefa própria para refletir a implementação real.
- **Evidence UI:** `EvidenceSection` permite adicionar e soft-delete de Evidence em LineUpMember, TitleCredit, SongCredit e PersonActivityPeriod; RecordingDetail deve ser conferido separadamente para RecordingCredit. O componente não expõe edição de Note/Locator nem restauração de Evidence, embora ambos existam na API. O Source editor lista Evidence por Source, mas apenas como leitura.
- **Bug administrativo de visibilidade:** `SourcesEditor.LoadAsync` chama `GET /api/catalog/sources` sem `includeUnpublished=true`. `CatalogEndpointSupport.ReadActor` só concede Actor Admin em Development quando esse parâmetro é true; sem ele, o handler recebe Visitor e `ListSourcesAsync` exclui fontes inativas. Portanto, depois de desativar uma Source, ela desaparece da lista e o Admin perde o caminho da UI para ativar/restaurar; SourcesEditor também não lista fontes soft-deleted porque a query nunca as inclui. Corrigir a query e fornecer filtro/estado para inativas/excluídas, preservando fail-closed fora de Development.
- **Bug administrativo de Evidence:** `EvidenceSection.LoadAsync` chama `GET /api/catalog/evidence?targetType=...&targetId=...` sem `includeUnpublished=true`. Em Development isso lê como Visitor: Evidence associada a fatos não publicados e fontes inativas é omitida, mesmo quando o componente está exibido para Admin. Incluir o parâmetro somente quando `Permissions.CanEditCatalog` e ambiente de Development permitir, mantendo comportamento público fora de Development.
- **Lacuna de referências gerais:** o modelo implementado cobre Evidence anexada a afirmações específicas, mas não encontrei relações de bibliografia geral ArtistSource/PersonSource nem referências gerais para Title/Song, nem uma aba References nas quatro páginas de detalhe. A decisão de produto prevê essas referências gerais; a implementação atual não a satisfaz. Separar Source bibliography (referência geral à entidade) de Evidence (prova de uma afirmação específica), sem transformar uma na outra.
- **Correção documental necessária:** `source-evidence-model.md` ainda afirma que esquema e implementação estão abertos e descreve alvos/atributos candidatos antigos (ex.: LineUpEvidence/LineUp, sem os cinco alvos concretos atuais). Não alterar sem reconciliação cuidadosa, mas registrar atualização documental como item.
- **Conclusão parcial:** a proveniência claim-specific está parcialmente operacional, mas há lacunas de UX/visibilidade Admin e falta bibliografia geral nas entidades. RP-001 permanece aberta.


## Passagem 12 — Imagens e histórico de auditoria

- **Image CRUD:** `PrimaryImageEditor` oferece upload múltiplo, legenda/crédito, ordenação, escolha de principal e soft-delete; `ImageGallery` oferece galeria/lightbox. Os endpoints de galeria e conteúdo aceitam `includeUnpublished=true` em Development, e o componente já acrescenta esse parâmetro às URLs de conteúdo para Admin.
- **Bug de visibilidade em Draft:** as consultas de metadados/listagem não acompanham o conteúdo: `PrimaryImage` busca `/metadata` sem `includeUnpublished=true`; `PrimaryImageEditor.LoadAsync` busca `/gallery` sem o parâmetro; `ImageGallery.OnParametersSetAsync` também busca `/gallery` sem ele. Como `CatalogEndpointSupport.ReadActor` concede Admin apenas quando o parâmetro é true em Development, o Admin não consegue carregar imagem principal/galeria de Artist, Person ou Title ainda Draft/Archived, apesar de as URLs de conteúdo já incluírem o parâmetro. Corrigir as três leituras com a mesma regra de permissões/ambiente, mantendo Visitor fora de Development.
- **Histórico:** `RecordHistory` é exibido somente para Admin e chama o endpoint por entidade. O endpoint `/api/catalog/audit/history/{entityType}/{entityId}` é explicitamente Development-only e sempre usa DevelopmentAdmin; o argumento includeUnpublished=false enviado pelo componente é irrelevante para essa rota, não representando vazamento nem bloqueio.
- **Auditoria transversal:** existe explorer de eventos, detalhe, integridade, exportação e access logs com estatísticas/reveal, conforme endpoint. A auditoria por registro apresenta até 25 eventos, mas a UI não oferece paginação nem link para carregar histórico adicional; o link para explorer existe. Registrar como melhoria de UX se o volume de eventos exigir, não bloqueio imediato.
- **Conclusão parcial:** gestão de imagem e histórico possuem implementação substancial; gap de visibilidade de imagem em Draft é concreto. RP-001 segue aberta para consolidar gaps de UI e validar runtime.



## Passagem 13 — catálogos auxiliares e recuperação de registros

Base: leitura estática dos editores, handlers, endpoints e stores no branch da auditoria; sem execução de testes ou validação browser.

- **Gêneros:** editor cobre criação, nome, descrição, ordem, hierarquia, ativação/desativação, soft-delete/restauração e aliases (incluindo restauração de alias). O store lista registros não excluídos e inclui inativos para Admin, mas sempre filtra `IsDeleted`; portanto, um gênero soft-deleted não aparece na lista que alimenta o botão Restore. O mesmo problema atinge aliases excluídos, pois a listagem de aliases não expõe os removidos.
- **Roles:** editor cobre nome, categoria, descrição, ordem, ativação/desativação, soft-delete/restauração, contextos e aliases. `RoleStore.ListAsync` também filtra `!IsDeleted`; a lista de aliases não inclui os excluídos. Os botões Restore existem, mas não há caminho de UI para selecionar os registros excluídos.
- **TitleTypes:** editor cobre criação, nome, elegibilidade para coleção/rating, ativação/desativação, soft-delete/restauração. `TitleTypeStore.ListAsync` filtra `!IsDeleted`, inclusive para Admin; restauração de um TitleType excluído não é alcançável pela lista atual.
- **ActivityTypes:** editor cobre criação, renomeação, ativação/desativação, soft-delete/restauração. `PersonActivityStore.ListTypesAsync` filtra `!IsDeleted`; a UI não oferece listagem separada de excluídos, logo o botão Restore não é alcançável para um registro já excluído.
- **ReleaseFormats:** editor e página pública foram encontrados; o editor tem criação, renomeação, ordenação, ativação/desativação, soft-delete/restauração. O comportamento do store de listagem ainda precisa de confirmação específica antes de classificar a mesma falha como confirmada.
- **Padrão transversal:** nos quatro catálogos confirmados, Admin recebe inativos, mas não excluídos. O controle Restore na tela não basta: é necessário um modo/lista administrativa de excluídos (ou endpoint específico) que permita localizar o registro e então restaurá-lo. Não expor removidos ao público.
- **Testes:** os testes de API encontrados verificam leitura e dados seed desses catálogos; não foi identificada evidência suficiente de testes de UI para o ciclo soft-delete → localizar excluído → restore. Verificar também conflitos de slug/código e restrições relacionais em testes PostgreSQL.
- **Conclusão:** o CRUD auxiliar está funcionalmente amplo, porém há um gap real de recuperação administrativa em Genre, Role, TitleType e PersonActivityType. ReleaseFormat permanece sob verificação. RP-001 continua aberta; nenhum código/teste foi alterado ou executado nesta passagem.



## Passagem 14 — confirmação de ReleaseFormats e escopo do filtro administrativo

Complemento/correção da passagem 13 após inspeção de `CatalogApiClient` e `ReleaseRecordingStores`:

- **ReleaseFormats confirmado:** `ReleaseRecordingStore.ListFormatsAsync` filtra `!IsDeleted` sempre, inclusive quando `includeInactive=true`; o handler inclui inativos para Admin, mas não excluídos. O botão Restore do editor, portanto, também não permite recuperar um ReleaseFormat já soft-deleted.
- **Conclusão transversal definitiva:** os cinco catálogos auxiliares examinados — Genre, Role, TitleType, PersonActivityType e ReleaseFormat — têm o mesmo padrão: a listagem administrativa pode incluir inativos, mas os stores filtram registros soft-deleted. O editor oferece Restore, mas não há fluxo para localizar esses registros excluídos.
- **Precisão sobre visibilidade:** `CatalogApiClient` adiciona automaticamente `includeUnpublished=true` às leituras `/api/catalog/*` quando `CatalogPermissions.CanEditCatalog` está ativo. Portanto, a ausência explícita desse parâmetro nos editores não é, por si só, um defeito para os catálogos administrados. O gap aqui é especificamente a exclusão permanente das linhas soft-deleted nas consultas de listagem, não a visibilidade dos registros inativos.
- **Aliases:** as listas de aliases de Genre e Role também não expõem aliases soft-deleted, embora haja botões Restore para aliases retornados pela lista. Verificar se os stores/consultas podem oferecer modo administrativo de recuperação.
- **Testes:** a busca estática não localizou testes específicos que cubram a recuperação pela UI de Genre, Role, TitleType, PersonActivityType ou ReleaseFormat. A ausência de teste encontrado não prova ausência de qualquer teste indireto; manter como lacuna de evidência até revisão de cobertura completa.
- **RP-001:** registrar como uma única correção transversal de recuperação administrativa, evitando cinco soluções divergentes. Não alterar código, percentuais ou prioridades sem consolidar o backlog final.



## Passagem 15 — revisão das conclusões de visibilidade (correção das passagens 11 e 12)

A inspeção de `CatalogApiClient` demonstrou que o cliente injeta automaticamente `includeUnpublished=true` em leituras `/api/catalog/*` quando `CatalogPermissions.CanEditCatalog` está ativo. Os componentes revisados usam esse cliente:

- `SourcesEditor` e `EvidenceSection`: usam `Api.GetListAsync`, cujo parâmetro `includeUnpublished` é true por padrão.
- `PrimaryImage`: usa `Api.TryGetAsync`, que chama `WithUnpublished(url, true)`.
- `PrimaryImageEditor` e `ImageGallery`: usam `Api.GetListAsync`, também com inclusão padrão.
- O cliente só adiciona o parâmetro quando a URL começa com `/api/catalog/`, a permissão administrativa está ativa e o chamador não desabilitou explicitamente a inclusão.

**Correção:** as conclusões das passagens 11 e 12 que atribuíam a ausência de `includeUnpublished=true` nas chamadas dos componentes à invisibilidade administrativa de Sources/Evidence e imagens de entidades não publicadas estavam incorretas. Esses itens devem ser retirados do backlog como bugs confirmados. A auditoria não demonstrou, por essa via, falha de visibilidade para Admin. Permanecem válidos os demais achados dessas passagens que não dependem dessa premissa: documentação de Source/Evidence desatualizada, ausência de bibliografia geral, lacunas de edição/restauração da UI de Evidence (separadas da visibilidade) e auditoria/histórico.



## Passagem 16 — Source/Evidence: ciclo de vida e cobertura da UI

Base: leitura estática dos componentes, endpoints, handlers e `SourceStore`; sem execução de testes.

- **Source:** `SourcesEditor` permite criar, editar metadados, ativar/desativar, soft-delete e restaurar. O `SourceStore.ListSourcesAsync` sempre filtra `!IsDeleted`, inclusive para Admin. Como o editor seleciona fontes somente a partir dessa listagem, o botão Restore não permite recuperar uma Source já soft-deleted. É o mesmo gap de recuperação administrativa dos cinco catálogos auxiliares, agora também confirmado para Source.
- **Evidence:** `EvidenceSection` permite adicionar e soft-delete; não expõe edição de Note/Locator nem restauração. Entretanto, a API tem `PUT /api/catalog/evidence/{id}` (UpdateEvidence) e `POST /api/catalog/evidence/{id}/restore`; a ausência é da UI, não do contrato API.
- **Evidence list:** `SourceStore.ListEvidenceByTargetAsync` filtra `!IsDeleted`; assim, Evidence soft-deleted também não aparece na lista do alvo para ser restaurada. A API oferece restore por ID, mas a UI não apresenta uma lista administrativa de excluídos nem ação Restore.
- **SourceEvidence editor:** a tabela “Evidence citing this source” em SourcesEditor é somente leitura, o que é adequado como resumo, mas não substitui a edição contextual do EvidenceSection.
- **Referências gerais:** a decisão/documentação de domínio prevê área/tab References em Artist, Person, Title e Song, além de bibliografia geral independente da Evidence ligada a uma afirmação. Não foram encontrados tabs/componentes de referências gerais nas páginas de detalhe examinadas anteriormente. O modelo implementado atualmente liga Evidence a LineUpMember, TitleCredit, SongCredit, RecordingCredit e PersonActivityPeriod; isso não cobre referência bibliográfica genérica diretamente à entidade Artist/Person/Title/Song.
- **Correção de documentação:** `source-evidence-model.md` ainda afirma que schema e implementação permanecem abertos e que não há entidades/endpoints/UI, embora Source/Evidence, migration, API e UI estejam implementados. O documento precisa ser reescrito/reconciliado com o modelo real e as decisões posteriores, preservando apenas as questões realmente abertas.
- **RP-001 backlog:** (1) recuperação administrativa de Source/Evidence excluídos; (2) UI para editar Note/Locator e restaurar Evidence; (3) referências bibliográficas gerais nas quatro entidades; (4) atualizar documentação Source/Evidence. Não há evidência de execução de testes nesta passagem.


## Passagem 17 — consolidação do backlog RP-001

A auditoria estática dos principais fluxos e catálogos foi consolidada. A lista abaixo separa correções de implementação, decisões ainda abertas e validações que não podem ser concluídas apenas por leitura de código.

| Prioridade proposta | Item | Evidência / impacto | Natureza |
|---|---|---|---|
| Alta | Criar Person + solo Artist atomicamente pelo fluxo aprovado “Solo Artist?” | Ausente no editor/fluxo de criação Person examinado | Gap funcional |
| Alta | Corrigir pré-preenchimento da data de Release e Song ao editar Track | Dois defeitos identificados em ReleasesEditor (passagem 9) | Bug de UI |
| Alta | Recuperação administrativa de registros soft-deleted | Genre, Role, TitleType, PersonActivityType, ReleaseFormat e Source não podem ser localizados para Restore; Evidence excluída também não aparece na listagem do alvo | Gap transversal de CRUD |
| Alta | UI Evidence: editar Note/Locator e restaurar | API já possui Update/Restore; EvidenceSection não oferece controles | Gap de UI |
| Alta | Referências bibliográficas gerais em Artist, Person, Title e Song | Previstas no produto/documento, mas não encontradas nas páginas; não confundir com Evidence de uma relação | Feature ausente |
| Alta | Editar períodos de Line-up e membros existentes | Controles de edição não foram encontrados no fluxo ArtistsEditor examinado; confirmar se existe outro caminho antes de implementar | Gap de UI a confirmar |
| Média/alta | Paginação reutilizável nas listas principais | Artists, Persons, Titles, Songs e Releases consultam page=1/pageSize=50 sem navegação identificada | Gap transversal de UX |
| Média/alta | Testes PostgreSQL para constraints e conflitos de restore | Fluxos de integração usam InMemory; não comprovam índices/constraints reais nem SQLSTATE 23505 | Gap de validação |
| Média | Reconciliar `source-evidence-model.md` | Documento descrevia implementação como inexistente; seção 10 adicionada para registrar estado real e limites | Documentação |
| Média | Revisar cobertura de ciclo de vida dos catálogos/aliases | UI possui botões Restore, mas listagens não retornam soft-deleted; testes específicos não localizados | Testes/regressão |
| Baixa | Reduzir N+1 ao carregar tracklist em TitlesEditor | Consulta sequencial para resolver nome de cada Song | Eficiência |
| Decisão pendente | Definir se Artist exige campo persistido Type | O conceito musical é claro, mas o registro não fecha enum/catálogo/atributo | Decisão de domínio; não inferir |
| RP-002 | Normalizar Country/Region/City | Localizações ainda textuais/código | Fora da RP-001 |

**Correções de conclusões anteriores:** (a) não há bug de visibilidade Admin em Sources/Evidence/imagens por falta de query explícita; CatalogApiClient injeta includeUnpublished automaticamente (passagem 15); (b) ReleaseFormat e Source compartilham o gap de recuperação soft-deleted (passagens 14 e 16).

**Limites desta consolidação:** auditoria estática, sem testes executados, browser, PostgreSQL real ou validação Aspire. Prioridades são proposta técnica para ordenar o trabalho, não autorização para implementar automaticamente. RP-001 permanece aberta até validar critérios de aceite e resolver/reclassificar os itens prioritários.
