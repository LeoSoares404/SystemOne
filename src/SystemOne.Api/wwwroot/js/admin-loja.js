// =========================================================
// Admin › Cliente: dados, empresas (CNPJ) com o plano de cada uma, usuários (suporte) e faturas
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;
const id = new URLSearchParams(location.search).get("id");
let loja = null;
let empresaEditando = null;

function mostrarErro(texto) {
  $("sucesso").classList.add("d-none");
  $("alerta").textContent = texto;
  $("alerta").classList.toggle("d-none", !texto);
  if (texto) $("alerta").focus();
}
function mostrarSucesso(texto) {
  $("alerta").classList.add("d-none");
  $("sucesso").textContent = texto;
  $("sucesso").classList.remove("d-none");
  clearTimeout(mostrarSucesso.t);
  mostrarSucesso.t = setTimeout(() => $("sucesso").classList.add("d-none"), 5000);
}
const numero = (rotulo, valor, detalhe = "") =>
  `<div class="numero-fin"><span class="numero-fin__rotulo">${rotulo}</span><strong>${valor}</strong>${detalhe ? `<span class="numero-fin__detalhe">${detalhe}</span>` : ""}</div>`;

function desenhar() {
  const l = loja;
  document.title = `${l.nomeFantasia} · Admin · Origin Systems`;
  $("nome-loja").textContent = l.nomeFantasia;
  $("desde-loja").textContent = `Cliente desde ${formato.data(l.criadoEm.slice(0, 10))}`;
  $("situacao-loja").innerHTML = l.ativa ? '<span class="etiqueta etiqueta--disponivel">Ativa</span>' : '<span class="etiqueta etiqueta--devolvido">Bloqueada</span>';
  $("btn-situacao").className = `btn btn-sm ${l.ativa ? "btn-outline-danger" : "btn-outline-success"}`;
  $("btn-situacao").textContent = l.ativa ? "Bloquear loja" : "Liberar loja";

  const ativas = l.empresas.filter((e) => e.ativa);
  const consumoMes = ativas.reduce((s2, e) => s2 + e.valorConsultasMes + e.valorComandosVozMes, 0);
  const abertas = l.faturas.filter((f) => f.situacao === "Aberta" || f.situacao === "Atrasada");
  $("numeros").innerHTML = [
    numero("CNPJs", ativas.length, l.empresas.length > ativas.length ? `${l.empresas.length - ativas.length} inativa(s)` : ""),
    numero("Mensalidades", din(ativas.reduce((s2, e) => s2 + e.mensalidade, 0)), "por mês"),
    numero("Consumo do mês", din(consumoMes), `${ativas.reduce((s2, e) => s2 + e.consultasMes, 0)} consulta(s) de placa`),
    numero("Em aberto", din(abertas.reduce((s2, f) => s2 + f.total, 0)), abertas.some((f) => f.situacao === "Atrasada") ? "tem fatura atrasada" : ""),
  ].join("");

  $("usuarios").innerHTML = l.usuarios.map((u) => `
    <tr>
      <td><div class="fw-semibold">${esc(u.nome)}</div><div class="small text-secondary">${esc(u.email)}</div></td>
      <td class="d-none d-md-table-cell">${esc(u.perfil || "—")}</td>
      <td class="d-none d-md-table-cell">${u.ultimoAcesso ? formato.dataHora(u.ultimoAcesso) : '<span class="text-secondary">nunca</span>'}</td>
      <td>${u.ativo ? '<span class="etiqueta etiqueta--disponivel">Ativo</span>' : '<span class="etiqueta etiqueta--cancelada">Inativo</span>'}</td>
      <td><div class="d-flex gap-1 justify-content-end flex-wrap">
        <button type="button" class="btn btn-sm btn-outline-primary" data-senha="${u.id}">Nova senha</button>
        ${u.dono ? "" : `<button type="button" class="btn btn-sm btn-link" data-ativo="${u.id}">${u.ativo ? "Desativar" : "Ativar"}</button>`}
      </div></td>
    </tr>`).join("") || '<tr><td colspan="5" class="vazio">Nenhum usuário.</td></tr>';

  $("empresas").innerHTML = l.empresas.map((e) => `
    <article class="empresa ${e.ativa ? "" : "empresa--inativa"}">
      <div class="empresa__topo"><strong>${esc(e.nome)}</strong>
        ${e.principal ? '<span class="etiqueta etiqueta--disponivel">Principal</span>' : ""}
        ${e.ativa ? "" : '<span class="etiqueta etiqueta--cancelada">Inativa</span>'}</div>
      <div class="small text-secondary">${[e.razaoSocial ? esc(e.razaoSocial) : null, e.cnpj ? `CNPJ ${formato.cnpj(e.cnpj)}` : "sem CNPJ", [e.cidade, e.uf].filter(Boolean).map(esc).join("/") || null].filter(Boolean).join(" · ")}</div>
      <div class="small">${e.mensalidade ? `<strong>${din(e.mensalidade)}</strong>/mês · vence dia ${e.diaVencimento}` : '<span class="text-secondary">sem mensalidade</span>'}</div>
      <div class="small text-secondary">Placa ${din(e.precoConsultaPlaca)}/consulta · IA ${din(e.precoComandoVoz)}/comando</div>
      <div class="small text-secondary">Este mês: ${e.consultasMes} consulta(s) = ${din(e.valorConsultasMes)}${e.comandosVozMes ? ` · ${e.comandosVozMes} comando(s) = ${din(e.valorComandosVozMes)}` : ""}</div>
      <div><button type="button" class="btn btn-link btn-sm p-0" data-empresa="${e.id}">Editar</button></div>
    </article>`).join("") || '<p class="text-secondary">Nenhuma empresa.</p>';

  $("faturas").innerHTML = l.faturas.map((f) => `
    <tr><td>${adminComum.mesTexto(f.competencia)}</td><td>${esc(f.empresa)}</td><td>${formato.data(f.vencimento)}</td>
      <td class="text-end">${din(f.total)}</td><td>${adminComum.etiquetaFatura(f.situacao)}</td></tr>`).join("")
    || '<tr><td colspan="5" class="vazio">Nenhuma fatura ainda.</td></tr>';

  $("p-nome").value = l.nomeFantasia;
  $("p-telefone").value = l.telefone || "";
  $("p-email").value = l.email || "";
}

async function carregar() {
  const r = await api.get(`/api/admin/lojas/${id}`);
  if (!r.ok) return mostrarErro(r.status === 404 ? "Loja não encontrada." : api.mensagemDeErro(r, "Não foi possível carregar a loja."));
  loja = r.dados;
  desenhar();
}

$("form-plano").addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!$("p-nome").value.trim()) return mostrarErro("Informe o nome do cliente.");
  const r = await api.requisitar("PUT", `/api/admin/lojas/${id}`, {
    nomeFantasia: $("p-nome").value.trim(),
    telefone: $("p-telefone").value.trim() || null,
    email: $("p-email").value.trim() || null,
  });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar."));
  mostrarSucesso("Dados do cliente salvos.");
  carregar();
});

$("btn-situacao").addEventListener("click", async () => {
  const aviso = loja.ativa ? " Ninguém da loja vai conseguir entrar até você liberar." : "";
  if (!confirm(`${loja.ativa ? "Bloquear" : "Liberar"} "${loja.nomeFantasia}"?${aviso}`)) return;
  const r = await api.requisitar("PUT", `/api/admin/lojas/${id}/situacao`, { ativa: !loja.ativa });
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível alterar a loja."));
  mostrarSucesso(loja.ativa ? "Loja bloqueada." : "Loja liberada.");
  carregar();
});

// ----- Usuários -----
$("usuarios").addEventListener("click", async (e) => {
  const bSenha = e.target.closest("[data-senha]");
  const bAtivo = e.target.closest("[data-ativo]");
  if (bSenha) {
    const u = loja.usuarios.find((x) => x.id === bSenha.dataset.senha);
    if (!confirm(`Gerar uma senha nova para ${u.nome}? A senha atual dele para de funcionar na hora.`)) return;
    const r = await api.post(`/api/admin/usuarios/${u.id}/redefinir-senha`);
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível gerar a senha."));
    $("senha-texto").textContent = r.dados.mensagem;
    $("senha-valor").textContent = r.dados.senha;
    $("janela-senha").showModal();
  } else if (bAtivo) {
    const u = loja.usuarios.find((x) => x.id === bAtivo.dataset.ativo);
    if (!confirm(`${u.ativo ? "Desativar" : "Ativar"} o acesso de ${u.nome} a esta loja?`)) return;
    const r = await api.requisitar("PUT", `/api/admin/lojas/${id}/usuarios/${u.id}/situacao`, { ativo: !u.ativo });
    if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível alterar o usuário."));
    mostrarSucesso(u.ativo ? "Usuário desativado." : "Usuário ativado.");
    carregar();
  }
});

$("btn-copiar-senha").addEventListener("click", async () => {
  try {
    await navigator.clipboard.writeText($("senha-valor").textContent);
    $("btn-copiar-senha").innerHTML = '<i class="bi bi-check2 me-1" aria-hidden="true"></i>Copiada';
  } catch { /* sem área de transferência: a senha fica selecionável */ }
});
$("janela-senha").addEventListener("close", () => {
  $("senha-valor").textContent = ""; // não deixa a senha na tela
  $("btn-copiar-senha").innerHTML = '<i class="bi bi-clipboard me-1" aria-hidden="true"></i>Copiar';
});

// ----- Empresas -----
function abrirEmpresa(e = null) {
  empresaEditando = e;
  $("empresa-titulo").textContent = e ? `Editar ${e.nome}` : "Nova empresa";
  $("em-nome").value = e?.nome || "";
  $("em-razao").value = e?.razaoSocial || "";
  $("em-cnpj").value = e?.cnpj ? formato.cnpj(e.cnpj) : "";
  $("em-cidade").value = e?.cidade || "";
  $("em-uf").value = e?.uf || "";
  $("em-ativa").checked = e ? e.ativa : true;
  $("em-mensalidade").value = e?.mensalidade ?? 0;
  $("em-dia").value = e?.diaVencimento ?? 10;
  $("em-desde").value = e?.cobrancaDesde ? e.cobrancaDesde.slice(0, 7) : "";
  $("em-consulta").value = e?.precoConsultaPlaca ?? 0;
  $("em-voz").value = e?.precoComandoVoz ?? 0;
  $("em-obs").value = e?.observacaoCobranca || "";
  $("campo-em-ativa").hidden = !e || e.principal;
  $("janela-empresa").showModal();
}
$("btn-nova-empresa").addEventListener("click", () => abrirEmpresa());
$("empresas").addEventListener("click", (ev) => {
  const b = ev.target.closest("[data-empresa]");
  if (b) abrirEmpresa(loja.empresas.find((x) => x.id === b.dataset.empresa));
});
$("em-uf").addEventListener("input", (ev) => { ev.target.value = ev.target.value.toUpperCase().replace(/[^A-Z]/g, ""); });
$("form-empresa").addEventListener("submit", async (ev) => {
  ev.preventDefault();
  if (!$("em-nome").value.trim()) return;
  const corpo = {
    nome: $("em-nome").value.trim(), razaoSocial: $("em-razao").value.trim() || null,
    cnpj: $("em-cnpj").value.replace(/\D/g, "") || null, cidade: $("em-cidade").value.trim() || null,
    uf: $("em-uf").value.trim() || null, ativa: $("em-ativa").checked,
    mensalidade: Number($("em-mensalidade").value || 0),
    diaVencimento: Number($("em-dia").value || 10),
    cobrancaDesde: $("em-desde").value ? `${$("em-desde").value}-01` : null,
    precoConsultaPlaca: Number($("em-consulta").value || 0),
    precoComandoVoz: Number($("em-voz").value || 0),
    observacaoCobranca: $("em-obs").value.trim() || null,
  };
  if (!(corpo.diaVencimento >= 1 && corpo.diaVencimento <= 28)) { $("janela-empresa").close(); return mostrarErro("O vencimento vai do dia 1 ao 28."); }
  const r = empresaEditando
    ? await api.requisitar("PUT", `/api/admin/lojas/${id}/empresas/${empresaEditando.id}`, corpo)
    : await api.post(`/api/admin/lojas/${id}/empresas`, corpo);
  $("janela-empresa").close();
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar a empresa."));
  mostrarSucesso(empresaEditando ? "Empresa atualizada." : "Empresa adicionada.");
  carregar();
});

document.querySelectorAll("dialog [data-fechar]").forEach((b) => b.addEventListener("click", () => b.closest("dialog").close()));

adminComum.iniciar("lojas").then((u) => {
  if (!u) return;
  if (!id) { window.location.replace("admin.html"); return; }
  carregar();
});
