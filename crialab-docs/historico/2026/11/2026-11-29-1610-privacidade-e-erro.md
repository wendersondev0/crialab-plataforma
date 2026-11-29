# Privacidade e página de erro

- **Data:** 2026-11-29 16:10 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

`/privacidade` abre o texto-modelo da política. Um endereço desconhecido e `/Error` abrem a página de erro, com o identificador da solicitação.

## Decisões

- O Razor guarda o texto em inglês do modelo do ASP.NET. A tela mostra o mesmo texto em português: ainda não há uma política escrita.
- `/Privacy` chega em `/privacidade`. O roteador não diferencia maiúsculas.
- O identificador segue a regra do Razor: vale o id da atividade e, sem ele, o rastreio da requisição. Vazio não aparece. A resposta não entra em cache.
- Sem identificador, a página de erro continua visível e avisa que não conseguiu obtê-lo.

## O que foi feito

- `/Privacy` abriu a política em `/privacidade`, com o rodapé. Um caminho inexistente e `/Error` mostraram “Erro.”, o identificador da solicitação e o aviso de modo de desenvolvimento. Em 390px não houve rolagem horizontal. Com a API parada, o texto do erro ficou e o identificador pôde ser buscado de novo quando a API voltou.
