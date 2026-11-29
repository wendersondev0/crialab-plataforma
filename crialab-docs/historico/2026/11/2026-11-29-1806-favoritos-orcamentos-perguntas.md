# Favoritos, orçamentos e perguntas

- **Data:** 2026-11-29 18:06 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A conta lista e remove favoritos, acompanha orçamentos e mostra as perguntas feitas nos anúncios.

## Decisões

- Aceitar só vale para orçamento `respondido` com valor. O pedido nasce `aguardando pagamento`, com forma `orcamento` e endereço “A confirmar”.
- Recusar só vale para `respondido`.
- A pergunta entra na conta quando o autor é o nome, o usuário ou o e-mail da pessoa.

## O que foi feito

- A lista vazia de favoritos disse “Nenhum favorito.” Uma peça salva na ficha apareceu na conta e a remoção devolveu a lista vazia.
- Sem orçamento, a tela disse “Nenhum orçamento.” Um pedido novo ficou em aberto, sem botão de aceitar, porque ainda não tem valor. Aceitar e recusar foram conferidos na API.
- A pergunta enviada na ficha apareceu em Todas e em Aguardando. Respondidas ficou vazio.
