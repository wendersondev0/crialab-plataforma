# Contexto para agentes

Estado em 2026-12-24: as fases 0 a 12 da conversão fecharam e resta o corte (seção 9 do plano). O próximo trabalho está em `planejamento/melhorias-da-loja.md`. Os testes manuais estão em `planejamento/testes-manuais.md`.

Leia isto antes de implementar a conversão. Em seguida leia o plano inteiro. A skill `seguir-planejamento-crialab` manda a ordem dos checkboxes e o fecho `N tarefas feitas de T`.

## Onde está cada coisa

| Pasta | Papel |
| --- | --- |
| `crialab-plataforma-old/` | App atual em Razor Pages. É a fonte do comportamento até o corte. |
| `crialab-frontend/` | Vue 3 + TypeScript + Vite + PrimeVue + Pinia + Vue Router. A home, a busca, a listagem, a ficha, o carrinho, o checkout, o recibo, o contato e o sobre já leem a API. O rodapé da loja lista os parceiros que podem aparecer, com a URL de cada um. `/privacidade` repete o texto-modelo da política e `/Privacy` chega nela. Endereço desconhecido e `/Error` mostram a página de erro, com o identificador da solicitação. O topo, para quem está autenticado, lista até seis avisos: orçamento `respondido`, pedido `aguardando pagamento` ou `pago`, e pergunta respondida. Até 720px, o menu gaveta lista a loja, a conta, o carrinho e, para o papel `Administrador`, a administração. `/conta/entrar`, `/conta/cadastrar` e `/conta/sair` entram, criam a conta e saem. O retorno do login só aceita caminho local. Lembrar de mim guarda o token no `localStorage`; sem a marca, ele fica na sessão. `/conta` mostra e grava nome, telefone e documento em `PUT /api/conta/eu`. O e-mail não muda. Sem sessão, a página manda para o login. A aba Endereços inclui e remove rótulo, CEP e linha. `/conta/pedidos` lista os pedidos da pessoa, com filtros, pagamento simulado, cancelamento e devolução. `/conta/favoritos` lista e remove. `/conta/orcamentos` filtra, aceita um `respondido` com valor e recusa um `respondido`. `/conta/perguntas` separa todas, aguardando e respondidas pelo nome da pessoa. No login e no cadastro, os favoritos anônimos do `localStorage` entram na conta e a lista local some. Sem token, `/conta`, pedidos, favoritos, orçamentos, perguntas e o recibo voltam para o login. A API só devolve lista e recibo do dono; o administrador continua vendo qualquer recibo. `/admin/produtos` lista o catálogo para o papel `Administrador`, com pausa, publicação, duplicata pausada e exclusão. A ficha cria e edita a peça, mostra a prévia do card, grava a foto válida, recusa arquivo inválido e remove a foto. `/admin/personalizados` abre a lista filtrada. `/admin/pedidos` lista os pedidos, troca o status, grava a nota e devolve o valor dos orçamentos `aguardando` ou `respondido`. `/admin/os` lista pedidos com OS ou item personalizado e abre a OS em `aguardando` quando ela ainda não existe. Concluir a ordem entrega o pedido, marca a OS `concluida`, baixa o insumo e desconta 0,05 do primeiro insumo, sem saldo negativo. `/admin/orcamentos` lista os cálculos internos e os orçamentos da loja; o interno novo abre a edição, que grava nome, números, desconto e itens extras. A edição calcula o preço à vista e o preço da Shopee, mostra o aviso de faixa e, sem faixas, não inventa Mercado Livre. `/admin/fiscal` é a aba fiscal de Pedidos: filtra, marca a nota como revisada ou pendente e baixa o CSV. `/admin/perguntas` e `/admin/depoimentos` abrem `/admin/atendimento` na aba `perguntas` ou `depoimentos`. A ficha grava o carrinho e o favorito anônimo no navegador. A página do carrinho lista esses itens, soma e remove por produto, cor e tamanho. O checkout exige `crialab-access-token` e cota frete, cupom e desconto à vista. Confirmar grava o pedido, limpa `crialab-carrinho` e abre `/recibo/:id`. O recibo exige sessão e só aparece para o dono ou para o administrador. O contato é público: os canais são clicáveis e o formulário válido grava mensagem `aberto`. Com sessão, o nome e o e-mail da conta preenchem o formulário. Com token, o favorito e o pedido de orçamento vão para a API. A pergunta da ficha vale sem sessão e, com token, grava o e-mail da conta. A ficha também cota o frete pelo preço da peça. A administração inteira está no Vue: Painel, Produtos, Pedidos, Marketing, Atendimento, Patrimônio, Financeiro (com Mês, Energia e Conciliação), Sistema, Usuários (com Papéis) e Impressão. As telas novas usam `AdminQuadro.vue`, `useAdmin.ts` e `admin.css`. O PWA fica em `pwa/` e `public/`: o service worker sai no build e guarda só o shell. |
| `crialab-backend/` | API com seed em `crialab_api`, Auth, `AdminOnly`, `storage` público, upload de imagem, `GET /api/loja/home`, `GET /api/loja/busca`, `GET /api/loja/produtos`, `GET /api/loja/produtos/{id}`, `POST /api/loja/carrinho/itens`, `POST /api/loja/carrinho/resumo`, `POST /api/loja/checkout/cotacao`, `POST /api/loja/checkout/pedidos`, `GET /api/loja/pedidos/{id}`, `GET`/`POST /api/loja/contato`, `GET /api/loja/sobre`, `GET /api/loja/erro`, `GET /api/loja/notificacoes`, `GET`/`POST /api/loja/favoritos/{produtoId}` e `POST /api/loja/produtos/{id}/orcamentos` e `POST /api/loja/produtos/{id}/perguntas` e `GET /api/loja/produtos/{id}/frete`. No Domain: cálculos da fase 2, a busca da loja, o item e a lista do carrinho, a cotação do checkout, a gravação do pedido com OS, o pedido de orçamento, a pergunta da ficha, o contato da loja e as constantes de status. |
| `crialab-docs/` | Plano, histórico e este contexto. |
| `arquivos-crialab-dm/` | Fotos, planilhas, PDFs e material de redes sociais. Referência humana. Nenhum projeto lê esta pasta. |
| `.claude/` | Skills e regras ativas. |

O Git está na raiz `crialab-plataforma/`. `crialab-plataforma-old/` e `arquivos-crialab-dm/` ficam dentro dela e no `.gitignore`.

## Regras da conversão

- O plano manda: `crialab-docs/planejamento/conversao-razor-para-vue-api.md`.
- Recriar o comportamento que o Razor já tem. Uma melhoria de regra de negócio fica fora da conversão e entra como lacuna, para decisão humana.
- Banco PostgreSQL, tabelas e colunas em snake_case, sem renomear o que já existe.
- Durante a construção, a API usa o banco `crialab_api`. O Razor continua em `crialab`.
- EF Core grava, migra e cuida do Identity. Dapper só lê listas, busca e indicadores.
- Carrinho e favorito anônimo ficam no navegador. Preço, frete, cupom e total são recalculados no servidor.
- `arquivos-crialab-dm` não entra em código, seed nem static files.
- As fotos e a marca que a loja já usa estão em `crialab-plataforma-old/src/CriaLab.Web/wwwroot` (`fotos/`, `marca/`). Essas sim migram para o storage da API.
- Fiscal continua aba de Pedidos. Papéis continua aba de Usuários.
- Texto visível em português.
- Ao terminar um bloco, marcar o item no plano, reler o PageModel Razor correspondente e registrar o que faltou em `planejamento/lacunas.md`.
- Registrar o trabalho em `crialab-docs/historico/`, na pasta do ano e do mês, e atualizar `historico/INDEX.md`.

## O que não fazer nesta etapa

- Não apagar `crialab-plataforma-old`.
- Não apontar a API para o banco `crialab` antes do corte descrito no plano.
- Não colocar o frontend de volta na pasta do Razor. Frontend, backend e docs ficam no repositório `crialab-plataforma`.
- Não forçar push nem reescrever o histórico sem pedido explícito. Commit e push comuns estão liberados.
