import { createHash } from "node:crypto";
import { readFileSync } from "node:fs";
import type { Plugin } from "vite";

const MODELO = new URL("./sw.js", import.meta.url);
const ARQUIVOS_FIXOS = ["/index.html", "/manifest.webmanifest", "/icones/icone-192.png", "/icones/favicon-48.png"];
const TAMANHO_DA_VERSAO = 12;

export function serviceWorker(): Plugin {
  return {
    name: "crialab-service-worker",
    apply: "build",
    generateBundle(_, pacote) {
      const gerados = Object.keys(pacote).filter((nome) => /\.(js|css|woff2)$/.test(nome)).map((nome) => `/${nome}`);
      const modelo = readFileSync(MODELO, "utf8");
      const arquivos = JSON.stringify([...ARQUIVOS_FIXOS, ...gerados]);
      const versao = createHash("sha256").update(modelo).update(arquivos).digest("hex").slice(0, TAMANHO_DA_VERSAO);
      this.emitFile({ type: "asset", fileName: "sw.js", source: modelo.replace("__VERSAO__", versao).replace("__ARQUIVOS__", arquivos) });
    },
  };
}
