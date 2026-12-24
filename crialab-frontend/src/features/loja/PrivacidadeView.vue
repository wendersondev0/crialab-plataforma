<template>
  <div class="loja">
    <header class="topo">
      <RouterLink class="marca" to="/">Cria Lab DM</RouterLink>
      <p class="atalho">Privacidade</p>
    </header>
    <main class="miolo">
      <h1>Política de privacidade</h1>
      <p>A Cria Lab DM, CNPJ 68.914.190/0001-96, usa seus dados para vender, produzir e entregar suas peças. Esta página explica o que guardamos e o que você pode pedir.</p>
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
    </main>
  </div>
</template>

<script setup lang="ts">
import { RouterLink } from "vue-router";
</script>

<style scoped>
.loja {
  min-height: 100vh;
  color: #1b2430;
  background: #f7f4ee;
  font-family: "Segoe UI", sans-serif;
}

.topo {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem 1rem;
  align-items: center;
  justify-content: space-between;
  padding: 0.85rem 1rem;
  background: #e8772a;
  color: #fff;
}

.marca,
.atalho {
  margin: 0;
  color: #fff;
  font-weight: 800;
  text-decoration: none;
}

.miolo {
  width: min(1120px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.25rem 0 2.5rem;
}

p {
  max-width: 42rem;
  color: #5c6b7a;
}
</style>
