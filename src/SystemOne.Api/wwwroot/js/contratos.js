// =========================================================
// Configurações › Contratos (texto do contrato de venda)
// =========================================================
const $ = (id) => document.getElementById(id);
const form = $("form-modelo");
const lista = $("clausulas");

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

function itemClausula(texto = "") {
  const li = document.createElement("li");
  li.className = "clausula";
  li.innerHTML = `
    <div class="clausula__cabeca">
      <span class="clausula__numero"></span>
      <span class="clausula__acoes">
        <button type="button" class="btn-icone" data-mover="-1" title="Subir"><i class="bi bi-arrow-up" aria-hidden="true"></i></button>
        <button type="button" class="btn-icone" data-mover="1" title="Descer"><i class="bi bi-arrow-down" aria-hidden="true"></i></button>
        <button type="button" class="btn-icone" data-remover title="Remover"><i class="bi bi-trash" aria-hidden="true"></i></button>
      </span>
    </div>
    <textarea class="form-control" rows="3" maxlength="4000"></textarea>`;
  li.querySelector("textarea").value = texto;
  return li;
}

/** A caixa cresce com o texto, para a cláusula aparecer inteira. */
function ajustarAltura(t) { t.style.height = "auto"; t.style.height = `${t.scrollHeight + 2}px`; }
lista.addEventListener("input", (e) => { if (e.target.tagName === "TEXTAREA") ajustarAltura(e.target); });

function numerar() {
  [...lista.children].forEach((li, i) => {
    const n = `Cláusula ${i + 1}`;
    li.querySelector(".clausula__numero").textContent = n;
    li.querySelector("textarea").setAttribute("aria-label", n);
    li.querySelector("[data-mover='-1']").setAttribute("aria-label", `Subir ${n}`);
    li.querySelector("[data-mover='1']").setAttribute("aria-label", `Descer ${n}`);
    li.querySelector("[data-remover]").setAttribute("aria-label", `Remover ${n}`);
  });
}

function preencher(m) {
  $("titulo").value = m.titulo;
  $("abertura").value = m.abertura ?? "";
  $("fechamento").value = m.fechamento ?? "";
  $("testemunhas").checked = m.testemunhas;
  lista.replaceChildren(...m.clausulas.map(itemClausula));
  numerar();
  lista.querySelectorAll("textarea").forEach(ajustarAltura);
  $("situacao-modelo").textContent = m.padrao
    ? "Usando o texto padrão do sistema (baseado no contrato da Castelo)."
    : "Usando o texto personalizado da loja.";
  $("btn-padrao").disabled = m.padrao;
}

lista.addEventListener("click", (e) => {
  const li = e.target.closest(".clausula");
  if (!li) return;
  const mover = e.target.closest("[data-mover]");
  if (mover) {
    const alvo = mover.dataset.mover === "-1" ? li.previousElementSibling : li.nextElementSibling?.nextElementSibling;
    if (mover.dataset.mover === "-1" && !alvo) return;
    if (mover.dataset.mover === "1" && !li.nextElementSibling) return;
    lista.insertBefore(li, alvo ?? null);
    numerar();
    mover.focus();
  }
  if (e.target.closest("[data-remover]")) {
    if (li.querySelector("textarea").value.trim() && !confirm("Remover esta cláusula?")) return;
    li.remove();
    numerar();
  }
});

$("btn-nova-clausula").addEventListener("click", () => {
  const li = itemClausula();
  lista.append(li);
  numerar();
  li.querySelector("textarea").focus();
});

form.addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!$("titulo").value.trim()) { $("titulo").classList.add("is-invalid"); $("titulo").focus(); return mostrarErro("Informe o título do contrato."); }
  const clausulas = [...lista.querySelectorAll("textarea")].map((t) => t.value.trim()).filter(Boolean);
  if (!clausulas.length) return mostrarErro("O contrato precisa de pelo menos uma cláusula.");
  $("btn-salvar").disabled = true;
  const r = await api.requisitar("PUT", "/api/contratos/modelos/Venda", {
    titulo: $("titulo").value.trim(),
    abertura: $("abertura").value.trim() || null,
    clausulas,
    fechamento: $("fechamento").value.trim() || null,
    testemunhas: $("testemunhas").checked,
  });
  $("btn-salvar").disabled = false;
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível salvar o contrato."));
  preencher(r.dados);
  mostrarSucesso("Contrato salvo.");
});
$("titulo").addEventListener("input", () => $("titulo").classList.remove("is-invalid"));

$("btn-padrao").addEventListener("click", async () => {
  if (!confirm("Voltar ao texto padrão? As mudanças da loja no contrato de venda serão perdidas.")) return;
  const r = await api.requisitar("DELETE", "/api/contratos/modelos/Venda");
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível restaurar."));
  preencher(r.dados);
  mostrarSucesso("Texto padrão restaurado.");
});

layout.iniciar().then(async () => {
  const r = await api.get("/api/contratos/modelos/Venda");
  if (!r.ok) return mostrarErro(api.mensagemDeErro(r, "Não foi possível carregar o contrato."));
  preencher(r.dados);
});
