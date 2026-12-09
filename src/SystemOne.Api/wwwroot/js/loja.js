// =========================================================
// Configurações › Dados da loja (vai no cabeçalho dos contratos)
// =========================================================
const form = document.getElementById("form-loja");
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

const SO_DIGITOS = new Set(["cnpj", "telefone", "endereco.cep", "inscricaoEstadual"]);
const ler = (obj, caminho) => caminho.split(".").reduce((o, p) => o?.[p], obj);
function definir(obj, caminho, valor) {
  const partes = caminho.split(".");
  let atual = obj;
  partes.slice(0, -1).forEach((p) => { atual = atual[p] ??= {}; });
  atual[partes.at(-1)] = valor;
}

function coletar() {
  const dados = {};
  for (const el of form.elements) {
    if (!el.name) continue;
    const v = SO_DIGITOS.has(el.name) ? campos.digitos(el.value) : el.value.trim();
    if (el.type === "number") { definir(dados, el.name, v === "" ? 0 : Number(v)); continue; }
    definir(dados, el.name, v === "" ? null : v);
  }
  return dados;
}

function preencher(loja) {
  for (const el of form.elements) if (el.name) el.value = ler(loja, el.name) ?? "";
  campos.aplicarMascaras(form);
  mostrarLogo(loja.temLogo);
}

function mostrarLogo(tem) {
  $("logo-img").hidden = !tem;
  $("logo-vazio").hidden = tem;
  $("btn-remover-logo").hidden = !tem;
  $("logo-texto-botao").textContent = tem ? "Trocar logo" : "Enviar logo";
  if (tem) $("logo-img").src = `/api/loja/logo?v=${Date.now()}`; // evita mostrar a antiga do cache
}

function validar() {
  const erros = [];
  const marcar = (el, msg) => { el.classList.add("is-invalid"); erros.push({ el, msg }); };
  for (const el of form.elements) {
    if (!el.name) continue;
    el.classList.remove("is-invalid");
    if (el.checkValidity()) continue;
    if (el.validity.valueMissing) marcar(el, "Informe o nome fantasia.");
    else marcar(el, el.dataset.erro || "Confira o valor.");
  }
  if ($("cnpj").value.trim() && !campos.cnpjValido($("cnpj").value)) marcar($("cnpj"), "CNPJ inválido. Confira os números.");
  return erros;
}

form.addEventListener("input", (e) => e.target.classList.remove("is-invalid"));

form.addEventListener("submit", async (e) => {
  e.preventDefault();
  const erros = validar();
  if (erros.length) {
    mostrarErro(erros.map((x) => x.msg).join(" "));
    erros[0].el.focus();
    return;
  }
  $("btn-salvar").disabled = true;
  const r = await api.requisitar("PUT", "/api/loja", coletar());
  $("btn-salvar").disabled = false;
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar os dados da loja."));
  preencher(r.dados);
  mostrarSucesso("Dados da loja salvos.");
});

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
});
