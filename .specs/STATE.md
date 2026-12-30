# Estado do Projeto — FinanMap Back-End

## Decisões Arquiteturais

| ID | Decisão | Justificativa | Status | Data |
| --- | --- | --- | --- | --- |
| AD-001 | A preferência de permitir marcar despesas como pagas em meses futuros é persistida por conta em `Usuario.PermitirMarcarComoPagaEmMesesFuturos` (padrão `false`) e exposta em `GET`/`PUT /api/usuarios/configuracoes/despesas` com `{ "permitirMarcarComoPagaEmMesesFuturos": boolean }`. | Persistência por conta no back-end em vez de `localStorage`; o campo e a rota seguem o padrão de `/api/usuarios/configuracoes/custos-fixos`. | active | 2026-12-27 |
| AD-002 | Preferências de conta em `/api/usuarios/configuracoes/*` são lidas e gravadas pelo `UsuarioLogado.Id` (usuário autenticado), ignorando `X-Proprietario-Id` e o proprietário do contexto compartilhado. | Preferências pessoais pertencem ao usuário autenticado mesmo durante visualização/edição de conta compartilhada; segue o precedente de `ServiceUsuario.AtualizarAvatarAsync`. | active | 2026-12-27 |
| AD-003 | O bloqueio de marcação de despesa como paga em meses futuros, quando a preferência está desligada, vive na UI e nos handlers do front-end; os endpoints `marcar-paga`/`desmarcar-paga` do back-end não mudam. | Mantém a API de despesas compatível com chamadas diretas enquanto a preferência controla o comportamento da interface. | active | 2026-12-27 |
