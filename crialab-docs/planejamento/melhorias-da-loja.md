# Melhorias da loja

Plano seguinte à conversão. A ordem é a recomendada: primeiro o que impede vender, depois o que aumenta venda, depois o que poupa trabalho na oficina.

Cada item só fecha com API, tela e teste prontos. Os itens com **Decisão** dependem de uma escolha da pessoa.

## Fase A — O que falta para vender de verdade

- [ ] **Pagamento por Pix e cartão.** Hoje o pagamento é simulado e o pedido fica em `aguardando pagamento`.
  - **Decisão:** qual provedor contratar. Sugestão: Mercado Pago, por ter Pix, cartão e boleto numa integração só. Confira as taxas antes.
  - Pronto quando: o cliente paga no checkout, o aviso do provedor muda o pedido para `pago`, um aviso repetido não duplica nada e nenhum dado de cartão passa pela API.
- [ ] **Reserva de estoque com prazo.** O pedido baixa o estoque na confirmação. Com pagamento real, pedido abandonado prende a peça.
  - Pronto quando: pedido não pago no prazo é cancelado sozinho e o estoque volta.
- [ ] **E-mail da loja.** Confirmação do pedido, pagamento, envio e resposta de orçamento.
  - **Decisão:** qual serviço de envio usar e qual endereço remetente.
  - Pronto quando: cada mudança manda um e-mail e a falha no envio não derruba o pedido.
- [ ] **Recuperar senha.** Hoje quem esquece a senha perde a conta. Depende do e-mail.
  - Pronto quando: o link vale uma vez, expira, e a tela não revela se o e-mail existe.
- [ ] **Hospedagem, domínio e HTTPS.** Front e API no mesmo endereço.
  - **Decisão:** servidor e domínio.
  - Pronto quando: a loja abre no domínio, com `Jwt:Chave` e senha de administrador novas, e o limite de tentativas enxerga o IP real atrás do proxy.
- [ ] **Backup do banco e das fotos.** Diário, guardado fora do servidor.
  - Pronto quando: uma restauração foi feita de verdade em outro banco.
- [ ] **Textos legais.** Privacidade e trocas foram escritos como modelo.
  - **Decisão:** a pessoa revisa os dois textos, com atenção ao arrependimento em 7 dias e às peças personalizadas.
- [ ] **Dados da loja.** Endereço e horário estão vazios e por isso não aparecem no rodapé. A home ainda mostra uma frase que explica a própria página; trocar por um texto de venda.
- [ ] **Corte do Razor.** Seção 9 do plano da conversão.

## Fase B — Vender mais

- [ ] **Frete real por peso e medida.** Hoje o valor vem de faixas de CEP digitadas. Pronto quando a cotação usa peso e medida da peça e volta para as faixas se a transportadora falhar.
- [ ] **Código de rastreio.** Campo no pedido, link na conta do cliente e no e-mail de envio.
- [ ] **Avaliação após a entrega.** Só quem recebeu avalia, com nota, texto e foto, e a oficina aprova antes de publicar.
- [ ] **Prévia ao compartilhar.** WhatsApp e Instagram leem título, foto e preço da peça. Hoje toda página mostra a mesma prévia genérica, porque o conteúdo nasce no navegador.
- [ ] **Busca no Google.** Mapa do site, endereço legível por peça e dados de produto.
- [ ] **Envio do arquivo do cliente.** Na peça personalizada só o nome do arquivo é guardado. Pronto quando a oficina abre a foto enviada, com limite de tamanho e tipo.
- [ ] **Conversa no orçamento.** Cliente e oficina trocam mensagens e versões de preço no próprio pedido de orçamento.
- [ ] **Cupons variados.** Validade, limite de uso, valor mínimo e mais de um cupom ativo.
- [ ] **Carrinho na conta.** O mesmo carrinho no celular e no computador.
- [ ] **Avise-me quando chegar.** Para peça esgotada. Depende do e-mail.
- [ ] **Medição de visitas e vendas.** Visita, ficha, carrinho e compra, com aviso de privacidade ajustado.

## Fase C — Poupar trabalho na oficina

- [ ] **Saldo do insumo por cor.** A impressão e a compra alteram um total que a tela não mostra quando o insumo tem cores. Pronto quando a pessoa escolhe a cor na compra e na impressão e o saldo visível muda.
- [ ] **Estoque sem baixa dupla.** Venda e impressão tiram do mesmo estoque. Pronto quando a impressão de peça pronta soma no estoque e a de peça vendida não mexe nele.
- [ ] **Consumo real na OS.** Concluir a ordem baixa sempre 0,05 do primeiro insumo. Usar o peso e o material da peça.
- [ ] **Pedido pago vira trabalho de impressão.** Um botão na OS cria o item na fila com peça e peso preenchidos.
- [ ] **Venda da loja entra no financeiro.** Pedido pago vira receita, com a taxa do provedor como despesa, e o estorno desfaz.
- [ ] **Trava no fechamento de energia.** Avisar quando o mês já foi fechado e permitir refazer.
- [ ] **Aviso de estoque mínimo.** No painel, com a lista do que comprar.
- [ ] **Painel com pendências do dia.** Pedidos a enviar, orçamentos sem resposta, perguntas e contas a vencer.
- [ ] **Etiqueta e lista de separação.** Impressão com endereço e itens.
- [ ] **Pedido em produção no filtro "Em andamento".** Hoje some do filtro do cliente.
- [ ] **Nota fiscal eletrônica.** Hoje o fiscal é só controle manual. **Decisão:** falar com a contabilidade antes, pelo enquadramento de MEI.

## Fase D — Segurança e manutenção

- [ ] **Encerrar o acesso na hora.** Conta bloqueada continua valendo por até 15 minutos.
- [ ] **Várias sessões.** Entrar no celular derruba a renovação do computador. Guardar uma sessão por aparelho e listar na conta.
- [ ] **Segunda etapa no login da administração.**
- [ ] **Registro de ações da administração.** Quem mudou preço, status, papel e estorno.
- [ ] **Exportar e apagar os próprios dados.** Pedido do cliente pela conta, conforme a LGPD.
- [ ] **Testes automáticos e entrega.** Rodar testes e compilação a cada envio ao GitHub, e o smoke de navegador antes de publicar.
- [ ] **Registro de erros em produção.** Aviso quando a API falhar, sem dados pessoais no registro.
- [ ] **Imagens leves.** Gerar tamanhos menores e WebP no envio das fotos. O logo e o mascote da loja já estão em WebP.
- [ ] **Contraste e teclado na administração.** A loja já foi refeita com contraste e foco visível. Falta a administração, que ainda tem botão laranja com texto branco, e o teste com leitor de tela.
- [ ] **Loja em partes menores.** As telas da loja carregam todas juntas; só a administração já é dividida.
- [ ] **Atualizar o `vue-tsc`.** O `npm audit` acusa três avisos moderados, só em ferramenta de desenvolvimento.

## Por onde começar

A Fase A na ordem escrita. O primeiro passo é escolher o provedor de pagamento, porque a conta costuma exigir documentos e aprovação.
