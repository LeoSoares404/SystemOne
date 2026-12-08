// =========================================================
// Financeiro: contas a receber / a pagar
//   financeiro.html?tipo=Receber | financeiro.html?tipo=Pagar
// =========================================================
const params = new URLSearchParams(location.search);
const tipo = params.get("tipo") === "Pagar" ? "Pagar" : "Receber";
const receber = tipo === "Receber";
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;

let itens = [];
let contas = [];        // caixa e bancos
let atual = null;       // conta (lançamento) aberta numa janela

const CATEGORIAS_RECEBER = ["VendaVeiculo", "Financiamento", "RetornoFinanceira", "OutrasReceitas"];
const CATEGORIAS_PAGAR = ["Salarios", "Aluguel", "EnergiaAgua", "TelefoneInternet", "Impostos", "Marketing", "Manutencao",
  "Sistemas", "Comissao", "DespesaVeiculo", "DespesaVenda", "CompraVeiculo", "RepasseConsignado", "Outros"];

// ---------------------------------------------------------
// Mensagens
// ---------------------------------------------------------
function mostrarErro(texto) {
  $("sucesso").classList.add("d-none");
  $("alerta").textContent = texto;
  $("alerta").classList.remove("d-none");
  $("alerta").focus();
}
function mostrarSucesso(texto) {
  $("alerta").classList.add("d-none");
  $("sucesso").textContent = texto;
  $("sucesso").classList.remove("d-none");
  clearTimeout(mostrarSucesso.t);
  mostrarSucesso.t = setTimeout(() => $("sucesso").classList.add("d-none"), 4000);
}

// ---------------------------------------------------------
// Textos que mudam entre "a receber" e "a pagar"
// ---------------------------------------------------------
function textos() {
  $("titulo").textContent = receber ? "Contas a receber" : "Contas a pagar";
  $("subtitulo").textContent = receber
    ? "O que clientes e financeiras devem para a loja."
    : "O que a loja tem para pagar: comissões, despesas, repasses e contas do dia a dia.";
  $("btn-nova-texto").textContent = receber ? "Nova conta a receber" : "Nova conta a pagar";
  $("opcao-pagas").textContent = receber ? "Recebidas" : "Pagas";
  $("rotulo-favorecido").textContent = receber ? "De quem" : "Para quem";
  document.title = `${$("titulo").textContent} · SystemOne`;
  const cats = receber ? CATEGORIAS_RECEBER : CATEGORIAS_PAGAR;
  $("conta-categoria").innerHTML = cats.map((c) => `<option value="${c}">${formato.nomes.categoriaLancamento[c]}</option>`).join("");
  $("baixa-forma").innerHTML = '<option value="">—</option>' +
    Object.entries(formato.nomes.formaPagamento).map(([v, t]) => `<option value="${v}">${t}</option>`).join("");
}

// ---------------------------------------------------------
// Lista
// ---------------------------------------------------------
function situacao(l) {
  if (l.pago) return `<span class="etiqueta etiqueta--concluida">${receber ? "Recebida" : "Paga"}</span>`;
  if (l.vencido) return '<span class="etiqueta etiqueta--vencida">Vencida</span>';
  if (l.vencimento === formato.hojeIso()) return '<span class="etiqueta etiqueta--reservada">Vence hoje</span>';
  return '<span class="etiqueta etiqueta--cancelada">Em aberto</span>';
}

function origem(l) {
  if (l.vendaId) return `<a href="venda.html?id=${l.vendaId}" data-ignorar>venda nº ${l.vendaNumero}</a>`;
  if (l.veiculoId) return `<a href="veiculo.html?id=${l.veiculoId}" data-ignorar>ver veículo</a>`;
  return "";
}

function linha(l) {
  const podeBaixar = layout.pode("financeiro.baixar") && contas.length > 0;
  const data = l.pago ? l.dataPagamento : l.vencimento;
  const valor = l.pago && l.valorPago != null
    ? `${din(l.valorPago)}<div class="small text-secondary text-decoration-line-through">${din(l.valor)}</div>` : din(l.valor);
  const detalhes = [l.favorecido ? esc(l.favorecido) : null, origem(l), l.pago && l.contaNome ? esc(l.contaNome) : null]
    .filter(Boolean).join(" · ");
  return `
    <tr data-id="${l.id}" class="${l.vencido ? "linha-vencida" : ""}">
      <td class="text-nowrap">${formato.data(data)}${l.pago ? `<div class="small text-secondary">venc. ${formato.data(l.vencimento)}</div>` : ""}</td>
      <td>
        <div class="fw-semibold">${l.automatico ? '<i class="bi bi-arrow-repeat text-secondary me-1" title="Criada pelo sistema" aria-label="Automática"></i>' : ""}${esc(l.descricao)}</div>
        ${detalhes ? `<div class="small text-secondary">${detalhes}</div>` : ""}
        <div class="d-sm-none mt-1">${situacao(l)}</div>
      </td>
      <td class="d-none d-lg-table-cell">${formato.nomes.categoriaLancamento[l.categoria]}</td>
      <td class="text-end text-nowrap fw-semibold">${valor}</td>
      <td class="d-none d-sm-table-cell">${situacao(l)}</td>
      <td class="text-end text-nowrap">
        ${!l.pago && podeBaixar ? `<button type="button" class="btn btn-sm btn-outline-success" data-baixar="${l.id}">${receber ? "Receber" : "Pagar"}</button>` : ""}
        ${l.pago && layout.pode("financeiro.baixar") ? `<button type="button" class="btn btn-sm btn-link" data-estornar="${l.id}">Estornar</button>` : ""}
        ${layout.pode("financeiro.lancar") ? `<button type="button" class="btn-icone" data-editar="${l.id}" aria-label="Abrir ${esc(l.descricao)}" title="Abrir"><i class="bi bi-pencil" aria-hidden="true"></i></button>` : ""}
      </td>
    </tr>`;
}

function numeros(t) {
  const n = (rotulo, valor, classe = "") => `<div class="numero-fin ${classe}"><span>${rotulo}</span><strong>${din(valor)}</strong></div>`;
  $("numeros").innerHTML = [
    n("Vencido", t.vencido, t.vencido > 0 ? "numero-fin--alerta" : ""),
    n("Vence hoje", t.venceHoje),
    n("Total em aberto", t.emAberto),
    $("filtro-situacao").value === "pagas" ? n(receber ? "Recebido no período" : "Pago no período", t.pagoNoPeriodo) : "",
  ].join("");
}

async function carregar() {
  const sit = $("filtro-situacao").value;
  const p = new URLSearchParams({ tipo, situacao: sit });
  if ($("busca").value.trim()) p.set("busca", $("busca").value.trim());
  if ($("filtro-de").value) p.set("de", $("filtro-de").value);
  if ($("filtro-ate").value) p.set("ate", $("filtro-ate").value);
  $("col-data").textContent = sit === "pagas" ? (receber ? "Recebida em" : "Paga em") : "Vencimento";
  $("texto-periodo").textContent = $("filtro-de").value || $("filtro-ate").value
    ? `Período pela data ${sit === "pagas" ? "do pagamento" : "de vencimento"}.` : "";

  const r = await api.get(`/api/financeiro/lancamentos?${p}`);
  if (!r.ok) {
    $("linhas").innerHTML = `<tr><td colspan="6" class="text-center text-danger py-5">${esc(api.mensagemDeErro(r, "Não foi possível carregar as contas."))}</td></tr>`;
    return;
  }
  itens = r.dados.itens;
  numeros(r.dados.totais);
  const vazio = sit === "abertas" ? `Nenhuma conta ${receber ? "a receber" : "a pagar"} em aberto.` : "Nada encontrado com esses filtros.";
  $("linhas").innerHTML = itens.length ? itens.map(linha).join("") : `<tr><td colspan="6" class="vazio">${vazio}</td></tr>`;
}

// ---------------------------------------------------------
// Janelas (dialog)
// ---------------------------------------------------------
document.querySelectorAll("dialog [data-fechar]").forEach((b) => b.addEventListener("click", () => b.closest("dialog").close()));

// ----- Baixa -----
function abrirBaixa(l) {
  atual = l;
  $("baixa-titulo").textContent = receber ? "Registrar recebimento" : "Registrar pagamento";
  $("baixa-descricao").textContent = `${l.descricao} · ${din(l.valor)} · venc. ${formato.data(l.vencimento)}`;
  $("baixa-data").value = formato.hojeIso();
  campos.escreverMoeda($("baixa-valor"), l.valor);
  $("baixa-conta").innerHTML = contas.filter((c) => c.ativa)
    .map((c) => `<option value="${c.id}" ${c.padrao ? "selected" : ""}>${esc(c.nome)}</option>`).join("");
  $("baixa-forma").value = l.forma ?? "";
  $("baixa-diferenca").textContent = "";
  $("btn-confirmar-baixa").textContent = receber ? "Confirmar recebimento" : "Confirmar pagamento";
  $("janela-baixa").showModal();
}

$("baixa-valor").addEventListener("input", () => {
  const v = campos.lerMoeda($("baixa-valor")) ?? 0;
  const dif = Math.round((v - atual.valor) * 100) / 100;
  $("baixa-diferenca").textContent = dif > 0 ? `${din(dif)} a mais (juros/multa).` : dif < 0 ? `${din(-dif)} a menos (desconto).` : "";
});

$("form-baixa").addEventListener("submit", async (e) => {
  e.preventDefault();
  const valor = campos.lerMoeda($("baixa-valor"));
  if (!$("baixa-data").value || !valor || !$("baixa-conta").value) return mostrarErro("Preencha data, valor e conta.");
  const r = await api.post(`/api/financeiro/lancamentos/${atual.id}/baixar`, {
    data: $("baixa-data").value, valorPago: valor, contaFinanceiraId: $("baixa-conta").value, forma: $("baixa-forma").value || null,
  });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível dar baixa."));
  $("janela-baixa").close();
  mostrarSucesso(`${receber ? "Recebimento" : "Pagamento"} registrado: ${atual.descricao}.`);
  carregar();
});

// ----- Nova / editar -----
function atualizarTextoParcelas() {
  const n = Number($("conta-parcelas").value || 1);
  const v = campos.lerMoeda($("conta-valor")) ?? 0;
  const repetir = $("conta-modo").value === "repetir";
  $("conta-modo").disabled = n <= 1;
  $("texto-parcelas").textContent = n > 1 && v
    ? repetir ? `${n} contas de ${din(v)}, uma por mês (total ${din(v * n)}).`
              : `${n} parcelas de ${din(Math.floor(v / n * 100) / 100)}, uma por mês.`
    : "";
}
["conta-parcelas", "conta-valor", "conta-modo"].forEach((id) => $(id).addEventListener("input", atualizarTextoParcelas));

function abrirConta(l = null) {
  atual = l;
  const auto = !!l?.automatico;
  $("form-conta").reset();
  $("conta-titulo").textContent = l ? (auto ? "Conta automática" : "Editar conta") : $("btn-nova-texto").textContent;
  $("conta-automatica").classList.toggle("d-none", !auto);
  $("campo-parcelas").classList.toggle("d-none", !!l);
  $("btn-excluir-conta").classList.toggle("d-none", !l || auto || l.pago);
  ["conta-descricao", "conta-categoria", "conta-favorecido", "conta-valor", "conta-vencimento"].forEach((id) => { $(id).disabled = auto; });
  if (l) {
    $("conta-descricao").value = l.descricao;
    if (![...$("conta-categoria").options].some((o) => o.value === l.categoria))
      $("conta-categoria").insertAdjacentHTML("beforeend", `<option value="${l.categoria}">${formato.nomes.categoriaLancamento[l.categoria]}</option>`);
    $("conta-categoria").value = l.categoria;
    $("conta-favorecido").value = l.favorecido ?? "";
    campos.escreverMoeda($("conta-valor"), l.valor);
    $("conta-vencimento").value = l.vencimento;
    $("conta-observacao").value = l.observacao ?? "";
  } else {
    $("conta-vencimento").value = formato.hojeIso();
    $("conta-categoria").value = receber ? "OutrasReceitas" : "Outros";
  }
  atualizarTextoParcelas();
  $("janela-conta").showModal();
}

$("form-conta").addEventListener("submit", async (e) => {
  e.preventDefault();
  const valor = campos.lerMoeda($("conta-valor"));
  if (!atual?.automatico && (!$("conta-descricao").value.trim() || !valor || !$("conta-vencimento").value))
    return mostrarErro("Preencha descrição, valor e vencimento.");
  const corpo = {
    tipo,
    categoria: $("conta-categoria").value,
    descricao: $("conta-descricao").value.trim(),
    favorecido: $("conta-favorecido").value.trim() || null,
    valor: valor ?? 0,
    vencimento: $("conta-vencimento").value,
    parcelas: Number($("conta-parcelas").value || 1),
    repetir: $("conta-modo").value === "repetir",
    observacao: $("conta-observacao").value.trim() || null,
  };
  const r = atual
    ? await api.requisitar("PUT", `/api/financeiro/lancamentos/${atual.id}`, corpo)
    : await api.post("/api/financeiro/lancamentos", corpo);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar a conta."));
  $("janela-conta").close();
  mostrarSucesso(atual ? "Conta atualizada." : corpo.parcelas > 1 ? `${corpo.parcelas} contas lançadas.` : "Conta lançada.");
  carregar();
});

$("btn-excluir-conta").addEventListener("click", async () => {
  if (!confirm(`Excluir "${atual.descricao}"?`)) return;
  const r = await api.requisitar("DELETE", `/api/financeiro/lancamentos/${atual.id}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível excluir."));
  $("janela-conta").close();
  mostrarSucesso("Conta excluída.");
  carregar();
});

// ---------------------------------------------------------
// Ações na tabela
// ---------------------------------------------------------
$("linhas").addEventListener("click", async (e) => {
  if (e.target.closest("[data-ignorar]")) return;
  const achar = (id) => itens.find((x) => x.id === id);
  const b = e.target.closest("[data-baixar]");
  if (b) return abrirBaixa(achar(b.dataset.baixar));
  const ed = e.target.closest("[data-editar]");
  if (ed) return abrirConta(achar(ed.dataset.editar));
  const es = e.target.closest("[data-estornar]");
  if (es) {
    const l = achar(es.dataset.estornar);
    if (!confirm(`Estornar "${l.descricao}"? Ela volta a ficar em aberto e o valor sai do saldo de ${l.contaNome ?? "da conta"}.`)) return;
    const r = await api.post(`/api/financeiro/lancamentos/${l.id}/estornar`);
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível estornar."));
    mostrarSucesso("Estornado.");
    carregar();
  }
});

$("btn-nova").addEventListener("click", () => abrirConta());
$("btn-recalcular").addEventListener("click", async () => {
  const r = await api.post("/api/financeiro/recalcular");
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível conferir."));
  mostrarSucesso(r.dados.mensagem);
  carregar();
});

let espera;
$("busca").addEventListener("input", () => { clearTimeout(espera); espera = setTimeout(carregar, 300); });
["filtro-situacao", "filtro-de", "filtro-ate"].forEach((id) => $(id).addEventListener("change", carregar));
$("filtros").addEventListener("submit", (e) => { e.preventDefault(); carregar(); });

layout.iniciar().then(async () => {
  textos();
  const rc = await api.get("/api/financeiro/contas");
  contas = rc.ok ? rc.dados : [];
  $("aviso-contas").classList.toggle("d-none", contas.some((c) => c.ativa) || !layout.pode("financeiro.baixar"));
  carregar();
});
