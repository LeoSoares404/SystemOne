// =========================================================
// Admin › Financeiro › Despesas: contas a pagar da Origin Systems
// (servidor, APIs, domínio, IA...) e o resultado do mês (faturas recebidas − despesas pagas)
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;
let situacao = "abertas";
let dados = null;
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
const numero = (rotulo, valor, detalhe = "", classe = "") =>
  `<div class="numero-fin ${classe}"><span class="numero-fin__rotulo">${rotulo}</span><strong>${valor}</strong>${detalhe ? `<span class="numero-fin__detalhe">${detalhe}</span>` : ""}</div>`;

function linha(d) {
  const repete = d.frequencia ? `<span class="despesa-fixa"><i class="bi bi-arrow-repeat" aria-hidden="true"></i> ${d.frequencia === "Anual" ? "todo ano" : "todo mês"}</span>` : "";
  const acoes = d.paga
    ? `<button type="button" class="btn btn-sm btn-link" data-acao="estornar" data-id="${d.id}">Estornar</button>`
    : `<button type="button" class="btn btn-sm btn-primary" data-acao="pagar" data-id="${d.id}">Pagar</button>
       <button type="button" class="btn btn-sm btn-outline-secondary" data-acao="editar" data-id="${d.id}" title="Editar"><i class="bi bi-pencil" aria-hidden="true"></i><span class="visually-hidden">Editar</span></button>
       <button type="button" class="btn btn-sm btn-link text-danger" data-acao="excluir" data-id="${d.id}" title="Apagar"><i class="bi bi-trash" aria-hidden="true"></i><span class="visually-hidden">Apagar</span></button>`;
  return `
    <tr>
      <td class="text-nowrap">${formato.data(d.vencimento)}</td>
      <td><div class="fw-semibold">${esc(d.descricao)}</div>
        <div class="small text-secondary">${[d.fornecedor ? esc(d.fornecedor) : null, repete || null, d.observacao ? esc(d.observacao) : null].filter(Boolean).join(" · ")}</div></td>
      <td class="d-none d-md-table-cell">${esc(adminComum.CATEGORIAS[d.categoria] ?? d.categoria)}</td>
      <td class="text-end fw-semibold text-nowrap">${din(d.valorEfetivo)}${d.valorPago != null ? `<div class="small text-secondary">previsto ${din(d.valor)}</div>` : ""}</td>
      <td>${adminComum.etiquetaDespesa(d)}${d.paga ? `<div class="small text-secondary">${formato.data(d.pagaEm)}${d.formaPagamento ? ` · ${esc(d.formaPagamento)}` : ""}</div>` : ""}</td>
      <td><div class="d-flex gap-1 justify-content-end flex-wrap">${acoes}</div></td>
    </tr>`;
}

async function carregar() {
  const r = await api.get(`/api/admin/financeiro/despesas?mes=${$("mes").value}&situacao=${situacao}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível carregar as despesas."));
  dados = r.dados;
  const s = dados.resumo;
  $("numeros").innerHTML = [
    numero("Entrou no mês", din(s.entrouMes), s.aReceberMes ? `falta receber ${din(s.aReceberMes)}` : "faturas pagas pelos clientes"),
    numero("Saiu no mês", din(s.pagoMes), s.aPagarMes ? `falta pagar ${din(s.aPagarMes)}` : "despesas pagas"),
    numero("Resultado", din(s.resultado), "entrou − saiu", s.resultado < 0 ? "numero-fin--atencao" : ""),
    numero("Atrasadas", din(s.vencidas), s.qtdVencidas ? `${s.qtdVencidas} conta(s)` : "nada atrasado", s.qtdVencidas ? "numero-fin--atencao" : ""),
    numero("Vence nos próximos 7 dias", din(s.venceLogo), s.qtdVenceLogo ? `${s.qtdVenceLogo} conta(s)` : "nada"),
    numero("Contas fixas por mês", din(s.contasFixasPorMes), `API de placa usou ${din(s.custoConsultasMes)} no mês`),
  ].join("");
  $("aviso-vencidas").classList.toggle("d-none", !s.qtdVencidas || situacao === "vencidas");
  $("aviso-vencidas").innerHTML = `${s.qtdVencidas} conta(s) atrasada(s), somando ${din(s.vencidas)}. <button type="button" class="btn btn-link p-0 align-baseline" data-ver-atrasadas>Ver atrasadas</button>`;
  const vazio = { abertas: "Nada em aberto neste mês.", vencidas: "Nenhuma conta atrasada.", pagas: "Nenhuma despesa paga neste mês.", todas: "Nenhuma despesa neste mês." }[situacao];
  $("linhas").innerHTML = dados.itens.length ? dados.itens.map(linha).join("")
    : `<tr><td colspan="6" class="vazio">${vazio} ${situacao === "abertas" ? 'Lance em "Nova despesa" ou cadastre as Contas fixas (servidor, API, domínio).' : ""}</td></tr>`;
}

function mudarSituacao(s) {
  situacao = s;
  document.querySelectorAll("#abas [data-situacao]").forEach((b) => b.setAttribute("aria-pressed", String(b.dataset.situacao === s)));
  carregar();
}
document.querySelectorAll("#abas [data-situacao]").forEach((b) => b.addEventListener("click", () => mudarSituacao(b.dataset.situacao)));
$("aviso-vencidas").addEventListener("click", (e) => { if (e.target.closest("[data-ver-atrasadas]")) mudarSituacao("vencidas"); });

// ----- Nova / editar -----
function abrir(d = null) {
  atual = d;
  $("despesa-titulo").textContent = d ? "Editar despesa" : "Nova despesa";
  $("d-descricao").value = d?.descricao || "";
  $("d-fornecedor").value = d?.fornecedor || "";
  $("d-categoria").value = d?.categoria || "Servidor";
  $("d-valor").value = d?.valor ?? "";
  $("d-vencimento").value = d?.vencimento || formato.hojeIso();
  $("d-observacao").value = d?.observacao || "";
  $("campo-repetir").hidden = !!d;
  document.querySelector('input[name="repetir"][value=""]').checked = true;
  $("janela-despesa").showModal();
  $("d-descricao").focus();
}
$("btn-nova").addEventListener("click", () => abrir());

$("form-despesa").addEventListener("submit", async (e) => {
  e.preventDefault();
  const valor = Number($("d-valor").value);
  if (!$("d-descricao").value.trim() || !(valor > 0) || !$("d-vencimento").value) {
    $("janela-despesa").close();
    return mostrarErro("Preencha descrição, valor e vencimento.");
  }
  const corpo = {
    descricao: $("d-descricao").value.trim(), fornecedor: $("d-fornecedor").value.trim() || null,
    categoria: $("d-categoria").value, valor, vencimento: $("d-vencimento").value,
    observacao: $("d-observacao").value.trim() || null,
    repetir: atual ? null : (document.querySelector('input[name="repetir"]:checked').value || null),
  };
  const r = atual
    ? await api.requisitar("PUT", `/api/admin/financeiro/despesas/${atual.id}`, corpo)
    : await api.post("/api/admin/financeiro/despesas", corpo);
  $("janela-despesa").close();
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar a despesa."));
  mostrarSucesso(atual ? "Despesa alterada." : r.dados?.mensagem || "Despesa lançada.");
  carregar();
});

// ----- Ações da linha -----
$("linhas").addEventListener("click", async (e) => {
  const b = e.target.closest("[data-acao]");
  if (!b) return;
  const d = dados.itens.find((x) => x.id === b.dataset.id);
  if (!d) return;
  if (b.dataset.acao === "editar") return abrir(d);
  if (b.dataset.acao === "pagar") {
    atual = d;
    $("pagar-texto").textContent = `${d.descricao} · vence ${formato.data(d.vencimento)} · ${din(d.valor)}`;
    $("p-data").value = formato.hojeIso();
    $("p-valor").value = d.valor;
    $("janela-pagar").showModal();
    return;
  }
  if (b.dataset.acao === "excluir") {
    const aviso = d.contaFixaId ? " É de uma conta fixa: só este mês some (as próximas continuam)." : "";
    if (!confirm(`Apagar "${d.descricao}" de ${formato.data(d.vencimento)}?${aviso}`)) return;
    const r = await api.requisitar("DELETE", `/api/admin/financeiro/despesas/${d.id}`);
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível apagar."));
    mostrarSucesso("Despesa apagada.");
    return carregar();
  }
  if (b.dataset.acao === "estornar") {
    if (!confirm(`Estornar o pagamento de "${d.descricao}"? Ela volta a ficar em aberto.`)) return;
    const r = await api.post(`/api/admin/financeiro/despesas/${d.id}/estornar`);
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível estornar."));
    mostrarSucesso("Pagamento estornado.");
    carregar();
  }
});

$("form-pagar").addEventListener("submit", async (e) => {
  e.preventDefault();
  const r = await api.post(`/api/admin/financeiro/despesas/${atual.id}/pagar`, {
    data: $("p-data").value || null,
    valorPago: $("p-valor").value === "" ? null : Number($("p-valor").value),
    forma: $("p-forma").value,
  });
  $("janela-pagar").close();
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível marcar como paga."));
  mostrarSucesso(`"${atual.descricao}" marcada como paga.`);
  carregar();
});

document.querySelectorAll("dialog [data-fechar]").forEach((b) => b.addEventListener("click", () => b.closest("dialog").close()));
$("mes").addEventListener("change", carregar);

adminComum.iniciar().then((u) => {
  if (!u) return;
  $("mes").value = formato.hojeIso().slice(0, 7);
  carregar();
});
