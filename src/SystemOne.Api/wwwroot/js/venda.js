// =========================================================
// Negociação de venda
//   venda.html               → nova negociação (escolhe carro e cliente)
//   venda.html?veiculo=<id>  → nova, com o carro já escolhido (vem do estoque)
//   venda.html?id=<id>       → a negociação em si
// =========================================================
const params = new URLSearchParams(location.search);
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;

let venda = null;        // detalhe que veio da API
let vendedores = [];     // opções de vendedor com a regra de comissão
let podeNegociar = false;

// ---------------------------------------------------------
// Mensagens
// ---------------------------------------------------------
function mostrarErro(texto) {
  $("sucesso").classList.add("d-none");
  $("alerta").textContent = texto;
  $("alerta").classList.remove("d-none");
  $("alerta").focus();
}
function esconderErro() { $("alerta").classList.add("d-none"); }
function mostrarSucesso(texto) {
  $("alerta").classList.add("d-none");
  $("sucesso").textContent = texto;
  $("sucesso").classList.remove("d-none");
  clearTimeout(mostrarSucesso.t);
  mostrarSucesso.t = setTimeout(() => $("sucesso").classList.add("d-none"), 4000);
}

/** Chama a API; se der certo, atualiza a tela com a venda que voltou. */
async function enviar(metodo, url, corpo, msgErro) {
  const r = await api.requisitar(metodo, url, corpo);
  if (!r.ok) {
    mostrarErro(api.mensagemDeErro(r, msgErro));
    return false;
  }
  esconderErro();
  venda = r.dados;
  renderizar();
  return true;
}

// ---------------------------------------------------------
// Busca com lista de escolhas (carro e cliente)
// ---------------------------------------------------------
function ligarBusca({ input, lista, buscar, item, aoEscolher, semTermo = "Nada disponível." }) {
  let espera, resultados = [];
  async function atualizar() {
    resultados = await buscar(input.value.trim());
    lista.innerHTML = resultados.length
      ? resultados.map((r, i) => r.indisponivel
          ? `<li><div class="escolha escolha--indisponivel">${item(r)}</div></li>`
          : `<li><button type="button" class="escolha" data-i="${i}">${item(r)}</button></li>`).join("")
      : `<li class="escolhas__vazio">${input.value.trim() ? "Nada encontrado." : semTermo}</li>`;
  }
  input.addEventListener("input", () => { clearTimeout(espera); espera = setTimeout(atualizar, 250); });
  lista.addEventListener("click", (e) => {
    const b = e.target.closest("[data-i]");
    if (b) aoEscolher(resultados[Number(b.dataset.i)]);
  });
  return atualizar;
}

const buscarVeiculos = async (termo) => {
  const p = new URLSearchParams({ status: "Disponivel" });
  if (termo) p.set("busca", termo);
  const r = await api.get(`/api/veiculos?${p}`);
  const disponiveis = r.ok ? r.dados.itens.slice(0, 8) : [];
  if (disponiveis.length || !termo) return disponiveis;

  // Nenhum disponível: mostra os que batem com a busca, explicando por que não dá para escolher
  const todos = await api.get(`/api/veiculos?${new URLSearchParams({ busca: termo, todos: true })}`);
  if (!todos.ok) return [];
  const outros = todos.dados.itens.slice(0, 5).map((v) => ({ ...v, indisponivel: true }));
  if (layout.pode("vendas.ver")) {
    await Promise.all(outros.map(async (v) => {
      const vs = await api.get(`/api/vendas?${new URLSearchParams({ veiculoId: v.id, situacao: "todas" })}`);
      v.venda = vs.ok ? vs.dados.itens.find((x) => x.status !== "Cancelada") ?? null : null;
    }));
  }
  return outros;
};
const buscarClientes = async (termo) => {
  if (!termo) return [];
  const r = await api.get(`/api/clientes?${new URLSearchParams({ busca: termo })}`);
  return r.ok ? r.dados.itens.slice(0, 8) : [];
};

const htmlVeiculo = (v) => `
  ${v.placa ? `<span class="placa-chip">${formato.placa(v.placa)}</span>` : '<span class="text-secondary small">sem placa</span>'}
  <span class="escolha__texto"><strong>${esc(v.marca)} ${esc(v.modelo)}</strong>
    <small>${esc(v.anoFormatado || v.ano)}${v.cor ? " · " + esc(v.cor) : ""}${v.km != null ? " · " + formato.numero(v.km) + " km" : ""}</small></span>
  ${v.indisponivel
    ? `<span class="escolha__valor text-end"><span class="etiqueta etiqueta--${v.status.toLowerCase()}">${formato.nomes.status[v.status]}</span>
        ${v.venda ? `<br><a class="small" href="venda.html?id=${v.venda.id}">ver venda nº ${v.venda.numero}</a>` : ""}</span>`
    : `<span class="escolha__valor">${din(v.precoVenda)}</span>`}`;

const htmlCliente = (c) => `
  <i class="bi bi-person-circle escolha__icone" aria-hidden="true"></i>
  <span class="escolha__texto"><strong>${esc(c.nome)}</strong>
    <small>${formato.documento(c.cpfCnpj) || "sem CPF"}${c.celular ? " · " + formato.telefone(c.celular) : ""}${c.cidade ? " · " + esc(c.cidade) : ""}</small></span>`;

// =========================================================
// NOVA NEGOCIAÇÃO
// =========================================================
const nova = { veiculo: null, cliente: null };

function mostrarEscolhido(tipo) {
  const v = nova[tipo];
  const caixa = $(`${tipo}-escolhido`);
  const area = $(`${tipo}-busca-area`);
  caixa.classList.toggle("d-none", !v);
  area.classList.toggle("d-none", !!v);
  if (v) {
    caixa.innerHTML = `<div class="escolha escolha--fixa">${tipo === "veiculo" ? htmlVeiculo(v) : htmlCliente(v)}</div>
      <button type="button" class="btn btn-link btn-sm" data-trocar="${tipo}">Trocar</button>`;
  }
  $("btn-abrir").disabled = !(nova.veiculo && nova.cliente);
}

async function iniciarNova() {
  $("etapa-nova").classList.remove("d-none");
  if (!podeNegociar) {
    $("etapa-nova").innerHTML = '<div class="painel-vazio">Seu perfil pode ver as vendas, mas não abrir negociações.</div>';
    return;
  }

  const listarVeiculos = ligarBusca({
    input: $("busca-veiculo"), lista: $("lista-veiculos"), buscar: buscarVeiculos, item: htmlVeiculo,
    aoEscolher: (v) => { nova.veiculo = v; mostrarEscolhido("veiculo"); if (!nova.cliente) $("busca-cliente").focus(); },
  });
  ligarBusca({
    input: $("busca-cliente"), lista: $("lista-clientes"), buscar: buscarClientes, item: htmlCliente, semTermo: "Digite para buscar.",
    aoEscolher: (c) => { nova.cliente = c; mostrarEscolhido("cliente"); $("btn-abrir").focus(); },
  });

  document.addEventListener("click", (e) => {
    const t = e.target.closest("[data-trocar]");
    if (!t) return;
    nova[t.dataset.trocar] = null;
    mostrarEscolhido(t.dataset.trocar);
    $(`busca-${t.dataset.trocar}`).focus();
  });

  // Veio do estoque com o carro escolhido
  const veiculoId = params.get("veiculo");
  if (veiculoId) {
    const r = await api.get(`/api/veiculos/${veiculoId}`);
    if (r.ok && r.dados.status === "Disponivel") {
      nova.veiculo = { ...r.dados, anoFormatado: r.dados.anoFormatado };
      mostrarEscolhido("veiculo");
      $("busca-cliente").focus();
    } else if (r.ok) {
      // Já está numa negociação: leva para ela
      const v = await api.get(`/api/vendas?${new URLSearchParams({ veiculoId, situacao: "abertas" })}`);
      if (v.ok && v.dados.itens.length) return location.replace(`venda.html?id=${v.dados.itens[0].id}`);
      mostrarErro("Este carro não está disponível para negociar.");
    }
  }
  if (!nova.veiculo) { listarVeiculos(); $("busca-veiculo").focus(); }

  $("btn-abrir").addEventListener("click", async () => {
    $("btn-abrir").disabled = true;
    const r = await api.post("/api/vendas", { veiculoId: nova.veiculo.id, clienteId: nova.cliente.id });
    if (!r.ok) {
      $("btn-abrir").disabled = false;
      return mostrarErro(api.mensagemDeErro(r, "Não foi possível abrir a negociação."));
    }
    location.replace(`venda.html?id=${r.dados.id}`);
  });
}

// =========================================================
// NEGOCIAÇÃO
// =========================================================
const formVenda = $("form-venda");
const aberta = () => venda && (venda.status === "EmNegociacao" || venda.status === "Reservada");
const editavel = () => aberta() && podeNegociar;

function preencherSelects() {
  const opcoes = (obj) => Object.entries(obj).map(([v, t]) => `<option value="${v}">${t}</option>`).join("");
  $("pag-forma").innerHTML = '<option value="">Escolha…</option>' + opcoes(formato.nomes.formaPagamento);
  $("despesa-tipo").innerHTML = opcoes(formato.nomes.despesaVenda);
}

function renderizar() {
  const v = venda;
  document.title = `Venda nº ${v.numero} · Origin Systems`;
  $("titulo").textContent = `Negociação nº ${v.numero}`;
  $("titulo-status").innerHTML = `<span class="etiqueta etiqueta--${v.status.toLowerCase()}">${formato.nomes.statusVenda[v.status]}</span>`
    + (v.empresaNome && layout.variasEmpresas()
      ? ` <span class="etiqueta-empresa" title="Empresa que vende (a dona do carro): contrato e contas saem nela">${formato.escapar(v.empresaNome)}</span>` : "");

  renderPartes();
  if (!formVenda.contains(document.activeElement) || !editavel()) preencherCabecalho();
  renderTrocas();
  renderDespesas();
  renderPagamentos();
  renderContas();
  renderAcoes();

  // Fechada (ou sem permissão): só leitura
  const ed = editavel();
  formVenda.querySelectorAll("input, select, textarea").forEach((el) => { el.disabled = !ed; });
  if (ed) $("comissaoValor").disabled = !vendedorAtual();
  document.querySelectorAll("[data-so-aberta]").forEach((el) => el.classList.toggle("d-none", !ed));
  if (!ed) ["form-troca", "form-despesa", "form-pagamento"].forEach((id) => $(id).classList.add("d-none"));
}

function renderPartes() {
  const c = venda.veiculo, cl = venda.cliente;
  $("resumo-veiculo").innerHTML = `
    <div class="parte">
      <div class="parte__rotulo">Carro</div>
      <a class="parte__nome" href="veiculo.html?id=${c.id}">${esc(c.marca)} ${esc(c.modelo)}</a>
      <div class="parte__linha">${c.placa ? `<span class="placa-chip">${formato.placa(c.placa)}</span>` : ""}
        ${esc(c.ano)}${c.cor ? " · " + esc(c.cor) : ""}${c.km != null ? " · " + formato.numero(c.km) + " km" : ""}</div>
      <div class="parte__linha small text-secondary">
        Anunciado ${din(c.precoVenda)}${c.precoVendaComTroca ? ` · com troca ${din(c.precoVendaComTroca)}` : ""}${c.valorFipe ? ` · FIPE ${din(c.valorFipe)}` : ""}
        ${c.operacao === "Consignado" ? " · <strong>consignado</strong>" : ""}
      </div>
    </div>`;
  $("resumo-cliente").innerHTML = `
    <div class="parte">
      <div class="parte__rotulo">Cliente</div>
      <a class="parte__nome" href="cliente.html?id=${cl.id}">${esc(cl.nome)}</a>
      <div class="parte__linha">${cl.cpfCnpj ? formato.documento(cl.cpfCnpj) : '<span class="valor-falta">sem CPF/CNPJ (precisa para o contrato)</span>'}</div>
      <div class="parte__linha small text-secondary">${cl.celular ? formato.telefone(cl.celular) : ""}${cl.cidade ? ` · ${esc(cl.cidade)}/${esc(cl.uf || "")}` : ""}</div>
      ${editavel() ? '<button type="button" class="btn btn-link btn-sm p-0" id="btn-trocar-cliente">Trocar cliente</button>' : ""}
    </div>`;
}

// ---------------------------------------------------------
// Cabeçalho: valor, vendedor, comissão, datas. Salva sozinho.
// ---------------------------------------------------------
let sugestaoAnterior = null;

function preencherCabecalho() {
  campos.escreverMoeda($("valorVenda"), venda.valorVenda || null);
  $("vendedorId").value = venda.vendedorId ?? "";
  campos.escreverMoeda($("comissaoValor"), venda.comissaoValor || null);
  $("dataNegociacao").value = venda.dataNegociacao ?? "";
  $("dataEntregaPrevista").value = venda.dataEntregaPrevista ?? "";
  $("origem").value = venda.origem ?? "";
  $("observacoes").value = venda.observacoes ?? "";
  $("observacaoInterna").value = venda.observacaoInterna ?? "";
  sugestaoAnterior = sugestaoComissao();
  atualizarDicas();
}

function vendedorAtual() { return vendedores.find((x) => x.id === $("vendedorId").value) ?? null; }

/** Comissão sugerida pela regra do funcionário (null se for "informar na venda"). */
function sugestaoComissao() {
  const f = vendedorAtual();
  const valor = campos.lerMoeda($("valorVenda")) ?? 0;
  if (!f) return null;
  if (f.tipoComissao === "ValorFixo") return f.valorComissao ?? 0;
  if (f.tipoComissao === "Percentual") return Math.round(valor * (f.valorComissao ?? 0)) / 100;
  return null;
}

function atualizarDicas() {
  const f = vendedorAtual();
  let dica = "";
  if (!f) dica = "Sem vendedor, a venda fica sem comissão.";
  else if (f.tipoComissao === "ValorFixo") dica = `Regra de ${esc(f.nome)}: ${din(f.valorComissao)} por carro. Pode mudar nesta venda.`;
  else if (f.tipoComissao === "Percentual") dica = `Regra de ${esc(f.nome)}: ${formato.percentual(f.valorComissao)} da venda (${din(sugestaoComissao())}). Pode mudar nesta venda.`;
  else dica = `${esc(f.nome)} não tem comissão fixa: digite o valor combinado nesta venda.`;
  $("dica-comissao").innerHTML = dica;
  $("comissaoValor").disabled = !f || !editavel();

  const c = venda.veiculo;
  const valor = campos.lerMoeda($("valorVenda"));
  const temTroca = venda.trocas.length > 0;
  const sugerido = temTroca && c.precoVendaComTroca ? c.precoVendaComTroca : c.precoVenda;
  const desconto = sugerido && valor ? sugerido - valor : 0;
  let dicaPreco = "";
  if (sugerido && valor !== sugerido) {
    dicaPreco = `Anunciado${temTroca && c.precoVendaComTroca ? " com troca" : ""}: ${din(sugerido)}`;
    dicaPreco += desconto > 0 ? ` · <strong>desconto de ${din(desconto)}</strong> (${formato.percentual(Math.round(desconto / sugerido * 1000) / 10)})` : ".";
    if (editavel()) dicaPreco += ` <button type="button" class="btn btn-link btn-sm p-0 align-baseline" id="btn-usar-preco" data-valor="${sugerido}">Usar o anunciado</button>`;
  }
  $("dica-preco").innerHTML = dicaPreco;
}

function coletarCabecalho() {
  const d = (el) => el.value || null;
  return {
    clienteId: venda.cliente.id,
    vendedorId: $("vendedorId").value || null,
    comissaoValor: $("vendedorId").value ? campos.lerMoeda($("comissaoValor")) ?? 0 : 0,
    valorVenda: campos.lerMoeda($("valorVenda")) ?? 0,
    dataNegociacao: d($("dataNegociacao")),
    dataEntregaPrevista: d($("dataEntregaPrevista")),
    origem: $("origem").value.trim() || null,
    observacoes: $("observacoes").value.trim() || null,
    observacaoInterna: $("observacaoInterna").value.trim() || null,
  };
}

let salvando = Promise.resolve(true);
function salvarCabecalho(extra = {}) {
  salvando = salvando.then(async () => {
    const dados = { ...coletarCabecalho(), ...extra };
    if (!dados.valorVenda) {
      $("valorVenda").classList.add("is-invalid");
      $("salvamento").textContent = "Informe o valor da venda.";
      return false;
    }
    $("valorVenda").classList.remove("is-invalid");
    $("salvamento").textContent = "Salvando…";
    const ok = await enviar("PUT", `/api/vendas/${venda.id}`, dados, "Não foi possível salvar.");
    $("salvamento").textContent = ok ? "Salvo" : "Não salvou";
    return ok;
  });
  return salvando;
}

formVenda.addEventListener("input", (e) => {
  if (e.target.id === "valorVenda") {
    // Comissão em %: acompanha o valor enquanto ninguém mexeu nela
    const atual = campos.lerMoeda($("comissaoValor"));
    const nova = sugestaoComissao();
    if (vendedorAtual()?.tipoComissao === "Percentual" && (atual === null || atual === sugestaoAnterior)) {
      campos.escreverMoeda($("comissaoValor"), nova);
    }
    sugestaoAnterior = nova;
    atualizarDicas();
  }
  $("salvamento").textContent = "";
});

formVenda.addEventListener("change", (e) => {
  if (e.target.id === "vendedorId") {
    const s = sugestaoComissao();
    campos.escreverMoeda($("comissaoValor"), s ?? (vendedorAtual() ? campos.lerMoeda($("comissaoValor")) : null));
    sugestaoAnterior = s;
    atualizarDicas();
    if (vendedorAtual() && s === null) $("comissaoValor").focus();
  }
  salvarCabecalho();
});
formVenda.addEventListener("submit", (e) => e.preventDefault());

document.addEventListener("click", (e) => {
  if (e.target.id === "btn-usar-preco") {
    campos.escreverMoeda($("valorVenda"), Number(e.target.dataset.valor));
    $("valorVenda").dispatchEvent(new Event("input", { bubbles: true }));
    salvarCabecalho();
  }
  if (e.target.id === "btn-trocar-cliente") {
    $("trocar-cliente").classList.toggle("d-none");
    $("busca-cliente-troca").focus();
  }
});

ligarBusca({
  input: $("busca-cliente-troca"), lista: $("lista-clientes-troca"), buscar: buscarClientes, item: htmlCliente, semTermo: "Digite para buscar.",
  aoEscolher: async (c) => {
    if (await salvarCabecalho({ clienteId: c.id })) {
      $("trocar-cliente").classList.add("d-none");
      $("busca-cliente-troca").value = "";
      $("lista-clientes-troca").innerHTML = "";
      mostrarSucesso(`Cliente trocado para ${c.nome}.`);
    }
  },
});

// ---------------------------------------------------------
// Sub-formulários (troca, despesa, pagamento)
// ---------------------------------------------------------
function abrirSubform(id) {
  ["form-troca", "form-despesa", "form-pagamento"].forEach((f) => $(f).classList.toggle("d-none", f !== id));
  const form = $(id);
  form.querySelector("input:not([type=checkbox]):not([type=radio]), select")?.focus();
}
function fecharSubform(form) {
  form.classList.add("d-none");
  form.reset();
  form.querySelectorAll(".is-invalid").forEach((el) => el.classList.remove("is-invalid"));
}
document.querySelectorAll(".subform [data-fechar]").forEach((b) =>
  b.addEventListener("click", () => {
    fecharSubform(b.closest("form"));
    editandoTroca = editandoPagamento = null;
  }));

function camposObrigatoriosOk(form) {
  let primeiro = null;
  form.querySelectorAll("[required]").forEach((el) => {
    if (el.closest(".d-none")) return;
    const vazio = campos.ehMoeda(el) ? !campos.lerMoeda(el) : !el.value.trim();
    el.classList.toggle("is-invalid", vazio);
    if (vazio && !primeiro) primeiro = el;
  });
  if (primeiro) { primeiro.focus(); mostrarErro("Preencha os campos marcados."); }
  return !primeiro;
}

const botaoRemover = (tipo, id, rotulo) => editavel()
  ? `<button type="button" class="btn-icone" data-remover="${tipo}" data-id="${id}" aria-label="Remover ${esc(rotulo)}" title="Remover"><i class="bi bi-trash" aria-hidden="true"></i></button>`
  : "";

// ----- Troca -----
let editandoTroca = null;

function renderTrocas() {
  const l = venda.trocas;
  $("lista-trocas").innerHTML = l.length ? l.map((t) => `
    <li>
      <div>
        <div class="fw-semibold">${t.placa ? `<span class="placa-chip placa-chip--pequena">${formato.placa(t.placa)}</span> ` : ""}${esc(t.marca)} ${esc(t.modelo)} ${esc(t.ano)}</div>
        <div class="small text-secondary">${[t.cor, t.km != null ? formato.numero(t.km) + " km" : null].filter(Boolean).map(esc).join(" · ")}
          ${t.saldoDevedor ? ` · saldo a quitar ${din(t.saldoDevedor)}` : ""}
          ${t.veiculoGeradoId ? ` · <a href="veiculo.html?id=${t.veiculoGeradoId}">ver no estoque</a>` : ""}</div>
        ${t.observacao ? `<div class="small">${esc(t.observacao)}</div>` : ""}
      </div>
      <div class="itens-venda__valor">
        <strong>${din(t.valorAvaliado)}</strong>
        ${editavel() ? `<button type="button" class="btn-icone" data-editar-troca="${t.id}" aria-label="Editar carro da troca" title="Editar"><i class="bi bi-pencil" aria-hidden="true"></i></button>` : ""}
        ${botaoRemover("trocas", t.id, `${t.marca} ${t.modelo}`)}
      </div>
    </li>`).join("")
    : '<li class="itens-venda__vazio">Sem carro na troca.</li>';
}

$("btn-nova-troca").addEventListener("click", () => {
  editandoTroca = null;
  $("form-troca").reset();
  $("titulo-form-troca").textContent = "Carro na troca";
  abrirSubform("form-troca");
});

$("lista-trocas").addEventListener("click", (e) => {
  const b = e.target.closest("[data-editar-troca]");
  if (!b) return;
  const t = venda.trocas.find((x) => x.id === b.dataset.editarTroca);
  editandoTroca = t.id;
  $("titulo-form-troca").textContent = `Editar ${t.marca} ${t.modelo}`;
  $("troca-marca").value = t.marca;
  $("troca-modelo").value = t.modelo;
  $("troca-ano-fab").value = t.anoFabricacao;
  $("troca-ano-mod").value = t.anoModelo;
  $("troca-placa").value = t.placa ?? "";
  $("troca-cor").value = t.cor ?? "";
  $("troca-km").value = t.km ?? "";
  $("troca-renavam").value = t.renavam ?? "";
  $("troca-chassi").value = t.chassi ?? "";
  campos.escreverMoeda($("troca-valor"), t.valorAvaliado);
  campos.escreverMoeda($("troca-saldo"), t.saldoDevedor);
  $("troca-obs").value = t.observacao ?? "";
  abrirSubform("form-troca");
});

// Ano do modelo acompanha o de fabricação até a pessoa mexer nele
$("troca-ano-fab").addEventListener("input", () => {
  if (!$("troca-ano-mod").dataset.mexido) $("troca-ano-mod").value = $("troca-ano-fab").value;
});
$("troca-ano-mod").addEventListener("input", () => { $("troca-ano-mod").dataset.mexido = "1"; });

$("form-troca").addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!camposObrigatoriosOk(e.target)) return;
  const n = (id) => ($(id).value.trim() === "" ? null : Number($(id).value));
  const corpo = {
    marca: $("troca-marca").value.trim(),
    modelo: $("troca-modelo").value.trim(),
    anoFabricacao: n("troca-ano-fab"),
    anoModelo: n("troca-ano-mod"),
    placa: $("troca-placa").value.trim() || null,
    cor: $("troca-cor").value.trim() || null,
    km: n("troca-km"),
    renavam: $("troca-renavam").value.trim() || null,
    chassi: $("troca-chassi").value.trim() || null,
    valorAvaliado: campos.lerMoeda($("troca-valor")),
    saldoDevedor: campos.lerMoeda($("troca-saldo")),
    observacao: $("troca-obs").value.trim() || null,
  };
  const url = editandoTroca ? `/api/vendas/${venda.id}/trocas/${editandoTroca}` : `/api/vendas/${venda.id}/trocas`;
  const primeira = venda.trocas.length === 0 && !editandoTroca;
  if (await enviar(editandoTroca ? "PUT" : "POST", url, corpo, "Não foi possível salvar o carro da troca.")) {
    fecharSubform(e.target);
    delete $("troca-ano-mod").dataset.mexido;
    editandoTroca = null;
    mostrarSucesso(primeira && venda.veiculo.precoVendaComTroca
      ? "Carro da troca lançado. Confira o valor da venda: o carro tem preço diferente com troca."
      : "Carro da troca salvo.");
  }
});

// ----- Despesas -----
function renderDespesas() {
  const l = venda.despesas;
  $("lista-despesas").innerHTML = l.length ? l.map((d) => `
    <li>
      <div>
        <div class="fw-semibold">${formato.nomes.despesaVenda[d.tipo]}${d.descricao ? ` <span class="fw-normal">· ${esc(d.descricao)}</span>` : ""}</div>
        <div class="small text-secondary">${formato.nomes.pagadorVenda[d.pagador]}</div>
      </div>
      <div class="itens-venda__valor"><strong>${din(d.valor)}</strong>${botaoRemover("despesas", d.id, formato.nomes.despesaVenda[d.tipo])}</div>
    </li>`).join("")
    : '<li class="itens-venda__vazio">Nenhuma despesa lançada.</li>';
}

$("btn-nova-despesa").addEventListener("click", () => { $("form-despesa").reset(); abrirSubform("form-despesa"); });

$("form-despesa").addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!camposObrigatoriosOk(e.target)) return;
  if ($("despesa-tipo").value === "Outros" && !$("despesa-descricao").value.trim()) {
    $("despesa-descricao").classList.add("is-invalid");
    $("despesa-descricao").focus();
    return mostrarErro("Descreva a despesa.");
  }
  const corpo = {
    tipo: $("despesa-tipo").value,
    valor: campos.lerMoeda($("despesa-valor")),
    descricao: $("despesa-descricao").value.trim() || null,
    pagador: document.querySelector("[name=despesa-pagador]:checked").value,
  };
  if (await enviar("POST", `/api/vendas/${venda.id}/despesas`, corpo, "Não foi possível lançar a despesa.")) {
    fecharSubform(e.target);
    mostrarSucesso("Despesa lançada.");
  }
});

// ----- Pagamentos -----
let editandoPagamento = null;

function renderPagamentos() {
  const l = venda.pagamentos;
  const podeReceber = podeNegociar && venda.status !== "Cancelada";
  $("lista-pagamentos").innerHTML = l.length ? l.map((p) => {
    const detalhes = [
      p.financeira ? esc(p.financeira) : null,
      p.parcelas ? `${p.parcelas}x` : null,
      p.retornoValor ? `retorno ${formato.percentual(p.retornoPercentual)} = ${din(p.retornoValor)}` : null,
      p.pago ? `recebido em ${formato.data(p.dataPagamento)}` : `para ${formato.data(p.vencimento)}`,
    ].filter(Boolean).join(" · ");
    return `
    <li>
      <div>
        <div class="fw-semibold">${p.sinal ? '<span class="etiqueta etiqueta--sinal">Sinal</span> ' : ""}${formato.nomes.formaPagamento[p.forma]}</div>
        <div class="small ${p.pago ? "valor-ok" : "text-secondary"}">${p.pago ? '<i class="bi bi-check-circle-fill" aria-hidden="true"></i> ' : ""}${detalhes}</div>
        ${p.observacao ? `<div class="small">${esc(p.observacao)}</div>` : ""}
      </div>
      <div class="itens-venda__valor">
        <strong>${din(p.valor)}</strong>
        ${podeReceber && !p.pago ? `<button type="button" class="btn btn-sm btn-outline-success" data-receber="${p.id}">Recebido</button>` : ""}
        ${editavel() ? `<button type="button" class="btn-icone" data-editar-pagamento="${p.id}" aria-label="Editar pagamento" title="Editar"><i class="bi bi-pencil" aria-hidden="true"></i></button>` : ""}
        ${botaoRemover("pagamentos", p.id, formato.nomes.formaPagamento[p.forma])}
      </div>
    </li>`;
  }).join("")
    : '<li class="itens-venda__vazio">Nenhum pagamento lançado.</li>';
}

function ajustarCamposForma() {
  const forma = $("pag-forma").value;
  document.querySelectorAll("#form-pagamento [data-forma]").forEach((el) => {
    el.classList.toggle("d-none", !el.dataset.forma.split(" ").includes(forma));
  });
  $("pag-financeira").required = forma === "Financiamento";
  if (["Financiamento", "NotaPromissoria"].includes(forma) && !editandoPagamento) $("pag-sinal").checked = false;
  atualizarTextos();
}

/** Mostra quanto dá o retorno em R$ e como ficam as parcelas, enquanto digita. */
function atualizarTextos() {
  const valor = campos.lerMoeda($("pag-valor")) ?? 0;
  const pct = Number($("pag-retorno").value || 0);
  $("retorno-texto").textContent = pct && valor
    ? `${formato.percentual(pct)} de ${din(valor)} = ${din(Math.round(valor * pct) / 100)} de retorno bruto.`
    : "% que a financeira paga à loja sobre o valor financiado.";

  const forma = $("pag-forma").value;
  const n = Number($("pag-parcelas").value || 0);
  const gera = ["Boleto", "Cheque", "NotaPromissoria"].includes(forma) && n > 1 && !editandoPagamento;
  $("parcelas-texto").classList.toggle("d-none", !(n > 1 && valor));
  $("parcelas-texto").textContent = gera
    ? `Gera ${n} parcelas de ${din(Math.floor(valor / n * 100) / 100)}, uma por mês a partir da data combinada.`
    : forma === "CartaoCredito" ? `${n}x de ${din(Math.round(valor / n * 100) / 100)} na maquininha.` : "";
}
["pag-valor", "pag-retorno", "pag-parcelas"].forEach((id) => $(id).addEventListener("input", atualizarTextos));
function ajustarCampoRecebido() {
  $("campo-data-pagamento").classList.toggle("d-none", !$("pag-pago").checked);
  if ($("pag-pago").checked && !$("pag-data-pagamento").value) $("pag-data-pagamento").value = formato.hojeIso();
}
$("pag-forma").addEventListener("change", ajustarCamposForma);
$("pag-pago").addEventListener("change", ajustarCampoRecebido);

$("btn-novo-pagamento").addEventListener("click", () => {
  editandoPagamento = null;
  $("form-pagamento").reset();
  $("titulo-form-pagamento").textContent = "Pagamento";
  $("pag-vencimento").value = formato.hojeIso();
  // Primeiro pagamento costuma ser o sinal
  if (venda.pagamentos.length === 0) $("pag-sinal").checked = true;
  else if (venda.totais.falta > 0) campos.escreverMoeda($("pag-valor"), venda.totais.falta);
  if (venda.pagamentos.length > 0 && venda.dataEntregaPrevista) $("pag-vencimento").value = venda.dataEntregaPrevista;
  ajustarCamposForma();
  ajustarCampoRecebido();
  abrirSubform("form-pagamento");
});

$("btn-usar-falta").addEventListener("click", () => {
  const atual = editandoPagamento ? venda.pagamentos.find((p) => p.id === editandoPagamento).valor : 0;
  campos.escreverMoeda($("pag-valor"), Math.max(0, venda.totais.falta + atual));
});

$("lista-pagamentos").addEventListener("click", async (e) => {
  const editar = e.target.closest("[data-editar-pagamento]");
  const receber = e.target.closest("[data-receber]");
  const id = editar?.dataset.editarPagamento ?? receber?.dataset.receber;
  if (!id) return;
  const p = venda.pagamentos.find((x) => x.id === id);

  if (receber) {
    const corpo = { ...p, pago: true, dataPagamento: formato.hojeIso() };
    if (await enviar("PUT", `/api/vendas/${venda.id}/pagamentos/${id}`, corpo, "Não foi possível marcar como recebido."))
      mostrarSucesso(`${formato.nomes.formaPagamento[p.forma]} de ${din(p.valor)} marcado como recebido.`);
    return;
  }

  editandoPagamento = id;
  $("titulo-form-pagamento").textContent = "Editar pagamento";
  $("pag-forma").value = p.forma;
  campos.escreverMoeda($("pag-valor"), p.valor);
  $("pag-vencimento").value = p.vencimento;
  $("pag-sinal").checked = p.sinal;
  $("pag-pago").checked = p.pago;
  $("pag-data-pagamento").value = p.dataPagamento ?? "";
  $("pag-parcelas").value = p.parcelas ?? "";
  $("pag-financeira").value = p.financeira ?? "";
  $("pag-retorno").value = p.retornoPercentual ?? "";
  $("pag-obs").value = p.observacao ?? "";
  ajustarCamposForma();
  ajustarCampoRecebido();
  abrirSubform("form-pagamento");
});

$("form-pagamento").addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!camposObrigatoriosOk(e.target)) return;
  const forma = $("pag-forma").value;
  const corpo = {
    forma,
    valor: campos.lerMoeda($("pag-valor")),
    vencimento: $("pag-vencimento").value,
    sinal: $("pag-sinal").checked,
    pago: $("pag-pago").checked,
    dataPagamento: $("pag-pago").checked ? $("pag-data-pagamento").value || formato.hojeIso() : null,
    parcelas: ["CartaoCredito", "Cheque", "Boleto", "NotaPromissoria"].includes(forma) && $("pag-parcelas").value ? Number($("pag-parcelas").value) : null,
    financeira: forma === "Financiamento" ? $("pag-financeira").value.trim() : null,
    retornoPercentual: forma === "Financiamento" && $("pag-retorno").value ? Number($("pag-retorno").value) : null,
    observacao: $("pag-obs").value.trim() || null,
  };
  for (const id of ["pag-retorno", "pag-parcelas"]) {
    if (!$(id).closest(".d-none") && !$(id).checkValidity()) {
      $(id).classList.add("is-invalid");
      $(id).focus();
      return mostrarErro($(id).dataset.erro);
    }
  }
  if (corpo.parcelas > 1 && corpo.forma !== "CartaoCredito" && (corpo.sinal || corpo.pago))
    return mostrarErro("Parcelas não podem ser lançadas como sinal ou já recebidas. Lance o sinal separado.");
  const url = editandoPagamento ? `/api/vendas/${venda.id}/pagamentos/${editandoPagamento}` : `/api/vendas/${venda.id}/pagamentos`;
  if (await enviar(editandoPagamento ? "PUT" : "POST", url, corpo, "Não foi possível salvar o pagamento.")) {
    fecharSubform(e.target);
    editandoPagamento = null;
    mostrarSucesso("Pagamento salvo.");
  }
});

// ----- Remover (qualquer lista) -----
document.addEventListener("click", async (e) => {
  const b = e.target.closest("[data-remover]");
  if (!b) return;
  if (!confirm(`${b.getAttribute("aria-label")}?`)) return;
  if (await enviar("DELETE", `/api/vendas/${venda.id}/${b.dataset.remover}/${b.dataset.id}`, null, "Não foi possível remover."))
    mostrarSucesso("Removido.");
});

// ---------------------------------------------------------
// Contas (lateral)
// ---------------------------------------------------------
function renderContas() {
  const t = venda.totais;
  const linha = (rotulo, valor, classe = "") => `<div class="${classe}"><dt>${rotulo}</dt><dd>${valor}</dd></div>`;
  $("contas").innerHTML = [
    linha("Valor do carro", din(t.valorVenda)),
    t.despesasCliente ? linha("+ Despesas do cliente", din(t.despesasCliente)) : "",
    linha("Total do cliente", din(t.totalCliente), "contas__total"),
    t.trocas ? linha("− Carros na troca", din(t.trocas)) : "",
    linha("− Pagamentos lançados", din(t.pagamentos)),
  ].join("");

  const fechada = venda.status === "Concluida" || venda.status === "Cancelada";
  let falta;
  if (t.falta > 0) falta = `<span>Falta lançar</span><strong class="valor-falta">${din(t.falta)}</strong>`;
  else if (t.falta < 0) falta = `<span>Passou do total</span><strong class="valor-falta">${din(-t.falta)}</strong>`;
  else falta = `<span>Pagamento</span><strong class="valor-ok">Fechado</strong>`;
  $("contas-falta").innerHTML = (fechada ? "" : falta) +
    `<small>Recebido até agora: ${din(t.recebido)}${t.trocas ? " (com a troca)" : ""}</small>`;

  const lucro = $("contas-lucro");
  lucro.classList.toggle("d-none", t.lucro === null);
  if (t.lucro !== null) {
    const c = venda.veiculo;
    lucro.innerHTML = [
      c.operacao === "Consignado"
        ? linha(`Comissão da loja (${formato.percentual(c.comissaoLojaPercentual ?? 0)})`, din(t.valorVenda * (c.comissaoLojaPercentual ?? 0) / 100))
        : linha("− Custo do carro", din(c.custo)),
      c.operacao === "Consignado" && c.custo ? linha("− Despesas da loja com o carro", din(c.custo)) : "",
      t.despesasLoja ? linha("− Despesas da loja na venda", din(t.despesasLoja)) : "",
      t.comissao ? linha("− Comissão do vendedor", din(t.comissao)) : "",
      t.retorno ? linha("+ Retorno da financeira (bruto)", din(t.retorno)) : "",
      linha("Lucro da venda", `<span class="${t.lucro < 0 ? "valor-falta" : ""}">${din(t.lucro)}</span>`, "contas__total"),
    ].join("");
  }
}

// ---------------------------------------------------------
// Ações: reservar, concluir, cancelar
// ---------------------------------------------------------
function renderAcoes() {
  const v = venda, t = venda.totais;
  const html = [];

  if (v.status === "EmNegociacao" && podeNegociar) {
    const temSinal = v.pagamentos.some((p) => p.pago);
    html.push(`<button type="button" class="btn btn-outline-primary" data-acao="reservar" ${temSinal ? "" : "disabled"}>
      <i class="bi bi-bookmark-check me-1" aria-hidden="true"></i>Reservar com sinal</button>`);
    if (!temSinal) html.push('<p class="form-text mt-0">Para reservar, lance o sinal e marque como recebido.</p>');
  }
  if (aberta() && layout.pode("vendas.concluir")) {
    const pronta = t.falta === 0 && v.valorVenda > 0 && v.cliente.cpfCnpj;
    html.push(`<button type="button" class="btn btn-primary" data-acao="concluir" ${pronta ? "" : "disabled"}>
      <i class="bi bi-key me-1" aria-hidden="true"></i>Concluir venda (carro entregue)</button>`);
    if (!pronta) {
      const falta = [];
      if (t.falta !== 0) falta.push(t.falta > 0 ? `lançar ${din(t.falta)} no pagamento` : `acertar ${din(-t.falta)} a mais nos pagamentos`);
      if (!v.cliente.cpfCnpj) falta.push("CPF/CNPJ do cliente");
      html.push(`<p class="form-text mt-0">Para concluir, falta: ${falta.join(" e ")}.</p>`);
    }
  }
  if (v.status === "Reservada") html.push(`<p class="small mb-0">Reservado em ${formato.data(v.dataReserva)}${v.dataEntregaPrevista ? `, entrega combinada para ${formato.data(v.dataEntregaPrevista)}` : ""}.</p>`);
  if (v.status === "Concluida") html.push(`<p class="small mb-0">Carro entregue em ${formato.data(v.dataConclusao)}.${v.trocas.length ? " Os carros da troca já estão no estoque." : ""}</p>`);
  if (v.status !== "Cancelada") html.push(`<a class="btn btn-outline-secondary" href="contrato.html?venda=${v.id}" target="_blank" rel="noopener">
      <i class="bi bi-file-earmark-text me-1" aria-hidden="true"></i>Contrato de venda${v.status === "EmNegociacao" ? " (rascunho)" : ""}</a>`);
  if (v.status === "Cancelada") html.push(`<p class="small mb-0">Cancelada em ${formato.data(v.dataCancelamento)}: ${esc(v.motivoCancelamento)}</p>`);

  const podeCancelar = (aberta() && podeNegociar) || (v.status === "Concluida" && layout.pode("vendas.cancelar"));
  if (podeCancelar) html.push(`<button type="button" class="btn btn-outline-danger btn-sm" data-acao="cancelar">
    ${v.status === "Concluida" ? "Cancelar esta venda" : "Cancelar negociação"}</button>`);

  $("acoes").innerHTML = html.join("");
  $("bloco-acoes").classList.toggle("d-none", html.length === 0);
}

$("acoes").addEventListener("click", async (e) => {
  const b = e.target.closest("[data-acao]");
  if (!b) return;
  const acao = b.dataset.acao;

  if (acao === "cancelar") {
    $("form-cancelar").classList.remove("d-none");
    $("btn-confirmar-cancelamento").textContent = venda.status === "Concluida" ? "Cancelar a venda" : "Cancelar a negociação";
    $("motivo-cancelamento").focus();
    return;
  }

  if (!(await salvando)) return; // espera o cabeçalho terminar de salvar
  if (acao === "concluir" && !confirm(
    `Concluir a venda nº ${venda.numero}?\n\nO carro vira "Vendido"` +
    (venda.trocas.length ? ` e ${venda.trocas.length === 1 ? "o carro da troca entra" : "os carros da troca entram"} no estoque` : "") +
    ". Depois disso a negociação não pode mais ser alterada.")) return;

  b.disabled = true;
  const ok = await enviar("POST", `/api/vendas/${venda.id}/${acao}`, null,
    acao === "reservar" ? "Não foi possível reservar." : "Não foi possível concluir a venda.");
  if (ok) mostrarSucesso(acao === "reservar" ? "Carro reservado para o cliente." : "Venda concluída. Parabéns!");
  else b.disabled = false;
});

$("form-cancelar").querySelector("[data-fechar]").addEventListener("click", () => $("form-cancelar").classList.add("d-none"));
$("form-cancelar").addEventListener("submit", async (e) => {
  e.preventDefault();
  const motivo = $("motivo-cancelamento").value.trim();
  if (!motivo) {
    $("motivo-cancelamento").classList.add("is-invalid");
    return mostrarErro("Informe o motivo do cancelamento.");
  }
  if (await enviar("POST", `/api/vendas/${venda.id}/cancelar`, { motivo }, "Não foi possível cancelar.")) {
    $("form-cancelar").classList.add("d-none");
    mostrarSucesso("Cancelada. O carro voltou a ficar disponível.");
  }
});

// =========================================================
// Início
// =========================================================
async function iniciarVenda(id) {
  const [r, rv] = await Promise.all([api.get(`/api/vendas/${id}`), api.get("/api/vendas/vendedores")]);
  if (!r.ok) {
    $("titulo").textContent = "Negociação";
    return mostrarErro(r.status === 404 ? "Negociação não encontrada." : api.mensagemDeErro(r, "Não foi possível carregar a negociação."));
  }
  venda = r.dados;
  vendedores = rv.ok ? rv.dados : [];

  // Vendedor desligado ou sem comissão que já estava na venda continua aparecendo
  if (venda.vendedorId && !vendedores.some((f) => f.id === venda.vendedorId))
    vendedores.push({ id: venda.vendedorId, nome: venda.vendedorNome ?? "Vendedor", tipoComissao: "InformarNaVenda" });
  $("vendedorId").innerHTML = '<option value="">Sem vendedor</option>' +
    vendedores.map((f) => `<option value="${f.id}">${esc(f.nome)}${f.cargo ? ` (${esc(f.cargo)})` : ""}</option>`).join("");

  preencherSelects();
  $("etapa-venda").classList.remove("d-none");
  renderizar();
}

layout.iniciar().then(() => {
  podeNegociar = layout.pode("vendas.negociar");
  const id = params.get("id");
  if (id) iniciarVenda(id);
  else iniciarNova();
});
