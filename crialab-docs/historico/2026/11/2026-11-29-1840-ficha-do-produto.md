# Ficha do produto

- **Data:** 2026-11-29 18:40 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A administração cria e edita a peça, com prévia do card, foto e o atalho de personalizados.

## Decisões

- Título vazio não grava. Modalidade `personalizado` define o tipo e marca a peça como personalizável.
- Foto inválida mostra a mensagem da API e não entra na ficha. Remover apaga o arquivo da peça.

## O que foi feito

- A ficha de uma peça existente mostrou preço, variações e a prévia. O título digitado apareceu no card.
- Um arquivo de texto foi recusado com “Use JPG, PNG, WEBP ou GIF.”
- Um produto novo, sem título, permaneceu na ficha. Com título, foi salvo e depois excluído da lista.
- `/admin/personalizados` abriu a lista com a modalidade personalizado.
