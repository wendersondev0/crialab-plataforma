# Lacunas da conversão

Registro do que a revisão comparou com o Razor e ainda não fechou. Linha com estado `fechada` não é pendência.

| Data | Fase | Lacuna | Onde olhar no Razor | Estado |
| --- | --- | --- | --- | --- |
| 2026-11-06 | 0 | Nenhuma lacuna de comportamento. O Razor compilou, os três testes passaram e o esqueleto da API ficou fora desse repositório. Histórico: `historico/2026/11/2026-11-06-2038-esqueleto-da-solucao.md`. | compilação de `CriaLab.Web` e `CriaLab.Web.Tests` | fechada |
| 2026-12-24 | 9 | Compra e impressão alteram o saldo do insumo, mas insumo com cores ou variantes mostra a soma delas. A baixa do PLA e a compra não aparecem na tela. Mantido na conversão; a melhoria está em `melhorias-da-loja.md`. Histórico: `historico/2026/12/2026-12-24-0415-fases-7-a-12.md`. | `Admin/Financeiro.cshtml.cs`, `Admin/Impressao.cshtml.cs`, `Admin/Patrimonio.cshtml.cs` | fechada |
| 2026-12-24 | 8 | Impressão concluída com sucesso tira 1 do estoque do produto, e a venda também tira. Uma peça de pronta entrega vendida e depois impressa sai duas vezes. A baixa na venda entrou no app novo. Mantido na conversão; a melhoria está em `melhorias-da-loja.md`. Histórico: `historico/2026/12/2026-12-24-0415-fases-7-a-12.md`. | `Admin/Impressao.cshtml.cs`, `Checkout.cshtml.cs` | fechada |
| 2026-12-24 | 4 | O filtro "Em andamento" da conta não traz pedido `em produção`. Mantido na conversão; a melhoria está em `melhorias-da-loja.md`. Histórico: `historico/2026/12/2026-12-24-0415-fases-7-a-12.md`. | `Conta/Pedidos.cshtml.cs` | fechada |
| 2026-12-24 | 9 | A energia pode ser fechada mais de uma vez no mesmo mês, e cada fechamento lança o custo de novo. Mantido na conversão; a melhoria está em `melhorias-da-loja.md`. Histórico: `historico/2026/12/2026-12-24-0415-fases-7-a-12.md`. | `Admin/Energia.cshtml.cs` | fechada |
| 2026-12-24 | 4 | O pagamento é simulado. No app novo, o botão só aparece quando `Pagamento:PermitirSimulacao` está ligado, o que acontece em Development. É mais restrito que a seção 7 do plano, para ninguém marcar pedido como pago em produção. Mantido na conversão; a melhoria está em `melhorias-da-loja.md`. Histórico: `historico/2026/12/2026-12-24-0415-fases-7-a-12.md`. | `Conta/Pedidos.cshtml.cs` | fechada |
| 2026-12-24 | 10 | Conta bloqueada ou sem o papel continua com o token atual por até 15 minutos. A renovação já é recusada. Mantido na conversão; a melhoria está em `melhorias-da-loja.md`. Histórico: `historico/2026/12/2026-12-24-0415-fases-7-a-12.md`. | `Admin/Usuarios.cshtml.cs` | fechada |
| 2026-12-24 | 10 | Cliente que abre uma rota `/admin` recebe 403 da API e vê "Você não tem acesso", com o atalho para entrar com outra conta. Não há redirecionamento automático, que deixaria a pessoa em círculo no login. Mantido na conversão; a melhoria está em `melhorias-da-loja.md`. Histórico: `historico/2026/12/2026-12-24-0415-fases-7-a-12.md`. | política `AdminOnly` | fechada |

Quando um item for resolvido, trocar o estado para `fechada` e apontar o arquivo de histórico correspondente.
