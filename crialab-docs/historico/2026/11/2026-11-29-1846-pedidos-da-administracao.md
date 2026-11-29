# Pedidos da administração

- **Data:** 2026-11-29 18:46 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A administração lista os pedidos, troca o status e grava a nota.

## Decisões

- Só entram os status da lista: `novo`, `aguardando pagamento`, `pago`, `em produção`, `enviado`, `entregue`, `cancelado` e `devolvido`.
- O líquido desconta o frete quando a loja repassa o frete.

## O que foi feito

- A lista mostrou os pedidos com total, líquido, itens e nota.
- Um pedido passou a `em produção` e voltou a `pago`, com a frase “Status atualizado.”
