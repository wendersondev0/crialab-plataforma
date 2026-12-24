const VERSAO = "__VERSAO__";
const ARQUIVOS = __ARQUIVOS__;
const PREFIXO = "crialab-shell-";
const CACHE = `${PREFIXO}${VERSAO}`;
const PAGINA = "/index.html";
const BUSCA_NO_CACHE = { ignoreVary: true };
const ROTAS_DA_API = ["/api/", "/fotos/", "/marca/", "/parceiros/"];

async function guardarShell() {
  const cache = await caches.open(CACHE);
  await cache.addAll(ARQUIVOS);
}

async function apagarVersoesAntigas() {
  const nomes = await caches.keys();
  await Promise.all(nomes.filter((nome) => nome.startsWith(PREFIXO) && nome !== CACHE).map((nome) => caches.delete(nome)));
  await self.clients.claim();
}

async function abrirPagina(pedido) {
  try {
    return await fetch(pedido);
  } catch (falha) {
    const guardada = await caches.match(PAGINA, BUSCA_NO_CACHE);
    if (guardada) return guardada;
    throw falha;
  }
}

async function abrirArquivo(pedido) {
  return (await caches.match(pedido, BUSCA_NO_CACHE)) ?? fetch(pedido);
}

self.addEventListener("install", (evento) => evento.waitUntil(guardarShell()));
self.addEventListener("activate", (evento) => evento.waitUntil(apagarVersoesAntigas()));
self.addEventListener("fetch", (evento) => {
  const { request: pedido } = evento;
  const url = new URL(pedido.url);
  if (pedido.method !== "GET" || url.origin !== self.location.origin) return;
  if (ROTAS_DA_API.some((rota) => url.pathname.startsWith(rota))) return;
  evento.respondWith(pedido.mode === "navigate" ? abrirPagina(pedido) : abrirArquivo(pedido));
});
