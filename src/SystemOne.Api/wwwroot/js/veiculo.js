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
  document.querySelectorAll(".so-proprio").forEach((e) => e.classList.toggle("d-none", consignado));
  document.querySelectorAll(".so-consignado").forEach((e) => e.classList.toggle("d-none", !consignado));

  $("rotulo-custo").textContent = consignado ? "Custo para a loja" : "Custo do carro";
  recalcular();
}
form.querySelectorAll('input[name="operacao"]').forEach((r) => r.addEventListener("change", atualizarOperacao));

// ---------------------------------------------------------
// Números ao vivo (mesma regra do servidor)
// ---------------------------------------------------------
function recalcular() {
  const n = (id) => ($(id).value === "" ? null : Number($(id).value));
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

  document.title = `${v.marca} ${v.modelo} · SystemOne`;
  $("titulo").textContent = `${v.marca} ${v.modelo} ${v.anoFormatado}`;
  const chip = $("titulo-placa");
  chip.textContent = formato.placa(v.placa);
  chip.classList.toggle("d-none", !v.placa);
  $("titulo-status").innerHTML =
    `<span class="etiqueta etiqueta--${v.status.toLowerCase()}">${formato.nomes.status[v.status]}</span>`;

  $("btn-excluir").classList.toggle("d-none", v.status === "Vendido");
  $("btn-salvar").textContent = "Salvar alterações";
  $("bloco-despesas").classList.remove("d-none");
  $("bloco-historico").classList.remove("d-none");
  $("numeros-nota").textContent = "Inclui as despesas lançadas ao lado.";

  renderDespesas();
  renderHistorico();
  renderArquivos();
  recalcular();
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
        <button type="button" class="btn btn-link btn-sm text-danger p-0" data-remover="${d.id}"
                aria-label="Remover despesa ${formato.escapar(d.descricao)}">Remover</button>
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
  const valor = Number($("despesa-valor").value);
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
// Documentos do veículo
// ---------------------------------------------------------
const TIPOS_ACEITOS = ["application/pdf", "image/jpeg", "image/png", "image/webp"];
const TAMANHO_MAXIMO = 15 * 1024 * 1024;
const NOMES_ARQUIVO = {
  Crlv: "CRLV", Atpv: "CRV / ATPV", LaudoVistoria: "Laudo de vistoria", NotaFiscal: "Nota fiscal",
  Procuracao: "Procuração", Foto: "Foto", Outro: "Outro documento",
};
let pendentes = []; // no cadastro novo, os arquivos esperam o veículo ser salvo

function tamanho(bytes) {
  return bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / 1024 / 1024).toFixed(1).replace(".", ",")} MB`;
}

function iconeArquivo(tipoConteudo) {
  return tipoConteudo === "application/pdf" ? "bi-file-earmark-pdf" : "bi-file-earmark-image";
}

function renderArquivos() {
  const lista = $("lista-arquivos");
  const enviados = veiculoAtual?.arquivos ?? [];

  const htmlEnviados = enviados.map((a) => `
    <li>
      <i class="bi ${iconeArquivo(a.tipoConteudo)} lista-arquivos__icone" aria-hidden="true"></i>
      <div class="lista-arquivos__info">
        <a href="/api/veiculos/${veiculoId}/arquivos/${a.id}" target="_blank" rel="noopener" class="fw-semibold">
          ${NOMES_ARQUIVO[a.tipo] || a.tipo}</a>
        <div class="small text-secondary text-truncate">
          ${formato.escapar(a.nomeOriginal)} · ${tamanho(a.tamanhoBytes)} · ${formato.dataHora(a.enviadoEm)}
        </div>
      </div>
      <a class="btn btn-link btn-sm p-0" href="/api/veiculos/${veiculoId}/arquivos/${a.id}?baixar=true"
         aria-label="Baixar ${formato.escapar(a.nomeOriginal)}"><i class="bi bi-download" aria-hidden="true"></i></a>
      <button type="button" class="btn btn-link btn-sm text-danger p-0" data-remover-arquivo="${a.id}"
              aria-label="Remover ${formato.escapar(a.nomeOriginal)}">Remover</button>
    </li>`);

  const htmlPendentes = pendentes.map((p, i) => `
    <li class="lista-arquivos__pendente">
      <i class="bi ${iconeArquivo(p.arquivo.type)} lista-arquivos__icone" aria-hidden="true"></i>
      <div class="lista-arquivos__info">
        <span class="fw-semibold">${NOMES_ARQUIVO[p.tipo]}</span>
        <div class="small text-secondary text-truncate">
          ${formato.escapar(p.arquivo.name)} · ${tamanho(p.arquivo.size)} · enviado ao salvar o veículo
        </div>
      </div>
      <button type="button" class="btn btn-link btn-sm text-danger p-0" data-remover-pendente="${i}">Tirar</button>
    </li>`);

  const itens = [...htmlEnviados, ...htmlPendentes];
  lista.innerHTML = itens.length ? itens.join("") : '<li class="text-secondary small lista-arquivos__vazio">Nenhum documento anexado.</li>';
}

/** Confere tipo e tamanho antes de enviar; devolve a mensagem de erro ou null. */
function problemaNoArquivo(arquivo) {
  if (!TIPOS_ACEITOS.includes(arquivo.type)) return `"${arquivo.name}": formato não aceito (use PDF, JPG, PNG ou WEBP).`;
  if (arquivo.size > TAMANHO_MAXIMO) return `"${arquivo.name}": passa de 15 MB.`;
  return null;
}

async function enviarUm(arquivo, tipo) {
  const dados = new FormData();
  dados.append("arquivo", arquivo);
  dados.append("tipo", tipo);
  const r = await api.enviarFormulario(`/api/veiculos/${veiculoId}/arquivos`, dados);
  if (r.ok) veiculoAtual = r.dados;
  return r;
}

async function receberArquivos(lista) {
  const tipo = $("arquivo-tipo").value;
  const erros = [];

  for (const arquivo of lista) {
    const problema = problemaNoArquivo(arquivo);
    if (problema) { erros.push(problema); continue; }

    if (!veiculoId) {
      pendentes.push({ arquivo, tipo });
      continue;
    }

    $("area-envio").classList.add("envio--enviando");
    const r = await enviarUm(arquivo, tipo);
    $("area-envio").classList.remove("envio--enviando");
    if (!r.ok) erros.push(`"${arquivo.name}": ${api.mensagemDeErro(r, "não foi possível enviar.")}`);
  }

  if (veiculoId) atualizarCabecalho(); else renderArquivos();
  if (erros.length) mostrarErro(erros.join(" "));
  else if (veiculoId) mostrarSucesso(lista.length > 1 ? "Documentos enviados." : "Documento enviado.");
}

/** Depois de cadastrar um veículo novo, envia o que ficou na fila. Devolve as falhas. */
async function enviarPendentes() {
  const falhas = [];
  for (const p of pendentes) {
    const r = await enviarUm(p.arquivo, p.tipo);
    if (!r.ok) falhas.push(`"${p.arquivo.name}" (${api.mensagemDeErro(r, "erro no envio")}).`);
  }
  pendentes = [];
  atualizarCabecalho();
  return falhas;
}

$("arquivo-input").addEventListener("change", (e) => {
  receberArquivos([...e.target.files]);
  e.target.value = ""; // permite escolher o mesmo arquivo de novo
});

// Arrastar e soltar
const areaEnvio = $("area-envio");
["dragenter", "dragover"].forEach((ev) => areaEnvio.addEventListener(ev, (e) => {
  e.preventDefault();
  areaEnvio.classList.add("envio--arrastando");
}));
["dragleave", "drop"].forEach((ev) => areaEnvio.addEventListener(ev, (e) => {
  e.preventDefault();
  areaEnvio.classList.remove("envio--arrastando");
}));
areaEnvio.addEventListener("drop", (e) => receberArquivos([...e.dataTransfer.files]));

$("lista-arquivos").addEventListener("click", async (e) => {
  const pendente = e.target.closest("[data-remover-pendente]");
  if (pendente) {
    pendentes.splice(Number(pendente.dataset.removerPendente), 1);
    renderArquivos();
    return;
  }

  const botao = e.target.closest("[data-remover-arquivo]");
  if (!botao || !confirm("Remover este documento do veículo?")) return;

  const r = await api.requisitar("DELETE", `/api/veiculos/${veiculoId}/arquivos/${botao.dataset.removerArquivo}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível remover o documento."));
  veiculoAtual = r.dados;
  atualizarCabecalho();
  mostrarSucesso("Documento removido.");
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
    if (novo && pendentes.length) {
      const falhas = await enviarPendentes();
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
    if (valor) $("valorFipe").value = valor.toFixed(2);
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
// Início
// ---------------------------------------------------------
layout.iniciar().then(async () => {
  if (!veiculoId) {
    renderOpcionais();
    renderArquivos();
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
  $("despesa-data").value = formato.hojeIso();
  atualizarCabecalho();
});
