<template>
  <AdminQuadro titulo="Painel" intro="Atalhos e números da oficina." :estado="estado" @recarregar="carregar">
    <section v-if="mostrarGuia" class="adm-cartao">
      <h2>Bem-vindo ao painel</h2>
      <ol><li>Comece por Produtos para publicar as peças.</li><li>Acompanhe as vendas em Pedidos e responda em Atendimento.</li><li>Confira frete e dados da loja em Sistema.</li></ol>
      <button class="adm-linha" @click="mostrarGuia = false">Entendi</button>
    </section>
    <div v-if="contagens" class="adm-kpis">
      <RouterLink :to="produtos('pronta-entrega')"><strong>{{ contagens.prontaEntrega }}</strong><span>Pronta entrega</span></RouterLink>
      <RouterLink :to="produtos('sob-demanda')"><strong>{{ contagens.sobDemanda }}</strong><span>Sob demanda</span></RouterLink>
      <RouterLink :to="produtos('personalizado')"><strong>{{ contagens.personalizados }}</strong><span>Personalizados</span></RouterLink>
      <RouterLink to="/admin/atendimento"><strong>{{ contagens.mensagensAbertas }}</strong><span>Atendimentos abertos</span></RouterLink>
    </div>
    <div class="adm-grade">
      <RouterLink v-for="area in AREAS" :key="area.para" class="adm-cartao area" :to="area.para"><strong>{{ area.nome }}</strong><span class="adm-discreto">{{ area.texto }}</span></RouterLink>
    </div>
    <p v-if="podeRestaurar" class="adm-acoes"><AdminRestaurar :ocupado="estado.agindo" :enviar="enviar" /></p>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import AdminQuadro from "./AdminQuadro.vue";
import AdminRestaurar from "./AdminRestaurar.vue";
import { useAdmin } from "./useAdmin";

interface Contagens { prontaEntrega: number; sobDemanda: number; personalizados: number; mensagensAbertas: number }

const CHAVE_GUIA = "crialab_guia_visto";
const UM_ANO_MS = 365 * 24 * 60 * 60 * 1000;
const AREAS = [
  { nome: "Gestão de produtos", para: "/admin/produtos", texto: "Pronta entrega, sob demanda e personalizados." },
  { nome: "Pedidos, OS e fiscal", para: "/admin/pedidos", texto: "Status, recibos, notas e ordens de serviço." },
  { nome: "Orçamentos", para: "/admin/orcamentos", texto: "Cálculo interno e pedidos da loja." },
  { nome: "Marketing", para: "/admin/marketing", texto: "Cupom da loja e parceiros." },
  { nome: "Atendimento ao cliente", para: "/admin/atendimento", texto: "Mensagens e perguntas." },
  { nome: "Patrimônio e estoque", para: "/admin/patrimonio", texto: "Máquinas, filamento, embalagens e saldos." },
  { nome: "Gestão financeira", para: "/admin/financeiro", texto: "Resumo, contas, caderno, energia e conciliação." },
  { nome: "Administração do sistema", para: "/admin/sistema", texto: "Loja, frete, site e configuração." },
  { nome: "Usuários e papéis", para: "/admin/usuarios", texto: "Contas da loja e quem administra a oficina." },
  { nome: "Gestão de impressão 3D", para: "/admin/impressao", texto: "Mesa, fila, qualidade e manutenção." },
];
const { estado, ler, enviar } = useAdmin();
const contagens = ref<Contagens | null>(null);
const podeRestaurar = ref(false);
const mostrarGuia = ref(guiaPendente());

function guiaPendente() {
  const vistoEm = Number(localStorage.getItem(CHAVE_GUIA));
  if (vistoEm && Date.now() - vistoEm < UM_ANO_MS) return false;
  localStorage.setItem(CHAVE_GUIA, String(Date.now()));
  return true;
}

function produtos(modalidade: string) {
  return { path: "/admin/produtos", query: { modalidade } };
}

async function carregar() {
  const dados = await ler<{ contagens: Contagens; podeRestaurar: boolean }>("/api/admin/painel");
  if (!dados) return;
  contagens.value = dados.contagens;
  podeRestaurar.value = dados.podeRestaurar;
}

onMounted(carregar);
</script>

<style scoped>
.area { display: grid; gap: 0.3rem; color: inherit; text-decoration: none; }
.area:hover { border-color: #b8500e; }
</style>
