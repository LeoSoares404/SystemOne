// =========================================================
// Relatórios: vendas, comissões, estoque e custos, fluxo de caixa.
// Cada relatório vira um "modelo" (números do topo + colunas + linhas). O mesmo modelo
// desenha a tabela na tela, sai na impressão (PDF) e vira a planilha do Excel.
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;

const params = new URLSearchParams(location.search);
let tipo = params.get("tipo") || "vendas";
let modeloAtual = null;
let usuario = null;

function mostrarErro(texto) {
  $("alerta").textContent = texto;
  $("alerta").classList.toggle("d-none", !texto);
}

// ---------------------------------------------------------
// Período
// ---------------------------------------------------------
const iso = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
function atalho(qual) {
  const hoje = new Date(`${formato.hojeIso()}T12:00:00`);
  const y = hoje.getFullYear(), m = hoje.getMonth();
  const faixas = {
    mes: [new Date(y, m, 1), new Date(y, m + 1, 0)],
    anterior: [new Date(y, m - 1, 1), new Date(y, m, 0)],
    "3meses": [new Date(y, m - 2, 1), new Date(y, m + 1, 0)],
    ano: [new Date(y, 0, 1), new Date(y, 11, 31)],
  };
  const [de, ate] = faixas[qual];
  $("de").value = iso(de);
  $("ate").value = iso(ate);
  marcarAtalho(qual);
}
function marcarAtalho(qual) {
  document.querySelectorAll("[data-atalho]").forEach((b) => b.setAttribute("aria-pressed", String(b.dataset.atalho === qual)));
}

// ---------------------------------------------------------
// Os relatórios
// Coluna: { t: título, tipo: "texto"|"dinheiro"|"data"|"num"|"pct", alinhar?: "fim" }
// Linha: array de valores; ou { grupo: "Título" } (linha de seção); ou { total: true, valores: [...] }
// ---------------------------------------------------------
const RELATORIOS = {
  vendas: {
    titulo: "Vendas do período",
    periodo: true,
    url: (de, ate) => `/api/relatorios/vendas?de=${de}&ate=${ate}`,
    modelo(d) {
      const variasEmpresas = layout.variasEmpresas() && !layout.empresaAtual();
      const colunas = [
        { t: "Nº", tipo: "num" }, { t: "Data", tipo: "data" }, { t: "Veículo", tipo: "texto" }, { t: "Placa", tipo: "placa" },
        { t: "Cliente", tipo: "texto" }, { t: "Vendedor", tipo: "texto" }, { t: "Origem", tipo: "texto" },
        ...(variasEmpresas ? [{ t: "Empresa", tipo: "texto" }] : []),
        { t: "Valor", tipo: "dinheiro" }, { t: "Recebido", tipo: "dinheiro" },
        ...(d.comLucro ? [{ t: "Lucro", tipo: "dinheiro" }] : []),
      ];
      const linhas = d.linhas.map((l) => [
        l.numero, l.data, l.veiculo, l.placa, l.cliente, l.vendedor, l.origem,
        ...(variasEmpresas ? [l.empresa] : []),
        l.valorVenda, l.recebido, ...(d.comLucro ? [l.lucro] : []),
      ]);
      const vazias = colunas.length - (d.comLucro ? 3 : 2);
      linhas.push({ total: true, valores: ["Total", ...Array(vazias - 1).fill(""), d.total, d.linhas.reduce((s, l) => s + l.recebido, 0), ...(d.comLucro ? [d.lucroTotal] : [])] });
      return {
        numeros: [
          ["Carros vendidos", formato.numero(d.quantidade)],
          ["Total vendido", din(d.total)],
          ["Ticket médio", din(d.ticketMedio)],
          ...(d.comLucro ? [["Lucro", din(d.lucroTotal)]] : []),
        ],
        nota: d.comLucro ? "Lucro = venda − custo do carro − despesas da loja − comissão + retorno da financeira (sem impostos e despesas fixas)." : "",
        colunas, linhas, vazio: "Nenhuma venda concluída neste período.",
      };
    },
  },

  comissoes: {
    titulo: "Comissões",
    periodo: true,
    permissao: "funcionarios.salarios",
    url: (de, ate) => `/api/relatorios/comissoes?de=${de}&ate=${ate}`,
    modelo(d) {
      const colunas = [
        { t: "Venda", tipo: "num" }, { t: "Data", tipo: "data" }, { t: "Veículo", tipo: "texto" }, { t: "Placa", tipo: "placa" },
        { t: "Valor da venda", tipo: "dinheiro" }, { t: "Comissão", tipo: "dinheiro" }, { t: "Situação", tipo: "texto" },
      ];
      const linhas = [];
      d.vendedores.forEach((v) => {
        linhas.push({ grupo: `${v.vendedor} · ${v.vendas} ${v.vendas === 1 ? "venda" : "vendas"}` });
        v.linhas.forEach((l) => linhas.push([l.numero, l.data, l.veiculo, l.placa, l.valorVenda, l.comissao,
          l.paga ? `Paga${l.pagaEm ? ` em ${formato.data(l.pagaEm)}` : ""}` : "A pagar"]));
        linhas.push({ total: true, valores: [`Total ${v.vendedor}`, "", "", "", v.totalVendido, v.comissao, v.aPagar ? `A pagar ${din(v.aPagar)}` : "Tudo pago"] });
      });
      return {
        numeros: [["Comissões", din(d.total)], ["Já pagas", din(d.totalPago)], ["A pagar", din(d.totalAPagar)]],
        nota: "Comissão das vendas concluídas no período. \"Paga\" segue a conta da comissão em Contas a pagar.",
        colunas, linhas, vazio: "Nenhuma comissão neste período.",
      };
    },
  },

  estoque: {
    titulo: "Estoque e custos",
    periodo: false,
    url: () => "/api/relatorios/estoque",
    modelo(d) {
      const variasEmpresas = layout.variasEmpresas() || new Set(d.linhas.map((l) => l.empresa)).size > 1;
      const c = d.comCustos;
      const colunas = [
        { t: "Placa", tipo: "placa" }, { t: "Veículo", tipo: "texto" }, { t: "Ano", tipo: "texto" },
        ...(variasEmpresas ? [{ t: "Empresa", tipo: "texto" }] : []),
        { t: "Operação", tipo: "texto" }, { t: "Entrada", tipo: "data" }, { t: "Dias", tipo: "num" },
        ...(c ? [{ t: "Compra", tipo: "dinheiro" }, { t: "Despesas", tipo: "dinheiro" }, { t: "Custo", tipo: "dinheiro" }] : []),
        { t: "Preço", tipo: "dinheiro" }, { t: "FIPE", tipo: "dinheiro" },
        ...(c ? [{ t: "Lucro previsto", tipo: "dinheiro" }] : []),
      ];
      const linhas = d.linhas.map((l) => [
        l.placa, `${l.marca} ${l.modelo}${l.status === "Reservado" ? " (em negociação)" : ""}`, l.ano,
        ...(variasEmpresas ? [l.empresa] : []),
        formato.nomes.operacao[l.operacao] ?? l.operacao, l.entrada, l.dias,
        ...(c ? [l.precoCompra, l.despesasLoja, l.custo] : []),
        l.precoVenda, l.fipe, ...(c ? [l.lucroPrevisto] : []),
      ]);
      const antesDinheiro = colunas.findIndex((x) => x.tipo === "dinheiro");
      linhas.push({
        total: true,
        valores: ["Total", ...Array(antesDinheiro - 1).fill(""),
          ...(c ? [d.linhas.reduce((s, l) => s + (l.precoCompra ?? 0), 0), d.linhas.reduce((s, l) => s + l.despesasLoja, 0), d.totalCusto] : []),
          d.totalAnunciado, d.linhas.reduce((s, l) => s + (l.fipe ?? 0), 0), ...(c ? [d.lucroPrevistoTotal] : [])],
      });
      return {
        numeros: [
          ["Carros no pátio", formato.numero(d.quantidade)],
          ["Valor anunciado", din(d.totalAnunciado)],
          ...(c ? [["Custo total", din(d.totalCusto)], ["Lucro previsto", din(d.lucroPrevistoTotal)]] : []),
          ["Parados há mais de 60 dias", formato.numero(d.parados60)],
          ["Média no pátio", `${formato.numero(d.diasMedio)} dias`],
        ],
        nota: c ? "Custo = compra + despesas pagas pela loja. Consignado não tem compra: o lucro previsto é a comissão da loja menos as despesas." : "",
        colunas, linhas, vazio: "Nenhum carro no pátio.",
        subtitulo: `Posição em ${formato.data(d.data)}${variasEmpresas ? " · todas as empresas" : ""}`,
      };
    },
  },

  fluxo: {
    titulo: "Fluxo de caixa",
    periodo: true,
    url: (de, ate) => `/api/relatorios/fluxo?de=${de}&ate=${ate}`,
    modelo(d) {
      const nomeMes = (m) => {
        const [y, mm] = m.split("-");
        return new Date(Number(y), Number(mm) - 1, 1).toLocaleDateString("pt-BR", { month: "short", year: "2-digit" }).replace(". de ", "/").replace(".", "");
      };
      const colunas = [{ t: "", tipo: "texto" }, ...d.meses.map((m) => ({ t: nomeMes(m), tipo: "dinheiro" })), { t: "Total", tipo: "dinheiro" }];
      const secao = (titulo, itens, totais, total) => {
        const ls = [{ grupo: titulo }];
        let grupoAtual = null;
        itens.forEach((l) => {
          if (l.grupo !== grupoAtual) { grupoAtual = l.grupo; ls.push({ subgrupo: l.grupo }); }
          ls.push([formato.nomes.categoriaLancamento[l.categoria] ?? l.categoria, ...l.meses, l.total]);
        });
        ls.push({ total: true, valores: [`Total de ${titulo.toLowerCase()}`, ...totais, total] });
        return ls;
      };
      const linhas = [
        ...secao("Entradas", d.entradas, d.totalEntradas, d.somaEntradas),
        ...secao("Saídas", d.saidas, d.totalSaidas, d.somaSaidas),
        { total: true, destaque: true, valores: ["Resultado do mês", ...d.resultado, d.somaResultado] },
        { total: true, valores: ["Acumulado", ...d.acumulado, d.somaResultado] },
      ];
      return {
        numeros: [["Entrou", din(d.somaEntradas)], ["Saiu", din(d.somaSaidas)], ["Resultado", din(d.somaResultado)]],
        nota: "Regime de caixa: o que foi de fato pago e recebido, pela data do pagamento. Não substitui o resultado do contador.",
        colunas, linhas,
        vazio: d.entradas.length || d.saidas.length ? null : "Nenhum pagamento ou recebimento neste período.",
        subtitulo: `${formato.data(d.de)} a ${formato.data(d.ate)}`,
      };
    },
  },
};

// ---------------------------------------------------------
// Desenhar
// ---------------------------------------------------------
function celula(valor, col) {
  if (valor === null || valor === undefined || valor === "") return "—";
  if (typeof valor === "string" && col.tipo !== "texto" && col.tipo !== "placa" && isNaN(Number(valor)) && !/^\d{4}-\d{2}-\d{2}$/.test(valor)) return esc(valor);
  switch (col.tipo) {
    case "dinheiro": return din(valor);
    case "num": return formato.numero(valor);
    case "data": return formato.data(valor);
    case "placa": return `<span class="rel-placa">${esc(formato.placa(valor))}</span>`;
    default: return esc(valor);
  }
}
const alinhaFim = (col) => col.tipo === "dinheiro" || col.tipo === "num";

function desenhar(m) {
  $("rel-numeros").innerHTML = m.numeros.map(([r, v]) =>
    `<div class="numero-fin"><span class="numero-fin__rotulo">${esc(r)}</span><strong>${v}</strong></div>`).join("");
  $("rel-nota").textContent = m.nota || "";
  if (m.vazio && !m.linhas.some(Array.isArray)) {
    $("rel-tabela").innerHTML = `<p class="vazio">${esc(m.vazio)}</p>`;
    return;
  }
  const n = m.colunas.length;
  const cab = m.colunas.map((c) => `<th scope="col" class="${alinhaFim(c) ? "text-end" : ""}">${esc(c.t)}</th>`).join("");
  const corpo = m.linhas.map((l) => {
    if (l.grupo) return `<tr class="rel-grupo"><th colspan="${n}" scope="rowgroup">${esc(l.grupo)}</th></tr>`;
    if (l.subgrupo) return `<tr class="rel-subgrupo"><td colspan="${n}">${esc(l.subgrupo)}</td></tr>`;
    const valores = l.total ? l.valores : l;
    const tds = valores.map((v, i) => {
      const col = m.colunas[i];
      const negativo = col.tipo === "dinheiro" && typeof v === "number" && v < 0;
      const conteudo = l.total && (i === 0 || v === "") ? esc(v) : celula(v, col);
      const fim = alinhaFim(col) && !(l.total && i === 0);
      return `<td class="${fim ? "text-end text-nowrap" : ""}${l.total && i === 0 ? " text-nowrap" : ""}${negativo ? " valor-falta" : ""}">${conteudo}</td>`;
    }).join("");
    return `<tr class="${l.total ? `rel-total${l.destaque ? " rel-total--destaque" : ""}` : ""}">${tds}</tr>`;
  }).join("");
  $("rel-tabela").innerHTML = `<table class="table tabela-relatorio mb-0"><thead><tr>${cab}</tr></thead><tbody>${corpo}</tbody></table>`;
}

function textoEmpresa() {
  const lista = layout.empresas();
  if (lista.length < 2 || tipo === "estoque") return "";
  const atual = layout.empresaAtual();
  return atual ? (lista.find((e) => e.id === atual)?.nome ?? "") : "Todas as empresas";
}

async function carregar() {
  const def = RELATORIOS[tipo];
  mostrarErro("");
  $("datas").hidden = !def.periodo;
  $("atalhos").hidden = !def.periodo;
  if (def.periodo && (!$("de").value || !$("ate").value)) atalho(tipo === "fluxo" ? "ano" : "mes");

  $("rel-titulo").textContent = def.titulo;
  $("rel-loja").textContent = usuario.lojaNome;
  $("rel-gerado").textContent = `Gerado em ${new Date().toLocaleString("pt-BR", { dateStyle: "short", timeStyle: "short" })} por ${usuario.nome}`;
  $("rel-tabela").innerHTML = '<p class="text-secondary">Carregando…</p>';
  document.title = `${def.titulo} · Relatórios · Origin Systems`;

  const r = await api.get(def.url($("de").value, $("ate").value));
  if (!r.ok) {
    modeloAtual = null;
    $("rel-numeros").innerHTML = "";
    $("rel-tabela").innerHTML = "";
    return mostrarErro(api.mensagemDeErro(r, "Não foi possível gerar o relatório."));
  }
  modeloAtual = def.modelo(r.dados);
  const periodo = def.periodo ? `${formato.data($("de").value)} a ${formato.data($("ate").value)}` : "";
  $("rel-sub").textContent = [modeloAtual.subtitulo || periodo, textoEmpresa()].filter(Boolean).join(" · ");
  desenhar(modeloAtual);
}

function desenharAbas() {
  $("abas").innerHTML = Object.entries(RELATORIOS)
    .filter(([, d]) => !d.permissao || layout.pode(d.permissao))
    .map(([chave, d]) => `<a class="periodo" href="relatorios.html?tipo=${chave}" ${chave === tipo ? 'aria-current="page"' : ""}>${d.titulo}</a>`)
    .join("");
}

// ---------------------------------------------------------
// Excel (SheetJS, carregado só quando precisa)
// ---------------------------------------------------------
function carregarSheetJs() {
  if (window.XLSX) return Promise.resolve();
  return new Promise((ok, falha) => {
    const s = document.createElement("script");
    s.src = "https://cdn.jsdelivr.net/npm/xlsx@0.18.5/dist/xlsx.full.min.js";
    s.onload = ok;
    s.onerror = () => falha(new Error("sem conexão"));
    document.head.appendChild(s);
  });
}

function valorExcel(v, col) {
  if (v === null || v === undefined || v === "") return "";
  if (col.tipo === "data" && /^\d{4}-\d{2}-\d{2}$/.test(v)) return new Date(`${v}T12:00:00`);
  if (col.tipo === "placa") return formato.placa(v);
  return v;
}

async function baixarExcel() {
  if (!modeloAtual) return;
  try { await carregarSheetJs(); } catch { return mostrarErro("Não foi possível abrir o gerador de Excel. Confira a internet e tente de novo."); }
  const m = modeloAtual;
  const def = RELATORIOS[tipo];
  const linhas = [
    [`${usuario.lojaNome} · ${def.titulo}`],
    [$("rel-sub").textContent],
    [],
    m.colunas.map((c) => c.t),
  ];
  m.linhas.forEach((l) => {
    if (l.grupo) linhas.push([l.grupo]);
    else if (l.subgrupo) linhas.push([`  ${l.subgrupo}`]);
    else linhas.push((l.total ? l.valores : l).map((v, i) => (i === 0 && l.total ? v : valorExcel(v, m.colunas[i]))));
  });
  const planilha = XLSX.utils.aoa_to_sheet(linhas, { cellDates: true });
  // Formatos: dinheiro em R$ e datas dd/mm/aaaa
  const inicio = 4;
  for (let r = inicio; r < linhas.length; r++) {
    m.colunas.forEach((c, i) => {
      const cel = planilha[XLSX.utils.encode_cell({ r, c: i })];
      if (!cel) return;
      if (c.tipo === "dinheiro" && cel.t === "n") cel.z = '"R$" #,##0.00;[Red]-"R$" #,##0.00';
      if (c.tipo === "data" && cel.t === "d") cel.z = "dd/mm/yyyy";
    });
  }
  planilha["!cols"] = m.colunas.map((c) => ({ wch: c.tipo === "texto" ? 28 : c.tipo === "dinheiro" ? 15 : 12 }));
  const livro = XLSX.utils.book_new();
  XLSX.utils.book_append_sheet(livro, planilha, def.titulo.slice(0, 31));
  const sufixo = def.periodo ? `-${$("de").value}-a-${$("ate").value}` : `-${formato.hojeIso()}`;
  XLSX.writeFile(livro, `${tipo}${sufixo}.xlsx`);
}

// ---------------------------------------------------------
// Eventos e início
// ---------------------------------------------------------
document.querySelectorAll("[data-atalho]").forEach((b) => b.addEventListener("click", () => { atalho(b.dataset.atalho); carregar(); }));
["de", "ate"].forEach((id) => $(id).addEventListener("change", () => { marcarAtalho(null); carregar(); }));
$("filtros").addEventListener("submit", (e) => { e.preventDefault(); carregar(); });
$("btn-imprimir").addEventListener("click", () => window.print());
$("btn-excel").addEventListener("click", baixarExcel);

layout.iniciar().then((u) => {
  usuario = u;
  if (!RELATORIOS[tipo] || (RELATORIOS[tipo].permissao && !layout.pode(RELATORIOS[tipo].permissao))) tipo = "vendas";
  desenharAbas();
  carregar();
});
