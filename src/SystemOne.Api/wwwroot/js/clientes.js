// =========================================================
// Listagem de clientes
// =========================================================
const campoBusca = document.getElementById("busca");
const corpo = document.getElementById("linhas");
const resumo = document.getElementById("resumo");
const paginacao = document.getElementById("paginacao");
let pagina = 1;

function linkWhatsapp(celular) {
  const n = String(celular ?? "").replace(/\D/g, "");
  if (n.length < 10) return "";
  return `<a href="https://wa.me/55${n}" target="_blank" rel="noopener" class="ms-1 link-whatsapp"
             aria-label="Abrir conversa no WhatsApp" data-ignorar-linha><i class="bi bi-whatsapp" aria-hidden="true"></i></a>`;
}

function linha(c) {
  const cidade = [c.cidade, c.uf].filter(Boolean).map(formato.escapar).join(" / ");
  return `
    <tr data-id="${c.id}" tabindex="0" role="link" aria-label="Abrir ${formato.escapar(c.nome)}">
      <td>
        <div class="fw-semibold">${formato.escapar(c.nome)}</div>
        <div class="small text-secondary d-md-none">${formato.documento(c.cpfCnpj) || ""}</div>
        ${c.tipoPessoa === "Juridica" ? '<div class="small text-secondary">Pessoa jurídica</div>' : ""}
      </td>
      <td class="d-none d-md-table-cell text-nowrap">${formato.documento(c.cpfCnpj) || '<span class="text-secondary">—</span>'}</td>
      <td class="text-nowrap">${c.celular ? formato.telefone(c.celular) + linkWhatsapp(c.celular) : '<span class="text-secondary">—</span>'}</td>
      <td class="d-none d-lg-table-cell">${cidade || '<span class="text-secondary">—</span>'}</td>
      <td class="d-none d-lg-table-cell">${formato.diaDe(c.criadoEm)}</td>
    </tr>`;
}

async function carregar() {
  const p = new URLSearchParams({ pagina });
  const busca = campoBusca.value.trim();
  if (busca) p.set("busca", busca);

  const r = await api.get(`/api/clientes?${p}`);
  if (!r.ok) {
    corpo.innerHTML = `<tr><td colspan="5" class="text-center text-danger py-5">
      ${formato.escapar(api.mensagemDeErro(r, "Não foi possível carregar os clientes."))}</td></tr>`;
    return;
  }

  const { itens, total, tamanhoPagina } = r.dados;
  resumo.innerHTML = `<div><strong>${total}</strong> ${total === 1 ? "cliente" : "clientes"}${busca ? " encontrados" : ""}</div>`;

  corpo.innerHTML = itens.length
    ? itens.map(linha).join("")
    : `<tr><td colspan="5" class="vazio">${busca
        ? "Nenhum cliente encontrado com essa busca."
        : layout.pode("clientes.editar") ? 'Nenhum cliente cadastrado ainda. <a href="cliente.html">Cadastre o primeiro</a>.' : "Nenhum cliente cadastrado ainda."}</td></tr>`;

  const paginas = Math.max(1, Math.ceil(total / tamanhoPagina));
  paginacao.hidden = paginas <= 1;
  document.getElementById("pagina-info").textContent = `Página ${pagina} de ${paginas}`;
  document.getElementById("btn-anterior").disabled = pagina <= 1;
  document.getElementById("btn-proxima").disabled = pagina >= paginas;
}

corpo.addEventListener("click", (e) => {
  if (e.target.closest("[data-ignorar-linha]")) return;
  const tr = e.target.closest("tr[data-id]");
  if (tr) window.location.href = `cliente.html?id=${tr.dataset.id}`;
});
corpo.addEventListener("keydown", (e) => {
  const tr = e.target.closest("tr[data-id]");
  if (tr && e.key === "Enter" && !e.target.closest("[data-ignorar-linha]")) window.location.href = `cliente.html?id=${tr.dataset.id}`;
});

let espera;
campoBusca.addEventListener("input", () => {
  clearTimeout(espera);
  espera = setTimeout(() => { pagina = 1; carregar(); }, 300);
});
document.getElementById("filtros").addEventListener("submit", (e) => { e.preventDefault(); pagina = 1; carregar(); });
document.getElementById("btn-anterior").addEventListener("click", () => { pagina--; carregar(); });
document.getElementById("btn-proxima").addEventListener("click", () => { pagina++; carregar(); });

layout.iniciar().then(carregar);
