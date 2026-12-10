// =========================================================
// Cadastro / edição de funcionário
// =========================================================
const params = new URLSearchParams(window.location.search);
let funcionarioId = params.get("id");
let funcionarioAtual = null;

const form = document.getElementById("form-funcionario");
const $ = (id) => document.getElementById(id);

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

campos.ligarCep({ cep: "cep", logradouro: "logradouro", bairro: "bairro", cidade: "cidade", uf: "uf", numero: "numero", info: "cep-info" });

// ---------------------------------------------------------
// Comissão: valor fixo (R$) ou percentual (%)
// ---------------------------------------------------------
const VENDA_EXEMPLO = 50000;

function atualizarComissao() {
  const tipo = $("tipoComissao").value;
  const campo = $("valorComissao");
  const valorAtual = campos.ehMoeda(campo) ? campos.lerMoeda(campo) : (campo.value === "" ? null : Number(campo.value));

  const temValor = tipo === "ValorFixo" || tipo === "Percentual";
  $("campo-valor-comissao").classList.toggle("d-none", !temValor);

  if (tipo === "Percentual") {
    // Percentual: número comum (digitar 5 = 5%), não a máscara de dinheiro
    delete campo.dataset.moeda;
    campo.type = "number";
    campo.min = "0";
    campo.max = "100";
    campo.step = "0.01";
    campo.placeholder = "ex.: 5";
    campo.dataset.erro = "A comissão em % deve ficar entre 0 e 100.";
    campo.value = valorAtual ?? "";
    $("rotulo-valor-comissao").textContent = "Percentual da venda";
    $("prefixo-comissao").classList.add("d-none");
    $("sufixo-comissao").classList.remove("d-none");
  } else {
    campo.type = "text";
    campo.dataset.moeda = "";
    campo.removeAttribute("min");
    campo.removeAttribute("max");
    campo.removeAttribute("step");
    delete campo.dataset.erro;
    campo.placeholder = "0,00";
    campos.escreverMoeda(campo, valorAtual);
    $("rotulo-valor-comissao").textContent = "Valor por carro";
    $("prefixo-comissao").classList.remove("d-none");
    $("sufixo-comissao").classList.add("d-none");
  }
  atualizarExemplo();
}

function atualizarExemplo() {
  const tipo = $("tipoComissao").value;
  const campo = $("valorComissao");
  const valor = campos.ehMoeda(campo) ? campos.lerMoeda(campo) : Number(campo.value || 0);
  let texto = "";
  if (tipo === "Percentual" && valor) {
    texto = `Ex.: numa venda de ${formato.dinheiro(VENDA_EXEMPLO)}, a comissão fica ${formato.dinheiro(VENDA_EXEMPLO * valor / 100)}.`;
  } else if (tipo === "ValorFixo" && valor) {
    texto = `Ganha ${formato.dinheiro(valor)} em cada carro vendido, seja qual for o valor.`;
  }
  // (o valor sugerido sempre pode ser trocado na negociação)
  $("exemplo-comissao").textContent = texto;
}

$("tipoComissao").addEventListener("change", () => {
  // Trocou de R$ para % (ou o contrário): o número antigo não vale mais
  $("valorComissao").value = "";
  atualizarComissao();
  if (["ValorFixo", "Percentual"].includes($("tipoComissao").value)) $("valorComissao").focus();
});
$("valorComissao").addEventListener("input", atualizarExemplo);

// ---------------------------------------------------------
// Ler e preencher (nomes com ponto viram objetos: "endereco.cep")
// ---------------------------------------------------------
const SO_DIGITOS = new Set(["cpf", "celular", "endereco.cep", "pis"]);

function definir(obj, caminho, valor) {
  const partes = caminho.split(".");
  let atual = obj;
  partes.slice(0, -1).forEach((p) => { atual = atual[p] ??= {}; });
  atual[partes.at(-1)] = valor;
}
const ler = (obj, caminho) => caminho.split(".").reduce((o, p) => o?.[p], obj);

function coletar() {
  const dados = {};
  for (const el of form.elements) {
    if (!el.name) continue;
    let valor;
    if (campos.ehMoeda(el)) valor = campos.lerMoeda(el);
    else if (el.type === "number") valor = el.value === "" ? null : Number(el.value);
    else if (SO_DIGITOS.has(el.name)) valor = campos.digitos(el.value) || null;
    else valor = el.value.trim() === "" ? null : el.value.trim();
    definir(dados, el.name, valor);
  }
  if (!dados.tipoComissao) dados.tipoComissao = "Nenhuma";
  return dados;
}

function preencher(f) {
  // O tipo de comissão define o formato do campo de valor: ajusta antes de escrever o valor
  $("tipoComissao").value = f.tipoComissao || "Nenhuma";
  atualizarComissao();

  for (const el of form.elements) {
    if (!el.name || el.name === "tipoComissao") continue;
    const valor = ler(f, el.name);
    if (campos.ehMoeda(el)) campos.escreverMoeda(el, valor);
    else el.value = valor ?? "";
  }
  campos.aplicarMascaras(form);
  atualizarExemplo();
}

// ---------------------------------------------------------
// Validação
// ---------------------------------------------------------
function rotuloDo(el) {
  const label = form.querySelector(`label[for="${el.id}"]`);
  return label ? label.textContent.replace("*", "").trim() : el.name;
}

function validarFormulario() {
  const erros = [];
  const marcar = (el, msg) => { el.classList.add("is-invalid"); erros.push({ el, msg }); };

  for (const el of form.elements) {
    if (!el.name || el.closest(".d-none")) continue;
    el.classList.remove("is-invalid");
    if (el.checkValidity()) continue;
    if (el.validity.valueMissing) marcar(el, `Preencha o campo "${rotuloDo(el)}".`);
    else if (el.dataset.erro) marcar(el, el.dataset.erro);
    else marcar(el, `${rotuloDo(el)}: confira o valor.`);
  }

  if (/\d/.test($("nome").value)) marcar($("nome"), "O nome não pode ter números.");
  if ($("cpf").value.trim() && !campos.cpfValido($("cpf").value)) marcar($("cpf"), "CPF inválido. Confira os números.");

  const adm = $("dataAdmissao").value, desl = $("dataDesligamento").value;
  if (adm && desl && desl < adm) marcar($("dataDesligamento"), "O desligamento não pode ser antes da admissão.");

  if (layout.pode("funcionarios.salarios") && ["ValorFixo", "Percentual"].includes($("tipoComissao").value)) {
    const campo = $("valorComissao");
    const valor = campos.ehMoeda(campo) ? campos.lerMoeda(campo) : (campo.value === "" ? null : Number(campo.value));
    if (valor === null) marcar(campo, "Informe o valor da comissão.");
  }
  return erros;
}

form.addEventListener("input", (e) => {
  if (e.target.classList.contains("is-invalid")) e.target.classList.remove("is-invalid");
});

// ---------------------------------------------------------
// Férias
// ---------------------------------------------------------
function renderFerias() {
  const lista = funcionarioAtual?.ferias ?? [];
  $("lista-ferias").innerHTML = lista.length === 0
    ? '<li class="text-secondary small">Nenhuma férias lançada.</li>'
    : lista.map((x) => `
        <li>
          <div>
            <div class="fw-semibold">${formato.data(x.inicio)} a ${formato.data(x.fim)}</div>
            <div class="small text-secondary">${x.dias} dias${x.observacao ? ` · ${formato.escapar(x.observacao)}` : ""}</div>
          </div>
          ${layout.pode("funcionarios.editar") ? `<button type="button" class="btn btn-link btn-sm text-danger p-0" data-remover-ferias="${x.id}">Remover</button>` : ""}
        </li>`).join("");
}

$("form-ferias").addEventListener("submit", async (e) => {
  e.preventDefault();
  const inicio = $("ferias-inicio").value, fim = $("ferias-fim").value;
  if (!inicio || !fim) return mostrarErro("Informe o início e o fim das férias.");
  if (fim < inicio) return mostrarErro("O fim das férias não pode ser antes do início.");

  const r = await api.post(`/api/funcionarios/${funcionarioId}/ferias`, {
    inicio, fim, observacao: $("ferias-obs").value.trim() || null,
  });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível lançar as férias."));
  funcionarioAtual = r.dados;
  $("ferias-inicio").value = $("ferias-fim").value = $("ferias-obs").value = "";
  renderFerias();
  mostrarSucesso("Férias lançadas.");
});

$("lista-ferias").addEventListener("click", async (e) => {
  const b = e.target.closest("[data-remover-ferias]");
  if (!b || !confirm("Remover este período de férias?")) return;
  const r = await api.requisitar("DELETE", `/api/funcionarios/${funcionarioId}/ferias/${b.dataset.removerFerias}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível remover as férias."));
  funcionarioAtual = r.dados;
  renderFerias();
  mostrarSucesso("Férias removidas.");
});

// ---------------------------------------------------------
// Documentos (componente compartilhado)
// ---------------------------------------------------------
const docs = criarDocumentos({
  url: () => (funcionarioId ? `/api/funcionarios/${funcionarioId}/documentos` : null),
  nomes: {
    Rg: "RG", Cnh: "CNH", Ctps: "Carteira de trabalho", ComprovanteResidencia: "Comprovante de residência",
    Contrato: "Contrato de trabalho", Atestado: "Atestado", Outro: "Outro documento",
  },
  lista: () => funcionarioAtual?.documentos ?? [],
  podeEditar: () => layout.pode("funcionarios.editar"),
  aoAtualizar: (dados) => { funcionarioAtual = dados; },
  erro: (t) => mostrarErro(t),
  sucesso: (t) => mostrarSucesso(t),
});

// ---------------------------------------------------------
// Cabeçalho, salvar, excluir
// ---------------------------------------------------------
function atualizarCabecalho() {
  const f = funcionarioAtual;
  if (!f) return;
  document.title = `${f.nome} · Origin Systems`;
  $("titulo").textContent = f.nome;
  $("titulo-situacao").innerHTML = f.ativo
    ? '<span class="etiqueta etiqueta--disponivel">Trabalhando</span>'
    : '<span class="etiqueta etiqueta--devolvido">Desligado</span>';
  $("btn-excluir").classList.toggle("d-none", !layout.pode("funcionarios.editar"));
  $("btn-salvar").textContent = "Salvar alterações";
  $("bloco-ferias").classList.toggle("d-none", !f.podeVerRemuneracao);
  renderFerias();
  docs.render();
}

form.addEventListener("submit", async (e) => {
  e.preventDefault();
  const erros = validarFormulario();
  if (erros.length) {
    mostrarErro(erros.map((x) => x.msg).join(" "));
    erros[0].el.focus();
    return;
  }

  const botao = $("btn-salvar");
  botao.disabled = true;
  try {
    const dados = coletar();
    const r = funcionarioId
      ? await api.requisitar("PUT", `/api/funcionarios/${funcionarioId}`, dados)
      : await api.post("/api/funcionarios", dados);
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar o funcionário."));

    const novo = !funcionarioId;
    funcionarioAtual = r.dados;
    funcionarioId = r.dados.id;
    if (novo) history.replaceState(null, "", `funcionario.html?id=${funcionarioId}`);

    let aviso = "";
    if (novo && docs.temPendentes()) {
      const falhas = await docs.enviarPendentes();
      aviso = falhas.length ? ` Atenção: ${falhas.length} documento(s) não foram enviados: ${falhas.join(" ")}` : " Documentos enviados.";
    }

    preencher(funcionarioAtual);
    atualizarCabecalho();
    mostrarSucesso(novo ? `Funcionário cadastrado.${aviso}` : "Alterações salvas.");
    window.scrollTo({ top: 0, behavior: "smooth" });
  } catch {
    mostrarErro("Sem conexão com o servidor. Tente de novo.");
  } finally {
    botao.disabled = false;
  }
});

$("btn-excluir").addEventListener("click", async () => {
  const dica = funcionarioAtual?.ativo ? " Se a pessoa só saiu da loja, prefira preencher a data de desligamento: o histórico fica guardado." : "";
  if (!confirm(`Excluir este funcionário?${dica}`)) return;
  const r = await api.requisitar("DELETE", `/api/funcionarios/${funcionarioId}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível excluir o funcionário."));
  window.location.replace("funcionarios.html");
});

// ---------------------------------------------------------
// Início
// ---------------------------------------------------------
layout.iniciar().then(async () => {
  if (!funcionarioId && !layout.pode("funcionarios.editar")) {
    window.location.replace("funcionarios.html");
    return;
  }
  if (!funcionarioId) {
    atualizarComissao();
    docs.render();
    $("nome").focus();
    return;
  }

  const r = await api.get(`/api/funcionarios/${funcionarioId}`);
  if (!r.ok) {
    mostrarErro(r.status === 404 ? "Funcionário não encontrado." : api.mensagemDeErro(r, "Não foi possível abrir o funcionário."));
    form.querySelectorAll("input, select, textarea, button").forEach((el) => (el.disabled = true));
    return;
  }
  funcionarioAtual = r.dados;
  preencher(funcionarioAtual);
  atualizarCabecalho();
  if (!layout.pode("funcionarios.editar")) layout.somenteLeitura(form, "Você pode ver este funcionário, mas não alterar.");
});
