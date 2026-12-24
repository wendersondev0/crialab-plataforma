# Testes manuais

Roteiro para conferir a loja inteira à mão. Marque o que passou. Se algo falhar, anote o número da tarefa, o que apareceu e uma captura.

## Antes de começar

- [ ] **00. Subir o projeto**
  - PostgreSQL ligado. Em um terminal, `crialab-backend/src/CriaLab.Api`, rode `dotnet run`. Em outro, `crialab-frontend`, rode `npm install` e `npm run dev`.
  - Abra `http://localhost:5173`. **Esperado:** a home aparece com peças.
  - Contas: o e-mail do administrador e os dos clientes de exemplo estão em `DbSeeder.cs`, e a senha do administrador em `appsettings.Development.json`.
  - Para recomeçar do zero: `/admin`, botão **Restaurar carga inicial**. Ele apaga o que estiver no banco `crialab_api`.

Repita os itens marcados com 📱 também no celular ou com a janela estreita.

## Loja

- [ ] **01. Página inicial** 📱 — `/`
  - Passe o carrossel, clique em modalidade, tema e peça. **Esperado:** cada clique abre a lista ou a ficha certa.
- [ ] **02. Busca e filtros** 📱 — barra do topo e `/busca`
  - Busque um nome, depois algo que não existe. Use categoria, preço, ordem e as marcações. Aperte F5. **Esperado:** os filtros continuam após o F5 e a busca sem resultado oferece limpar.
- [ ] **03. Ficha e frete** 📱 — abra uma peça
  - Troque foto, cor e quantidade. Cote `29101-000`, `29260-000` e `123`. **Esperado:** PAC e SEDEX no primeiro; Entrega Local a R$ 5 também no segundo; erro claro no terceiro.
- [ ] **04. Favorito, pergunta e orçamento**
  - Sem entrar, favorite uma peça e mande uma pergunta. Numa peça personalizada, preencha e peça orçamento. **Esperado:** o favorito fica após F5 e o orçamento pede login.
- [ ] **05. Carrinho** 📱 — `/carrinho`
  - Adicione duas peças, remova uma, aperte F5. **Esperado:** soma certa, contador na barra e o carrinho continua lá.
- [ ] **06. Compra completa** 📱 — `/checkout`
  - Entre como cliente. Escolha um endereço salvo, use o cupom `OFICINA10`, troque entre PIX e cartão, confirme. **Esperado:** 10% de cupom; desconto à vista em PIX e boleto, não no cartão; abre o recibo e o carrinho esvazia.
- [ ] **07. Limite de estoque**
  - Tente comprar mais do que há em estoque numa peça de pronta entrega. Compre até acabar. **Esperado:** a compra acima do estoque é recusada e a peça passa a **Esgotado**.
- [ ] **08. Recibo** — depois da compra
  - Imprima. Copie o endereço e abra com outra conta de cliente. **Esperado:** a outra conta não vê o recibo.
- [ ] **09. Páginas de apoio** 📱 — `/contato`, `/sobre`, `/privacidade`, `/trocas`
  - Mande uma mensagem de contato. Leia com calma privacidade e trocas, que precisam da sua revisão. Abra um endereço inventado. **Esperado:** mensagem enviada; página de erro no endereço inventado.
- [ ] **10. Menu e avisos** 📱
  - No celular, abra e feche o menu. Com a conta do cliente, abra Notificações. **Esperado:** o menu não corta itens e os avisos levam ao pedido ou orçamento.

## Conta do cliente

- [ ] **11. Cadastro, entrada e saída** 📱
  - Crie uma conta, saia, entre com e sem "Lembrar de mim". **Esperado:** senha fraca é recusada; o favorito feito sem login aparece na conta.
- [ ] **12. Bloqueio por senha errada**
  - Numa conta de teste, erre a senha cinco vezes. **Esperado:** a conta fica bloqueada por 15 minutos, mesmo com a senha certa.
- [ ] **13. Sessão longa**
  - Entre, deixe a página aberta por mais de 15 minutos e abra Meus pedidos. **Esperado:** continua conectado.
- [ ] **14. Dados e endereços** 📱 — `/conta`
  - Altere nome e telefone. Inclua e remova um endereço. **Esperado:** tudo continua após F5.
- [ ] **15. Pedidos** 📱 — `/conta/pedidos`
  - Use os filtros. Simule um pagamento, cancele outro pedido e peça devolução de um entregue. **Esperado:** status certo; ao cancelar, o estoque volta.
- [ ] **16. Orçamentos** — `/conta/orcamentos`
  - Aceite um respondido e recuse outro. Se faltar, responda um pela tarefa 21. **Esperado:** o aceito vira pedido aguardando pagamento.
- [ ] **17. Favoritos e perguntas** — `/conta/favoritos`, `/conta/perguntas`
  - Remova um favorito e veja a pergunta da tarefa 04 feita com login. **Esperado:** a resposta aparece depois da tarefa 27.

## Administração: vendas

- [ ] **18. Painel** 📱 — `/admin`
  - **Esperado:** o guia aparece só na primeira vez; os números abrem as listas; Ver loja volta à home.
- [ ] **19. Lista de produtos** — `/admin/produtos`
  - Filtre, pause, publique, duplique e exclua a cópia. **Esperado:** a cópia nasce pausada e peça pausada some da loja.
- [ ] **20. Criar e editar peça** 📱 — `/admin/produtos/novo`
  - Preencha, inclua variação e personalização, envie um arquivo de texto e depois uma foto. **Esperado:** o texto é recusado, a foto aparece na prévia e na loja.
- [ ] **21. Pedidos e orçamentos da loja** — `/admin/pedidos`
  - Mude o status, grave uma nota, devolva o valor de um orçamento. **Esperado:** o cliente vê o status e o valor.
- [ ] **22. Ordem de serviço** — `/admin/os`
  - Abra uma OS e conclua. **Esperado:** pedido entregue e 0,05 a menos no primeiro insumo. Se esse insumo tiver cores, a baixa não aparece na tela (já anotado).
- [ ] **23. Orçamento interno** — `/admin/orcamentos`
  - Crie um, altere peso, horas e itens. Leve o preço da Shopee para perto de R$ 79,99. **Esperado:** o cálculo muda na hora e o aviso sugere R$ 80,00.
- [ ] **24. Fiscal** — `/admin/fiscal`
  - Filtre, marque uma nota como revisada e baixe o CSV. **Esperado:** o arquivo abre no Excel com acentos certos.
- [ ] **25. Marketing** — `/admin/marketing`
  - Mude o cupom e teste no checkout. Crie um parceiro com logo, oculte e remova. Edite um texto de ajuda. **Esperado:** a loja acompanha cada mudança.

## Administração: atendimento e oficina

- [ ] **26. Mensagens** — `/admin/atendimento`
  - Ache a mensagem da tarefa 09 e mude o status. **Esperado:** o filtro por status acompanha.
- [ ] **27. Perguntas e depoimentos** — abas do atendimento
  - Responda uma pergunta. Crie, edite, oculte e remova um depoimento. **Esperado:** a resposta aparece na ficha e a pessoa recebe o aviso.
- [ ] **28. Patrimônio** 📱 — `/admin/patrimonio`
  - Mude o status de uma máquina. Aumente e diminua um saldo até zero. **Esperado:** nunca fica negativo.
- [ ] **29. Impressão** 📱 — `/admin/impressao`
  - Crie um trabalho, imprima, pause, conclua com sucesso e outro com falha. Copie a taxa de falha e lance uma manutenção. **Esperado:** o histórico e a taxa mudam; com produto ligado, o estoque dele cai 1. A baixa do PLA não aparece, porque ele tem cores (já anotado).

## Administração: financeiro e sistema

- [ ] **30. Resumo financeiro** 📱 — `/admin/financeiro`
  - Troque entre mês, ano e geral. Passe o mouse nos cartões. Mude a meta. **Esperado:** os números batem com o que você conhece da oficina.
- [ ] **31. Caderno e CSV** — aba Caderno
  - Filtre, registre uma compra, estorne e baixe o CSV. **Esperado:** o estornado sai dos totais.
- [ ] **32. Lançar e contas** — abas Lançar e Contas
  - Lance uma venda de balcão e um gasto. Crie uma conta a pagar e dê baixa. **Esperado:** os totais mudam.
- [ ] **33. Mês, energia e conciliação** — abas do financeiro
  - Lance pelo Mês. Em Energia, confirme o preço, informe kWh e feche. **Esperado:** o fechamento vira lançamento. Fechar duas vezes soma duas vezes (já anotado).
- [ ] **34. Sistema: loja, vendas e frete** 📱 — `/admin/sistema`
  - Preencha endereço e horário. Mude o frete grátis. Edite uma faixa de CEP e cote. **Esperado:** o rodapé e o checkout acompanham. Desfaça o que for só teste.
- [ ] **35. Sistema: site e avançado**
  - Oculte e publique um parceiro. Crie e remova um tipo de insumo. Mude um parâmetro e uma margem. **Esperado:** o orçamento interno usa os novos valores.
- [ ] **36. Usuários** 📱 — `/admin/usuarios`
  - Crie, edite, bloqueie, desbloqueie e apague uma conta. **Esperado:** bloqueada não entra; conta com pedido não oferece Apagar; a sua própria conta não tem os botões.
- [ ] **37. Papéis** — aba Papéis
  - Crie um papel, atribua, tente excluir em uso, tire e exclua. Tente tirar o seu Administrador. **Esperado:** em uso e o próprio Administrador são recusados.
- [ ] **38. Acesso negado**
  - Entre como cliente e abra `/admin/financeiro`. **Esperado:** aviso de sem acesso e nenhum dado.

## Aplicativo

- [ ] **39. Instalar no computador**
  - Rode `npm run build` e `npm run preview`. Abra `http://localhost:4173` no Chrome ou Edge e clique em instalar. **Esperado:** abre em janela própria com o ícone do mascote.
- [ ] **40. Instalar no celular** 📱
  - Precisa da loja publicada com HTTPS. **Esperado:** ícone na tela inicial e abertura sem a barra do navegador.
- [ ] **41. Sem internet**
  - No app da tarefa 39, com itens no carrinho, pare a API e o `preview` e reabra. **Esperado:** a loja abre com o aviso de sem conexão e o checkout não deixa confirmar.
