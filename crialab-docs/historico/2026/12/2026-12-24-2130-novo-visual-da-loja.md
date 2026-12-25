# Novo visual da loja

- **Data:** 2026-12-24 21:30

## O que mudou

- Loja e conta do cliente refeitas: fundo branco, títulos em Gabarito, texto em Figtree e ícones do Lucide.
- Base visual em `crialab-frontend/src/app/base.css` e `loja.css`. Peças reutilizáveis em `src/features/loja` (`CartaoProduto`, `EstadoVazio`, `AvisoErro`, `MolduraConta`, `SeletorQuantidade`, `CampoSenha`).
- Início sem carrossel. Os temas abrem a busca filtrada. Os parceiros ficam no rodapé.
- Busca com filtros ao lado, que aplicam ao mudar a opção.
- Carrinho com foto e mudança de quantidade.
- Checkout calcula o frete ao completar o CEP e avisa quando o cupom não vale.
- Meus pedidos mostra as etapas do pedido e pede confirmação antes de cancelar.
- Página de erro escrita para o cliente, com o código só em falha do sistema.
- Logo e mascote em WebP. PrimeVue removido do projeto.
- Administração recebeu só a fonte e o logo leve.

## Prints do roteiro de testes

Ficam no ramo `prints-testes`, só com imagens, e aparecem nos cartões do quadro Teste. Os valores do financeiro nesses prints são fictícios.

## Conferência

- `vue-tsc` e `vite build` sem erro. 94 testes de domínio e 131 de API aprovados.
- Compra completa com cliente de teste, telas em 1366 e 390 px, sem erro no console e sem rolagem lateral.
