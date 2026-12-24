import { createApp } from "vue";
import { createPinia } from "pinia";
import PrimeVue from "primevue/config";
import Aura from "@primevue/themes/aura";
import { definePreset } from "@primevue/themes";
import App from "./App.vue";
import { router } from "./app/router";
import { registrarServiceWorker } from "./shared/rede";
import "./app/base.css";

const CriaLab = definePreset(Aura, {
  semantic: {
    primary: {
      50: "{orange.50}",
      100: "{orange.100}",
      200: "{orange.200}",
      300: "{orange.300}",
      400: "{orange.400}",
      500: "{orange.500}",
      600: "{orange.600}",
      700: "{orange.700}",
      800: "{orange.800}",
      900: "{orange.900}",
      950: "{orange.950}",
    },
  },
});

createApp(App).use(createPinia()).use(router).use(PrimeVue, {
  theme: {
    preset: CriaLab,
    options: { darkModeSelector: false },
  },
}).mount("#app");

registrarServiceWorker();
