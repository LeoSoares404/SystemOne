// =========================================================
// Configurações: usuários, perfis e permissões
// =========================================================
const $ = (id) => document.getElementById(id);
let catalogo = [];   // [{codigo, modulo, nome, descricao}]
let perfis = [];     // [{id, nome, descricao, permissoes, usuarios}]
let usuarios = [];   // [{id, nome, email, dono, perfilId, perfilNome, ativo, ultimoAcesso, souEu}]
let usuarioEditando = null; // null = novo
let perfilEditando = null;  // null = nenhum; {id:null} = novo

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
const limparMensagens = () => { $("alerta").classList.add("d-none"); $("sucesso").classList.add("d-none"); };

// ---------------------------------------------------------
// Abas
// ---------------------------------------------------------
function abrirAba(qual) {
  const usuariosAtiva = qual === "usuarios";
  $("aba-usuarios").classList.toggle("aba--ativa", usuariosAtiva);
  $("aba-perfis").classList.toggle("aba--ativa", !usuariosAtiva);
  $("aba-usuarios").setAttribute("aria-selected", String(usuariosAtiva));
  $("aba-perfis").setAttribute("aria-selected", String(!usuariosAtiva));
  $("aba-usuarios").tabIndex = usuariosAtiva ? 0 : -1;
  $("aba-perfis").tabIndex = usuariosAtiva ? -1 : 0;
  $("painel-usuarios").hidden = !usuariosAtiva;
  $("painel-perfis").hidden = usuariosAtiva;
  limparMensagens();
}
$("aba-usuarios").addEventListener("click", () => abrirAba("usuarios"));
$("aba-perfis").addEventListener("click", () => { abrirAba("perfis"); if (perfilEditando) voltarParaPerfis(); });
document.querySelector(".abas").addEventListener("keydown", (e) => {
  if (e.key !== "ArrowRight" && e.key !== "ArrowLeft") return;
  const proxima = $("aba-usuarios").getAttribute("aria-selected") === "true" ? "perfis" : "usuarios";
  abrirAba(proxima);
  $(`aba-${proxima}`).focus();
});

// ---------------------------------------------------------
// Usuários
// ---------------------------------------------------------
const contem = (texto, termo) =>
  (texto ?? "").normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase()
    .includes(termo.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase());

const botaoIcone = (icone, rotulo, atributo, perigo = false) =>
  `<button type="button" class="btn-icone${perigo ? " btn-icone--perigo" : ""}" ${atributo}
           title="${rotulo}" aria-label="${rotulo}"><i class="bi bi-${icone}" aria-hidden="true"></i></button>`;

function renderUsuarios() {
  const termo = $("busca-usuario").value.trim();
  const lista = usuarios.filter((u) => !termo || contem(u.nome, termo) || contem(u.email, termo) || contem(u.perfilNome, termo));

  $("linhas-usuarios").innerHTML = lista.map((u) => `
    <tr>
      <td>
        <div class="fw-semibold">${formato.escapar(u.nome)}${u.souEu ? ' <span class="text-secondary fw-normal">(você)</span>' : ""}</div>
        <div class="small text-secondary">${formato.escapar(u.email)}</div>
      </td>
      <td>${u.dono ? '<span class="etiqueta etiqueta--vendido">Dono</span>' : formato.escapar(u.perfilNome || "—")}</td>
      <td>${u.ativo ? '<span class="etiqueta etiqueta--disponivel">Ativo</span>' : '<span class="etiqueta etiqueta--devolvido">Desativado</span>'}</td>
      <td class="d-none d-md-table-cell">${u.ultimoAcesso ? formato.dataHora(u.ultimoAcesso) : '<span class="text-secondary">nunca entrou</span>'}</td>
      <td class="text-end text-nowrap">
        ${u.dono && !layoutUsuario.dono ? "" : botaoIcone("pencil", `Editar ${formato.escapar(u.nome)}`, `data-editar-usuario="${u.id}"`)}
      </td>
    </tr>`).join("") || `<tr><td colspan="5" class="vazio">${termo ? "Nenhum usuário encontrado." : "Nenhum usuário."}</td></tr>`;
}
$("busca-usuario").addEventListener("input", renderUsuarios);

function opcoesPerfil(selecionado) {
  $("u-perfil").innerHTML = '<option value="">Escolha…</option>' + perfis
    .map((p) => `<option value="${p.id}" ${p.id === selecionado ? "selected" : ""}>${formato.escapar(p.nome)}</option>`)
    .join("");
}

function abrirFormUsuario(u) {
  usuarioEditando = u;
  limparMensagens();
  const form = $("form-usuario");
  form.classList.remove("d-none");
  form.querySelectorAll(".is-invalid").forEach((e) => e.classList.remove("is-invalid"));

  const novo = !u;
  form.querySelectorAll(".so-novo").forEach((e) => e.classList.toggle("d-none", !novo));
  form.querySelectorAll(".so-edicao").forEach((e) => e.classList.toggle("d-none", novo));
  $("form-usuario-titulo").textContent = novo ? "Novo usuário" : `Editar ${u.nome}`;
  $("btn-salvar-usuario").textContent = novo ? "Criar usuário" : "Salvar alterações";

  $("u-nome").value = u?.nome ?? "";
  $("u-email").value = u?.email ?? "";
  $("u-email").disabled = !novo; // o login não muda depois de criado
  $("u-senha").value = "";
  $("u-nova-senha").value = "";
  opcoesPerfil(u?.perfilId ?? null);
  $("u-ativo").checked = u?.ativo ?? true;

  // Empresas (CNPJ): só com mais de uma; dono vê todas. Nada marcado = todas.
  const empresas = layout.empresas();
  $("campo-empresas").hidden = empresas.length < 2 || !!u?.dono;
  const marcadas = u?.empresaIds?.length ? u.empresaIds : empresas.map((e) => e.id);
  $("u-empresas").innerHTML = empresas.map((e) => `
    <div class="form-check">
      <input class="form-check-input" type="checkbox" id="u-emp-${e.id}" value="${e.id}" ${marcadas.includes(e.id) ? "checked" : ""}>
      <label class="form-check-label" for="u-emp-${e.id}">${formato.escapar(e.nome)}</label>
    </div>`).join("");

  // Dono: não tem perfil (pode tudo) e não pode ser desativado
  $("campo-perfil").classList.toggle("d-none", !!u?.dono);
  $("campo-ativo").classList.toggle("d-none", novo || !!u?.dono || !!u?.souEu);

  $("u-nome").focus();
  form.scrollIntoView({ behavior: "smooth", block: "start" });
}

function fecharFormUsuario() {
  $("form-usuario").classList.add("d-none");
  usuarioEditando = null;
}

$("btn-novo-usuario").addEventListener("click", () => abrirFormUsuario(null));
$("btn-cancelar-usuario").addEventListener("click", fecharFormUsuario);
$("linhas-usuarios").addEventListener("click", (e) => {
  const b = e.target.closest("[data-editar-usuario]");
  if (b) abrirFormUsuario(usuarios.find((u) => u.id === b.dataset.editarUsuario));
});

function validarUsuario() {
  const erros = [];
  const marcar = (id, msg) => { $(id).classList.add("is-invalid"); erros.push(msg); };
  $("form-usuario").querySelectorAll(".is-invalid").forEach((e) => e.classList.remove("is-invalid"));

  if (!$("u-nome").value.trim()) marcar("u-nome", "Informe o nome.");
  if (!usuarioEditando) {
    if (!$("u-email").checkValidity() || !$("u-email").value.trim()) marcar("u-email", "Informe um e-mail válido.");
    const senha = $("u-senha").value;
    if (senha.length < 8 || !/[a-zA-Z]/.test(senha) || !/\d/.test(senha))
      marcar("u-senha", "A senha precisa ter pelo menos 8 caracteres, com letras e números.");
  }
  if (!usuarioEditando?.dono && !$("u-perfil").value) marcar("u-perfil", "Escolha o perfil.");
  if (!$("campo-empresas").hidden && !empresasMarcadas().length) erros.push("Marque pelo menos uma empresa.");
  return erros;
}

const empresasMarcadas = () => [...document.querySelectorAll("#u-empresas input:checked")].map((c) => c.value);

$("form-usuario").addEventListener("submit", async (e) => {
  e.preventDefault();
  const erros = validarUsuario();
  if (erros.length) return mostrarErro(erros.join(" "));

  const r = usuarioEditando
    ? await api.requisitar("PUT", `/api/equipe/usuarios/${usuarioEditando.id}`, {
        nome: $("u-nome").value.trim(),
        perfilId: $("u-perfil").value || null,
        ativo: $("u-ativo").checked,
        empresaIds: $("campo-empresas").hidden ? null : empresasMarcadas(),
      })
    : await api.post("/api/equipe/usuarios", {
        nome: $("u-nome").value.trim(),
        email: $("u-email").value.trim(),
        senha: $("u-senha").value,
        perfilId: $("u-perfil").value,
        empresaIds: $("campo-empresas").hidden ? null : empresasMarcadas(),
      });

  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar o usuário."));
  const novo = !usuarioEditando;
  fecharFormUsuario();
  await carregarTudo();
  mostrarSucesso(novo ? `Usuário criado. Ele já pode entrar com ${r.dados.email}.` : "Usuário atualizado.");
});

$("btn-redefinir").addEventListener("click", async () => {
  const senha = $("u-nova-senha").value;
  if (senha.length < 8 || !/[a-zA-Z]/.test(senha) || !/\d/.test(senha)) {
    $("u-nova-senha").classList.add("is-invalid");
    return mostrarErro("A nova senha precisa ter pelo menos 8 caracteres, com letras e números.");
  }
  const r = await api.post(`/api/equipe/usuarios/${usuarioEditando.id}/senha`, { senha });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível redefinir a senha."));
  $("u-nova-senha").value = "";
  $("u-nova-senha").classList.remove("is-invalid");
  mostrarSucesso(`Senha de ${usuarioEditando.nome} redefinida. Passe a nova senha para a pessoa.`);
});

// ---------------------------------------------------------
// Perfis
// ---------------------------------------------------------
function renderPerfis() {
  const termo = $("busca-perfil").value.trim();
  const total = catalogo.length;
  const lista = perfis.filter((p) => !termo || contem(p.nome, termo) || contem(p.descricao, termo));

  $("linhas-perfis").innerHTML = lista.map((p) => {
    const pct = total ? Math.round((p.permissoes.length / total) * 100) : 0;
    return `
      <tr>
        <td>
          <div class="fw-semibold">${formato.escapar(p.nome)}</div>
          ${p.descricao ? `<div class="small text-secondary">${formato.escapar(p.descricao)}</div>` : ""}
        </td>
        <td>
          <div class="contagem">
            <span class="contagem__barra" aria-hidden="true"><span style="width:${pct}%"></span></span>
            <span><strong>${p.permissoes.length}</strong> de ${total}</span>
          </div>
        </td>
        <td class="d-none d-md-table-cell">${p.usuarios === 0
          ? '<span class="text-secondary">ninguém</span>'
          : `${p.usuarios} ${p.usuarios === 1 ? "usuário" : "usuários"}`}</td>
        <td class="text-end text-nowrap">
          ${botaoIcone("pencil", `Editar perfil ${formato.escapar(p.nome)}`, `data-editar-perfil="${p.id}"`)}
          ${botaoIcone("trash", `Excluir perfil ${formato.escapar(p.nome)}`, `data-excluir-perfil="${p.id}"`, true)}
        </td>
      </tr>`;
  }).join("") || `<tr><td colspan="4" class="vazio">${termo ? "Nenhum perfil encontrado." : "Nenhum perfil. Crie o primeiro."}</td></tr>`;
}
$("busca-perfil").addEventListener("input", renderPerfis);

function atualizarContador() {
  const marcadas = $("permissoes").querySelectorAll("input:checked").length;
  $("contador-permissoes").textContent = `${marcadas} de ${catalogo.length} permissões marcadas`;
}

function renderPermissoes(marcadas) {
  const modulos = [...new Set(catalogo.map((c) => c.modulo))];
  $("permissoes").innerHTML = modulos.map((modulo, mi) => {
    const itens = catalogo.filter((c) => c.modulo === modulo);
    return `
      <fieldset class="permissoes__grupo">
        <legend>
          <span>${formato.escapar(modulo)}</span>
          <button type="button" class="btn btn-link btn-sm p-0" data-marcar-modulo="${mi}">marcar todas</button>
        </legend>
        ${itens.map((c) => `
          <div class="form-check">
            <input class="form-check-input" type="checkbox" id="perm-${c.codigo}" value="${c.codigo}" data-modulo="${mi}"
                   ${marcadas.includes(c.codigo) ? "checked" : ""}>
            <label class="form-check-label" for="perm-${c.codigo}">
              ${formato.escapar(c.nome)}
              <span class="d-block small text-secondary">${formato.escapar(c.descricao)}</span>
            </label>
          </div>`).join("")}
      </fieldset>`;
  }).join("");
}

function abrirPerfil(p) {
  perfilEditando = p ?? { id: null, nome: "", descricao: "", permissoes: [], usuarios: 0 };
  limparMensagens();
  $("perfis-lista").classList.add("d-none");
  $("form-perfil").classList.remove("d-none");
  $("form-perfil-titulo").textContent = perfilEditando.id ? `Editar perfil: ${perfilEditando.nome}` : "Novo perfil";
  $("p-nome").value = perfilEditando.nome;
  $("p-descricao").value = perfilEditando.descricao ?? "";
  $("p-nome").classList.remove("is-invalid");
  renderPermissoes(perfilEditando.permissoes);
  atualizarContador();
  window.scrollTo({ top: 0 });
  $("p-nome").focus();
}

function voltarParaPerfis() {
  perfilEditando = null;
  $("form-perfil").classList.add("d-none");
  $("perfis-lista").classList.remove("d-none");
  renderPerfis();
}

$("btn-novo-perfil").addEventListener("click", () => abrirPerfil(null));
$("btn-voltar-perfis").addEventListener("click", voltarParaPerfis);
$("btn-cancelar-perfil").addEventListener("click", voltarParaPerfis);

$("linhas-perfis").addEventListener("click", async (e) => {
  const editar = e.target.closest("[data-editar-perfil]");
  if (editar) return abrirPerfil(perfis.find((p) => p.id === editar.dataset.editarPerfil));

  const excluir = e.target.closest("[data-excluir-perfil]");
  if (!excluir) return;
  const perfil = perfis.find((p) => p.id === excluir.dataset.excluirPerfil);
  if (!confirm(`Excluir o perfil "${perfil.nome}"?`)) return;
  const r = await api.requisitar("DELETE", `/api/equipe/perfis/${perfil.id}`);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível excluir o perfil."));
  await carregarTudo();
  mostrarSucesso(`Perfil "${perfil.nome}" excluído.`);
});

$("permissoes").addEventListener("change", atualizarContador);
$("permissoes").addEventListener("click", (e) => {
  const b = e.target.closest("[data-marcar-modulo]");
  if (!b) return;
  const caixas = [...$("permissoes").querySelectorAll(`input[data-modulo="${b.dataset.marcarModulo}"]`)];
  const marcar = caixas.some((c) => !c.checked);
  caixas.forEach((c) => { c.checked = marcar; });
  atualizarContador();
});

$("form-perfil").addEventListener("submit", async (e) => {
  e.preventDefault();
  const nome = $("p-nome").value.trim();
  if (!nome) {
    $("p-nome").classList.add("is-invalid");
    return mostrarErro("Dê um nome ao perfil.");
  }
  const corpo = {
    nome,
    descricao: $("p-descricao").value.trim() || null,
    permissoes: [...$("permissoes").querySelectorAll("input:checked")].map((c) => c.value),
  };
  const novo = !perfilEditando.id;
  const r = novo
    ? await api.post("/api/equipe/perfis", corpo)
    : await api.requisitar("PUT", `/api/equipe/perfis/${perfilEditando.id}`, corpo);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar o perfil."));

  await carregarTudo();
  voltarParaPerfis();
  mostrarSucesso(novo
    ? `Perfil "${r.dados.nome}" criado.`
    : `Perfil "${r.dados.nome}" salvo. Vale na hora para ${r.dados.usuarios} ${r.dados.usuarios === 1 ? "usuário" : "usuários"}.`);
});

// ---------------------------------------------------------
// Carga
// ---------------------------------------------------------
async function carregarTudo() {
  const [rc, rp, ru] = await Promise.all([
    catalogo.length ? Promise.resolve({ ok: true, dados: catalogo }) : api.get("/api/equipe/permissoes"),
    api.get("/api/equipe/perfis"),
    api.get("/api/equipe/usuarios"),
  ]);
  if (!rc.ok || !rp.ok || !ru.ok) return mostrarErro("Não foi possível carregar as configurações.");
  catalogo = rc.dados;
  perfis = rp.dados;
  usuarios = ru.dados;
  renderUsuarios();
  renderPerfis();
}

// O endereço acompanha a aba (o menu lateral aponta para configuracoes.html#perfis)
function abrirAbaDoEndereco() {
  abrirAba(location.hash === "#perfis" ? "perfis" : "usuarios");
}
window.addEventListener("hashchange", abrirAbaDoEndereco);
$("aba-usuarios").addEventListener("click", () => { history.replaceState(null, "", "configuracoes.html"); layout.atualizarMenu(); });
$("aba-perfis").addEventListener("click", () => { history.replaceState(null, "", "configuracoes.html#perfis"); layout.atualizarMenu(); });
window.addEventListener("hashchange", () => layout.atualizarMenu());

let layoutUsuario = null;
layout.iniciar().then(async (u) => {
  layoutUsuario = u;
  abrirAbaDoEndereco();
  await carregarTudo();
});
