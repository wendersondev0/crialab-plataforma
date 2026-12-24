# Cria Lab — frontend

PWA em Vue 3, TypeScript, Vite, PrimeVue, Pinia e Vue Router. Traz a loja, a conta do cliente e a administração.

## Subir

A API precisa estar em `http://localhost:5080`. O Vite repassa `/api`, `/fotos`, `/marca` e `/parceiros` para ela.

```powershell
npm install
npm run dev
```

A loja abre em `http://localhost:5173` e a administração em `http://localhost:5173/admin`.

## Versão de produção e PWA

O service worker só existe na versão compilada:

```powershell
npm run build
npm run preview
```

Abra `http://localhost:4173` para testar a instalação e o uso sem rede. Em produção, sirva `dist/` e a API no mesmo endereço, devolvendo `index.html` para as rotas da loja.

| Pasta | Papel |
| --- | --- |
| `src/app` | Rotas, títulos e layouts |
| `src/features/loja` | Loja e conta |
| `src/features/admin` | Administração |
| `src/shared` | Requisições, rede e formatos |
| `pwa` | Service worker e o plugin que o gera |
| `public` | Manifesto e ícones |

Plano da conversão: [../crialab-docs/planejamento/conversao-razor-para-vue-api.md](../crialab-docs/planejamento/conversao-razor-para-vue-api.md). Próximos passos: [../crialab-docs/planejamento/melhorias-da-loja.md](../crialab-docs/planejamento/melhorias-da-loja.md).
