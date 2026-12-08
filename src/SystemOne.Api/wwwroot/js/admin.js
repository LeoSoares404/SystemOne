// =========================================================
// Administração da plataforma: lojas e donos
// =========================================================
const $ = (id) => document.getElementById(id);
let lojas = [];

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
}

function linha(l) {
  const local = [l.cidade, l.uf].filter(Boolean).map(formato.escapar).join(" / ");
  return `
    <tr>
      <td>
        <div class="fw-semibold">${formato.escapar(l.nomeFantasia)}</div>
        <div class="small text-secondary">${[formato.documento(l.cnpj), local].filter(Boolean).join(" · ") || "—"}</div>
      </td>
      <td class="d-none d-md-table-cell">
        ${l.donoNome ? `<div>${formato.escapar(l.donoNome)}</div><div class="small text-secondary">${formato.escapar(l.donoEmail)}</div>` : "—"}
      </td>
      <td class="d-none d-lg-table-cell text-end">${l.usuarios}</td>
      <td class="d-none d-lg-table-cell text-end">${l.veiculos}</td>
      <td class="d-none d-md-table-cell">${l.ultimoAcesso ? formato.dataHora(l.ultimoAcesso) : '<span class="text-secondary">nunca</span>'}</td>
      <td>${l.ativa ? '<span class="etiqueta etiqueta--disponivel">Ativa</span>' : '<span class="etiqueta etiqueta--devolvido">Bloqueada</span>'}</td>
      <td class="text-end">
        <button type="button" class="btn btn-sm ${l.ativa ? "btn-outline-danger" : "btn-outline-success"}" data-situacao="${l.id}">
          ${l.ativa ? "Bloquear" : "Liberar"}
        </button>
      </td>
    </tr>`;
}

async function carregar() {
  const r = await api.get("/api/admin/lojas");
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível carregar as lojas."));
  lojas = r.dados;
  $("linhas").innerHTML = lojas.length
    ? lojas.map(linha).join("")
    : '<tr><td colspan="7" class="vazio">Nenhuma loja ainda. Crie a primeira.</td></tr>';
}

$("linhas").addEventListener("click", async (e) => {
  const b = e.target.closest("[data-situacao]");
  if (!b) return;
  const loja = lojas.find((l) => l.id === b.dataset.situacao);
  const acao = loja.ativa ? "Bloquear" : "Liberar";
  const aviso = loja.ativa ? " Ninguém da loja vai conseguir entrar até você liberar." : "";
  if (!confirm(`${acao} "${loja.nomeFantasia}"?${aviso}`)) return;

  const r = await api.requisitar("PUT", `/api/admin/lojas/${loja.id}/situacao`, { ativa: !loja.ativa });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível alterar a loja."));
  await carregar();
  mostrarSucesso(loja.ativa ? `"${loja.nomeFantasia}" bloqueada.` : `"${loja.nomeFantasia}" liberada.`);
});

// ----- Nova loja -----
$("btn-nova-loja").addEventListener("click", () => {
  $("form-loja").reset();
  $("form-loja").classList.remove("d-none");
  $("l-nome").focus();
});
$("btn-cancelar-loja").addEventListener("click", () => $("form-loja").classList.add("d-none"));
$("l-uf").addEventListener("input", (e) => { e.target.value = e.target.value.toUpperCase().replace(/[^A-Z]/g, ""); });

$("form-loja").addEventListener("submit", async (e) => {
  e.preventDefault();
  const v = (id) => $(id).value.trim();
  const erros = [];
  if (!v("l-nome")) erros.push("Informe o nome fantasia da loja.");
  if (!v("d-nome")) erros.push("Informe o nome do dono.");
  if (!v("d-email") || !$("d-email").checkValidity()) erros.push("Informe um e-mail válido para o dono.");
  const senha = $("d-senha").value;
  if (senha.length < 8 || !/[a-zA-Z]/.test(senha) || !/\d/.test(senha))
    erros.push("A senha do dono precisa ter pelo menos 8 caracteres, com letras e números.");
  if (erros.length) return mostrarErro(erros.join(" "));

  const r = await api.post("/api/admin/lojas", {
    nomeFantasia: v("l-nome"),
    razaoSocial: v("l-razao") || null,
    cnpj: v("l-cnpj") || null,
    telefone: v("l-telefone") || null,
    email: v("l-email") || null,
    cidade: v("l-cidade") || null,
    uf: v("l-uf") || null,
    donoNome: v("d-nome"),
    donoEmail: v("d-email"),
    donoSenha: senha,
  });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível criar a loja."));

  $("form-loja").classList.add("d-none");
  await carregar();
  mostrarSucesso(r.dados.mensagem);
});

$("btn-sair").addEventListener("click", async () => {
  await api.post("/api/auth/logout");
  window.location.replace("index.html");
});

// ----- Início: só o administrador da plataforma fica aqui -----
(async () => {
  const r = await api.get("/api/auth/me");
  if (!r.ok) return window.location.replace("index.html");
  if (!r.dados.administradorPlataforma) return window.location.replace("painel.html");
  $("admin-nome").textContent = r.dados.nome;
  $("conteudo-admin").hidden = false;
  await carregar();
})();
