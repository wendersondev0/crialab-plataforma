# Endereços e pedidos da conta

- **Data:** 2026-11-29 17:56 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A conta guarda e remove endereços. Os pedidos da pessoa filtram, simulam pagamento, cancelam e registram devolução.

## Decisões

- O CEP guarda só os dígitos. Apelido vazio vira “Extra”.
- Andamento continua sendo só `pago` e `enviado`. `em produção` aparece em Todos, como no Razor.
- Pagar e cancelar só valem para `aguardando pagamento` e `novo`. Devolver só vale para `entregue`.

## O que foi feito

- A lista vazia disse “Nenhum endereço guardado.” Um endereço com CEP pontuado entrou como dígitos e a remoção devolveu a lista vazia.
- Sem pedidos, a tela disse “Nenhum pedido por aqui.” Com um pedido em aberto, Aguardando mostrou pagar e cancelar. O pagamento simulado tirou o pedido desse filtro e Em andamento passou a mostrar o recibo.
- Com a API parada, a lista de pedidos avisou que não carregou.
