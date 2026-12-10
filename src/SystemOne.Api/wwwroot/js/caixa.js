// =========================================================
// Financeiro › Caixa e bancos
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;
let contas = [];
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

function cartao(c) {
  return `
    <article class="conta-fin ${c.ativa ? "" : "conta-fin--inativa"}">
      <div class="conta-fin__topo">
        <span class="conta-fin__nome"><i class="bi bi-${c.tipo === "Caixa" ? "cash-stack" : "bank"} me-1" aria-hidden="true"></i>${esc(c.nome)}</span>
        ${layout.variasEmpresas() && !layout.empresaAtual() && c.empresaNome ? `<span class="etiqueta-empresa">${esc(c.empresaNome)}</span>` : ""}
        ${c.padrao ? '<span class="etiqueta etiqueta--disponivel">Padrão</span>' : ""}${c.ativa ? "" : '<span class="etiqueta etiqueta--cancelada">Inativa</span>'}
      </div>
      <div class="conta-fin__saldo ${c.saldo < 0 ? "conta-fin__saldo--negativo" : ""}">${din(c.saldo)}</div>
      <div class="small text-secondary">${formato.nomes.tipoConta[c.tipo]} · saldo inicial ${din(c.saldoInicial)} · ${c.movimentos} ${c.movimentos === 1 ? "movimento" : "movimentos"}</div>
      ${layout.pode("financeiro.lancar") ? `<div><button type="button" class="btn btn-link btn-sm p-0" data-editar="${c.id}">Editar</button></div>` : ""}
    </article>`;
}

async function carregar() {
  const r = await api.get("/api/financeiro/resumo");
  const rc = await api.get("/api/financeiro/contas");
  if (!r.ok || !rc.ok) return mostrarErro(api.mensagemDeErro(r.ok ? rc : r, "Não foi possível carregar."));
  contas = rc.dados;
  const s = r.dados;
  const n = (rotulo, valor, classe = "", link = "") =>
    `<div class="numero-fin ${classe}"><span>${rotulo}</span><strong>${din(valor)}</strong>${link}</div>`;
  $("numeros").innerHTML = [
    n("Saldo de todas as contas", s.saldoTotal, s.saldoTotal < 0 ? "numero-fin--alerta" : ""),
    n("A receber hoje", s.receberHoje),
    n("A pagar hoje", s.pagarHoje),
    n("A receber vencido", s.receberVencido, s.receberVencido > 0 ? "numero-fin--alerta" : "",
      s.receberVencido > 0 ? '<a class="small" href="financeiro.html?tipo=Receber">ver</a>' : ""),
    n("A pagar vencido", s.pagarVencido, s.pagarVencido > 0 ? "numero-fin--alerta" : "",
      s.pagarVencido > 0 ? '<a class="small" href="financeiro.html?tipo=Pagar">ver</a>' : ""),
    n("Próximos 7 dias", s.receber7Dias - s.pagar7Dias, "",
      `<span class="small text-secondary">entra ${din(s.receber7Dias)} · sai ${din(s.pagar7Dias)}</span>`),
  ].join("");
  $("contas").innerHTML = contas.length ? contas.map(cartao).join("")
    : '<div class="painel-vazio">Nenhuma conta ainda. Cadastre o caixa da loja e os bancos para começar a dar baixa nas contas.</div>';
}

function abrir(c = null) {
  editando = c;
  $("form").reset();
  $("janela-titulo").textContent = c ? `Editar ${c.nome}` : "Nova conta";
  $("campo-ativa").classList.toggle("d-none", !c);
  const empresas = layout.empresas();
  $("campo-empresa").hidden = empresas.length < 2 || !!c; // a empresa de um caixa já criado não muda
  $("empresa").innerHTML = empresas.map((e) => `<option value="${e.id}">${esc(e.nome)}</option>`).join("");
  $("empresa").value = c?.empresaId || layout.empresaAtual() || (empresas.find((e) => e.principal) || empresas[0])?.id || "";
  if (c) {
    $("nome").value = c.nome;
    $("tipo").value = c.tipo;
    campos.escreverMoeda($("saldo-inicial"), Math.abs(c.saldoInicial) || null);
    $("negativo").checked = c.saldoInicial < 0;
    $("padrao").checked = c.padrao;
    $("ativa").checked = c.ativa;
  } else {
    $("padrao").checked = !contas.some((x) => x.empresaId === $("empresa").value);
  }
  $("janela").showModal();
  $("nome").focus();
}

$("form").addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!$("nome").value.trim()) { $("nome").focus(); return mostrarErro("Informe o nome da conta."); }
  const saldo = (campos.lerMoeda($("saldo-inicial")) ?? 0) * ($("negativo").checked ? -1 : 1);
  const corpo = { nome: $("nome").value.trim(), tipo: $("tipo").value, saldoInicial: saldo, padrao: $("padrao").checked, ativa: editando ? $("ativa").checked : true,
    empresaId: editando ? editando.empresaId : ($("empresa").value || null) };
  const r = editando
    ? await api.requisitar("PUT", `/api/financeiro/contas/${editando.id}`, corpo)
    : await api.post("/api/financeiro/contas", corpo);
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar a conta."));
  $("janela").close();
  mostrarSucesso(editando ? "Conta atualizada." : "Conta criada.");
  carregar();
});

document.querySelector("#janela [data-fechar]").addEventListener("click", () => $("janela").close());
$("btn-nova").addEventListener("click", () => abrir());
$("contas").addEventListener("click", (e) => {
  const b = e.target.closest("[data-editar]");
  if (b) abrir(contas.find((c) => c.id === b.dataset.editar));
});

layout.iniciar().then(carregar);
