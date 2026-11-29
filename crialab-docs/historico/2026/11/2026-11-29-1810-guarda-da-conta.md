# Guarda da conta

- **Data:** 2026-11-29 18:10 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A área da conta e o recibo exigem sessão. Lista e recibo só saem para o dono.

## Decisões

- O administrador continua abrindo qualquer recibo, como a tela atual.
- Sair não exige sessão.

## O que foi feito

- Sem token, `/conta/pedidos` e `/recibo/ped-e2ea3356` foram para o login com o endereço de volta.
- Com sessão, o recibo do próprio pedido abriu. Um identificador de outra pessoa mostrou “Recibo não encontrado.”
