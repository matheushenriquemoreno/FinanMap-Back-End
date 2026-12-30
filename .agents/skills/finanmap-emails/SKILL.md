---
name: finanmap-emails
description: >-
  Padrão visual, técnico e de segurança para criar, remodelar, ajustar ou testar
  e-mails transacionais do FinanMap (Login, Lembretes de Custo Fixo e novos
  fluxos) no Back-End e no Stitch. Use sempre que a tarefa envolver templates em
  Application/Email/Htmls/, previews em Template-emails/ ou o projeto Stitch de
  e-mails do FinanMap.
---

# E-mails Transacionais do FinanMap

Procedimento e padrão aprovado para todos os e-mails enviados via Resend pelo
`FinanMap-Back-End`.

## 1. Referência de design no Stitch

- **Projeto Canvas:** `FinanMap — E-mails Transacionais`
  - **ID:** `10790557266683399307`
  - **URL:** https://stitch.google.com/projects/10790557266683399307
- **Base aprovada:** **Direção 6 — Clean Sóbria Centralizada** (sem ícones,
  layout centralizado com card secundário tracejado, código de acesso em preto
  `#111827`).
  - `Direção 6 — Login` (`node_2575808764574802976`)
  - `Direção 6 — Lembrete 3 dias` (`node_14282757385447548642`)
  - `Direção 6 — Lembrete Hoje` (`node_4363041079292925811`)

## 2. Identidade visual aprovada

- **Superfície externa e container:**
  - Fundo externo `#f7f7f7` e card branco único `600px` (`#ffffff`, borda
    `1px solid #e5e7eb`, `border-radius: 18px`), **sem cabeçalho escuro**.
- **Topo branco centralizado:**
  - Monograma **`FM`** em HTML/CSS puro (`30x30`, `border-radius: 8px`,
    `background-color: #1d169c`, texto `#ffffff`) seguido do nome `FinanMap`
    (`#111827`). **Não usar** a logo PNG `logo-sem-fundo.png` nos e-mails.
- **Tipografia:**
  - Stack do sistema em todo o e-mail:
    `-apple-system, BlinkMacSystemFont, 'Inter', 'Segoe UI', Roboto, Helvetica, Arial, sans-serif`.
  - Código de acesso em monoespaçada tabular (`'SFMono-Regular', Consolas, 'Liberation Mono', Menlo, monospace`
    com `font-variant-numeric: tabular-nums`) na cor preta sóbria (`#111827`),
    dentro de caixa `#f9fafb` com borda `1px solid #e5e7eb` (`border-radius: 12px`).
- **Card secundário com divisórias tracejadas:**
  - Container `#f9fafb` com borda `1px solid #e5e7eb` e `border-radius: 12px`.
  - Divisórias entre itens (todos exceto o último):
    `border-bottom: 1px dashed #e5e7eb;`.
  - Indicadores numerados neutros (`1`, `2`, ...) em HTML/CSS puro (`30x30`,
    `border-radius: 8px`, fundo `#ffffff`, borda `1px solid #e5e7eb`, texto `#6b7280`).
- **Sem ícones gráficos nem `<svg>`:**
  - Não usar `<svg>` inline, imagens externas ou ícones decorativos.
- **Estados de lembrete:**
  - **3 dias (antecedência):** subtítulo hero em `#4b5563`; pílula central
    (`#f0fdfa`, borda `1px solid #99e2d8`, texto `#15756b`, `font-weight: 600`)
    e pílula por item (`#f0fdfa`, borda `1px solid #bfeae4`, texto `#15756b`).
  - **Hoje (urgência):** subtítulo hero em `#c10015` (`font-weight: 600`); pílula
    central e pílula por item em `#fef2f2` com borda `1px solid #f5b8bf` e texto
    `#c10015` (`font-weight: 700`).

## 3. Regras de compatibilidade (Gmail, Outlook, Apple Mail)

1. Layout **exclusivamente em `<table>`** com `role="presentation"` e estilos
   inline (nunca `display: flex` ou `grid`).
2. **Sem `<svg>` inline** e **sem ícones gráficos**: usar apenas indicadores
   numerados neutros em HTML/CSS puro (`1`, `2`, ...) e pílulas tipográficas.
3. **Sem imagens externas ou fontes remotas obrigatórias:** manter o e-mail 100%
   independente de CDN/hospedagem para logos, ícones ou fontes.
4. **Não usar `min-height: 100vh`** na tabela externa.
5. Remover prefixos de exploração do Stitch (ex.: `"Direção 6 — "`) da tag `<title>`.

## 4. Segurança em templates C#

- Aplicar `WebUtility.HtmlEncode(...)` em **todos** os dados dinâmicos
  (código, nome de usuário, nomes de itens) e tratar listas possivelmente nulas.
- Ao substituir múltiplos placeholders com `.Replace(...)`, substituir todos os
  placeholders internos (inclusive `@itensHtml`) **antes** de dados
  fornecidos pelo usuário (ex.: `@nomeUsuario`) para evitar injeção cruzada.

## 5. Checklist de arquivos e validação

1. Atualizar/criar o gerador C# em
   `Modulos/GerenciamentoMensal/Application/Email/Htmls/`.
2. Manter os previews estáticos sincronizados em
   `Template-emails/` (`login.html`,
   `lembrete-custo-fixo.html` e `lembrete-custo-fixo-hoje.html`).
3. Atualizar/criar testes xUnit em
   `Modulos/GerenciamentoMensal/Tests/`:
   - Validar placeholders não residuais, ausência de `<svg>`, `min-height: 100vh`
     e `logo-sem-fundo`, presença de `>FM</div>`, código em `#111827`,
     divisória `1px dashed #e5e7eb`, numeração de itens e badges dos estados
     `3 dias` e `hoje`.
   - Para asserções de texto visível acentuado em pt-BR (codificado por
     `WebUtility.HtmlEncode`), usar `WebUtility.HtmlDecode(html)`.
   - Para proteção XSS e injeção cruzada, validar o escape (`&lt;script&gt;`,
     `&lt;img ...`) no HTML bruto.
4. Executar exatamente os checks do CI (`.github/workflows/tests.yml`) na raiz do `FinanMap-Back-End`:
   ```powershell
   dotnet build Modulos/GerenciamentoMensal/FinancasPessoais.sln -c Release
   dotnet test Modulos/GerenciamentoMensal/FinancasPessoais.sln -c Release --no-build
   ```
