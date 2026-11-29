# Ordens de serviço

- **Data:** 2026-11-29 20:59 (America/Sao_Paulo)
- **Tipo:** feat

## Resumo

A administração lista as ordens de serviço e abre a OS em `aguardando` quando o pedido ainda não tem uma.

## Decisões

- Entram na lista os pedidos que já têm OS ou algum item com tipo `personalizado`.
- Abrir uma OS que já existe não muda o status.

## O que foi feito

- O pedido `ped-5cc1623a`, ainda sem OS, passou a `aguardando` com insumo pendente, e o botão de abrir sumiu.
