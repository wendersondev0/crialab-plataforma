# Fiscal dos pedidos

- **Data:** 2026-11-29 21:18 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

O fiscal entrou como aba de Pedidos, com filtros, revisão da nota e exportação CSV.

## Decisões

- Os totais do topo contam todos os pedidos. A lista é que obedece à busca, ao status, ao documento, à nota e à ordem.
- Sem recibo, a nota não muda. O CSV usa o mesmo filtro da tela e sai com o cabeçalho do Razor.

## O que foi feito

- O pedido `ped-fiscal-tela` apareceu com recibo, foi marcado como revisado e o CSV dessa busca foi baixado. A busca sem resultado mostrou a lista vazia. O pedido foi apagado depois da conferência.
