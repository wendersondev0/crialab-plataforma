# Valor do orçamento

- **Data:** 2026-11-29 20:56 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A administração devolve um valor ao orçamento do cliente e o status passa a `respondido`.

## Decisões

- A lista mostra os orçamentos `aguardando` e `respondido`, do mais novo para o mais antigo.
- Devolver o valor grava o número e marca `respondido`, mesmo quando o orçamento já tinha resposta.

## O que foi feito

- Um orçamento “Peça da tela”, ainda sem preço, recebeu R$ 25 e passou a `respondido`, com a frase “Valor devolvido ao cliente.”
