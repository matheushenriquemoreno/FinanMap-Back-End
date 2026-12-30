verified_sha: frontend fbc9dbe83c0f4d4275802677842567668e4e5b2c / backend 2568bbf3f8a04272bfa56f062e005d701c2a83f5

# Review - despesa paga em mês futuro

**Veredito:** Aprovado. O que foi entregue atende ao pedido (marcar/desmarcar como paga restrito ao mês atual e anteriores por padrão, com preferência configurável por conta em Configurações → Conta), às seis respostas de `## Answers` e aos critérios 1–19. Nenhum problema de comportamento foi confirmado por probe e não há capturas visuais para comparar.

## Findings

Nenhum achado confirmado por probe e nenhuma linha `differs` (o plano registra que não houve captura/design visual de origem; a comparação visual foi feita no app rodando em desktop 1280×800 e mobile 390×844 contra o que o plano promete).

## Notes

- Verificação de UI feita no app rodando (`http://localhost:9000`) com preferência e chamadas de despesa **stubadas no navegador** via `network route` (nada foi gravado no backend): GET `false`/`true`/abortado, PUT 200/abortado, POST `marcar-paga`/`desmarcar-paga` stubados e, no teste de lote, tentativa de stub de relatório descartada. Ao final, o MongoDB/API confirmou `permitirMarcarComoPagaEmMesesFuturos=false` e `paga` originais (Luz atual=true, Internet atual=false, Aluguel futuro=true, Academia futura=true).
- Mês atual (2026-12, preferência false): badges `Paga`/`Pendente`, opacidade `despesa-paga`, cursor/duplo clique e 3 ações por linha (editar, alternar paga, excluir); menu mobile com `Marcar como paga`/`Desmarcar como paga`.
- Mês futuro (2027-01, preferência false): sem badges, sem classe `despesa-paga`, sem `cursor-pointer`, sem tooltip de duplo clique, apenas 2 ações por linha (editar/excluir); duplo clique na descrição não gerou nenhuma chamada `marcar-paga`; com linhas selecionadas, botão desktop e item mobile `Marcar como pagas` ausentes (desktop: só `date_range` e `delete_forever`; mobile: só `Enviar para o próximo mês` e `Excluir selecionados`); menu mobile da linha só com `Editar`/`Excluir`.
- Preferência true (stub no navegador): mês futuro 2027-01 volta a mostrar `Paga` nos dois itens pagos, opacidade, cursor, 3 ações por linha e menus de lote; clicar no alternar de linha paga emitiu `POST /api/Despesas/{id}/desmarcar-paga`; no mês atual, linha não paga emitiu `POST /api/Despesas/{id}/marcar-paga`.
- Toggle em Configurações → Conta (desktop e mobile, sem overflow horizontal; no mobile o card empilha título/descrição e toggle): alternar desligando enviou `PUT /api/usuarios/configuracoes/despesas`, mostrou notificação positiva e removeu badges/ações do mês futuro aberto sem nenhuma chamada a `/api/Despesas`; religar mostrou novamente os mesmos `paga` salvos (Aluguel e Academia como `Paga`).
- Falha do GET inicial (rota abortada): manteve `false`, notificou erro de indisponibilidade e mês futuro continuou sem badges/ações. Falha do PUT (rota abortada): toggle permaneceu no valor anterior (`true`), notificou erro e mês futuro continuou com badges/ações regidos pelo valor anterior.
- Logout pelo menu `Sair` limpou `token`/`refreshToken` e voltou ao login; nova sessão com GET retornando `false` voltou a bloquear 2027-01.
- Backend via curl: `GET /api/usuarios/configuracoes/despesas` com JWT retorna `200 {"permitirMarcarComoPagaEmMesesFuturos":false}`, sem token retorna `401`; o relatório mensal inclui `ano`/`mes` em cada despesa, então as guardas de `alternarPaga`/lote recebem o período real.
- Revisão de código sem confirmação de defeito: `PUT` grava apenas o campo no `Usuario` carregado por `UsuarioLogado.Id` (ignora `X-Proprietario-Id`), espelhando o padrão de custos fixos e invalidando o cache; `podeAlternarPaga` é reativo a `mesAtual`, à preferência e ao timer de 60 s limpo no unmount; `DespesaTableRow` bloqueia botão, item mobile, duplo clique e duplo toque quando a prop é `false`.
- Nota menor (não confirmada como alcançável na UI): em `usuario-preferencias-store.ts`, se `atualizarPermitir...` iniciar enquanto `carregarPreferencias` ainda está em voo, o `finally` da carga não zera `carregando` (fica `true`); hoje o toggle fica desabilitado durante a carga, impedindo esse caminho pela tela.
- Nota menor: `DespesaPagaHelper.chaveMes` usa o mês de referência como fallback quando `ano`/`mes` faltam, tratando objeto malformado como mês atual (o relatório real sempre traz os campos; as linhas também escondem os controles pelo mês exibido).
- Nota menor: o app não tem listener de evento `storage` para "remoção de token em outra aba"; o reset da preferência ocorre via `clearSession`/`startSession` na próxima transição de sessão (logout, falha de refresh, novo login), como implementado no `SessionManager.resetStores`.
- Nota menor (backend): no `GET`, o fallback quando `GetById` retorna nulo acessa `UsuarioLogado.Usuario`, que consulta o repositório de novo e lança exceção de autenticação se o usuário não existir; cenário inalcançável para JWT válido de usuário existente.
- Não há capturas em `.specs/features/despesa-paga-mes-futuro/captures/`; inventário visual linha a linha não se aplica. No backend há apenas arquivos não rastreados pré-existentes (`AGENTS.md`, `docs/`); nenhum código foi alterado por esta revisão.
