// =========================================================
// Cadastro / edição de veículo
// =========================================================
const OPCIONAIS_PADRAO = [
  "Ar-condicionado", "Direção hidráulica", "Direção elétrica", "Vidros elétricos", "Travas elétricas",
  "Alarme", "Airbag", "Freios ABS", "Multimídia", "Bluetooth", "Câmera de ré", "Sensor de estacionamento",
  "Computador de bordo", "Piloto automático", "Rodas de liga leve", "Bancos de couro", "Teto solar",
  "Faróis de neblina", "Chave presencial",
];

const params = new URLSearchParams(window.location.search);
let veiculoId = params.get("id");
let veiculoAtual = null; // dados vindos da API (com despesas e histórico)

const form = document.getElementById("form-veiculo");
const alerta = document.getElementById("alerta");
const sucesso = document.getElementById("sucesso");
const $ = (id) => document.getElementById(id);

// ---------------------------------------------------------
// Mensagens
// ---------------------------------------------------------
function mostrarErro(texto) {
  sucesso.classList.add("d-none");
  alerta.textContent = texto;
  alerta.classList.remove("d-none");
  alerta.focus();
}
function mostrarSucesso(texto) {
  alerta.classList.add("d-none");
  sucesso.textContent = texto;
  sucesso.classList.remove("d-none");
  clearTimeout(mostrarSucesso.t);
  mostrarSucesso.t = setTimeout(() => sucesso.classList.add("d-none"), 4000);
}

// ---------------------------------------------------------
// Opcionais
// ---------------------------------------------------------
function renderOpcionais(selecionados = []) {
  const extras = selecionados.filter((o) => !OPCIONAIS_PADRAO.some((p) => p.toLowerCase() === o.toLowerCase()));
  const todos = [...OPCIONAIS_PADRAO, ...extras];
  const marcados = new Set(selecionados.map((o) => o.toLowerCase()));

  $("opcionais").innerHTML = todos.map((nome, i) => `
    <input type="checkbox" class="btn-check" id="opc-${i}" value="${formato.escapar(nome)}"
           ${marcados.has(nome.toLowerCase()) ? "checked" : ""}>
    <label class="opcional" for="opc-${i}">${formato.escapar(nome)}</label>`).join("");
}

function opcionaisMarcados() {
  return [...$("opcionais").querySelectorAll("input:checked")].map((i) => i.value);
}

$("btn-opcional").addEventListener("click", () => {
  const novo = $("opcional-novo").value.trim();
  if (!novo) return;
  renderOpcionais([...opcionaisMarcados(), novo]);
  $("opcional-novo").value = "";
  $("opcional-novo").focus();
});
$("opcional-novo").addEventListener("keydown", (e) => {
  if (e.key === "Enter") { e.preventDefault(); $("btn-opcional").click(); }
});

// ---------------------------------------------------------
// Ler e preencher o formulário
// ---------------------------------------------------------
function coletar() {
  const dados = {};
  for (const el of form.elements) {
    if (!el.name || el.closest("#opcionais")) continue;

    if (el.type === "radio") {
      if (el.checked) dados[el.name] = el.value;
    } else if (el.type === "checkbox") {
      dados[el.name] = el.checked;
    } else if (campos.ehMoeda(el)) {
      dados[el.name] = campos.lerMoeda(el);
    } else if (el.type === "number" || el.dataset.tipo === "numero") {
      dados[el.name] = el.value === "" ? null : Number(el.value);
    } else {
      dados[el.name] = el.value.trim() === "" ? null : el.value.trim();
    }
  }
  dados.opcionais = opcionaisMarcados();
  return dados;
}

function preencher(v) {
  for (const el of form.elements) {
    if (!el.name || el.closest("#opcionais")) continue;
    const valor = v[el.name];

    if (el.type === "radio") el.checked = el.value === valor;
    else if (el.type === "checkbox") el.checked = !!valor;
    else if (campos.ehMoeda(el)) campos.escreverMoeda(el, valor);
    else el.value = valor ?? "";
  }
  renderOpcionais(v.opcionais || []);
  atualizarOperacao();
  mostrarReferenciaFipe();
}

// ---------------------------------------------------------
// Próprio x consignado
// ---------------------------------------------------------
function operacao() {
  return form.querySelector('input[name="operacao"]:checked').value;
}

function atualizarOperacao() {
  const consignado = operacao() === "Consignado";
  const semPermissao = (e) => e.dataset.permissao && !layout.pode(e.dataset.permissao);
  document.querySelectorAll(".so-proprio").forEach((e) => e.classList.toggle("d-none", consignado || semPermissao(e)));
  document.querySelectorAll(".so-consignado").forEach((e) => e.classList.toggle("d-none", !consignado));

  $("rotulo-custo").textContent = consignado ? "Custo para a loja" : "Custo do carro";
  recalcular();
}
form.querySelectorAll('input[name="operacao"]').forEach((r) => r.addEventListener("change", atualizarOperacao));

// ---------------------------------------------------------
// Números ao vivo (mesma regra do servidor)
// ---------------------------------------------------------
function recalcular() {
  const n = (id) => {
    const el = $(id);
    if (campos.ehMoeda(el)) return campos.lerMoeda(el);
    return el.value === "" ? null : Number(el.value);
  };
  const consignado = operacao() === "Consignado";
  const despesasLoja = veiculoAtual?.totalDespesasLoja ?? 0;
  const compra = n("precoCompra");
  const venda = n("precoVenda");
  const fipe = n("valorFipe");

  const custo = (consignado ? 0 : compra ?? 0) + despesasLoja;
  let lucro = null;
  if (venda !== null) {
    if (consignado) lucro = venda * ((n("comissaoLojaPercentual") ?? 0) / 100) - despesasLoja;
    else if (compra !== null) lucro = venda - custo;
  }
  const margem = lucro !== null && venda > 0 ? Math.round((lucro / venda) * 10000) / 100 : null;

  $("n-custo").textContent = formato.dinheiro(custo);
  $("n-despesas").textContent = formato.dinheiro(despesasLoja);

  const elLucro = $("n-lucro");
  elLucro.textContent = formato.dinheiro(lucro);
  elLucro.classList.toggle("text-danger", lucro !== null && lucro < 0);

  $("n-margem").textContent = formato.percentual(margem);

  if (venda !== null && fipe) {
    const dif = Math.round(((venda - fipe) / fipe) * 1000) / 10;
    $("n-fipe").textContent = dif === 0 ? "igual à FIPE" : `${formato.numero(Math.abs(dif))}% ${dif > 0 ? "acima" : "abaixo"}`;
  } else {
    $("n-fipe").textContent = "—";
  }

  $("n-dias").textContent = veiculoAtual
    ? `${veiculoAtual.diasEmEstoque} ${veiculoAtual.diasEmEstoque === 1 ? "dia" : "dias"}`
    : "—";
}
["precoCompra", "precoVenda", "comissaoLojaPercentual", "valorFipe"].forEach((id) =>
  $(id).addEventListener("input", recalcular));

// Placa/chassi: maiúsculas, só letras e números
["placa", "chassi"].forEach((id) =>
  $(id).addEventListener("input", (e) => {
    e.target.value = e.target.value.toUpperCase().replace(/[^A-Z0-9]/g, "");
  }));

$("renavam").addEventListener("input", (e) => { e.target.value = e.target.value.replace(/\D/g, ""); });

// ---------------------------------------------------------
// Validação antes de enviar (mensagens em português, campo a campo)
// ---------------------------------------------------------
function rotuloDo(el) {
  const label = form.querySelector(`label[for="${el.id}"]`);
  return label ? label.textContent.replace("*", "").trim() : el.name;
}

function mensagemDoCampo(el) {
  const v = el.validity;
  if (v.valueMissing) return `Preencha o campo "${rotuloDo(el)}".`;
  if (v.patternMismatch && el.dataset.erro) return el.dataset.erro;
  if (v.rangeOverflow) return `${rotuloDo(el)}: o valor máximo é ${el.id.startsWith("ano") || el.id === "ipvaAno" ? el.max : formato.numero(Number(el.max))}.`;
  if (v.rangeUnderflow) return `${rotuloDo(el)}: o valor mínimo é ${el.id.startsWith("ano") || el.id === "ipvaAno" ? el.min : formato.numero(Number(el.min))}.`;
  if (v.badInput || v.stepMismatch) return `${rotuloDo(el)}: valor inválido.`;
  return `${rotuloDo(el)}: confira o valor.`;
}

/** Marca os campos com problema e devolve as mensagens. */
function validarFormulario() {
  const erros = [];
  for (const el of form.elements) {
    if (!el.name || el.closest("#opcionais") || el.closest(".d-none")) continue;
    el.classList.toggle("is-invalid", !el.checkValidity());
    if (!el.checkValidity()) erros.push({ el, msg: mensagemDoCampo(el) });
  }

  const ano = Number($("anoFabricacao").value), mod = Number($("anoModelo").value);
  if (ano && mod && (mod < ano || mod > ano + 1)) {
    $("anoModelo").classList.add("is-invalid");
    erros.push({ el: $("anoModelo"), msg: "O ano do modelo deve ser igual ao de fabricação ou o ano seguinte." });
  }
  return erros;
}

// Tira o vermelho do campo assim que a pessoa corrige
form.addEventListener("input", (e) => {
  if (e.target.classList.contains("is-invalid") && e.target.checkValidity()) e.target.classList.remove("is-invalid");
});

// Ano modelo sugerido = ano de fabricação
// (acompanha a digitação até a pessoa mexer no ano do modelo por conta própria)
let anoModeloEditado = false;
$("anoModelo").addEventListener("input", () => { anoModeloEditado = true; });
$("anoFabricacao").addEventListener("input", () => {
  if (!anoModeloEditado) $("anoModelo").value = $("anoFabricacao").value;
});

// ---------------------------------------------------------
// Cabeçalho, despesas e histórico
// ---------------------------------------------------------
function atualizarCabecalho() {
  const v = veiculoAtual;
  if (!v) return;

  document.title = `${v.marca} ${v.modelo} · Origin Systems`;
  $("titulo").textContent = `${v.marca} ${v.modelo} ${v.anoFormatado}`;
  const chip = $("titulo-placa");
  chip.textContent = formato.placa(v.placa);
  chip.classList.toggle("d-none", !v.placa);
  $("titulo-status").innerHTML =
    `<span class="etiqueta etiqueta--${v.status.toLowerCase()}">${formato.nomes.status[v.status]}</span>`;

  $("btn-excluir").classList.toggle("d-none", v.status === "Vendido" || !layout.pode("estoque.excluir"));
  $("btn-salvar").textContent = "Salvar alterações";
  $("bloco-despesas").classList.toggle("d-none", !v.podeVerCustos);
  $("bloco-historico").classList.remove("d-none");
  $("numeros-nota").textContent = v.podeVerCustos ? "Inclui as despesas lançadas ao lado." : "";

  renderDespesas();
  renderHistorico();
  docs.render();
  recalcular();
  atualizarLinkVenda(v);
}

/** Botão "Negociar veículo" (disponível) ou "Ver venda nº X" (em negociação/vendido). */
async function atualizarLinkVenda(v) {
  const link = $("link-venda");
  link.classList.add("d-none");
  if (!layout.pode("vendas.ver")) return;

  if (v.status === "Disponivel") {
    if (!layout.pode("vendas.negociar")) return;
    link.href = `venda.html?veiculo=${v.id}`;
    link.innerHTML = '<i class="bi bi-receipt me-1" aria-hidden="true"></i>Negociar veículo';
    link.classList.remove("d-none");
    return;
  }
  const r = await api.get(`/api/vendas?${new URLSearchParams({ veiculoId: v.id, situacao: "todas" })}`);
  const venda = r.ok ? r.dados.itens.find((x) => x.status !== "Cancelada") : null;
  if (!venda) return;
  link.href = `venda.html?id=${venda.id}`;
  link.textContent = `Ver venda nº ${venda.numero}`;
  link.classList.remove("d-none");
}

function renderDespesas() {
  const lista = $("lista-despesas");
  const despesas = veiculoAtual?.despesas ?? [];

  if (despesas.length === 0) {
    lista.innerHTML = '<li class="text-secondary small">Nenhuma despesa lançada.</li>';
    return;
  }

  lista.innerHTML = despesas.map((d) => `
    <li>
      <div>
        <div class="fw-semibold">${formato.escapar(d.descricao)}</div>
        <div class="small text-secondary">
          ${formato.nomes.categoriaDespesa[d.categoria]} · ${formato.data(d.data)}
          ${d.pagador === "Proprietario" ? " · paga pelo proprietário" : ""}
        </div>
      </div>
      <div class="text-end">
        <div class="text-nowrap">${formato.dinheiro(d.valor)}</div>
        ${layout.pode("estoque.editar") ? `<button type="button" class="btn btn-link btn-sm text-danger p-0" data-remover="${d.id}"
                aria-label="Remover despesa ${formato.escapar(d.descricao)}">Remover</button>` : ""}
      </div>
    </li>`).join("");
}

function renderHistorico() {
  const itens = veiculoAtual?.historico ?? [];
  $("lista-historico").innerHTML = itens.length === 0
    ? '<li class="text-secondary small">Sem registros.</li>'
    : itens.map((h) => `
        <li>
          <div>${formato.escapar(h.descricao)}</div>
          <div class="small text-secondary">${formato.dataHora(h.data)}${h.usuarioNome ? ` · ${formato.escapar(h.usuarioNome)}` : ""}</div>
        </li>`).join("");
}

$("form-despesa").addEventListener("submit", async (e) => {
  e.preventDefault();
  const valor = campos.lerMoeda($("despesa-valor")) ?? 0;
  const descricao = $("despesa-descricao").value.trim();
  if (!descricao || !(valor > 0)) {
    mostrarErro("Informe a descrição e um valor maior que zero para a despesa.");
    return;
  }

  const r = await api.post(`/api/veiculos/${veiculoId}/despesas`, {
    categoria: $("despesa-categoria").value,
    descricao,
    valor,
    data: $("despesa-data").value || null,
    pagador: $("despesa-pagador").value,
  });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível lançar a despesa."));

  veiculoAtual = r.dados;
  $("despesa-valor").value = "";
  $("despesa-descricao").value = "";
  atualizarCabecalho();
  mostrarSucesso("Despesa lançada.");
});

$("lista-despesas").addEventListener("click", async (e) => {
  const botao = e.target.closest("[data-remover]");
  if (!botao) return;
  if (!confirm("Remover esta despesa?")) return;

  const r = await api.requisitar("DELETE", `/api/veiculos/${veiculoId}/despesas/${botao.dataset.remover}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível remover a despesa."));
  veiculoAtual = r.dados;
  atualizarCabecalho();
  mostrarSucesso("Despesa removida.");
});

// ---------------------------------------------------------
// Documentos do veículo (componente compartilhado: js/documentos.js)
// ---------------------------------------------------------
const docs = criarDocumentos({
  url: () => (veiculoId ? `/api/veiculos/${veiculoId}/arquivos` : null),
  nomes: {
    Crlv: "CRLV", Atpv: "CRV / ATPV", LaudoVistoria: "Laudo de vistoria", NotaFiscal: "Nota fiscal",
    Procuracao: "Procuração", Foto: "Foto", Outro: "Outro documento",
  },
  lista: () => veiculoAtual?.arquivos ?? [],
  podeEditar: () => layout.pode("estoque.editar"),
  aoAtualizar: (dados) => { veiculoAtual = dados; atualizarCabecalho(); },
  erro: (t) => mostrarErro(t),
  sucesso: (t) => mostrarSucesso(t),
});

// ---------------------------------------------------------
// Salvar e excluir
// ---------------------------------------------------------
form.addEventListener("submit", async (e) => {
  e.preventDefault();
  const dados = coletar();

  const erros = validarFormulario();
  if (erros.length) {
    mostrarErro(erros.map((e) => e.msg).join(" "));
    erros[0].el.focus();
    return;
  }

  const botao = $("btn-salvar");
  botao.disabled = true;
  try {
    const r = veiculoId
      ? await api.requisitar("PUT", `/api/veiculos/${veiculoId}`, dados)
      : await api.post("/api/veiculos", dados);

    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar o veículo."));

    const novo = !veiculoId;
    veiculoAtual = r.dados;
    veiculoId = r.dados.id;
    if (novo) history.replaceState(null, "", `veiculo.html?id=${veiculoId}`);

    preencher(veiculoAtual);
    atualizarCabecalho();

    let avisoArquivos = "";
    if (novo && docs.temPendentes()) {
      const falhas = await docs.enviarPendentes();
      avisoArquivos = falhas.length
        ? ` Atenção: ${falhas.length} documento(s) não foram enviados: ${falhas.join(" ")}`
        : " Documentos enviados.";
    }
    mostrarSucesso(novo ? `Veículo cadastrado.${avisoArquivos}` : "Alterações salvas.");
    window.scrollTo({ top: 0, behavior: "smooth" });
  } catch {
    mostrarErro("Sem conexão com o servidor. Tente de novo.");
  } finally {
    botao.disabled = false;
  }
});

$("btn-excluir").addEventListener("click", async () => {
  if (!confirm("Excluir este veículo do estoque? Ele deixa de aparecer nas listagens.")) return;
  const r = await api.requisitar("DELETE", `/api/veiculos/${veiculoId}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível excluir o veículo."));
  window.location.replace("estoque.html");
});

// ---------------------------------------------------------
// Assistente FIPE
// ---------------------------------------------------------
const fipe = {
  carregouMarcas: false,

  async consultar(caminho) {
    const r = await api.get(`/api/fipe/${caminho}`);
    if (!r.ok) throw new Error(api.mensagemDeErro(r, "Tabela FIPE indisponível agora."));
    return r.dados;
  },

  preencherSelect(select, itens, vazio) {
    select.innerHTML = `<option value="">${vazio}</option>` +
      itens.map((i) => `<option value="${formato.escapar(String(i.codigo))}">${formato.escapar(i.nome)}</option>`).join("");
    select.disabled = itens.length === 0;
  },

  info(texto, erro = false) {
    const p = $("fipe-info");
    p.textContent = texto;
    p.classList.toggle("text-danger", erro);
    p.classList.toggle("text-secondary", !erro);
  },

  async carregarMarcas() {
    const tipo = $("fipe-tipo").value;
    $("fipe-marca").disabled = true;
    this.preencherSelect($("fipe-modelo"), [], "Escolha a marca");
    this.preencherSelect($("fipe-ano"), [], "—");
    try {
      const marcas = await this.consultar(`${tipo}/marcas`);
      this.preencherSelect($("fipe-marca"), marcas, "Escolha…");
      this.carregouMarcas = true;
    } catch (erro) {
      this.info(erro.message, true);
    }
  },

  async aplicar() {
    const tipo = $("fipe-tipo").value;
    const caminho = `${tipo}/marcas/${$("fipe-marca").value}/modelos/${$("fipe-modelo").value}/anos/${$("fipe-ano").value}`;
    const d = await this.consultar(caminho);

    $("marca").value = (d.Marca || "").toUpperCase();
    $("modelo").value = d.Modelo || "";
    // Na FIPE, ano 32000 significa "zero km".
    const ano = d.AnoModelo === 32000 ? new Date().getFullYear() : d.AnoModelo;
    $("anoModelo").value = ano;
    if (!$("anoFabricacao").value) $("anoFabricacao").value = ano;

    const combustivel = { Gasolina: "Gasolina", "Álcool": "Etanol", Diesel: "Diesel", "Elétrico": "Eletrico", "Híbrido": "Hibrido", Flex: "Flex" }[d.Combustivel];
    if (combustivel && !$("combustivel").value) $("combustivel").value = combustivel;

    $("tipo").value = tipo === "motos" ? "Motocicleta" : tipo === "caminhoes" ? "Caminhao" : $("tipo").value;

    const valor = Number(String(d.Valor || "").replace(/[^\d,]/g, "").replace(",", "."));
    if (valor) campos.escreverMoeda($("valorFipe"), valor);
    $("fipeCodigo").value = d.CodigoFipe || "";
    $("fipeReferencia").value = (d.MesReferencia || "").trim();

    mostrarReferenciaFipe();
    recalcular();
    this.info(`Preenchido: ${d.Marca} ${d.Modelo} ${d.AnoModelo === 32000 ? "0 km" : d.AnoModelo}. Confira e ajuste se precisar.`);
  },
};

function mostrarReferenciaFipe() {
  const ref = $("fipeReferencia").value;
  const cod = $("fipeCodigo").value;
  $("fipe-referencia-texto").textContent = ref ? `Tabela de ${ref}${cod ? ` · código ${cod}` : ""}` : "";
}

$("fipe").addEventListener("toggle", () => {
  if ($("fipe").open && !fipe.carregouMarcas) fipe.carregarMarcas();
});
$("fipe-tipo").addEventListener("change", () => fipe.carregarMarcas());

$("fipe-marca").addEventListener("change", async () => {
  fipe.preencherSelect($("fipe-ano"), [], "—");
  if (!$("fipe-marca").value) return fipe.preencherSelect($("fipe-modelo"), [], "Escolha a marca");
  $("fipe-modelo").disabled = true;
  try {
    const r = await fipe.consultar(`${$("fipe-tipo").value}/marcas/${$("fipe-marca").value}/modelos`);
    fipe.preencherSelect($("fipe-modelo"), r.modelos || [], "Escolha…");
  } catch (erro) { fipe.info(erro.message, true); }
});

$("fipe-modelo").addEventListener("change", async () => {
  if (!$("fipe-modelo").value) return fipe.preencherSelect($("fipe-ano"), [], "—");
  $("fipe-ano").disabled = true;
  try {
    const anos = await fipe.consultar(
      `${$("fipe-tipo").value}/marcas/${$("fipe-marca").value}/modelos/${$("fipe-modelo").value}/anos`);
    fipe.preencherSelect($("fipe-ano"), anos.map((a) => ({ ...a, nome: a.nome.replace(/^32000/, "0 km") })), "Ano");
  } catch (erro) { fipe.info(erro.message, true); }
});

$("fipe-ano").addEventListener("change", async () => {
  if (!$("fipe-ano").value) return;
  try { await fipe.aplicar(); } catch (erro) { fipe.info(erro.message, true); }
});

// ---------------------------------------------------------
// Consulta de placa (consultadeplaca.net, pela API do Origin Systems)
// Cada consulta custa: só roda no clique; a mesma placa é reaproveitada por 30 dias.
// ---------------------------------------------------------
let ultimaConsulta = null;

const simNao = (v, sim, nao) => (v === true ? sim : v === false ? nao : null);

function renderResultadoPlaca(r) {
  const caixa = $("resultado-placa");
  caixa.classList.remove("d-none");
  if (!r.encontrado) {
    caixa.innerHTML = `<div class="consulta-placa consulta-placa--vazia">
      <strong>Placa ${formato.placa(r.placa)} não encontrada.</strong> Preencha os dados à mão ou use a tabela FIPE acima.</div>`;
    return;
  }
  const d = r.dados;
  const restr = d.restricoes;
  // Alertas: roubo/furto e restrições primeiro, porque mudam a decisão de comprar
  const alertas = [];
  if (d.rouboFurto === true) alertas.push('<li class="alerta-placa alerta-placa--critico"><i class="bi bi-exclamation-octagon" aria-hidden="true"></i> Consta registro de <strong>roubo ou furto</strong>.</li>');
  if (restr) {
    const lista = [
      restr.alienacaoFiduciaria && "alienação fiduciária (financiamento a quitar)",
      restr.administrativa && "restrição administrativa",
      restr.judicial && "restrição judicial",
    ].filter(Boolean);
    if (lista.length) alertas.push(`<li class="alerta-placa alerta-placa--atencao"><i class="bi bi-exclamation-triangle" aria-hidden="true"></i> Restrições: ${lista.join(", ")}.</li>`);
  }
  const semRestricao = d.rouboFurto === false && restr && !restr.alienacaoFiduciaria && !restr.administrativa && !restr.judicial;
  const naoInformado = d.rouboFurto == null || !restr;

  const linhas = [
    ["Marca", d.marca], ["Modelo", d.modelo],
    ["Ano", d.anoFabricacao ? `${d.anoFabricacao}/${d.anoModelo ?? d.anoFabricacao}` : null],
    ["Cor", d.cor], ["Combustível", d.combustivel ? formato.nomes.combustivel?.[d.combustivel] ?? d.combustivel : d.combustivelOriginal],
    ["Cidade", d.cidade ? `${d.cidade}${d.uf ? `/${d.uf}` : ""}` : null],
    ["FIPE", d.fipe?.valor ? `${formato.dinheiro(d.fipe.valor)}${d.fipe.codigo ? ` · ${formato.escapar(d.fipe.codigo)}` : ""}` : null],
  ].filter(([, v]) => v);

  caixa.innerHTML = `
    <div class="consulta-placa">
      <div class="consulta-placa__topo">
        <span class="placa-chip">${formato.placa(r.placa)}</span>
        <span class="small text-secondary">${r.reaproveitada
          ? `Consulta de ${formato.dataHora(r.consultadaEm)}${r.consultadaPor ? ` por ${formato.escapar(r.consultadaPor)}` : ""}, reaproveitada (sem custo)`
          : `Consultada agora${r.gratis ? " (grátis)" : r.preco ? ` · ${formato.dinheiro(r.preco)}` : ""}`}${r.chaveDeTeste ? " · <strong>chave de TESTE</strong>" : ""}</span>
      </div>
      ${alertas.length ? `<ul class="alertas-placa">${alertas.join("")}</ul>` : ""}
      ${semRestricao ? '<p class="small valor-ok mb-2"><i class="bi bi-check-circle" aria-hidden="true"></i> Sem roubo/furto e sem restrições informadas pela base.</p>' : ""}
      ${naoInformado ? '<p class="small text-secondary mb-2">A base não informou roubo/furto ou restrições (isso não quer dizer que não existam).</p>' : ""}
      <dl class="consulta-placa__dados">${linhas.map(([k, v]) => `<div><dt>${k}</dt><dd>${typeof v === "string" && k !== "FIPE" ? formato.escapar(v) : v}</dd></div>`).join("")}</dl>
      <div class="d-flex flex-wrap gap-2 align-items-center">
        <button type="button" class="btn btn-primary btn-sm" id="btn-preencher-placa">Preencher o cadastro com esses dados</button>
        <span class="small text-secondary">Confira depois: a base pode ter erros ou estar desatualizada.</span>
      </div>
    </div>`;
}

function preencherComPlaca(d) {
  const definir = (id, valor) => { if (valor != null && valor !== "") $(id).value = valor; };
  definir("marca", d.marca);
  definir("modelo", d.modelo);
  definir("anoFabricacao", d.anoFabricacao);
  definir("anoModelo", d.anoModelo ?? d.anoFabricacao);
  definir("cor", d.cor);
  if (d.combustivel) definir("combustivel", d.combustivel);
  if (d.tipo) definir("tipo", d.tipo);
  if (d.fipe?.valor) {
    campos.escreverMoeda($("valorFipe"), d.fipe.valor);
    $("fipeCodigo").value = d.fipe.codigo || "";
    $("fipeReferencia").value = "";
    mostrarReferenciaFipe();
    $("fipe-referencia-texto").textContent = `Pela consulta de placa${d.fipe.codigo ? ` · código ${d.fipe.codigo}` : ""}`;
  }
  anoModeloEditado = true;
  form.dispatchEvent(new Event("input", { bubbles: true }));
  recalcular();
  mostrarSucesso("Cadastro preenchido com os dados da placa. Confira antes de salvar.");
}

$("btn-consultar-placa").addEventListener("click", async () => {
  const placa = $("placa").value.replace(/[^a-z0-9]/gi, "").toUpperCase();
  if (!/^[A-Z]{3}[0-9][A-Z0-9][0-9]{2}$/.test(placa)) {
    $("placa").classList.add("is-invalid");
    $("placa").focus();
    return mostrarErro("Digite a placa no formato ABC1234 ou ABC1D23 para consultar.");
  }
  const botao = $("btn-consultar-placa");
  botao.disabled = true;
  botao.innerHTML = '<span class="spinner-border spinner-border-sm me-1" aria-hidden="true"></span>Consultando…';
  const r = await api.post("/api/placas/consulta", { placa });
  botao.disabled = false;
  botao.innerHTML = '<i class="bi bi-search me-1" aria-hidden="true"></i>Consultar placa';
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível consultar a placa."));
  ultimaConsulta = r.dados;
  renderResultadoPlaca(r.dados);
});

$("resultado-placa").addEventListener("click", (e) => {
  if (e.target.id === "btn-preencher-placa" && ultimaConsulta?.dados) preencherComPlaca(ultimaConsulta.dados);
});

async function prepararConsultaPlaca() {
  if (!layout.pode("estoque.editar")) return;
  const r = await api.get("/api/placas/status");
  const ok = r.ok && r.dados.disponivel;
  $("btn-consultar-placa").classList.toggle("d-none", !ok);
  $("texto-consulta-placa").classList.toggle("d-none", !ok);
  if (ok && r.dados.chaveDeTeste) $("texto-consulta-placa").textContent = "Chave de TESTE: use as placas TST0001 (achada), TST0002 (não achada) ou TST0003 (fora do ar).";
}

// ---------------------------------------------------------
// Início
// ---------------------------------------------------------
layout.iniciar().then(async () => {
  prepararConsultaPlaca();
  if (!veiculoId && !layout.pode("estoque.editar")) {
    window.location.replace("estoque.html"); // sem permissão para cadastrar
    return;
  }
  if (!veiculoId) {
    renderOpcionais();
    docs.render();
    $("dataEntrada").value = formato.hojeIso();
    $("despesa-data").value = formato.hojeIso();
    atualizarOperacao();
    $("fipe").open = true; // no cadastro novo, já sugere a FIPE
    return;
  }

  const r = await api.get(`/api/veiculos/${veiculoId}`);
  if (!r.ok) {
    mostrarErro(r.status === 404 ? "Veículo não encontrado." : api.mensagemDeErro(r, "Não foi possível abrir o veículo."));
    form.querySelectorAll("input, select, textarea, button").forEach((el) => (el.disabled = true));
    return;
  }

  veiculoAtual = r.dados;
  preencher(veiculoAtual);
  anoModeloEditado = true;
  if (!layout.pode("estoque.editar")) layout.somenteLeitura(form, "Você pode ver este veículo, mas não alterar.");
  $("despesa-data").value = formato.hojeIso();
  atualizarCabecalho();
});
