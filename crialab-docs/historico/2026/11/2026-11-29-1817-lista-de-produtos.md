# Lista administrativa de produtos

- **Data:** 2026-11-29 18:17 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

O administrador lista o catálogo e pausa, publica, duplica e exclui a peça.

## Decisões

- A duplicata nasce pausada, com vendas zeradas e o título acrescido de “ (cópia)”.
- Quem não é administrador recebe 403. Sem sessão, a tela volta para o login.

## O que foi feito

- A lista mostrou 8 peças, com os totais de modalidade. A busca sem resultado disse “Nenhuma peça nesta vista.”
- Uma cópia foi criada pausada, publicada, pausada de novo e excluída. A lista voltou a 8.
