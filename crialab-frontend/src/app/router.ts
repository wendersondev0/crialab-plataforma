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
import { lerToken } from "../features/loja/sessao";
import { NOME_DA_LOJA, TITULOS } from "./titulos";

export const router = createRouter({
  history: createWebHistory(),
  scrollBehavior(para, de, salvo) {
    if (salvo) return salvo;
    return para.path === de.path ? false : { top: 0 };
  },
  routes: [
    {
      path: "/admin",
      component: () => import("./AdminLayout.vue"),
      meta: { exigeSessao: true },
      children: [
        { path: "", name: "admin-painel", component: () => import("../features/admin/AdminPainelView.vue") },
        { path: "financeiro", name: "admin-financeiro", component: () => import("../features/admin/AdminFinanceiroView.vue") },
        { path: "mes", name: "admin-mes", component: () => import("../features/admin/AdminMesView.vue") },
        { path: "energia", name: "admin-energia", component: () => import("../features/admin/AdminEnergiaView.vue") },
        { path: "conciliacao", name: "admin-conciliacao", component: () => import("../features/admin/AdminConciliacaoView.vue") },
        { path: "sistema", name: "admin-sistema", component: () => import("../features/admin/AdminSistemaView.vue") },
        { path: "usuarios", name: "admin-usuarios", component: () => import("../features/admin/AdminUsuariosView.vue") },
        { path: "papeis", redirect: { path: "/admin/usuarios", query: { aba: "papeis" } } },
        { path: "marketing", name: "admin-marketing", component: () => import("../features/admin/AdminMarketingView.vue") },
        { path: "patrimonio", name: "admin-patrimonio", component: () => import("../features/admin/AdminPatrimonioView.vue") },
        { path: "estoque", redirect: "/admin/patrimonio" },
        { path: "impressao", name: "admin-impressao", component: () => import("../features/admin/AdminImpressaoView.vue") },
        { path: "impressoes", redirect: "/admin/impressao" },
        { path: "personalizados", redirect: { path: "/admin/produtos", query: { modalidade: "personalizado" } } },
        { path: "ProdutoEdit/:id?", redirect: (para) => `/admin/produtos/${para.params.id || "novo"}` },
        { path: "OrcamentoEdit/:id", redirect: (para) => `/admin/orcamentos/${para.params.id}` },
        { path: "produtos/novo", name: "admin-produto-novo", component: () => import("../features/admin/AdminProdutoEditView.vue") },
        { path: "produtos/:id", name: "admin-produto-editar", component: () => import("../features/admin/AdminProdutoEditView.vue") },
        { path: "produtos", name: "admin-produtos", component: () => import("../features/admin/AdminProdutosView.vue") },
        { path: "pedidos", name: "admin-pedidos", component: () => import("../features/admin/AdminPedidosView.vue") },
        { path: "fiscal", name: "admin-fiscal", component: () => import("../features/admin/AdminFiscalView.vue") },
        { path: "atendimento", name: "admin-atendimento", component: () => import("../features/admin/AdminAtendimentoView.vue") },
        { path: "perguntas", redirect: { path: "/admin/atendimento", query: { aba: "perguntas" } } },
        { path: "depoimentos", redirect: { path: "/admin/atendimento", query: { aba: "depoimentos" } } },
        { path: "os/:id", name: "admin-os-detalhe", component: () => import("../features/admin/AdminOsView.vue") },
        { path: "os", name: "admin-os", component: () => import("../features/admin/AdminOsView.vue") },
        { path: "orcamentos/:id", name: "admin-orcamento-editar", component: () => import("../features/admin/AdminOrcamentoEditView.vue") },
        { path: "orcamentos", name: "admin-orcamentos", component: () => import("../features/admin/AdminOrcamentosView.vue") },
      ],
    },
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
        { path: "Favorito", redirect: "/conta/favoritos" },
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
