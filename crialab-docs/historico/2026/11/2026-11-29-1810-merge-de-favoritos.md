# Merge de favoritos

- **Data:** 2026-11-29 18:10 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

No login e no cadastro, os favoritos guardados sem conta entram na pessoa e a lista local some.

## Decisões

- Produto inexistente não entra. Favorito que a conta já tem não duplica. A comparação ignora maiúsculas.
- Se a gravação falhar, o login segue e a lista local permanece.

## O que foi feito

- Sem sessão, a peça `pers-action-figure` ficou no `localStorage`. Depois do login, a lista local sumiu e a peça apareceu em Favoritos. O login voltou para o recibo pedido.
