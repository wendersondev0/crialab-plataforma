import { createApp } from "vue";
import { createPinia } from "pinia";
import App from "./App.vue";
import { router } from "./app/router";
import { registrarServiceWorker } from "./shared/rede";
import "@fontsource-variable/figtree";
import "@fontsource-variable/gabarito";
import "./app/base.css";

createApp(App).use(createPinia()).use(router).mount("#app");

registrarServiceWorker();
