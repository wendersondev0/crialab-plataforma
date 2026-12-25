<template>
  <article class="miolo texto-longo">
    <h1>Política de privacidade</h1>
    <p class="entrada">A Cria Lab DM, CNPJ 68.914.190/0001-96, usa seus dados para vender, produzir e entregar suas peças. Esta página explica o que guardamos e o que você pode pedir.</p>
    <h2>Dados que guardamos</h2>
    <p>Conta: nome, e-mail, telefone e senha cifrada. Ninguém da loja consegue ler a sua senha.</p>
    <p>Compra: itens, personalização, endereço, CEP, forma de pagamento escolhida e histórico do pedido. Não guardamos número de cartão.</p>
    <p>Atendimento: mensagens, perguntas e pedidos de orçamento que você enviar.</p>
    <h2>Para que usamos</h2>
    <p>Para cumprir a compra, responder você, emitir documentos fiscais e proteger a sua conta. Não vendemos seus dados.</p>
    <p>Compartilhamos só o necessário com quem participa da entrega, do pagamento ou de uma obrigação legal.</p>
    <h2>O que fica no seu navegador</h2>
    <p>Usamos um cookie de sessão para manter a sua conta aberta. Carrinho e favoritos de visitante ficam guardados no próprio aparelho.</p>
    <h2>Seus direitos</h2>
    <p>Você pode pedir acesso, correção, portabilidade ou exclusão dos seus dados pelo <RouterLink to="/contato">contato</RouterLink>. Registros fiscais e de pedidos ficam guardados pelo prazo que a lei exige.</p>
  </article>
</template>

<script setup lang="ts">
import { RouterLink } from "vue-router";
</script>

<style scoped>
.texto-longo {
  max-width: 760px;
}

.entrada {
  margin-top: 0.75rem;
  font-size: 1.1rem;
}
</style>
