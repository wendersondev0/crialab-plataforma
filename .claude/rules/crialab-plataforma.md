# Skill crialab-plataforma

O repositório Git é esta pasta. O app Razor em execução está em `crialab-plataforma-old/`. Este repositório contém `crialab-frontend/`, `crialab-backend/` e `crialab-docs/`. `crialab-plataforma-old/` e `arquivos-crialab-dm/` ficam no `.gitignore`: existem só nesta máquina e servem de contexto.

Sempre que a tarefa tocar o Razor (`crialab-plataforma-old/src/CriaLab.Web`, CriaLab.Web, Financeiro, Patrimônio, Pedidos, Fiscal, favoritos ou seed):

1. Ler `.claude/skills/crialab-plataforma/SKILL.md` e seguir o fluxo obrigatório.
2. **Antes de implementar**, ler `crialab-plataforma-old/README.md` (contexto principal).
3. **Ao final**, atualizar o README se o estado/arquitetura mudou e registrar a atividade em `crialab-plataforma-old/docs/historico/` com versão sequencial + atualizar `INDEX.md`.


A conversão para API e PWA está em `crialab-docs/planejamento/conversao-razor-para-vue-api.md`. Até o corte desse plano, o Razor continua sendo o app em execução. A referência humana é `arquivos-crialab-dm/`. Tarefa de conversão segue `.claude/skills/seguir-planejamento-crialab/SKILL.md` e fecha a resposta com a linha de progresso dessa skill.
