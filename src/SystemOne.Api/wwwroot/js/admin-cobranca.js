// =========================================================
// Admin › Cobrança: uma fatura por empresa (CNPJ) e mês = mensalidade + consumo (placa, IA) − desconto
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;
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

function acoes(f) {
  const b = [];
  if (f.situacao === "Aberta" || f.situacao === "Atrasada") {
    b.push(`<button type="button" class="btn btn-sm btn-primary" data-acao="pagar" data-id="${f.id}">Marcar paga</button>`);
    b.push(`<button type="button" class="btn btn-sm btn-outline-secondary" data-acao="editar" data-id="${f.id}" title="Ajustar"><i class="bi bi-pencil" aria-hidden="true"></i><span class="visually-hidden">Ajustar</span></button>`);
    b.push(`<button type="button" class="btn btn-sm btn-link text-danger" data-acao="cancelar" data-id="${f.id}">Cancelar</button>`);
  } else {
    b.push(`<button type="button" class="btn btn-sm btn-link" data-acao="reabrir" data-id="${f.id}">Reabrir</button>`);
  }
  return `<div class="d-flex gap-1 justify-content-end flex-wrap">${b.join("")}</div>`;
}

const quem = (f) => `<a class="fw-semibold" href="admin-loja.html?id=${f.lojaId}">${esc(f.empresa)}</a>
  <div class="small text-secondary">${[f.cnpj ? `CNPJ ${formato.cnpj(f.cnpj)}` : "sem CNPJ", f.cliente !== f.empresa ? `cliente ${esc(f.cliente)}` : null].filter(Boolean).join(" · ")}</div>`;

function consumo(f) {
  const partes = [];
  if (f.consultasPlaca) partes.push(`${f.consultasPlaca} consulta(s) × ${din(f.precoConsultaPlaca)}`);
  if (f.comandosVoz) partes.push(`${f.comandosVoz} comando(s) de voz × ${din(f.precoComandoVoz)}`);
  if (!partes.length) return "—";
  return `${din(f.valorConsultas + f.valorComandosVoz)}<div class="small text-secondary">${partes.join("<br>")}</div>`;
}

function linha(f) {
  return `
    <tr>
      <td>${quem(f)}${f.observacao ? `<div class="small text-secondary">${esc(f.observacao)}</div>` : ""}</td>
      <td>${formato.data(f.vencimento)}</td>
      <td class="text-end d-none d-md-table-cell">${din(f.mensalidade)}</td>
      <td class="text-end d-none d-md-table-cell">${consumo(f)}</td>
      <td class="text-end d-none d-lg-table-cell">${f.desconto ? `− ${din(f.desconto)}` : "—"}</td>
      <td class="text-end fw-semibold">${din(f.total)}</td>
      <td>${adminComum.etiquetaFatura(f.situacao)}
        ${f.situacao === "Paga" ? `<div class="small text-secondary">${formato.data(f.pagaEm)}${f.formaPagamento ? ` · ${esc(f.formaPagamento)}` : ""}</div>` : ""}
        ${f.diasAtraso ? `<div class="small acesso-antigo">${f.diasAtraso} ${f.diasAtraso === 1 ? "dia" : "dias"}</div>` : ""}</td>
      <td>${acoes(f)}</td>
    </tr>`;
}

async function carregar() {
  const r = await api.get(`/api/admin/faturas?competencia=${$("mes").value}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível carregar as faturas."));
  dados = r.dados;
  $("numeros").innerHTML = [
    numero("Total do mês", din(dados.total), `${dados.itens.filter((f) => f.situacao !== "Cancelada").length} fatura(s)`),
    numero("Recebido", din(dados.recebido)),
    numero("Em aberto", din(dados.emAberto)),
    numero("Atrasado", din(dados.atrasado), dados.atrasadasOutrosMeses.length ? "inclui meses anteriores" : "", dados.atrasado ? "numero-fin--atencao" : ""),
  ].join("");
  $("aviso-sem-fatura").classList.toggle("d-none", !dados.cnpjsSemFatura);
  $("aviso-sem-fatura").textContent = `${dados.cnpjsSemFatura} CNPJ(s) com cobrança ainda sem fatura em ${adminComum.mesTexto(dados.competencia)}. Clique em "Gerar faturas do mês".`;
  $("linhas").innerHTML = dados.itens.length ? dados.itens.map(linha).join("")
    : `<tr><td colspan="8" class="vazio">Nenhuma fatura em ${adminComum.mesTexto(dados.competencia)}. Defina a mensalidade de cada CNPJ (Lojas › abrir o cliente › Editar a empresa) e gere as faturas.</td></tr>`;
  $("secao-antigas").hidden = !dados.atrasadasOutrosMeses.length;
  $("linhas-antigas").innerHTML = dados.atrasadasOutrosMeses.map((f) => `
    <tr>
      <td>${quem(f)}</td>
      <td>${adminComum.mesTexto(f.competencia)}</td>
      <td>${formato.data(f.vencimento)}</td>
      <td class="text-end fw-semibold">${din(f.total)}</td>
      <td class="acesso-antigo">${f.diasAtraso} ${f.diasAtraso === 1 ? "dia" : "dias"}</td>
      <td>${acoes(f)}</td>
    </tr>`).join("");
}

const todas = () => [...(dados?.itens || []), ...(dados?.atrasadasOutrosMeses || [])];

document.addEventListener("click", async (e) => {
  const b = e.target.closest("[data-acao]");
  if (!b) return;
  atual = todas().find((f) => f.id === b.dataset.id);
  if (!atual) return;
  const acao = b.dataset.acao;
  if (acao === "pagar") {
    $("pagar-texto").textContent = `${atual.empresa}${atual.cnpj ? ` (CNPJ ${formato.cnpj(atual.cnpj)})` : ""} · ${adminComum.mesTexto(atual.competencia)} · ${din(atual.total)}`;
    $("pagar-data").value = formato.hojeIso();
    $("janela-pagar").showModal();
  } else if (acao === "editar") {
    $("e-vencimento").value = atual.vencimento;
    $("e-mensalidade").value = atual.mensalidade;
    $("e-desconto").value = atual.desconto;
    $("e-observacao").value = atual.observacao || "";
    $("janela-editar").showModal();
  } else if (acao === "cancelar") {
    if (!confirm(`Cancelar a fatura de ${atual.empresa} (${adminComum.mesTexto(atual.competencia)})? Ela deixa de ser cobrada.`)) return;
    const r = await api.post(`/api/admin/faturas/${atual.id}/cancelar`);
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível cancelar."));
    mostrarSucesso("Fatura cancelada.");
    carregar();
  } else if (acao === "reabrir") {
    if (!confirm(`Reabrir a fatura de ${atual.empresa}? Ela volta a ficar em aberto.`)) return;
    const r = await api.post(`/api/admin/faturas/${atual.id}/reabrir`);
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível reabrir."));
    mostrarSucesso("Fatura reaberta.");
    carregar();
  }
});

$("form-pagar").addEventListener("submit", async (e) => {
  e.preventDefault();
  const r = await api.post(`/api/admin/faturas/${atual.id}/pagar`, { data: $("pagar-data").value || null, forma: $("pagar-forma").value });
  $("janela-pagar").close();
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível marcar como paga."));
  mostrarSucesso(`Fatura de ${atual.empresa} marcada como paga.`);
  carregar();
});

$("form-editar").addEventListener("submit", async (e) => {
  e.preventDefault();
  const r = await api.requisitar("PUT", `/api/admin/faturas/${atual.id}`, {
    vencimento: $("e-vencimento").value,
    mensalidade: Number($("e-mensalidade").value || 0),
    desconto: Number($("e-desconto").value || 0),
    observacao: $("e-observacao").value.trim() || null,
  });
  $("janela-editar").close();
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar a fatura."));
  mostrarSucesso("Fatura ajustada.");
  carregar();
});

document.querySelectorAll("dialog [data-fechar]").forEach((b) => b.addEventListener("click", () => b.closest("dialog").close()));

$("btn-gerar").addEventListener("click", async () => {
  const mes = adminComum.mesTexto(`${$("mes").value}-01`);
  if (!confirm(`Gerar as faturas de ${mes} para os CNPJs com cobrança que ainda não têm fatura neste mês?`)) return;
  const r = await api.post("/api/admin/faturas/gerar", { competencia: $("mes").value });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível gerar as faturas."));
  mostrarSucesso(r.dados.mensagem);
  carregar();
});

$("mes").addEventListener("change", carregar);

adminComum.iniciar("cobranca").then((u) => {
  if (!u) return;
  $("mes").value = formato.hojeIso().slice(0, 7);
  carregar();
});
