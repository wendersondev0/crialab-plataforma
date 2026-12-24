<template>
  <div class="loja">
    <header class="topo">
      <RouterLink class="marca" to="/">Cria Lab DM</RouterLink>
      <p class="atalho">Trocas</p>
    </header>
    <main class="miolo">
      <h1>Trocas e devoluções</h1>
      <p>Comprou pelo site e algo não saiu como esperado? Veja como resolver.</p>
      <h2>Desistência em até 7 dias</h2>
      <p>Na compra pela internet, você pode desistir em até 7 dias corridos depois de receber a peça. Devolvemos o valor pago, incluindo o frete.</p>
      <h2>Peça com defeito</h2>
      <p>Se a peça chegou quebrada ou com defeito, mande fotos assim que perceber. O prazo legal para reclamar é de 90 dias em produtos duráveis.</p>
      <h2>Peças personalizadas</h2>
      <p>Confira nomes, cores e medidas antes de confirmar. Se a peça vier diferente do que foi combinado, refazemos ou devolvemos o valor.</p>
      <h2>Como pedir</h2>
      <p>Abra <RouterLink to="/conta/pedidos">Meus pedidos</RouterLink> e escolha Pedir devolução no pedido entregue, ou fale com a gente pelo <RouterLink to="/contato">contato</RouterLink>. Combinamos o envio da peça e o reembolso por lá.</p>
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
