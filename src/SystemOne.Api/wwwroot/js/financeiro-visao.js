// =========================================================
// Financeiro › Visão geral (dashboard do caixa)
// Entradas = azul, saídas = laranja (par validado para daltonismo).
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;
const MESES = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];
const MESES_LONGOS = ["janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"];
const COR_ENTRADA = "#2f55b8";
const COR_SAIDA = "#d0762a";

let meses = 6;

/** R$ compacto para eixos e rótulos: 12,5 mil · 1,2 mi */
function compacto(v) {
  const a = Math.abs(v), s = v < 0 ? "−" : "";
  if (a >= 1_000_000) return `${s}${(a / 1_000_000).toLocaleString("pt-BR", { maximumFractionDigits: 1 })} mi`;
  if (a >= 1_000) return `${s}${(a / 1_000).toLocaleString("pt-BR", { maximumFractionDigits: 1 })} mil`;
  return `${s}${Math.round(a)}`;
}

function variacao(atual, anterior, quandoSobeEhBom) {
  if (!anterior) return '<span class="numero-fin__detalhe">sem período anterior para comparar</span>';
  const pct = Math.round(((atual - anterior) / Math.abs(anterior)) * 1000) / 10;
  if (pct === 0) return '<span class="numero-fin__detalhe">igual ao período anterior</span>';
  const bom = (pct > 0) === quandoSobeEhBom;
  return `<span class="numero-fin__detalhe ${bom ? "valor-ok" : "valor-falta"}">
    <i class="bi bi-arrow-${pct > 0 ? "up" : "down"}" aria-hidden="true"></i>
    ${formato.percentual(Math.abs(pct))} ${pct > 0 ? "a mais" : "a menos"} que o período anterior</span>`;
}

function numero(rotulo, valor, detalhe = "", classe = "") {
  return `<div class="numero-fin ${classe}"><span class="numero-fin__rotulo">${rotulo}</span><strong>${valor}</strong>${detalhe}</div>`;
}

// ---------------------------------------------------------
// Entradas × saídas por mês (colunas agrupadas)
// ---------------------------------------------------------
function grafMeses(lista) {
  const max = Math.max(1, ...lista.flatMap((m) => [m.entradas, m.saidas]));
  const colunas = lista.map((m) => {
    const [ano, mes] = m.mes.split("-").map(Number);
    const h = (v) => (v === 0 ? 0 : Math.max(2, Math.round((v / max) * 100)));
    const dica = `${MESES_LONGOS[mes - 1]} de ${ano}: entrou ${din(m.entradas)}, saiu ${din(m.saidas)}, resultado ${din(m.entradas - m.saidas)}`;
    return `
      <div class="grupo" tabindex="0" aria-label="${dica}" data-dica="${dica}">
        <div class="grupo__barras">
          <span class="grupo__barra" style="height:${h(m.entradas)}%;background:${COR_ENTRADA}"></span>
          <span class="grupo__barra" style="height:${h(m.saidas)}%;background:${COR_SAIDA}"></span>
        </div>
        <span class="grupo__mes">${MESES[mes - 1]}${lista.length > 6 ? "" : `/${String(ano).slice(2)}`}</span>
      </div>`;
  }).join("");
  return `
    <div class="legenda">
      <span><i class="legenda__cor" style="background:${COR_ENTRADA}"></i>Entradas</span>
      <span><i class="legenda__cor" style="background:${COR_SAIDA}"></i>Saídas</span>
    </div>
    <div class="grupos" style="grid-template-columns:repeat(${lista.length},1fr)">${colunas}</div>`;
}

// ---------------------------------------------------------
// Por categoria (barras ordenadas, um tom)
// ---------------------------------------------------------
function grafCategorias(lista, cor, vazio) {
  if (!lista.length) return `<p class="text-secondary small mb-0">${vazio}</p>`;
  const total = lista.reduce((s, c) => s + c.valor, 0);
  const max = lista[0].valor;
  // Mais de 7 categorias: o resto vira "Outras"
  const mostrar = lista.length > 7
    ? [...lista.slice(0, 6), { categoria: null, valor: lista.slice(6).reduce((s, c) => s + c.valor, 0) }]
    : lista;
  return `<ul class="barras">${mostrar.map((c) => `
    <li class="barras__linha barras__linha--valor">
      <span class="barras__nome">${c.categoria ? formato.nomes.categoriaLancamento[c.categoria] : "Outras"}</span>
      <span class="barras__trilho"><span class="barras__barra" style="width:${Math.round((c.valor / max) * 100)}%;background:${cor}"></span></span>
      <span class="barras__valor">${compacto(c.valor)}<small>${Math.round((c.valor / total) * 100)}%</small></span>
    </li>`).join("")}</ul>`;
}

// ---------------------------------------------------------
// Saldo previsto (linha, SVG)
// ---------------------------------------------------------
function grafPrevisao(dias, largura) {
  // Desenha na largura real do cartão: o texto fica do tamanho certo em qualquer tela
  const W = Math.max(320, Math.round(largura)), H = 220, esq = 64, dir = 16, topo = 16, base = 28;
  const saldos = dias.map((d) => d.saldo);
  let min = Math.min(0, ...saldos), max = Math.max(...saldos);
  if (max === min) max = min + 1;
  const folga = (max - min) * 0.1;
  min -= min < 0 ? folga : 0; max += folga;
  const x = (i) => esq + (i / (dias.length - 1)) * (W - esq - dir);
  const y = (v) => topo + (1 - (v - min) / (max - min)) * (H - topo - base);

  const ticks = [0, 1, 2, 3].map((i) => min + ((max - min) * i) / 3);
  const grade = ticks.map((t) => `
    <line x1="${esq}" x2="${W - dir}" y1="${y(t)}" y2="${y(t)}" class="grade"/>
    <text x="${esq - 8}" y="${y(t)}" class="eixo" text-anchor="end" dominant-baseline="central">${compacto(t)}</text>`).join("");
  const zero = min < 0 ? `<line x1="${esq}" x2="${W - dir}" y1="${y(0)}" y2="${y(0)}" class="zero"/>` : "";
  const rotulosX = [0, 10, 20, 30].filter((i) => i < dias.length).map((i) => {
    const [, m, d] = dias[i].data.split("-");
    return `<text x="${x(i)}" y="${H - 8}" class="eixo" text-anchor="${i === 0 ? "start" : i === 30 ? "end" : "middle"}">${i === 0 ? "hoje" : `${d}/${m}`}</text>`;
  }).join("");
  // Degraus: o saldo fica parado e só muda no dia em que algo vence
  const caminho = dias.map((d, i) => i === 0
    ? `M${x(0).toFixed(1)},${y(d.saldo).toFixed(1)}`
    : `H${x(i).toFixed(1)} V${y(d.saldo).toFixed(1)}`).join(" ");
  const pontos = dias.map((d, i) => (d.entra || d.sai)
    ? `<circle cx="${x(i)}" cy="${y(d.saldo)}" r="4" fill="${COR_ENTRADA}" stroke="#fff" stroke-width="2"/>` : "").join("");

  // Menor saldo do período: é o ponto que importa
  const iMin = saldos.indexOf(Math.min(...saldos));
  const [, mm, dd] = dias[iMin].data.split("-");
  const final = dias[dias.length - 1].saldo;

  return `
    <div class="previsao">
      <svg viewBox="0 0 ${W} ${H}" data-largura="${W}" role="img" aria-label="Saldo previsto: hoje ${din(saldos[0])}, menor ${din(saldos[iMin])} em ${dd}/${mm}, em 30 dias ${din(final)}">
        ${grade}${zero}
        <path d="${caminho}" fill="none" stroke="${COR_ENTRADA}" stroke-width="2" stroke-linejoin="round"/>
        ${pontos}
        <line class="cursor" id="cursor" x1="0" x2="0" y1="${topo}" y2="${H - base}" visibility="hidden"/>
        ${rotulosX}
        <rect x="${esq}" y="${topo}" width="${W - esq - dir}" height="${H - topo - base}" fill="transparent" id="area-previsao"/>
      </svg>
      <div class="previsao__dica" id="dica-previsao" hidden></div>
    </div>
    <p class="small mb-0 mt-2">
      Menor saldo: <strong class="${saldos[iMin] < 0 ? "valor-falta" : ""}">${din(saldos[iMin])}</strong> em ${dd}/${mm}
      · em 30 dias: <strong class="${final < 0 ? "valor-falta" : ""}">${din(final)}</strong>
    </p>`;
}

function ligarPrevisao(dias) {
  const area = $("area-previsao");
  if (!area) return;
  const svg = area.ownerSVGElement, dica = $("dica-previsao"), cursor = $("cursor");
  const W = Number(svg.dataset.largura), esq = 64, dir = 16;
  area.addEventListener("mousemove", (e) => {
    const r = svg.getBoundingClientRect();
    const px = ((e.clientX - r.left) / r.width) * W;
    const i = Math.max(0, Math.min(dias.length - 1, Math.round(((px - esq) / (W - esq - dir)) * (dias.length - 1))));
    const d = dias[i];
    const cx = esq + (i / (dias.length - 1)) * (W - esq - dir);
    cursor.setAttribute("x1", cx); cursor.setAttribute("x2", cx); cursor.setAttribute("visibility", "visible");
    const [, m, dd] = d.data.split("-");
    dica.innerHTML = `<strong>${i === 0 ? "Hoje" : `${dd}/${m}`}</strong> · saldo ${din(d.saldo)}` +
      (d.entra ? `<br>entra ${din(d.entra)}` : "") + (d.sai ? `<br>sai ${din(d.sai)}` : "");
    dica.hidden = false;
    dica.style.left = `${(cx / W) * 100}%`;
  });
  area.addEventListener("mouseleave", () => { dica.hidden = true; cursor.setAttribute("visibility", "hidden"); });
}

// ---------------------------------------------------------
// Monta a tela
// ---------------------------------------------------------
async function carregar() {
  function desenharPrevisao(dias) {
  const caixa = $("caixa-previsao");
  if (!caixa) return;
  caixa.innerHTML = grafPrevisao(dias, caixa.clientWidth);
  ligarPrevisao(dias);
}
let ultimaPrevisao = null, esperaResize;
window.addEventListener("resize", () => {
  clearTimeout(esperaResize);
  esperaResize = setTimeout(() => ultimaPrevisao && desenharPrevisao(ultimaPrevisao), 150);
});

document.querySelectorAll(".periodo").forEach((b) => b.setAttribute("aria-pressed", String(Number(b.dataset.meses) === meses)));
  const r = await api.get(`/api/financeiro/visao-geral?meses=${meses}`);
  if (!r.ok) {
    $("alerta").textContent = api.mensagemDeErro(r, "Não foi possível carregar a visão geral.");
    $("alerta").classList.remove("d-none");
    return;
  }
  const v = r.dados;
  const resultado = v.entradas - v.saidas;
  const resultadoAnterior = v.entradasAnterior - v.saidasAnterior;
  const margem = v.entradas ? Math.round((resultado / v.entradas) * 1000) / 10 : null;
  $("texto-periodo").textContent = `${formato.data(v.de)} até hoje, comparando com os ${meses === 1 ? "mesmos dias do mês anterior" : `${meses} meses antes`}.`;

  const vencidos = v.receberVencido + v.pagarVencido;
  $("visao").innerHTML = `
    <div class="numeros-fin">
      ${numero("Saldo em caixa e bancos", din(v.saldoAtual),
        `<span class="numero-fin__detalhe">${v.contasAtivas} ${v.contasAtivas === 1 ? "conta" : "contas"} · <a href="caixa.html">ver</a></span>`,
        v.saldoAtual < 0 ? "numero-fin--alerta" : "")}
      ${numero("Entrou", din(v.entradas), variacao(v.entradas, v.entradasAnterior, true))}
      ${numero("Saiu", din(v.saidas), variacao(v.saidas, v.saidasAnterior, false))}
      ${numero("Resultado", din(resultado), variacao(resultado, resultadoAnterior, true), resultado < 0 ? "numero-fin--alerta" : "")}
      ${numero("Margem do caixa", margem === null ? "—" : formato.percentual(margem),
        '<span class="numero-fin__detalhe">resultado ÷ entradas</span>')}
    </div>
    ${vencidos > 0 ? `<div class="alert alert-warning py-2 small">
      Fora da previsão: ${v.receberVencido ? `<a href="financeiro.html?tipo=Receber">${din(v.receberVencido)} a receber vencidos</a>` : ""}
      ${v.receberVencido && v.pagarVencido ? " e " : ""}${v.pagarVencido ? `<a href="financeiro.html?tipo=Pagar">${din(v.pagarVencido)} a pagar vencidos</a>` : ""}.
    </div>` : ""}

    <div class="painel-grade">
      <div class="painel-cartao painel-cartao--dobro">
        <h2 class="painel-cartao__titulo">Entradas e saídas por mês</h2>
        ${grafMeses(v.meses)}
      </div>
      <div class="painel-cartao">
        <h2 class="painel-cartao__titulo">Para onde foi o dinheiro</h2>
        ${grafCategorias(v.saidasPorCategoria, COR_SAIDA, "Nenhuma saída no período.")}
      </div>
      <div class="painel-cartao">
        <h2 class="painel-cartao__titulo">De onde veio o dinheiro</h2>
        ${grafCategorias(v.entradasPorCategoria, COR_ENTRADA, "Nenhuma entrada no período.")}
      </div>
      <div class="painel-cartao painel-cartao--dobro">
        <h2 class="painel-cartao__titulo">Saldo previsto nos próximos 30 dias</h2>
        <p class="small text-secondary mt-n2">Saldo de hoje + o que vence para receber − o que vence para pagar.</p>
        <div id="caixa-previsao"></div>
      </div>
    </div>`;
  ultimaPrevisao = v.previsao;
  desenharPrevisao(v.previsao);
}

document.querySelectorAll(".periodo").forEach((b) => b.addEventListener("click", () => {
  meses = Number(b.dataset.meses);
  carregar();
}));

layout.iniciar().then(carregar);
