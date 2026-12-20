# RP-001 — Auditoria de fechamento do catálogo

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
