<template>
  <div>
    <TopoLoja />
    <RouterView />
    <RodapeLoja />
  </div>
</template>

<script setup lang="ts">
import { RouterView } from "vue-router";
import RodapeLoja from "../features/loja/RodapeLoja.vue";
import TopoLoja from "../features/loja/TopoLoja.vue";
</script>
