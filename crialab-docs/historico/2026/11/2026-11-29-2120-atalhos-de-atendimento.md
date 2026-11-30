# Atalhos de atendimento

- **Data:** 2026-11-29 21:20 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

Os endereços antigos de perguntas e depoimentos abrem o atendimento na aba correspondente.

## Decisões

- `/admin/perguntas` vai para `/admin/atendimento?aba=perguntas`.
- `/admin/depoimentos` vai para `/admin/atendimento?aba=depoimentos`.
- Sem sessão, o destino volta para o login e o retorno guarda a aba.

## O que foi feito

- `/admin/perguntas` e `/Admin/Depoimentos` abriram o atendimento com a aba certa. Sem token, o login guardou o retorno para a aba de perguntas.
