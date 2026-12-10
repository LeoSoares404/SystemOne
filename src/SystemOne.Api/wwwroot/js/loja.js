// =========================================================
// Configurações › Dados da loja
// - Loja: nome do topo e margem do preço sugerido
// - Empresas (CNPJ): o que sai no contrato. Mais de uma = estoque junto, financeiro separado
// - Logo
// =========================================================
const form = document.getElementById("form-loja");
const formEmpresa = document.getElementById("form-empresa");
const $ = (id) => document.getElementById(id);
let empresas = [];
let editando = null;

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

const SO_DIGITOS = new Set(["cnpj", "telefone", "endereco.cep", "inscricaoEstadual"]);
const ler = (obj, caminho) => caminho.split(".").reduce((o, p) => o?.[p], obj);
function definir(obj, caminho, valor) {
  const partes = caminho.split(".");
  let atual = obj;
  partes.slice(0, -1).forEach((p) => { atual = atual[p] ??= {}; });
  atual[partes.at(-1)] = valor;
}

function coletar(f) {
  const dados = {};
  for (const el of f.elements) {
    if (!el.name) continue;
    if (el.type === "checkbox") { definir(dados, el.name, el.checked); continue; }
    const v = SO_DIGITOS.has(el.name) ? campos.digitos(el.value) : el.value.trim();
    if (el.type === "number") { definir(dados, el.name, v === "" ? 0 : Number(v)); continue; }
    definir(dados, el.name, v === "" ? null : v);
  }
  return dados;
}

function preencherForm(f, obj) {
  for (const el of f.elements) {
    if (!el.name) continue;
    if (el.type === "checkbox") el.checked = !!ler(obj, el.name);
    else el.value = ler(obj, el.name) ?? "";
  }
  campos.aplicarMascaras(f);
}

function preencher(loja) {
  preencherForm(form, loja);
  mostrarLogo(loja.temLogo);
}

function mostrarLogo(tem) {
  $("logo-img").hidden = !tem;
  $("logo-vazio").hidden = tem;
  $("btn-remover-logo").hidden = !tem;
  $("logo-texto-botao").textContent = tem ? "Trocar logo" : "Enviar logo";
  if (tem) $("logo-img").src = `/api/loja/logo?v=${Date.now()}`; // evita mostrar a antiga do cache
}

function validar(f, extra) {
  const erros = [];
  const marcar = (el, msg) => { el.classList.add("is-invalid"); erros.push({ el, msg }); };
  for (const el of f.elements) {
    if (!el.name) continue;
    el.classList.remove("is-invalid");
    if (el.checkValidity()) continue;
    if (el.validity.valueMissing) marcar(el, "Preencha o nome.");
    else marcar(el, el.dataset.erro || "Confira o valor.");
  }
  extra?.(marcar);
  return erros;
}

function mostrarErros(erros) {
  mostrarErro(erros.map((x) => x.msg).join(" "));
  erros[0].el.focus();
}

form.addEventListener("input", (e) => e.target.classList.remove("is-invalid"));
formEmpresa.addEventListener("input", (e) => e.target.classList.remove("is-invalid"));

form.addEventListener("submit", async (e) => {
  e.preventDefault();
  const erros = validar(form);
  if (erros.length) return mostrarErros(erros);
  $("btn-salvar").disabled = true;
  const r = await api.requisitar("PUT", "/api/loja", coletar(form));
  $("btn-salvar").disabled = false;
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar os dados da loja."));
  preencher(r.dados);
  mostrarSucesso("Dados da loja salvos.");
});

// ---------------------------------------------------------
// Empresas (CNPJ)
// ---------------------------------------------------------
const esc = formato.escapar;

function cartaoEmpresa(e) {
  const local = [e.endereco?.cidade, e.endereco?.uf].filter(Boolean).join("/");
  return `
    <article class="empresa ${e.ativa ? "" : "empresa--inativa"}">
      <div class="empresa__topo">
        <strong>${esc(e.nome)}</strong>
        ${e.principal ? '<span class="etiqueta etiqueta--disponivel">Principal</span>' : ""}
        ${e.ativa ? "" : '<span class="etiqueta etiqueta--cancelada">Inativa</span>'}
      </div>
      <div class="small text-secondary">${[e.razaoSocial ? esc(e.razaoSocial) : null, e.cnpj ? `CNPJ ${formato.cnpj(e.cnpj)}` : "sem CNPJ", local ? esc(local) : null]
        .filter(Boolean).join(" · ")}</div>
      <div class="small text-secondary">${e.veiculosNoEstoque} ${e.veiculosNoEstoque === 1 ? "carro" : "carros"} no estoque</div>
      <div><button type="button" class="btn btn-link btn-sm p-0" data-editar="${e.id}">Editar</button></div>
    </article>`;
}

async function carregarEmpresas() {
  const r = await api.get("/api/empresas");
  if (!r.ok) {
    $("empresas").innerHTML = `<p class="text-danger">${esc(api.mensagemDeErro(r, "Não foi possível carregar as empresas."))}</p>`;
    return;
  }
  empresas = r.dados;
  $("empresas").innerHTML = empresas.map(cartaoEmpresa).join("");
}

function abrirEmpresa(e = null) {
  editando = e;
  formEmpresa.reset();
  formEmpresa.querySelectorAll(".is-invalid").forEach((el) => el.classList.remove("is-invalid"));
  $("empresa-titulo").textContent = e ? `Editar ${e.nome}` : "Nova empresa";
  preencherForm(formEmpresa, e ?? { ativa: true, endereco: {} });
  $("campo-ativa").hidden = !e || e.principal; // a principal fica sempre ativa
  $("janela-empresa").showModal();
  $("nome").focus();
}

$("btn-nova-empresa").addEventListener("click", () => abrirEmpresa());
$("empresas").addEventListener("click", (ev) => {
  const b = ev.target.closest("[data-editar]");
  if (b) abrirEmpresa(empresas.find((x) => x.id === b.dataset.editar));
});
document.querySelectorAll("dialog [data-fechar]").forEach((b) => b.addEventListener("click", () => b.closest("dialog").close()));

formEmpresa.addEventListener("submit", async (ev) => {
  ev.preventDefault();
  const erros = validar(formEmpresa, (marcar) => {
    if ($("cnpj").value.trim() && !campos.cnpjValido($("cnpj").value)) marcar($("cnpj"), "CNPJ inválido. Confira os números.");
  });
  if (erros.length) { $("janela-empresa").close(); return mostrarErros(erros); }
  const corpo = coletar(formEmpresa);
  if (!editando) corpo.ativa = true;
  const r = editando
    ? await api.requisitar("PUT", `/api/empresas/${editando.id}`, corpo)
    : await api.post("/api/empresas", corpo);
  if (!r.ok) { $("janela-empresa").close(); return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar a empresa.")); }
  $("janela-empresa").close();
  mostrarSucesso(editando ? "Empresa atualizada." : "Empresa adicionada. O seletor de empresa aparece no topo na próxima tela que você abrir.");
  carregarEmpresas();
});

// ---------------------------------------------------------
// Logo
// ---------------------------------------------------------
$("logo-input").addEventListener("change", async () => {
  const arquivo = $("logo-input").files[0];
  $("logo-input").value = "";
  if (!arquivo) return;
  const dados = new FormData();
  dados.append("arquivo", arquivo);
  $("logo-area").classList.add("envio--enviando");
  const r = await api.enviarFormulario("/api/loja/logo", dados);
  $("logo-area").classList.remove("envio--enviando");
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível enviar a logo."));
  mostrarLogo(true);
  mostrarSucesso("Logo atualizada.");
});

$("btn-remover-logo").addEventListener("click", async () => {
  if (!confirm("Remover a logo da loja?")) return;
  const r = await api.requisitar("DELETE", "/api/loja/logo");
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível remover a logo."));
  mostrarLogo(false);
  mostrarSucesso("Logo removida.");
});

layout.iniciar().then(async () => {
  const r = await api.get("/api/loja");
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível carregar os dados da loja."));
  preencher(r.dados);
  carregarEmpresas();
});
