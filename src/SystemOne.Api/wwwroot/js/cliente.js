// =========================================================
// Cadastro / edição de cliente
// =========================================================
const params = new URLSearchParams(window.location.search);
let clienteId = params.get("id");
let clienteAtual = null;

const form = document.getElementById("form-cliente");
const alerta = document.getElementById("alerta");
const sucesso = document.getElementById("sucesso");
const $ = (id) => document.getElementById(id);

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
// CPF / CNPJ (mesma regra do servidor, pra avisar na hora)
// ---------------------------------------------------------
const digitos = (v) => String(v ?? "").replace(/\D/g, "");

function cpfValido(valor) {
  const d = digitos(valor);
  if (d.length !== 11 || /^(\d)\1+$/.test(d)) return false;
  const dv = (n) => {
    let soma = 0;
    for (let i = 0; i < n; i++) soma += Number(d[i]) * (n + 1 - i);
    const resto = soma % 11;
    return resto < 2 ? 0 : 11 - resto;
  };
  return dv(9) === Number(d[9]) && dv(10) === Number(d[10]);
}

function cnpjValido(valor) {
  const d = digitos(valor);
  if (d.length !== 14 || /^(\d)\1+$/.test(d)) return false;
  const dv = (pesos) => {
    const soma = pesos.reduce((s, p, i) => s + Number(d[i]) * p, 0);
    const resto = soma % 11;
    return resto < 2 ? 0 : 11 - resto;
  };
  return dv([5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) === Number(d[12])
      && dv([6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) === Number(d[13]);
}

// ---------------------------------------------------------
// Máscaras enquanto digita
// ---------------------------------------------------------
const mascaras = {
  telefone: (v) => {
    const d = digitos(v).slice(0, 11);
    if (d.length <= 2) return d;
    if (d.length <= 6) return `(${d.slice(0, 2)}) ${d.slice(2)}`;
    if (d.length <= 10) return `(${d.slice(0, 2)}) ${d.slice(2, 6)}-${d.slice(6)}`;
    return `(${d.slice(0, 2)}) ${d.slice(2, 7)}-${d.slice(7)}`;
  },
  cep: (v) => {
    const d = digitos(v).slice(0, 8);
    return d.length > 5 ? `${d.slice(0, 5)}-${d.slice(5)}` : d;
  },
  cpf: (v) => {
    const d = digitos(v).slice(0, 11);
    return d.replace(/(\d{3})(\d)/, "$1.$2").replace(/(\d{3})(\d)/, "$1.$2").replace(/(\d{3})(\d{1,2})$/, "$1-$2");
  },
  cnpj: (v) => {
    const d = digitos(v).slice(0, 14);
    return d.replace(/^(\d{2})(\d)/, "$1.$2").replace(/^(\d{2})\.(\d{3})(\d)/, "$1.$2.$3")
            .replace(/\.(\d{3})(\d)/, ".$1/$2").replace(/(\d{4})(\d)/, "$1-$2");
  },
};

function aplicarMascara(el) {
  const tipo = el.id === "cpfCnpj" ? (pessoaJuridica() ? "cnpj" : "cpf") : el.dataset.mascara;
  if (tipo && mascaras[tipo]) el.value = mascaras[tipo](el.value);
}

document.addEventListener("input", (e) => {
  if (e.target.dataset?.mascara || e.target.id === "cpfCnpj") aplicarMascara(e.target);
});
$("uf").addEventListener("input", (e) => { e.target.value = e.target.value.toUpperCase().replace(/[^A-Z]/g, ""); });

// Filtros: o campo nem deixa digitar o que não faz sentido (data-filtro="...")
const filtros = {
  digitos: (v) => v.replace(/\D/g, ""),
  // RG: números, ponto, hífen e X (alguns estados usam X como dígito)
  rg: (v) => v.toUpperCase().replace(/[^0-9X.\-]/g, ""),
  // Órgão emissor: letras, barra, hífen e espaço (SSP/MS, DETRAN-MS)
  orgao: (v) => v.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toUpperCase().replace(/[^A-Z/ \-]/g, ""),
  categoriaCnh: (v) => v.toUpperCase().replace(/[^A-E]/g, ""),
  // Nome de pessoa: sem números nem símbolos (acentos, apóstrofo e hífen ok)
  nome: (v) => v.replace(/[^\p{L} '\-.]/gu, ""),
};
document.addEventListener("input", (e) => {
  const filtro = filtros[e.target.dataset?.filtro];
  if (!filtro) return;
  const antes = e.target.value;
  const depois = filtro(antes);
  if (depois !== antes) e.target.value = depois;
});

// Datas que não podem ser no futuro: o calendário já bloqueia depois de hoje
document.querySelectorAll("[data-nao-futuro]").forEach((el) => { el.max = formato.hojeIso(); });

// ---------------------------------------------------------
// Pessoa física x jurídica
// ---------------------------------------------------------
function pessoaJuridica() {
  return form.querySelector('input[name="tipoPessoa"]:checked').value === "Juridica";
}

function atualizarTipoPessoa() {
  const pj = pessoaJuridica();
  document.querySelectorAll(".so-pf").forEach((e) => e.classList.toggle("d-none", pj));
  document.querySelectorAll(".so-pj").forEach((e) => e.classList.toggle("d-none", !pj));
  $("cpfCnpj").maxLength = pj ? 18 : 14;
  aplicarMascara($("cpfCnpj"));
}
form.querySelectorAll('input[name="tipoPessoa"]').forEach((r) => r.addEventListener("change", atualizarTipoPessoa));

// ---------------------------------------------------------
// CEP → endereço (ViaCEP, serviço gratuito dos Correios)
// ---------------------------------------------------------
let ultimoCep = "";
$("cep").addEventListener("input", async () => {
  const cep = digitos($("cep").value);
  if (cep.length !== 8 || cep === ultimoCep) return;
  ultimoCep = cep;

  const info = $("cep-info");
  info.textContent = "Buscando endereço…";
  info.classList.remove("text-danger");
  try {
    const resposta = await fetch(`https://viacep.com.br/ws/${cep}/json/`);
    const d = await resposta.json();
    if (d.erro) throw new Error("CEP não encontrado.");

    $("logradouro").value = d.logradouro || $("logradouro").value;
    $("bairro").value = d.bairro || $("bairro").value;
    $("cidade").value = d.localidade || "";
    $("uf").value = d.uf || "";
    info.textContent = "Endereço preenchido. Confira e informe o número.";
    $("numero").focus();
  } catch (erro) {
    info.textContent = erro.message === "CEP não encontrado." ? erro.message : "Não deu pra buscar o CEP agora. Preencha manualmente.";
    info.classList.add("text-danger");
  }
});

// ---------------------------------------------------------
// Referências
// ---------------------------------------------------------
function adicionarReferencia(ref = {}) {
  const linha = $("modelo-referencia").content.firstElementChild.cloneNode(true);
  const n = $("referencias").children.length;
  linha.querySelectorAll("[data-campo]").forEach((el) => {
    el.id = `ref-${n}-${el.dataset.campo}`;
    el.previousElementSibling.htmlFor = el.id;
  });
  linha.querySelector('[data-campo="tipo"]').value = ref.tipo || "Pessoal";
  linha.querySelector('[data-campo="nome"]').value = ref.nome || "";
  linha.querySelector('[data-campo="telefone"]').value = ref.telefone ? mascaras.telefone(ref.telefone) : "";
  $("referencias").appendChild(linha);
  return linha;
}

$("btn-referencia").addEventListener("click", () => {
  adicionarReferencia().querySelector('[data-campo="nome"]').focus();
});
$("referencias").addEventListener("click", (e) => {
  const botao = e.target.closest("[data-remover-referencia]");
  if (botao) botao.closest(".referencia").remove();
});

function coletarReferencias() {
  return [...$("referencias").querySelectorAll(".referencia")]
    .map((l) => ({
      tipo: l.querySelector('[data-campo="tipo"]').value,
      nome: l.querySelector('[data-campo="nome"]').value.trim(),
      telefone: digitos(l.querySelector('[data-campo="telefone"]').value) || null,
    }))
    .filter((r) => r.nome);
}

// ---------------------------------------------------------
// Ler e preencher (nomes com ponto viram objetos: "endereco.cep")
// ---------------------------------------------------------
const CAMPOS_SO_DIGITOS = new Set(["cpfCnpj", "celular", "telefoneFixo", "telefoneComercial", "endereco.cep",
  "ficha.empresaCnpj", "ficha.empresaTelefone", "ficha.conjuge.cpf", "ficha.conjuge.celular"]);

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
    if (el.type === "radio") { if (!el.checked) continue; valor = el.value; }
    else if (campos.ehMoeda(el)) valor = campos.lerMoeda(el);
    else if (el.type === "number") valor = el.value === "" ? null : Number(el.value);
    else if (CAMPOS_SO_DIGITOS.has(el.name)) valor = digitos(el.value) || null;
    else valor = el.value.trim() === "" ? null : el.value.trim();
    definir(dados, el.name, valor);
  }
  definir(dados, "ficha.referencias", coletarReferencias());
  return dados;
}

function preencher(c) {
  for (const el of form.elements) {
    if (!el.name) continue;
    const valor = ler(c, el.name);
    if (el.type === "radio") el.checked = el.value === valor;
    else if (campos.ehMoeda(el)) campos.escreverMoeda(el, valor);
    else el.value = valor ?? "";
  }
  atualizarTipoPessoa();
  form.querySelectorAll("[data-mascara]").forEach(aplicarMascara);
  aplicarMascara($("cpfCnpj"));

  $("referencias").innerHTML = "";
  (c.ficha?.referencias ?? []).forEach(adicionarReferencia);

  // Abre a ficha se ela tiver algo preenchido
  const f = c.ficha ?? {};
  $("bloco-ficha").open = !!(f.empresaTrabalho || f.rendaMensal || f.conjuge?.nome || f.referencias?.length);
}

// ---------------------------------------------------------
// Validação
// ---------------------------------------------------------
function rotuloDo(el) {
  const label = form.querySelector(`label[for="${el.id}"]`);
  if (!label) return el.name;
  const visivel = [...label.childNodes]
    .filter((n) => n.nodeType === 3 || !n.classList?.contains("d-none"))
    .map((n) => n.textContent).join("");
  return visivel.replace("*", "").trim();
}

function validarFormulario() {
  const erros = [];
  const marcar = (el, msg) => { el.classList.add("is-invalid"); erros.push({ el, msg }); };

  for (const el of form.elements) {
    if (!el.name || el.closest(".d-none")) continue;
    el.classList.remove("is-invalid");
    if (el.checkValidity()) continue;
    const v = el.validity;
    if (v.valueMissing) marcar(el, `Preencha o campo "${rotuloDo(el)}".`);
    else if (el.dataset.erro) marcar(el, el.dataset.erro);
    else marcar(el, `${rotuloDo(el)}: confira o valor.`);
  }

  const nome = $("nome");
  if (!pessoaJuridica() && /\d/.test(nome.value)) marcar(nome, "O nome não pode ter números.");

  const doc = $("cpfCnpj");
  if (doc.value.trim()) {
    const ok = pessoaJuridica() ? cnpjValido(doc.value) : cpfValido(doc.value);
    if (!ok) marcar(doc, pessoaJuridica() ? "CNPJ inválido. Confira os números." : "CPF inválido. Confira os números.");
  }
  const cpfConjuge = $("conjugeCpf");
  if (cpfConjuge.value.trim() && !cpfValido(cpfConjuge.value)) {
    $("bloco-ficha").open = true;
    marcar(cpfConjuge, "CPF do cônjuge inválido.");
  }
  return erros;
}

form.addEventListener("input", (e) => {
  if (e.target.classList.contains("is-invalid")) e.target.classList.remove("is-invalid");
});

// ---------------------------------------------------------
// Documentos (componente compartilhado: js/documentos.js)
// ---------------------------------------------------------
const docs = criarDocumentos({
  url: () => (clienteId ? `/api/clientes/${clienteId}/documentos` : null),
  nomes: {
    Rg: "RG", Cnh: "CNH", ComprovanteResidencia: "Comprovante de residência",
    ComprovanteRenda: "Comprovante de renda", ContratoSocial: "Contrato social", Outro: "Outro documento",
  },
  lista: () => clienteAtual?.documentos ?? [],
  podeEditar: () => layout.pode("clientes.editar"),
  aoAtualizar: (dados) => { clienteAtual = dados; },
  erro: (t) => mostrarErro(t),
  sucesso: (t) => mostrarSucesso(t),
});

// ---------------------------------------------------------
// Cabeçalho, salvar, excluir
// ---------------------------------------------------------
function atualizarCabecalho() {
  const c = clienteAtual;
  if (!c) return;
  document.title = `${c.nome} · SystemOne`;
  $("titulo").textContent = c.nome;
  const partes = [];
  if (c.cpfCnpj) partes.push(formato.documento(c.cpfCnpj));
  if (c.criadoEm) partes.push(`cliente desde ${formato.diaDe(c.criadoEm)}`);
  $("titulo-info").textContent = partes.join(" · ");
  $("btn-excluir").classList.toggle("d-none", !layout.pode("clientes.excluir"));
  $("btn-salvar").textContent = "Salvar alterações";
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
    const r = clienteId
      ? await api.requisitar("PUT", `/api/clientes/${clienteId}`, dados)
      : await api.post("/api/clientes", dados);
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar o cliente."));

    const novo = !clienteId;
    clienteAtual = r.dados;
    clienteId = r.dados.id;
    if (novo) history.replaceState(null, "", `cliente.html?id=${clienteId}`);

    let aviso = "";
    if (novo && docs.temPendentes()) {
      const falhas = await docs.enviarPendentes();
      aviso = falhas.length ? ` Atenção: ${falhas.length} documento(s) não foram enviados: ${falhas.join(" ")}` : " Documentos enviados.";
    }

    preencher(clienteAtual);
    atualizarCabecalho();
    mostrarSucesso(novo ? `Cliente cadastrado.${aviso}` : "Alterações salvas.");
    window.scrollTo({ top: 0, behavior: "smooth" });
  } catch {
    mostrarErro("Sem conexão com o servidor. Tente de novo.");
  } finally {
    botao.disabled = false;
  }
});

$("btn-excluir").addEventListener("click", async () => {
  if (!confirm("Excluir este cliente? Ele deixa de aparecer nas listagens.")) return;
  const r = await api.requisitar("DELETE", `/api/clientes/${clienteId}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível excluir o cliente."));
  window.location.replace("clientes.html");
});

// ---------------------------------------------------------
// Início
// ---------------------------------------------------------
layout.iniciar().then(async () => {
  if (!clienteId && !layout.pode("clientes.editar")) {
    window.location.replace("clientes.html"); // sem permissão para cadastrar
    return;
  }
  if (!clienteId) {
    atualizarTipoPessoa();
    docs.render();
    $("nome").focus();
    return;
  }

  const r = await api.get(`/api/clientes/${clienteId}`);
  if (!r.ok) {
    mostrarErro(r.status === 404 ? "Cliente não encontrado." : api.mensagemDeErro(r, "Não foi possível abrir o cliente."));
    form.querySelectorAll("input, select, textarea, button").forEach((el) => (el.disabled = true));
    return;
  }
  clienteAtual = r.dados;
  preencher(clienteAtual);
  atualizarCabecalho();
  if (!layout.pode("clientes.editar")) {
    layout.somenteLeitura(form, "Você pode ver este cliente, mas não alterar.");
    $("referencias").querySelectorAll("[data-remover-referencia]").forEach((b) => b.classList.add("d-none"));
  }
});
