<template>
  <div>
    <RouterView />
    <RodapeLoja />
  </div>
</template>

<script setup lang="ts">
import { RouterView } from "vue-router";
import RodapeLoja from "../features/loja/RodapeLoja.vue";
</script>
