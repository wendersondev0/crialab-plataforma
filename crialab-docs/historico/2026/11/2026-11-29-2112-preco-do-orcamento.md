# Preço do orçamento interno

- **Data:** 2026-11-29 21:12 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A edição do orçamento interno calcula o preço à vista e o preço da Shopee enquanto os números mudam.

## Decisões

- A conta usa a fórmula já testada, com arredondamento para cima no preço do site.
- A Shopee só entra quando existem faixas desse canal. Sem faixa, a tela avisa e não mostra Mercado Livre.

## O que foi feito

- No orçamento “Parede de Contenção Moldes”, o site mostrou R$ 59,00 e a Shopee R$ 78,50. Ao aumentar os minutos, o site passou a R$ 65,00 sem gravar. Ao recarregar, os 583 minutos e os R$ 59,00 continuavam salvos.
