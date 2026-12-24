import { defineConfig } from "vite";
import vue from "@vitejs/plugin-vue";
import { serviceWorker } from "./pwa/serviceWorker";

const API = "http://localhost:5080";
const proxy = { "/api": API, "/fotos": API, "/marca": API, "/parceiros": API };

export default defineConfig({
  plugins: [vue(), serviceWorker()],
  server: { port: 5173, proxy },
  preview: { port: 4173, proxy },
});
