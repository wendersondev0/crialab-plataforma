<template>
  <article class="miolo texto-longo">
    <h1>Trocas e devoluções</h1>
    <p class="entrada">Comprou pelo site e algo não saiu como esperado? Veja como resolver.</p>
    <h2>Desistência em até 7 dias</h2>
    <p>Na compra pela internet, você pode desistir em até 7 dias corridos depois de receber a peça. Devolvemos o valor pago, incluindo o frete.</p>
    <h2>Peça com defeito</h2>
    <p>Se a peça chegou quebrada ou com defeito, mande fotos assim que perceber. O prazo legal para reclamar é de 90 dias em produtos duráveis.</p>
    <h2>Peças personalizadas</h2>
    <p>Confira nomes, cores e medidas antes de confirmar. Se a peça vier diferente do que foi combinado, refazemos ou devolvemos o valor.</p>
    <h2>Como pedir</h2>
    <p>Abra <RouterLink to="/conta/pedidos">Meus pedidos</RouterLink> e escolha Pedir devolução no pedido entregue, ou fale com a gente pelo <RouterLink to="/contato">contato</RouterLink>. Combinamos o envio da peça e o reembolso por lá.</p>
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
