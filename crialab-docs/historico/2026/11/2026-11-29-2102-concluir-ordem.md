# Concluir ordem de serviço

- **Data:** 2026-11-29 21:02 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

Concluir a OS entrega o pedido, marca a ordem como `concluida` e desconta 0,05 do primeiro insumo, sem deixar saldo negativo.

## Decisões

- O botão aparece enquanto a OS não está `concluida`, inclusive quando ela ainda não foi aberta.
- A baixa usa o primeiro insumo ordenado pelo id. Saldo 0,01 vira 0.

## O que foi feito

- A ordem do pedido “Peça da tela” mostrou “Ordem concluída.”, com pedido `entregue`, OS `concluida` e insumo baixado. O pedido e o saldo do insumo voltaram ao estado anterior depois da conferência.
