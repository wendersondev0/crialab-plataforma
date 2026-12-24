import { createRouter, createWebHistory } from "vue-router";
import LojaLayout from "./LojaLayout.vue";
import HomeView from "../features/loja/HomeView.vue";
import BuscaView from "../features/loja/BuscaView.vue";
import ProdutosView from "../features/loja/ProdutosView.vue";
import ProdutoView from "../features/loja/ProdutoView.vue";
import CarrinhoView from "../features/loja/CarrinhoView.vue";
import CheckoutView from "../features/loja/CheckoutView.vue";
import ReciboView from "../features/loja/ReciboView.vue";
import ContatoView from "../features/loja/ContatoView.vue";
import SobreView from "../features/loja/SobreView.vue";
import PrivacidadeView from "../features/loja/PrivacidadeView.vue";
import TrocasView from "../features/loja/TrocasView.vue";
import EntrarView from "../features/loja/EntrarView.vue";
import CadastrarView from "../features/loja/CadastrarView.vue";
import SairView from "../features/loja/SairView.vue";
import ContaView from "../features/loja/ContaView.vue";
import PedidosContaView from "../features/loja/PedidosContaView.vue";
import FavoritosContaView from "../features/loja/FavoritosContaView.vue";
import OrcamentosContaView from "../features/loja/OrcamentosContaView.vue";
import PerguntasContaView from "../features/loja/PerguntasContaView.vue";
import ErroView from "../features/loja/ErroView.vue";
import AdminProdutosView from "../features/admin/AdminProdutosView.vue";
import AdminProdutoEditView from "../features/admin/AdminProdutoEditView.vue";
import AdminPedidosView from "../features/admin/AdminPedidosView.vue";
import AdminFiscalView from "../features/admin/AdminFiscalView.vue";
import AdminAtendimentoView from "../features/admin/AdminAtendimentoView.vue";
import AdminOsView from "../features/admin/AdminOsView.vue";
import AdminOrcamentosView from "../features/admin/AdminOrcamentosView.vue";
import AdminOrcamentoEditView from "../features/admin/AdminOrcamentoEditView.vue";
import { lerToken } from "../features/loja/sessao";
import { NOME_DA_LOJA, TITULOS } from "./titulos";

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: "/",
      component: LojaLayout,
      children: [
        { path: "", name: "home", component: HomeView },
        { path: "busca", name: "busca", component: BuscaView },
        { path: "produtos", name: "produtos", component: ProdutosView },
        { path: "produto/:id", name: "produto", component: ProdutoView },
        { path: "carrinho", name: "carrinho", component: CarrinhoView },
        { path: "checkout", name: "checkout", component: CheckoutView },
        { path: "recibo/:id", name: "recibo", component: ReciboView, meta: { exigeSessao: true } },
        { path: "contato", name: "contato", component: ContatoView },
        { path: "sobre", name: "sobre", component: SobreView },
        { path: "privacidade", name: "privacidade", component: PrivacidadeView },
        { path: "trocas", name: "trocas", component: TrocasView },
        { path: "conta/entrar", name: "entrar", component: EntrarView },
        { path: "conta/cadastrar", name: "cadastrar", component: CadastrarView },
        { path: "conta/sair", name: "sair", component: SairView },
        { path: "conta/pedidos", name: "pedidos-conta", component: PedidosContaView, meta: { exigeSessao: true } },
        { path: "conta/favoritos", name: "favoritos-conta", component: FavoritosContaView, meta: { exigeSessao: true } },
        { path: "conta/orcamentos", name: "orcamentos-conta", component: OrcamentosContaView, meta: { exigeSessao: true } },
        { path: "conta/perguntas", name: "perguntas-conta", component: PerguntasContaView, meta: { exigeSessao: true } },
        { path: "conta", name: "conta", component: ContaView, meta: { exigeSessao: true } },
        { path: "admin", redirect: "/admin/produtos" },
        { path: "admin/personalizados", redirect: { path: "/admin/produtos", query: { modalidade: "personalizado" } } },
        { path: "admin/produtos/novo", name: "admin-produto-novo", component: AdminProdutoEditView, meta: { exigeSessao: true } },
        { path: "admin/produtos/:id", name: "admin-produto-editar", component: AdminProdutoEditView, meta: { exigeSessao: true } },
        { path: "admin/produtos", name: "admin-produtos", component: AdminProdutosView, meta: { exigeSessao: true } },
        { path: "admin/pedidos", name: "admin-pedidos", component: AdminPedidosView, meta: { exigeSessao: true } },
        { path: "admin/fiscal", name: "admin-fiscal", component: AdminFiscalView, meta: { exigeSessao: true } },
        { path: "admin/atendimento", name: "admin-atendimento", component: AdminAtendimentoView, meta: { exigeSessao: true } },
        { path: "admin/perguntas", redirect: { path: "/admin/atendimento", query: { aba: "perguntas" } } },
        { path: "admin/depoimentos", redirect: { path: "/admin/atendimento", query: { aba: "depoimentos" } } },
        { path: "admin/os/:id", name: "admin-os-detalhe", component: AdminOsView, meta: { exigeSessao: true } },
        { path: "admin/os", name: "admin-os", component: AdminOsView, meta: { exigeSessao: true } },
        { path: "admin/orcamentos/:id", name: "admin-orcamento-editar", component: AdminOrcamentoEditView, meta: { exigeSessao: true } },
        { path: "admin/orcamentos", name: "admin-orcamentos", component: AdminOrcamentosView, meta: { exigeSessao: true } },
        { path: "Privacy", redirect: "/privacidade" },
        { path: "Conta/Login", redirect: (para) => ({ path: "/conta/entrar", query: para.query }) },
        { path: "Conta/Register", redirect: "/conta/cadastrar" },
        { path: "Conta/Logout", redirect: "/conta/sair" },
        { path: "Error", name: "erro", component: ErroView },
        { path: "pronta-entrega", redirect: { path: "/produtos", query: { ModalidadeFiltro: "pronta-entrega" } } },
        { path: "sob-demanda", redirect: { path: "/produtos", query: { ModalidadeFiltro: "sob-demanda" } } },
        { path: "personalizados", redirect: { path: "/produtos", query: { ModalidadeFiltro: "personalizado" } } },
        { path: ":pathMatch(.*)*", name: "nao-encontrado", component: ErroView },
      ],
    },
  ],
});

router.beforeEach((para) => {
  if (!para.meta.exigeSessao || lerToken()) return;
  return { path: "/conta/entrar", query: { returnUrl: para.fullPath } };
});

router.afterEach((para) => {
  const nome = typeof para.name === "string" ? TITULOS[para.name] : undefined;
  document.title = nome ? `${nome} | ${NOME_DA_LOJA}` : NOME_DA_LOJA;
});
