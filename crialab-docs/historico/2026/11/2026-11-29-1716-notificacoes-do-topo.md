# Notificações do topo

- **Data:** 2026-11-29 17:16 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

O topo da loja abre os avisos de quem está autenticado: orçamento respondido, pedido aguardando pagamento ou pago, e pergunta respondida.

## Decisões

- Visitante recebe lista vazia. O aviso de pergunta só entra quando o nome completo da conta bate com o autor e a resposta não está vazia.
- A ordem copia o Razor: até quatro orçamentos, até quatro pedidos, até três perguntas, e no máximo seis no total. Os mais recentes vêm primeiro dentro de cada grupo.
- O link do orçamento vai para `/conta/orcamentos`, o do pedido para `/conta/pedidos` e o da pergunta para `/conta/perguntas`. Essas telas ainda são da fase da conta.

## O que foi feito

- Sem sessão, o popup disse “Nenhuma notificação.” Com o cliente de exemplo, apareceram o orçamento respondido e o pedido aguardando pagamento. Em 390px não houve rolagem horizontal. Com a API parada, o popup avisou que não carregou.
