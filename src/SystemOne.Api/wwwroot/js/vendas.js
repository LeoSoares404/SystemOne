// =========================================================
// Lista de negociações / vendas
// =========================================================
const campoBusca = document.getElementById("busca");
const campoSituacao = document.getElementById("filtro-situacao");
const corpo = document.getElementById("linhas");
const TITULOS = { abertas: "Negociações em andamento", concluidas: "Vendas concluídas", canceladas: "Vendas canceladas", todas: "Todas as vendas" };

const params = new URLSearchParams(location.search);
campoSituacao.value = TITULOS[params.get("situacao")] ? params.get("situacao") : "abertas";

const etiqueta = (s) => `<span class="etiqueta etiqueta--${s.toLowerCase()}">${formato.nomes.statusVenda[s]}</span>`;

function linha(v, verLucro) {
  const fechada = v.status === "Concluida" || v.status === "Cancelada";
  const extra = fechada
    ? formato.data(v.dataConclusao)
    : v.falta > 0 ? `<span class="valor-falta">${formato.dinheiro(v.falta)}</span>` : '<span class="valor-ok">Fechado</span>';
  return `
    <tr data-id="${v.id}" tabindex="0" role="link" aria-label="Abrir venda ${v.numero}">
      <td class="fw-semibold">${v.numero}</td>
      <td>
        <div class="fw-semibold">${formato.escapar(v.veiculo)}</div>
        <div class="small text-secondary">${v.placa ? formato.placa(v.placa) : "sem placa"}<span class="d-md-none"> · ${formato.escapar(v.cliente)}</span>${layout.variasEmpresas() && v.empresaNome ? ` · <span class="etiqueta-empresa">${formato.escapar(v.empresaNome)}</span>` : ""}</div>
      </td>
      <td class="d-none d-md-table-cell">${formato.escapar(v.cliente)}</td>
      <td class="d-none d-lg-table-cell">${v.vendedor ? formato.escapar(v.vendedor) : '<span class="text-secondary">—</span>'}</td>
      <td class="text-end text-nowrap">${formato.dinheiro(v.valorVenda)}</td>
      <td class="text-end text-nowrap d-none d-md-table-cell">${v.status === "Cancelada" ? "—" : extra}</td>
      <td class="text-end text-nowrap d-none d-lg-table-cell" ${verLucro ? "" : "hidden"}>${formato.dinheiro(v.lucro)}</td>
      <td class="d-none d-sm-table-cell">${etiqueta(v.status)}</td>
    </tr>`;
}

async function carregar() {
  const situacao = campoSituacao.value;
  document.getElementById("titulo").textContent = TITULOS[situacao];
  document.getElementById("col-coluna-extra").textContent = situacao === "abertas" ? "Falta" : situacao === "concluidas" ? "Entregue em" : "Falta / entrega";

  const p = new URLSearchParams({ situacao });
  const busca = campoBusca.value.trim();
  if (busca) p.set("busca", busca);
  history.replaceState(null, "", situacao === "abertas" ? "vendas.html" : `vendas.html?situacao=${situacao}`);

  const r = await api.get(`/api/vendas?${p}`);
  if (!r.ok) {
    corpo.innerHTML = `<tr><td colspan="8" class="text-center text-danger py-5">${formato.escapar(api.mensagemDeErro(r, "Não foi possível carregar as vendas."))}</td></tr>`;
    return;
  }

  const { itens } = r.dados;
  const verLucro = layout.pode("estoque.custos");
  document.getElementById("col-lucro").hidden = !verLucro;

  const total = itens.filter((v) => v.status !== "Cancelada").reduce((s, v) => s + v.valorVenda, 0);
  const lucro = itens.filter((v) => v.status !== "Cancelada" && v.lucro !== null).reduce((s, v) => s + v.lucro, 0);
  document.getElementById("resumo").innerHTML = `
    <div><strong>${itens.length}</strong> ${itens.length === 1 ? "venda" : "vendas"}</div>
    ${situacao !== "canceladas" && itens.length ? `<div>Somando <strong>${formato.dinheiro(total)}</strong></div>` : ""}
    ${verLucro && situacao !== "canceladas" && itens.length ? `<div>Lucro <strong>${formato.dinheiro(lucro)}</strong></div>` : ""}`;

  corpo.innerHTML = itens.length
    ? itens.map((v) => linha(v, verLucro)).join("")
    : `<tr><td colspan="8" class="vazio">${busca ? "Nenhuma venda encontrada com essa busca."
        : situacao === "abertas" && layout.pode("vendas.negociar")
          ? 'Nenhuma negociação em andamento. <a href="venda.html">Abrir uma negociação</a>.'
          : "Nada por aqui."}</td></tr>`;
}

const abrir = (tr) => { window.location.href = `venda.html?id=${tr.dataset.id}`; };
corpo.addEventListener("click", (e) => { const tr = e.target.closest("tr[data-id]"); if (tr) abrir(tr); });
corpo.addEventListener("keydown", (e) => { const tr = e.target.closest("tr[data-id]"); if (tr && e.key === "Enter") abrir(tr); });

let espera;
campoBusca.addEventListener("input", () => { clearTimeout(espera); espera = setTimeout(carregar, 300); });
campoSituacao.addEventListener("change", carregar);
document.getElementById("filtros").addEventListener("submit", (e) => { e.preventDefault(); carregar(); });

layout.iniciar().then(carregar);
