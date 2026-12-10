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
  $("aba-pagas").textContent = receber ? "Recebidas" : "Pagas";
  $("rotulo-favorecido").textContent = receber ? "De quem" : "Para quem";
  document.title = `${$("titulo").textContent} · Origin Systems`;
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
  return "";
}

/** Placa do veículo ligado à conta (do cadastro atual). Sem placa: aviso para cadastrar. */
function placaDa(c) {
  if (!c.veiculoId) return "";
  return c.veiculoPlaca
    ? `<a href="veiculo.html?id=${c.veiculoId}" class="placa-link" data-ignorar title="Abrir o veículo"><span class="placa-chip">${formato.placa(c.veiculoPlaca)}</span></a>`
    : `<a href="veiculo.html?id=${c.veiculoId}" class="etiqueta etiqueta--reservada placa-link" data-ignorar title="Cadastrar a placa do veículo">sem placa</a>`;
}

/** Vendo as duas empresas juntas: cada conta mostra de qual empresa é. */
const mostrarEmpresa = () => layout.variasEmpresas() && !layout.empresaAtual();

function linha(l) {
  const podeBaixar = layout.pode("financeiro.baixar");
  const data = l.pago ? l.dataPagamento : l.vencimento;
  const valor = l.pago && l.valorPago != null
    ? `${din(l.valorPago)}<div class="small text-secondary text-decoration-line-through">${din(l.valor)}</div>` : din(l.valor);
  const detalhes = [mostrarEmpresa() && l.empresaNome ? `<span class="etiqueta-empresa">${esc(l.empresaNome)}</span>` : null,
    l.favorecido ? esc(l.favorecido) : null, origem(l), l.pago && l.contaNome ? esc(l.contaNome) : null]
    .filter(Boolean).join(" · ");
  return `
    <tr data-id="${l.id}" class="${l.vencido ? "linha-vencida" : ""}">
      <td class="text-nowrap">${formato.data(data)}${l.pago ? `<div class="small text-secondary">venc. ${formato.data(l.vencimento)}</div>` : ""}</td>
      <td>
        <div class="fw-semibold">${l.automatico ? '<i class="bi bi-arrow-repeat text-secondary me-1" title="Criada pelo sistema" aria-label="Automática"></i>' : ""}${esc(l.descricao)}</div>
        ${detalhes ? `<div class="small text-secondary">${detalhes}</div>` : ""}
        ${l.veiculoId ? `<div class="d-md-none mt-1">${placaDa(l)}</div>` : ""}
        <div class="d-sm-none mt-1">${situacao(l)}</div>
      </td>
      <td class="d-none d-md-table-cell text-nowrap">${placaDa(l) || '<span class="text-secondary">—</span>'}</td>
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

// ---------------------------------------------------------
// Resumo (números + gráficos + vencidas) — some com "Esconder gráficos"
// ---------------------------------------------------------
const COR = receber ? "#2f55b8" : "#d0762a";
const MESES_CURTOS = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];
const MESES_LONGOS = ["janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"];
let mesesResumo = 6;
let graficosVisiveis = true;
try { graficosVisiveis = localStorage.getItem("fin-graficos") !== "0"; } catch { /* sem storage: mostra */ }

function compacto(v) {
  if (v >= 1_000_000) return `${(v / 1_000_000).toLocaleString("pt-BR", { maximumFractionDigits: 1 })} mi`;
  if (v >= 1_000) return `${(v / 1_000).toLocaleString("pt-BR", { maximumFractionDigits: 1 })} mil`;
  return String(Math.round(v));
}

function variacao(atual, anterior) {
  if (!anterior) return '<span class="numero-fin__detalhe">sem período anterior para comparar</span>';
  const pct = Math.round(((atual - anterior) / anterior) * 1000) / 10;
  if (pct === 0) return '<span class="numero-fin__detalhe">igual ao período anterior</span>';
  // Receber mais é bom; pagar mais, não
  const bom = (pct > 0) === receber;
  return `<span class="numero-fin__detalhe ${bom ? "valor-ok" : "valor-falta"}"><i class="bi bi-arrow-${pct > 0 ? "up" : "down"}" aria-hidden="true"></i>
    ${formato.percentual(Math.abs(pct))} ${pct > 0 ? "a mais" : "a menos"} que o período anterior</span>`;
}

function numeros(r) {
  const n = (rotulo, valor, detalhe = "", classe = "") =>
    `<div class="numero-fin ${classe}"><span class="numero-fin__rotulo">${rotulo}</span><strong>${valor}</strong>${detalhe}</div>`;
  $("numeros").innerHTML = [
    n(receber ? "Recebido no período" : "Pago no período", din(r.pagoNoPeriodo),
      `${variacao(r.pagoNoPeriodo, r.pagoAnterior)}<button type="button" class="btn btn-link btn-sm p-0 numero-fin__link" data-ver-pagas>Ver ${receber ? "recebidas" : "pagas"}</button>`),
    n("Em aberto", din(r.emAberto), `<span class="numero-fin__detalhe">${r.quantidadeAberta} ${r.quantidadeAberta === 1 ? "conta" : "contas"}</span>`),
    n("Próximos 7 dias", din(r.proximos7Dias), '<span class="numero-fin__detalhe">vence de hoje até daqui a 7 dias</span>'),
    n("Vencidas", din(r.vencido), `<span class="numero-fin__detalhe">${r.quantidadeVencida ? `${r.quantidadeVencida} ${r.quantidadeVencida === 1 ? "conta precisa" : "contas precisam"} de ação` : "nenhuma"}</span>`,
      r.vencido > 0 ? "numero-fin--alerta" : ""),
  ].join("");
}

function graficoMeses(lista) {
  const valores = lista.map((m) => (receber ? m.entradas : m.saidas));
  const max = Math.max(1, ...valores);
  return `<div class="colunas colunas--fin" style="grid-template-columns:repeat(${lista.length},1fr)">${lista.map((m, i) => {
    const [ano, mes] = m.mes.split("-").map(Number);
    const v = valores[i];
    const dica = `${MESES_LONGOS[mes - 1]} de ${ano}: ${din(v)}`;
    return `<div class="coluna" tabindex="0" aria-label="${dica}" data-dica="${dica}">
      <span class="coluna__valor">${v ? compacto(v) : ""}</span>
      <span class="coluna__barra" style="height:${v ? Math.max(2, Math.round((v / max) * 100)) : 0}%;background:${COR}"></span>
      <span class="coluna__mes">${MESES_CURTOS[mes - 1]}</span></div>`;
  }).join("")}</div>`;
}

function graficoFavorecidos(lista) {
  if (!lista.length) return '<p class="text-secondary small mb-0">Nada pago no período.</p>';
  const max = lista[0].valor;
  return `<ul class="barras">${lista.map((f) => `
    <li class="barras__linha barras__linha--valor">
      <span class="barras__nome" title="${esc(f.nome)}">${esc(f.nome)}</span>
      <span class="barras__trilho"><span class="barras__barra" style="width:${Math.round((f.valor / max) * 100)}%;background:${COR}"></span></span>
      <span class="barras__valor">${compacto(f.valor)}<small>${f.quantidade}×</small></span>
    </li>`).join("")}</ul>`;
}

function tabelaVencidas(lista, total) {
  if (!lista.length) return `<p class="text-secondary small mb-0">Nenhuma conta ${receber ? "a receber" : "a pagar"} vencida. </p>`;
  return `<div class="table-responsive"><table class="table tabela-estoque mb-0">
    <thead><tr><th scope="col">${receber ? "Quem deve" : "Para quem"}</th><th scope="col" class="d-none d-md-table-cell">Placa</th><th scope="col" class="text-end">Valor</th>
      <th scope="col" class="d-none d-md-table-cell">Vencimento</th><th scope="col" class="text-end">Atraso</th><th scope="col">Situação</th>
      ${layout.pode("financeiro.baixar") ? '<th scope="col"><span class="visually-hidden">Ação</span></th>' : ""}</tr></thead>
    <tbody>${lista.map((c) => `
      <tr>
        <td><div class="fw-semibold">${esc(c.favorecido || c.descricao)}</div>
          <div class="small text-secondary">${c.favorecido ? esc(c.descricao) : ""}${c.vendaId ? ` · <a href="venda.html?id=${c.vendaId}">venda nº ${c.vendaNumero}</a>` : ""}</div></td>
        <td class="d-none d-md-table-cell text-nowrap">${placaDa(c) || '<span class="text-secondary">—</span>'}</td>
        <td class="text-end text-nowrap fw-semibold">${din(c.valor)}</td>
        <td class="d-none d-md-table-cell">${formato.data(c.vencimento)}</td>
        <td class="text-end text-nowrap">${c.diasAtraso} ${c.diasAtraso === 1 ? "dia" : "dias"}</td>
        <td>${c.diasAtraso >= 15
          ? '<span class="etiqueta etiqueta--vencida"><i class="bi bi-exclamation-octagon me-1" aria-hidden="true"></i>Crítico</span>'
          : '<span class="etiqueta etiqueta--reservada"><i class="bi bi-exclamation-triangle me-1" aria-hidden="true"></i>Atenção</span>'}</td>
        ${layout.pode("financeiro.baixar") ? `<td class="text-end"><button type="button" class="btn btn-sm btn-outline-success" data-baixar-resumo="${c.id}">${receber ? "Receber" : "Pagar"}</button></td>` : ""}
      </tr>`).join("")}</tbody></table></div>
    ${total > lista.length ? `<p class="small text-secondary mt-2 mb-0">Mostrando as ${lista.length} mais antigas de ${total}. <button type="button" class="btn btn-link btn-sm p-0 align-baseline" id="ver-todas-vencidas">Ver todas na lista</button></p>` : ""}`;
}

let resumoAtual = null;
async function carregarResumo() {
  document.querySelectorAll(".periodo").forEach((b) => b.setAttribute("aria-pressed", String(Number(b.dataset.meses) === mesesResumo)));
  const r = await api.get(`/api/financeiro/resumo-tipo?tipo=${tipo}&meses=${mesesResumo}`);
  if (!r.ok) return;
  resumoAtual = r.dados;
  numeros(r.dados);
  $("resumo-graficos").innerHTML = `
    <div class="painel-grade mb-4">
      <div class="painel-cartao">
        <h2 class="painel-cartao__titulo">${receber ? "Recebido" : "Pago"} por mês</h2>
        ${graficoMeses(r.dados.meses)}
      </div>
      <div class="painel-cartao">
        <h2 class="painel-cartao__titulo">${receber ? "De quem mais recebemos" : "Para quem mais pagamos"}</h2>
        ${graficoFavorecidos(r.dados.porFavorecido)}
      </div>
      <div class="painel-cartao painel-cartao--dobro">
        <h2 class="painel-cartao__titulo">${receber ? "Cobrança: contas vencidas" : "Contas vencidas"}</h2>
        ${tabelaVencidas(r.dados.vencidas, r.dados.quantidadeVencida)}
      </div>
    </div>`;
  aplicarVisibilidade();
}

function aplicarVisibilidade() {
  $("resumo-graficos").hidden = !graficosVisiveis;
  $("btn-resumo").textContent = graficosVisiveis ? "Esconder gráficos" : "Mostrar gráficos";
  $("btn-resumo").setAttribute("aria-expanded", String(graficosVisiveis));
}
$("btn-resumo").addEventListener("click", () => {
  graficosVisiveis = !graficosVisiveis;
  try { localStorage.setItem("fin-graficos", graficosVisiveis ? "1" : "0"); } catch { /* ignora */ }
  aplicarVisibilidade();
});
document.querySelectorAll(".periodo").forEach((b) => b.addEventListener("click", () => {
  mesesResumo = Number(b.dataset.meses);
  carregarResumo();
}));
$("resumo-graficos").addEventListener("click", (e) => {
  const b = e.target.closest("[data-baixar-resumo]");
  if (b) {
    const c = resumoAtual.vencidas.find((x) => x.id === b.dataset.baixarResumo);
    abrirBaixa({ ...c, forma: null });
  }
  if (e.target.id === "ver-todas-vencidas") {
    mudarSituacao("vencidas");
    $("filtros").scrollIntoView({ behavior: "smooth" });
  }
});

// Abas "Em aberto / Vencidas / Pagas / Todas" (no lugar da lista de seleção, para a paga não "sumir")
let situacaoAtual = "abertas";
function mudarSituacao(sit) {
  situacaoAtual = sit;
  document.querySelectorAll("#abas-situacao [data-situacao]").forEach((b) =>
    b.setAttribute("aria-pressed", String(b.dataset.situacao === sit)));
  carregar();
}
document.querySelectorAll("#abas-situacao [data-situacao]").forEach((b) =>
  b.addEventListener("click", () => mudarSituacao(b.dataset.situacao)));

$("numeros").addEventListener("click", (e) => {
  if (!e.target.closest("[data-ver-pagas]")) return;
  $("filtro-de").value = ""; $("filtro-ate").value = "";
  mudarSituacao("pagas");
  $("abas-situacao").scrollIntoView({ behavior: "smooth", block: "start" });
});

$("btn-limpar-filtros").addEventListener("click", () => {
  $("busca").value = ""; $("filtro-de").value = ""; $("filtro-ate").value = "";
  carregar();
});

async function carregar() {
  const sit = situacaoAtual;
  const p = new URLSearchParams({ tipo, situacao: sit });
  if ($("busca").value.trim()) p.set("busca", $("busca").value.trim());
  if ($("filtro-de").value) p.set("de", $("filtro-de").value);
  if ($("filtro-ate").value) p.set("ate", $("filtro-ate").value);
  $("col-data").textContent = sit === "pagas" ? (receber ? "Recebida em" : "Paga em") : "Vencimento";
  $("texto-periodo").textContent = $("filtro-de").value || $("filtro-ate").value
    ? `Período pela data ${sit === "pagas" ? "do pagamento" : "de vencimento"}.` : "";
  $("btn-limpar-filtros").classList.toggle("d-none", !($("filtro-de").value || $("filtro-ate").value || $("busca").value.trim()));

  const r = await api.get(`/api/financeiro/lancamentos?${p}`);
  if (!r.ok) {
    $("linhas").innerHTML = `<tr><td colspan="7" class="text-center text-danger py-5">${esc(api.mensagemDeErro(r, "Não foi possível carregar as contas."))}</td></tr>`;
    return;
  }
  itens = r.dados.itens;
  const vazio = sit === "abertas" ? `Nenhuma conta ${receber ? "a receber" : "a pagar"} em aberto.`
    : `Nada encontrado com esses filtros.${sit !== "todas" ? " Tente a aba Todas." : ""}`;
  $("linhas").innerHTML = itens.length ? itens.map(linha).join("") : `<tr><td colspan="7" class="vazio">${vazio}</td></tr>`;
}

// ---------------------------------------------------------
// Janelas (dialog)
// ---------------------------------------------------------
document.querySelectorAll("dialog [data-fechar]").forEach((b) => b.addEventListener("click", () => b.closest("dialog").close()));

// ----- Baixa -----
function abrirBaixa(l) {
  atual = l;
  const daEmpresa = contas.filter((c) => c.ativa && (!l.empresaId || c.empresaId === l.empresaId));
  const semConta = !daEmpresa.length;
  $("baixa-sem-conta").classList.toggle("d-none", !semConta);
  $("baixa-campos").classList.toggle("d-none", semConta);
  $("btn-confirmar-baixa").classList.toggle("d-none", semConta);
  $("baixa-titulo").textContent = receber ? "Registrar recebimento" : "Registrar pagamento";
  $("baixa-descricao").textContent = `${l.descricao} · ${din(l.valor)} · venc. ${formato.data(l.vencimento)}`;
  $("baixa-data").value = formato.hojeIso();
  campos.escreverMoeda($("baixa-valor"), l.valor);
  $("baixa-conta").innerHTML = daEmpresa
    .map((c) => `<option value="${c.id}" ${c.padrao ? "selected" : ""}>${esc(c.nome)}${mostrarEmpresa() && c.empresaNome ? ` (${esc(c.empresaNome)})` : ""}</option>`).join("");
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
  mostrarSucesso(`${receber ? "Recebimento" : "Pagamento"} registrado: ${atual.descricao}. Ela agora fica na aba ${receber ? "Recebidas" : "Pagas"}.`);
  carregar();
  carregarResumo();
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
  // Empresa: escolhe só quando vê mais de uma; conta automática segue o carro, paga não troca
  const empresas = layout.empresas();
  $("campo-conta-empresa").hidden = empresas.length < 2;
  $("conta-empresa").innerHTML = empresas.map((e) => `<option value="${e.id}">${esc(e.nome)}</option>`).join("");
  $("conta-empresa").value = l?.empresaId || layout.empresaAtual() || (empresas.find((e) => e.principal) || empresas[0])?.id || "";
  $("conta-empresa").disabled = auto || !!l?.pago;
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
    empresaId: $("conta-empresa").value || null,
  };
  const r = atual
    ? await api.requisitar("PUT", `/api/financeiro/lancamentos/${atual.id}`, corpo)
    : await api.post("/api/financeiro/lancamentos", corpo);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar a conta."));
  $("janela-conta").close();
  mostrarSucesso(atual ? "Conta atualizada." : corpo.parcelas > 1 ? `${corpo.parcelas} contas lançadas.` : "Conta lançada.");
  carregar();
  carregarResumo();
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
    carregarResumo();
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
["filtro-de", "filtro-ate"].forEach((id) => $(id).addEventListener("change", carregar));
$("filtros").addEventListener("submit", (e) => { e.preventDefault(); carregar(); });

layout.iniciar().then(async () => {
  textos();
  const rc = await api.get("/api/financeiro/contas");
  contas = rc.ok ? rc.dados : [];
  $("aviso-contas").classList.toggle("d-none", contas.some((c) => c.ativa) || !layout.pode("financeiro.baixar"));
  carregar();
  carregarResumo();
});
