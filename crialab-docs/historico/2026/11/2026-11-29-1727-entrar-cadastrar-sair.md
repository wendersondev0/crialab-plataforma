# Entrar, cadastrar e sair

- **Data:** 2026-11-29 17:27 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A loja entra, cria conta e sai. O login volta para a página pedida quando o endereço é do próprio site.

## Decisões

- Endereço externo, com `//` ou com barra invertida, não é seguido. O login cai na home.
- Lembrar de mim guarda o token no `localStorage`. Sem a marca, o token fica só na sessão da aba. O cadastro também não lembra, como o Razor.
- Criar conta manda para `/conta`. A tela Meus dados ainda é o próximo item, então esse caminho mostra a página de erro até ela existir.
- O merge dos favoritos anônimos continua no item próprio da fase 4.

## O que foi feito

- Senha errada mostrou “E-mail ou senha inválidos.” Senhas diferentes mostraram “As senhas não conferem.” E-mail repetido mostrou “Este e-mail já está em uso.”
- O checkout mandou para o login e a entrada voltou ao checkout. `/Conta/Login` e `/Conta/Register` caem nas rotas novas.
- Com a API parada, entrar e sair avisaram a falha e mantiveram a sessão. O tentar de novo do login entrou quando a API voltou. Em 390px o formulário não estourou a largura.
