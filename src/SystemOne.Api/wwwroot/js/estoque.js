// =========================================================
// Listagem do estoque
// =========================================================
const campoBusca = document.getElementById("busca");
const campoSituacao = document.getElementById("filtro-situacao");
const campoOperacao = document.getElementById("filtro-operacao");
const corpo = document.getElementById("linhas");
const resumo = document.getElementById("resumo");

const DIAS_ALERTA = 90; // carro parado há mais tempo que isso ganha destaque

function montarUrl() {
  const p = new URLSearchParams();
  const busca = campoBusca.value.trim();
  if (busca) p.set("busca", busca);

  const situacao = campoSituacao.value;
  if (situacao === "todos") p.set("todos", "true");
  else if (situacao) p.set("status", situacao);

  if (campoOperacao.value) p.set("operacao", campoOperacao.value);
  return `/api/veiculos?${p}`;
}

function etiquetaStatus(status) {
  return `<span class="etiqueta etiqueta--${status.toLowerCase()}">${formato.nomes.status[status]}</span>`;
}

/** FIPE e quanto o anunciado está acima/abaixo dela. */
function celulaFipe(v) {
  if (!v.valorFipe) return '<span class="text-secondary">—</span>';
  if (!v.precoVenda) return formato.dinheiro(v.valorFipe);
  const pct = Math.round(((v.precoVenda - v.valorFipe) / v.valorFipe) * 1000) / 10;
  const texto = pct === 0 ? "igual à FIPE" : `${formato.percentual(Math.abs(pct))} ${pct > 0 ? "acima" : "abaixo"}`;
  return `${formato.dinheiro(v.valorFipe)}<div class="small text-secondary">${texto}</div>`;
}

/** Preço para ganhar a margem da loja; avisa se o anunciado está abaixo dele. */
function celulaSugerido(v) {
  if (v.precoSugerido == null) {
    return `<span class="text-secondary" title="${v.operacao === "Consignado" ? "Consignado: o preço é combinado com o dono" : "Informe o preço de compra"}">—</span>`;
  }
  const abaixo = v.precoVenda != null && v.precoVenda < v.precoSugerido;
  return `${formato.dinheiro(v.precoSugerido)}${abaixo
    ? `<div class="small valor-falta">${formato.dinheiro(v.precoSugerido - v.precoVenda)} abaixo</div>`
    : v.precoVenda != null ? '<div class="small text-secondary">margem ok</div>' : ""}`;
}

function linha(v) {
  const alerta = v.diasEmEstoque >= DIAS_ALERTA && (v.status === "Disponivel" || v.status === "Reservado");
  const detalhes = [v.anoFormatado, v.cor, v.km != null ? `${formato.numero(v.km)} km` : null]
    .filter(Boolean).map(formato.escapar).join(" · ") +
    (v.operacao === "Consignado" ? ' · <span class="etiqueta etiqueta--consignado">consignado</span>' : "");
  const lucro = v.lucroPrevisto == null ? "—"
    : `<span class="${v.lucroPrevisto < 0 ? "text-danger" : ""}">${formato.dinheiro(v.lucroPrevisto)}</span>`;

  return `
    <tr data-id="${v.id}" tabindex="0" role="link" aria-label="Abrir ${formato.escapar(v.modelo)}">
      <td class="d-none d-sm-table-cell">${v.placa ? `<span class="placa-chip">${formato.placa(v.placa)}</span>` : '<span class="text-secondary">sem placa</span>'}</td>
      <td class="d-none d-md-table-cell col-empresa"><span class="etiqueta-empresa">${formato.escapar(v.empresaNome || "—")}</span></td>
      <td class="d-none d-lg-table-cell fabricante">${formato.escapar(v.marca)}</td>
      <td>
        <div class="d-sm-none d-flex gap-2 align-items-center mb-1">
          ${v.placa ? `<span class="placa-chip">${formato.placa(v.placa)}</span>` : ""}${etiquetaStatus(v.status)}
        </div>
        <div class="fw-semibold"><span class="d-lg-none">${formato.escapar(v.marca)} </span>${formato.escapar(v.modelo)}</div>
        <div class="small text-secondary">${detalhes}</div>
      </td>
      <td class="text-end text-nowrap d-none d-lg-table-cell ${alerta ? "dias-alerta" : ""}"
          ${alerta ? `title="Parado há mais de ${DIAS_ALERTA} dias"` : ""}>
        ${v.diasEmEstoque} ${v.diasEmEstoque === 1 ? "dia" : "dias"}
      </td>
      <td class="text-end text-nowrap fw-semibold">${formato.dinheiro(v.precoVenda)}</td>
      <td class="text-end text-nowrap d-none d-md-table-cell">${celulaFipe(v)}</td>
      ${layout.pode("estoque.custos") ? `<td class="text-end text-nowrap d-none d-lg-table-cell">${celulaSugerido(v)}</td>` : ""}
      ${layout.pode("estoque.custos") ? `<td class="text-end text-nowrap d-none d-xl-table-cell">${lucro}</td>` : ""}
      <td class="d-none d-sm-table-cell">${etiquetaStatus(v.status)}</td>
    </tr>`;
}

async function carregar() {
  const r = await api.get(montarUrl());
  if (!r.ok) {
    corpo.innerHTML = `<tr><td colspan="10" class="text-center text-danger py-5">
      ${formato.escapar(api.mensagemDeErro(r, "Não foi possível carregar o estoque."))}</td></tr>`;
    resumo.textContent = "";
    return;
  }

  const { itens, quantidade, somaPrecoVenda, somaCusto, margemDesejadaPercentual } = r.dados;
  // Estoque compartilhado entre empresas (CNPJ): coluna "Loja" quando há mais de uma
  const variasEmpresas = layout.variasEmpresas() || new Set(itens.map((v) => v.empresaNome)).size > 1;
  document.getElementById("tabela-estoque").classList.toggle("com-empresa", variasEmpresas);
  if (margemDesejadaPercentual != null) {
    const $col = document.getElementById("col-sugerido");
    $col.textContent = `Sugerido (${formato.percentual(margemDesejadaPercentual)})`;
    $col.title = "Custo do carro + a margem que a loja quer ganhar (Configurações › Dados da loja)";
  }

  resumo.innerHTML = `
    <div><strong>${quantidade}</strong> ${quantidade === 1 ? "veículo" : "veículos"}</div>
    <div>Valor anunciado <strong>${formato.dinheiro(somaPrecoVenda)}</strong></div>
    ${somaCusto != null ? `<div>Custo <strong>${formato.dinheiro(somaCusto)}</strong></div>` : ""}`;

  if (itens.length === 0) {
    const filtrando = campoBusca.value.trim() || campoSituacao.value || campoOperacao.value;
    corpo.innerHTML = `<tr><td colspan="10" class="vazio">
      ${filtrando
        ? "Nenhum veículo encontrado com esses filtros."
        : layout.pode("estoque.editar") ? 'O estoque está vazio. <a href="veiculo.html">Cadastre o primeiro veículo</a>.' : "O estoque está vazio."}
    </td></tr>`;
    return;
  }

  corpo.innerHTML = itens.map(linha).join("");
}

// Abrir o veículo ao clicar (ou Enter) na linha
corpo.addEventListener("click", (e) => {
  const tr = e.target.closest("tr[data-id]");
  if (tr) window.location.href = `veiculo.html?id=${tr.dataset.id}`;
});
corpo.addEventListener("keydown", (e) => {
  const tr = e.target.closest("tr[data-id]");
  if (tr && e.key === "Enter") window.location.href = `veiculo.html?id=${tr.dataset.id}`;
});

// Filtros: busca espera a pessoa parar de digitar
let espera;
campoBusca.addEventListener("input", () => {
  clearTimeout(espera);
  espera = setTimeout(carregar, 300);
});
campoSituacao.addEventListener("change", carregar);
campoOperacao.addEventListener("change", carregar);
document.getElementById("filtros").addEventListener("submit", (e) => { e.preventDefault(); carregar(); });

// Link do menu "Vendidos" (estoque.html?situacao=Vendido) já abre com o filtro certo
const situacaoNaUrl = new URLSearchParams(location.search).get("situacao");
if (situacaoNaUrl && [...campoSituacao.options].some((o) => o.value === situacaoNaUrl)) {
  campoSituacao.value = situacaoNaUrl;
}
campoSituacao.addEventListener("change", () => {
  // Mantém o endereço igual ao filtro (o menu marca o item certo e dá pra compartilhar o link)
  const url = campoSituacao.value ? `?situacao=${campoSituacao.value}` : location.pathname.split("/").pop();
  history.replaceState(null, "", url);
  layout.atualizarMenu();
});

layout.iniciar().then(carregar);
