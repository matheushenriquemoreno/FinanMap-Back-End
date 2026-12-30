# Despesa paga em mês futuro

**Approved**: 2026-12-27 - user: "Plano aprovado!"
**Settled mid-build:** none
**Review:** sent at fbc9dbe (front) / 2568bbf (back)
**Fix pass:** done - no changes needed (review sem findings; notas menores não corrigidas por não serem alcançáveis pela UI ou fora do escopo)
**Break the plan:** round 1 - critical: 0 - high: 2 - (1) reset da preferência movido para `SessionManager.resetStores()` (cobre logout, falha de refresh, remoção de token em outra aba e novo login), atualizando hop 3, `Changes underneath` e critério 9; (2) gate de mês futuro passou a depender de uma referência de data reativa atualizada por timer e limpa no unmount (critério 11a), evitando congelar na virada do mês.

## Problem

Hoje, ao cadastrar despesas em meses futuros para ter previsibilidade, a listagem de Despesas oferece a mesma função de marcar/desmarcar como paga do mês atual: badges `Paga`/`Pendente`, botão de alternar por linha, ação em lote e duplo clique/duplo toque. Para um lançamento de previsão isso não faz sentido e convida o usuário a marcar como paga uma despesa que ainda não ocorreu, poluindo a leitura dos meses futuros. O usuário pede que a função exista somente para o mês atual e anteriores, mas que possa ser configurada por ele caso queira editá-la. Não há captura ou design visual anexado ao pedido.

O que fica diferente quando isso entra no ar: por padrão, meses futuros não exibem badges nem ações de paga e não disparam chamadas de marcação; o usuário pode ativar a exceção no card `Pagamento de despesas` em `Configurações` → `Conta`, preferência salva na própria conta (backend), e reativá-la quando quiser, sem perder o `paga` já salvo nem alterar totais, mês atual e meses passados.

## Must never

| Must never | Mechanism | Criterion |
| --- | --- | --- |
| Com a opção desligada, nenhuma chamada `marcar-paga`, `desmarcar-paga` ou `marcarPagasEmLote` parte de um mês futuro, nem por duplo clique/duplo toque ou atalho de teste | `DespesaPagaHelper.mjs#podeMarcarPagaNoPeriodo` retorna `false` para futuro com preferência `false`; `DespesaPage.vue` esconde os controles, reavalia o gate com data reativa e revalida a regra em `alternarPaga` e `marcarSelecionadasComoPagas` antes de chamar `DespesaService`; `DespesaTableRow.vue` não emite `alternarPaga` com `podeAlternarPaga=false` | 10, 11a, 12, 13, 14 |
| A preferência nunca altera o `paga` salvo nem totais/contagens | Endpoints de preferência gravam somente `Usuario.PermitirMarcarComoPagaEmMesesFuturos` pelo `IUsuarioRepository`; o front chama somente o service de preferência ao alternar o toggle e o helper só controla exibição | 3, 15 |
| Mês atual, meses passados e usuários somente leitura não mudam de comportamento | Regra retorna `true` para mês atual/passado independente da preferência, com referência de data reativa para a virada do mês; guards `podeEditar` existentes continuam na UI e nos handlers | 10, 11a, 13, 16 |
| Desligar e religar a preferência não perde o estado `paga` nem dados da despesa | O bloqueio é apenas de exibição/ação no front; o toggle não chama `/api/Despesas`; o valor persistido volta a ser lido do relatório ao reativar | 15, 19 |

## External behavior

None - no third-party service is touched; the change uses only this product's own API, MongoDB and browser UI.

## Shape

Reaproveita `Usuario` e o padrão de configuração por conta já usado em `usuarios/configuracoes/custos-fixos` no backend, o `UsuarioService`/Pinia no front, e o `DespesaTableRow`/`DespesaPage` existentes; a regra que decide se o status `paga` pode aparecer/ação pode rodar vive em `DespesaPagaHelper.mjs` (novo, testado por script Node como os demais helpers `.mjs`) e é revalidada nos handlers da página.

1. `InformacoesConta.vue` (exists) → `usuario-preferencias-store.ts` (new) → `UsuarioService` (exists) - o card `Pagamento de despesas` carrega e salva a preferência via `GET`/`PUT /api/usuarios/configuracoes/despesas`; erro mantém o valor anterior.
2. `Usuario.cs` (exists) → `ServiceUsuario` (exists) → `CachedUsuarioRepository` (exists) → `Usuario` (exists) - lê/atualiza `PermitirMarcarComoPagaEmMesesFuturos` do usuário autenticado (`UsuarioLogado.Id`), persistindo o campo (door 1).
3. `MainLayout.vue` (exists) → `usuario-preferencias-store.ts` (new) → `UsuarioService` (exists) - carrega a preferência ao montar o layout autenticado; `SessionManager.ts` (exists) zera o store em `resetStores()` (chamado por `clearSession` e `startSession`), cobrindo logout, falha de refresh, remoção de token em outra aba e novo login.
4. `DespesaPage.vue` (exists) → `DespesaPagaHelper.mjs` (new) + `usuario-preferencias-store.ts` (new) - combina `useGerenciamentoMensal.mesAtual`, a preferência e `dataReferencia` (ref atualizada a cada 60 s e limpa no unmount) para calcular `podeAlternarPaga`.
5. `DespesaPage.vue` (exists) → `DespesaTableRow.vue` (exists) - `podeAlternarPaga` esconde badges/estilo/ações e bloqueia duplo clique/toque; os handlers `alternarPaga` e `marcarSelecionadasComoPagas` revalidam a regra antes de chamar `DespesaService` (exists); com a regra falsa, nenhuma chamada sai.

```mermaid
sequenceDiagram
    participant UI as InformacoesConta.vue
    participant Store as usuario-preferencias-store.ts
    participant Svc as UsuarioService
    participant Ctrl as Usuario.cs
    participant App as ServiceUsuario
    participant Repo as CachedUsuarioRepository
    participant User as Usuario
    UI->>Store: 1. alterna o toggle
    Store->>Svc: 1. GET/PUT preferencia
    Svc->>Ctrl: 1. /api/usuarios/configuracoes/despesas
    Ctrl->>App: 2. obter/atualizar configuracao
    App->>Repo: 2. GetById(UsuarioLogado.Id) / Update
    Repo->>User: 2. persiste PermitirMarcarComoPagaEmMesesFuturos
    User-->>Store: 1. valor confirmado
```

```mermaid
flowchart TD
    ML["MainLayout.vue (exists)"] -->|"3. monta"| ST["usuario-preferencias-store.ts (new)"]
    SM["SessionManager.ts (exists)"] -->|"3. clearSession/startSession → resetStores"| ST
    ST --> US["UsuarioService (exists)"]
    DP["DespesaPage.vue (exists)"] -->|"4. periodo + preferencia + dataReferencia reativa"| HP["DespesaPagaHelper.mjs (new)"]
    DP --> ROW["DespesaTableRow.vue (exists)"]
    HP -->|"5. permite?"| GATE{"podeAlternarPaga"}
    ROW -->|"5. botao / duplo clique / lote"| GATE
    GATE -->|"false"| NOCALL["nenhuma chamada (existing guard)"]
    GATE -->|"true"| DS["DespesaService (exists)"]
    DS --> API["POST marcar-paga / desmarcar-paga / marcarPagasEmLote (existing)"]
```

**Changes underneath**

| Front | What changes |
| --- | --- |
| domain | `Usuario` passa a ter `PermitirMarcarComoPagaEmMesesFuturos` (bool, padrão `false`); o significado de `Despesa.Paga` continua informativo e fora de totais/contagens |
| stored data | sem backfill ou migração; documentos `Usuario` legados sem o campo passam a ler `false`; `Despesa.Paga` existente não é alterado |
| readers | `InformacoesConta.vue` ganha o card de preferência; `DespesaPage.vue`/`DespesaTableRow.vue` leem a preferência para bloquear/liberar status e ações em meses futuros; `MainLayout.vue` carrega/reseta; leitores de `Despesa` no backend não mudam |
| shared code | `UsuarioService` ganha `obterConfiguracaoDespesa`/`atualizarConfiguracaoDespesa` - callers (`grep -rn "UsuarioService" src`): `MainLayout.vue`, `InformacoesConta.vue` (métodos existentes intactos) + `usuario-preferencias-store.ts` (novo); `IServiceUsuario`/`ServiceUsuario` ganham `ObterConfiguracaoDespesaAsync`/`AtualizarConfiguracaoDespesaAsync` - callers (`grep -rn "IServiceUsuario"`): `WebApi/Controllers/Usuario.cs` + `UsuarioPreferenciaDespesaTests.cs` (novo); `SessionManager.ts#resetStores` ganha o reset de `usuario-preferencias-store.ts` - callers (`grep -rn "resetStores" src`): `startSession`, `clearSession` (este chamado por `MainLayout.vue#handleLogout`, `RefreshTokenManager.clearTokens` e outros); `DespesaTableRow.vue` ganha a prop `podeAlternarPaga` (emits existentes) - callers (`grep -rn "DespesaTableRow" src`): apenas `DespesaPage.vue`; `DespesaPage.vue#alternarPaga` e `#marcarSelecionadasComoPagas` ganham guarda - callers: tabela da própria página; `package.json#scripts.test` ganha `test:despesa-paga-mes-futuro` |

```mermaid
erDiagram
    Usuario ||--o{ Despesa : "possui"
    Usuario ||--o{ Categoria : "possui"
```

New: campo `PermitirMarcarComoPagaEmMesesFuturos` em `Usuario` (door 1); nenhuma coleção, entidade ou relação nova. One-way constraints: `PermitirMarcarComoPagaEmMesesFuturos` booleano com padrão `false` em `Usuario` (door 1); sem backfill.

Estados da preferência (o estado `Paga`/`Pendente` da despesa não ganha transição nova, só tem a exibição/ação bloqueada quando a preferência está `Bloqueado` e o mês é futuro):

```mermaid
stateDiagram-v2
    [*] --> Bloqueado: padrão false / documento legado
    Bloqueado --> Liberado: PUT permitirMarcarComoPagaEmMesesFuturos = true
    Liberado --> Bloqueado: PUT permitirMarcarComoPagaEmMesesFuturos = false
```

## Surface

| Route | In | Out | Status | Who |
| --- | --- | --- | --- | --- |
| `GET /api/usuarios/configuracoes/despesas` | nenhum | `{ "permitirMarcarComoPagaEmMesesFuturos": boolean }` | `200`, `401` | qualquer usuário autenticado por JWT; sem token válido recebe `401`; lê a própria conta mesmo com `X-Proprietario-Id` |
| `PUT /api/usuarios/configuracoes/despesas` | `{ "permitirMarcarComoPagaEmMesesFuturos": boolean }` | vazio | `200`, `401`, `404` | qualquer usuário autenticado por JWT; sem token válido recebe `401`; documento `Usuario` ausente recebe `404`; grava a própria conta mesmo com `X-Proprietario-Id` |

As rotas existentes `POST /api/Despesas/{id}/marcar-paga`, `POST /api/Despesas/{id}/desmarcar-paga` e o uso de `POST /api/Despesas/{id}/marcar-paga` em lote não mudam de assinatura nem de comportamento no backend.

## Landing

| One-way door | Literal shape | Alternative rejected |
| --- | --- | --- |
| Campo persistido na conta | `Usuario.PermitirMarcarComoPagaEmMesesFuturos` (`bool`, padrão `false`) mapeado em `UsuarioMapping` com `SetDefaultValue(false)`; documentos legados sem o campo leem `false`. | Preferência em `localStorage` por navegador — o usuário escolheu "Por conta no backend" para sincronizar por conta. |
| Contrato HTTP da preferência | `GET`/`PUT /api/usuarios/configuracoes/despesas` com JSON `{ "permitirMarcarComoPagaEmMesesFuturos": boolean }`; no front, `UsuarioService.obterConfiguracaoDespesa()` / `atualizarConfiguracaoDespesa(...)` e `usuario-preferencias-store.ts`. | Reaproveitar `/api/usuarios/configuracoes/custos-fixos` — recurso de lembretes de custos fixos, sem relação com despesas; acoplaria contratos e evoluções. |

- Nada mais nesta mudança é difícil de reverter.

## Criteria

### S1: Preferência de conta configurável em Configurações → Conta (P1)

O usuário consegue ativar/desativar a marcação em meses futuros pela própria conta, com padrão desligado, persistindo entre recargas e dispositivos.

**Acceptance Criteria**

1. O sistema DEVE persistir a preferência como `Usuario.PermitirMarcarComoPagaEmMesesFuturos` com padrão `false` para usuários novos e para documentos `Usuario` legados sem o campo.
   - usuário novo → `false`; documento Mongo sem o campo → `false` e campos `Nome`, `Email`, `AvatarId`, `ReceberNotificacoesCustosFixos` preservados; campo gravado `true` → `true`.
2. QUANDO um usuário autenticado chama `GET /api/usuarios/configuracoes/despesas` ENTÃO o sistema DEVE retornar `200` com `{ permitirMarcarComoPagaEmMesesFuturos: boolean }` lido do `Usuario` do usuário autenticado.
   - usuário com `true` → `true`; usuário com `false` → `false`.
3. QUANDO um usuário autenticado chama `PUT /api/usuarios/configuracoes/despesas` com `{ permitirMarcarComoPagaEmMesesFuturos: boolean }` ENTÃO o sistema DEVE persistir somente esse campo no `Usuario` do usuário autenticado e retornar `200`, e um `GET` seguinte DEVE retornar o booleano salvo.
   - `false` → `true` → `GET` retorna `true`; `true` → `false` → `GET` retorna `false`; nenhum campo de `Despesa` é tocado.
4. SE `PUT /api/usuarios/configuracoes/despesas` for chamado para um usuário ausente do `IUsuarioRepository` ENTÃO o sistema DEVE retornar `404` e deixar o repositório sem atualização.
   - `GetById` nulo → `Result` com `NotFound` (mapeado para `404`); nenhum `Update` é chamado.
5. ENQUANTO um contexto compartilhado válido de `X-Proprietario-Id` estiver ativo, o sistema DEVE ler e gravar, em `GET` e `PUT /api/usuarios/configuracoes/despesas`, a preferência do próprio `Usuario` do usuário autenticado, e NÃO DEVE alterar a preferência do proprietário dos dados.
   - convidado com `false` acessando proprietário com `true` → `GET` retorna `false`; `PUT true` atualiza o convidado e o proprietário continua `true`.
6. QUANDO o usuário abre `Configurações` → `Conta` ENTÃO o sistema DEVE mostrar o card intitulado `Pagamento de despesas` com o toggle rotulado `Permitir marcar despesas como pagas em meses futuros` refletindo a preferência carregada da conta, desabilitado enquanto carrega ou salva, e disponível também em modo compartilhado.
7. QUANDO o usuário altera esse toggle ENTÃO o sistema DEVE chamar `PUT /api/usuarios/configuracoes/despesas` com o novo booleano; em caso de sucesso DEVE mostrar uma notificação de sucesso e manter o novo valor; SE a requisição falhar ENTÃO o sistema DEVE manter o valor anterior, mostrar a notificação de erro do `AxiosHelper`, e os meses futuros DEVEM continuar regidos por esse valor anterior.
8. SE o `GET /api/usuarios/configuracoes/despesas` inicial falhar ENTÃO o sistema DEVE manter `permitirMarcarComoPagaEmMesesFuturos=false`, manter os controles de meses futuros ocultos como em S2, e mostrar a notificação de erro do `AxiosHelper`.
9. QUANDO a sessão termina ou uma nova sessão começa — logout em `MainLayout.vue#handleLogout`, falha de refresh que chama `clearTokens`/`clearSession`, remoção de token em outra aba ou novo login via `sessionManager.startSession` — ENTÃO `SessionManager.resetStores()` DEVE redefinir a preferência para `false` antes de qualquer tela autenticada renderizar, e o `GET` do próximo usuário autenticado DEVE preenchê-la a partir da própria conta desse usuário.
   - usuário A com `true` → logout ou falha de refresh → usuário B com conta `false` → `podeAlternarPaga` permanece `false` durante o carregamento e após `GET`; se o `GET` falhar, continua `false`.

### S2: Mês futuro bloqueado por padrão (P1)

Com a preferência desligada, meses futuros perdem badges, estilo de paga, ações por linha, ação em lote e duplo clique/toque, sem nenhuma chamada de despesa.

**Acceptance Criteria**

10. A regra `podeMarcarPagaNoPeriodo(periodo, permitirEmMesesFuturos = false, referencia = new Date())` DEVE retornar `true` para o mês atual e para qualquer mês passado independentemente da preferência, e DEVE retornar `false` para qualquer mês após o mês calendário atual quando a preferência for `false`; com a preferência `true` DEVE retornar `true` para esses meses futuros.
    - referência `2026-12-15`: `{ano:2026,mes:12}` → `true`; `{ano:2026,mes:11}` → `true`; `{ano:2025,mes:12}` → `true`; `{ano:2027,mes:1}` com preferência `false` → `false`; `{ano:2027,mes:1}` com preferência `true` → `true`; referência `2027-01-01`: `{ano:2027,mes:1}` → `true`, `{ano:2027,mes:2}` com preferência `false` → `false`.
11. ENQUANTO `useGerenciamentoMensal.mesAtual` for posterior ao mês calendário atual e a preferência for `false`, `DespesaPage.vue` DEVE calcular `podeAlternarPaga=false` via `podeMarcarPagaNoPeriodo` e passá-lo para cada `DespesaTableRow.vue` (linhas principais e filhas), e NÃO DEVE renderizar o botão de lote do desktop nem o item de menu mobile `Marcar como pagas` mesmo quando houver linhas selecionadas.
11a. ENQUANTO `DespesaPage.vue` permanecer montada na virada do mês calendário, o gate `podeAlternarPaga` DEVE depender de uma referência de data reativa (`dataReferencia`, atualizada no mínimo a cada 60 s por timer e limpa no unmount) para que o mês que virou atual passe a exibir badges/ações com preferência `false` sem recarregar a página; o timer DEVE ser encerrado no unmount.
    - referência `2026-12-31 23:59`, mês exibido `{ano:2027,mes:1}`, preferência `false` → `podeAlternarPaga=false`; referência vira `2027-01-01 00:00` no mesmo mês exibido → `podeAlternarPaga=true` sem recarregar ou trocar de mês.
12. ENQUANTO `podeAlternarPaga=false`, `DespesaTableRow.vue` NÃO DEVE renderizar os badges `Paga`/`Pendente`, NÃO DEVE aplicar o estilo/opacidade de linha paga, NÃO DEVE renderizar o botão de alternância do desktop nem o item mobile `Marcar como paga`/`Desmarcar como paga`, NÃO DEVE mostrar o tooltip de duplo clique nem o cursor pointer em descrição/categoria, e NÃO DEVE emitir `alternarPaga` em duplo clique ou duplo toque.
13. SE `alternarPaga(despesa)` for chamado para uma despesa cujo `ano`/`mes` seja um mês futuro enquanto a preferência for `false` ENTÃO `DespesaPage.vue` DEVE retornar antes de chamar `DespesaService.marcarPaga` ou `DespesaService.desmarcarPaga`, deixando os dados inalterados; meses atuais/passados DEVEM ainda passar pela guarda.
    - despesa `{ano:2027,mes:1}`, referência `2026-12-15`, preferência `false` → nenhuma chamada; `{ano:2026,mes:12}`, mesma referência → chama `marcarPaga`/`desmarcarPaga` conforme `paga`.
14. SE `marcarSelecionadasComoPagas()` for chamado enquanto qualquer despesa selecionada estiver em um mês futuro e a preferência for `false` ENTÃO `DespesaPage.vue` DEVE retornar antes de abrir o diálogo de confirmação e antes de chamar `DespesaService.marcarPagasEmLote`.
15. ENQUANTO um mês futuro for visualizado com a preferência `false`, o sistema DEVE manter o `paga` salvo de cada despesa inalterado e renderizar uma despesa anteriormente `paga=true` com visual neutro (sem badge, sem opacidade de paga, sem ação de paga); o próprio `GET`/`PUT` de preferência NÃO DEVE chamar nenhuma rota `/api/Despesas`.
16. ONDE `compartilhamentoStore.podeEditar=false`, `DespesaPage.vue` e `DespesaTableRow.vue` NÃO DEVEM renderizar o toggle de paga nem os controles de lote e os handlers DEVEM retornar sem chamar `DespesaService`, independentemente da preferência e do mês.

### S3: Ativação da exceção restaura o fluxo de paga em meses futuros (P1)

Ao ligar a preferência, meses futuros voltam a ter o comportamento atual; ao desligar, o bloqueio volta na hora, sem perder dados.

**Acceptance Criteria**

17. QUANDO o usuário ativa o toggle (`permitirMarcarComoPagaEmMesesFuturos=true`) ENTÃO `usuario-preferencias-store.ts` DEVE atualizar o estado reativo após o `PUT` ter sucesso e um mês futuro aberto em `DespesaPage.vue` DEVE mostrar os badges `Paga`/`Pendente`, o estilo de linha paga, o toggle por linha, a ação em lote e o comportamento de duplo clique/toque sem recarregar a página.
18. ENQUANTO a preferência for `true` em um mês futuro, `DespesaPage.vue` DEVE reproduzir o comportamento de paga do mês atual: o toggle por linha chama `marcarPaga` quando `paga` não é `true` e `desmarcarPaga` quando `paga` é `true`; o lote chama `marcarPagasEmLote` somente para linhas selecionadas com `paga!==true` após o diálogo de confirmação existente; linhas filhas de uma agrupadora paga mostram visual de paga enquanto o próprio valor `paga` delas permanece inalterado.
    - 1 despesa `paga=false` selecionada + 1 `paga=true` → `marcarPagasEmLote` recebe só o id da não paga; ambas `paga=true` → nenhuma chamada.
19. QUANDO o usuário desativa o toggle com um mês futuro aberto ENTÃO o estado reativo DEVE se tornar `false` após o `PUT` ter sucesso, os controles e badges DEVEM desaparecer imediatamente sem nenhuma chamada a `/api/Despesas`, e reativar o toggle DEVE mostrar novamente os mesmos valores de `paga` salvos.

## Out of scope

| Excluded | Why |
| --- | --- |
| Alterar ou bloquear no backend os endpoints `marcar-paga`, `desmarcar-paga` e o lote | O pedido é do front-end; o usuário escolheu apenas persistir a preferência no backend (AD-003). Chamadas diretas à API continuam aceitas. |
| Mudar o significado de `paga`, totais, contagens, dashboard ou relatórios | `paga` continua apenas informativo na listagem; totais vêm do backend e não são afetados. |
| Alterar criação de despesas, lote, replicação ou `paga` inicial | Despesas novas, em lote e replicadas continuam nascendo com `paga=false`; nada muda nesses fluxos. |
| Backfill ou migração de documentos `Usuario`/`Despesa` existentes | O campo novo lê `false` quando ausente; `Despesa.Paga` é preservado como está. |
| Preferência por proprietário dos dados, por mês ou por despesa | O usuário escolheu uma preferência única por conta autenticada (`UsuarioLogado.Id`), inclusive em modo compartilhado. |
| Preferência em `localStorage` | O usuário escolheu persistência por conta no backend. |
| Nova aba ou item de menu em Configurações | O usuário escolheu card na aba `Conta`. |
| Restringir navegação ou seleção de meses futuros em `MothYearSelector.vue` | A navegação e o cadastro de previsibilidade continuam livres; só o status/ação de paga em futuro é gateado. |

## Assumptions

| Assumption | Chosen default | Rationale | Confirmed? |
| --- | --- | --- | --- |
| Local da configuração | Card `Pagamento de despesas` na aba `Conta` de Configurações | Resposta do usuário à pergunta de local | y |
| Persistência da preferência | Por conta no backend, via novo campo em `Usuario` e endpoints próprios | Resposta do usuário à pergunta de persistência | y |
| Bloqueio padrão em mês futuro | Badges e ações somem; `paga` preservado e reaparece ao reativar | Resposta do usuário à pergunta de bloqueio | y |
| Preferência em modo compartilhado | Vale a preferência do usuário logado (`UsuarioLogado.Id`), não a do proprietário dos dados | Resposta do usuário à pergunta de modo compartilhado | y |
| Aparência de despesa futura já paga com a opção desligada | Visual neutro: sem badge, sem opacidade de paga e sem ações | Resposta do usuário à pergunta de aparência | y |
| Limite do "nunca" | Lista recomendada: sem chamadas de despesa em futuro bloqueado, sem alterar `paga`/totais, sem mudar atual/passado/somente leitura, sem perda de dados | Resposta do usuário à pergunta de must never | y |

**Open questions:** none - all resolved or logged above.

## Answers

- Q1 Onde configurar: "Configurações → Conta (Recomendado)" - criteria 6, Assumptions.
- Q2 Persistência: "Por conta no backend" - criteria 1, 2, 3, 4, 5, 9, AD-001, Landing.
- Q3 Mês futuro bloqueado: "Badges e ações (Recomendado)" - criteria 11, 12, 13, 14, 15, AD-003, Assumptions.
- Q4 O que nunca pode acontecer: "Lista recomendada (Recomendado)" — "Com a opção desligada, nenhuma chamada marcar-paga/desmarcar-paga/lote parte de mês futuro (nem por duplo clique); a preferência nunca altera o `paga` salvo nem totais; mês atual/passado e usuários somente leitura não mudam; desligar/ligar não perde dados." - Must never, criteria 10, 12, 13, 14, 15, 16, 19, Assumptions.
- Q5 Modo compartilhado: "Do usuário logado (Recomendado)" - criteria 5, 6, AD-002, Assumptions.
- Q6 Aparência de paga antiga: "Visual neutro (Recomendado)" - criteria 15, Assumptions.

## Differences from the source

None - no binding visual source or design capture was provided; the product matches the written request and the answers above.

## Sources

- Pedido escrito do usuário (conversa de 2026-12-27) - sem captura ou design visual - define o problema e o resultado esperado.
- Respostas do usuário às perguntas de produto (conversa de 2026-12-27) - registradas em `## Answers`.
