// =========================================================
// Admin › Financeiro › Contas fixas: contas da Origin que se repetem (mensal/anual)
// e geram as despesas sozinhas
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;
const MESES = ["janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"];
let contas = [];
let atual = null;

function mostrarErro(texto) {
  $("sucesso").classList.add("d-none");
  $("alerta").textContent = texto;
  $("alerta").classList.toggle("d-none", !texto);
}
function mostrarSucesso(texto) {
  $("alerta").classList.add("d-none");
  $("sucesso").textContent = texto;
  $("sucesso").classList.remove("d-none");
  clearTimeout(mostrarSucesso.t);
  mostrarSucesso.t = setTimeout(() => $("sucesso").classList.add("d-none"), 5000);
}
const numero = (rotulo, valor, detalhe = "") =>
  `<div class="numero-fin"><span class="numero-fin__rotulo">${rotulo}</span><strong>${valor}</strong>${detalhe ? `<span class="numero-fin__detalhe">${detalhe}</span>` : ""}</div>`;

function proximo(c) {
  if (!c.ativa) return '<span class="text-secondary">desativada</span>';
  if (!c.proximoVencimento) return '<span class="text-secondary">—</span>';
  const d = { situacao: c.situacaoProxima, diasAtraso: Math.max(0, Math.round((new Date(formato.hojeIso()) - new Date(c.proximoVencimento)) / 864e5)),
    diasParaVencer: Math.max(0, Math.round((new Date(c.proximoVencimento) - new Date(formato.hojeIso())) / 864e5)) };
  return `${formato.data(c.proximoVencimento)}<div>${adminComum.etiquetaDespesa(d)}</div>`;
}

function linha(c) {
  const repete = c.frequencia === "Anual" ? `todo ano · ${c.diaVencimento} de ${MESES[(c.mesVencimento || 1) - 1]}` : `todo mês · dia ${c.diaVencimento}`;
  return `
    <tr class="${c.ativa ? "" : "text-secondary"}">
      <td><div class="fw-semibold">${esc(c.descricao)}</div>
        <div class="small text-secondary">${[c.fornecedor ? esc(c.fornecedor) : null, c.fim ? `até ${formato.data(c.fim)}` : null, c.observacao ? esc(c.observacao) : null].filter(Boolean).join(" · ")}</div></td>
      <td class="d-none d-md-table-cell">${esc(adminComum.CATEGORIAS[c.categoria] ?? c.categoria)}</td>
      <td>${repete}</td>
      <td class="text-end fw-semibold text-nowrap">${din(c.valor)}${c.frequencia === "Anual" ? `<div class="small text-secondary">${din(c.porMes)}/mês</div>` : ""}</td>
      <td>${proximo(c)}</td>
      <td class="text-end"><button type="button" class="btn btn-sm btn-outline-secondary" data-editar="${c.id}">Editar</button></td>
    </tr>`;
}

async function carregar() {
  const r = await api.get("/api/admin/financeiro/contas-fixas");
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível carregar as contas fixas."));
  contas = r.dados;
  const ativas = contas.filter((c) => c.ativa);
  const porMes = ativas.reduce((s, c) => s + c.porMes, 0);
  const atrasadas = ativas.filter((c) => c.situacaoProxima === "Vencida").length;
  $("numeros").innerHTML = [
    numero("Contas ativas", ativas.length),
    numero("Custo fixo por mês", din(porMes), "anuais divididas por 12"),
    numero("Custo fixo por ano", din(porMes * 12)),
    numero("Com conta atrasada", atrasadas, atrasadas ? "veja em Despesas › Atrasadas" : "tudo em dia"),
  ].join("");
  $("linhas").innerHTML = contas.length ? contas.map(linha).join("")
    : '<tr><td colspan="6" class="vazio">Nenhuma conta fixa. Cadastre o servidor, a API de consulta de placa, o domínio...</td></tr>';
}

function abrir(c = null) {
  atual = c;
  $("conta-titulo").textContent = c ? `Editar ${c.descricao}` : "Nova conta fixa";
  $("c-descricao").value = c?.descricao || "";
  $("c-fornecedor").value = c?.fornecedor || "";
  $("c-categoria").value = c?.categoria || "Servidor";
  $("c-valor").value = c?.valor ?? "";
  $("c-frequencia").value = c?.frequencia || "Mensal";
  $("c-dia").value = c?.diaVencimento ?? 10;
  $("c-mes").value = c?.mesVencimento ?? new Date().getMonth() + 1;
  $("c-inicio").value = c?.inicio || formato.hojeIso();
  $("c-fim").value = c?.fim || "";
  $("c-observacao").value = c?.observacao || "";
  $("c-ativa").checked = c ? c.ativa : true;
  $("campo-ativa").hidden = !c;
  ajustarMes();
  $("janela-conta").showModal();
  $("c-descricao").focus();
}
function ajustarMes() { $("campo-mes").hidden = $("c-frequencia").value !== "Anual"; }

$("c-mes").innerHTML = MESES.map((m, i) => `<option value="${i + 1}">${m}</option>`).join("");
$("c-frequencia").addEventListener("change", ajustarMes);
$("btn-nova").addEventListener("click", () => abrir());
$("linhas").addEventListener("click", (e) => {
  const b = e.target.closest("[data-editar]");
  if (b) abrir(contas.find((c) => c.id === b.dataset.editar));
});

$("form-conta").addEventListener("submit", async (e) => {
  e.preventDefault();
  const dia = Number($("c-dia").value);
  if (!$("c-descricao").value.trim()) { $("janela-conta").close(); return mostrarErro("Informe a descrição."); }
  if (!(dia >= 1 && dia <= 28)) { $("janela-conta").close(); return mostrarErro("O vencimento vai do dia 1 ao 28."); }
  const corpo = {
    descricao: $("c-descricao").value.trim(), fornecedor: $("c-fornecedor").value.trim() || null,
    categoria: $("c-categoria").value, valor: Number($("c-valor").value || 0),
    frequencia: $("c-frequencia").value, diaVencimento: dia,
    mesVencimento: $("c-frequencia").value === "Anual" ? Number($("c-mes").value) : null,
    inicio: $("c-inicio").value || null, fim: $("c-fim").value || null,
    ativa: atual ? $("c-ativa").checked : true, observacao: $("c-observacao").value.trim() || null,
  };
  const r = atual
    ? await api.requisitar("PUT", `/api/admin/financeiro/contas-fixas/${atual.id}`, corpo)
    : await api.post("/api/admin/financeiro/contas-fixas", corpo);
  $("janela-conta").close();
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar a conta fixa."));
  mostrarSucesso(atual ? "Conta fixa alterada. As próximas despesas já seguem os dados novos." : "Conta fixa criada. As despesas aparecem em Despesas.");
  carregar();
});

document.querySelectorAll("dialog [data-fechar]").forEach((b) => b.addEventListener("click", () => b.closest("dialog").close()));

adminComum.iniciar().then((u) => { if (u) carregar(); });
