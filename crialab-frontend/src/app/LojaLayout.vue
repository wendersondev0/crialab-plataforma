<template>
  <div class="loja">
    <a class="pular" href="#conteudo">Pular para o conteúdo</a>
    <TopoLoja />
    <main id="conteudo" tabindex="-1">
      <RouterView />
    </main>
    <RodapeLoja />
  </div>
</template>

<script setup lang="ts">
import { RouterView } from "vue-router";
import RodapeLoja from "../features/loja/RodapeLoja.vue";
import TopoLoja from "../features/loja/TopoLoja.vue";
import "./loja.css";
</script>

<style scoped>
.pular {
  position: absolute;
  left: 1rem;
  z-index: 100;
  padding: 0.7rem 1rem;
  border-radius: 0 0 10px 10px;
  background: var(--tinta);
  color: #fff;
  transform: translateY(-110%);
}

.pular:focus {
  transform: none;
}
</style>
