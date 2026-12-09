// =========================================================
// Painel: resumo da loja. Cada bloco aparece se o perfil puder ver.
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;
const MESES = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];
const MESES_LONGOS = ["janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"];

/** Número com rótulo; link opcional para a tela que explica o número. */
function numero(rotulo, valor, { classe = "", detalhe = "", href = "" } = {}) {
  const conteudo = `<span class="numero-fin__rotulo">${rotulo}</span><strong>${valor}</strong>${detalhe ? `<span class="numero-fin__detalhe">${detalhe}</span>` : ""}`;
  return href
    ? `<a class="numero-fin numero-fin--link ${classe}" href="${href}">${conteudo}</a>`
    : `<div class="numero-fin ${classe}">${conteudo}</div>`;
}

/** "+2 que em novembro" / "−1 que em novembro" / "igual a novembro" */
function comparacao(atual, anterior, mesAnterior, emDinheiro = false) {
  const dif = atual - anterior;
  const texto = emDinheiro ? din(Math.abs(dif)) : Math.abs(dif);
  if (dif === 0) return `igual a ${mesAnterior}`;
  return `${dif > 0 ? "+" : "−"}${texto} que em ${mesAnterior}`;
}

// ---------------------------------------------------------
// Gráficos (HTML puro): colunas por mês e barras ordenadas
// ---------------------------------------------------------
function colunasMeses(meses) {
  const max = Math.max(1, ...meses.map((m) => m.quantidade));
  const colunas = meses.map((m, i) => {
    const [ano, mes] = m.mes.split("-").map(Number);
    const altura = m.quantidade === 0 ? 0 : Math.max(4, Math.round((m.quantidade / max) * 100));
    const dica = `${MESES_LONGOS[mes - 1]} de ${ano}: ${m.quantidade} ${m.quantidade === 1 ? "carro" : "carros"}, ${din(m.faturamento)}`;
    return `
      <div class="coluna ${i === meses.length - 1 ? "coluna--atual" : ""}" tabindex="0" aria-label="${dica}" data-dica="${dica}">
        <span class="coluna__valor">${m.quantidade}</span>
        <span class="coluna__barra" style="height:${altura}%"></span>
        <span class="coluna__mes">${MESES[mes - 1]}</span>
      </div>`;
  }).join("");
  return `<div class="colunas" role="list">${colunas}</div>`;
}

function barras(lista, vazio) {
  if (!lista.length) return `<p class="text-secondary small mb-0">${vazio}</p>`;
  const max = Math.max(...lista.map((r) => r.quantidade));
  return `<ul class="barras">${lista.slice(0, 6).map((r) => `
    <li class="barras__linha">
      <span class="barras__nome">${esc(r.nome)}</span>
      <span class="barras__trilho"><span class="barras__barra" style="width:${Math.round((r.quantidade / max) * 100)}%"></span></span>
      <span class="barras__valor">${r.quantidade}</span>
    </li>`).join("")}</ul>`;
}

// ---------------------------------------------------------
// Blocos
// ---------------------------------------------------------
function blocoFinanceiro(f) {
  const vencido = f.receberVencido + f.pagarVencido;
  return `
    <section class="painel-bloco" aria-labelledby="t-fin">
      <h2 class="painel-bloco__titulo" id="t-fin">Dinheiro</h2>
      <div class="numeros-fin">
        ${numero("Saldo em caixa e bancos", din(f.saldo), { classe: f.saldo < 0 ? "numero-fin--alerta" : "", href: "caixa.html" })}
        ${numero("A receber hoje", din(f.receberHoje), { href: "financeiro.html?tipo=Receber" })}
        ${numero("A pagar hoje", din(f.pagarHoje), { href: "financeiro.html?tipo=Pagar" })}
        ${vencido > 0 ? numero("Contas vencidas", din(vencido), {
          classe: "numero-fin--alerta",
          detalhe: `receber ${din(f.receberVencido)} · pagar ${din(f.pagarVencido)}`,
          href: f.receberVencido >= f.pagarVencido ? "financeiro.html?tipo=Receber" : "financeiro.html?tipo=Pagar",
        }) : ""}
        ${numero("Próximos 7 dias", din(f.receber7Dias - f.pagar7Dias), { detalhe: `entra ${din(f.receber7Dias)} · sai ${din(f.pagar7Dias)}` })}
      </div>
    </section>`;
}

function blocoVendas(v, hoje) {
  const [, mesAtual] = hoje.split("-").map(Number);
  const nomeMes = MESES_LONGOS[mesAtual - 1];
  const anterior = MESES_LONGOS[(mesAtual + 10) % 12];
  const m = v.mes, a = v.mesAnterior;
  const entregas = v.proximasEntregas.length
    ? `<ul class="lista-painel">${v.proximasEntregas.map((e) => `
        <li><a href="venda.html?id=${e.id}">
          <span><strong>${esc(e.veiculo)}</strong><small>${esc(e.cliente)} · venda nº ${e.numero}</small></span>
          <span class="text-end"><strong>${e.data ? formato.data(e.data) : "sem data"}</strong>
            <small class="${e.falta > 0 ? "valor-falta" : ""}">${e.falta > 0 ? `falta lançar ${din(e.falta)}` : "pagamento fechado"}</small></span>
        </a></li>`).join("")}</ul>`
    : '<p class="text-secondary small mb-0">Nenhum carro reservado esperando entrega.</p>';

  return `
    <section class="painel-bloco" aria-labelledby="t-vendas">
      <h2 class="painel-bloco__titulo" id="t-vendas">Vendas de ${nomeMes}</h2>
      <div class="numeros-fin">
        ${numero("Carros vendidos", m.quantidade, { detalhe: comparacao(m.quantidade, a.quantidade, anterior), href: "vendas.html?situacao=concluidas" })}
        ${numero("Faturamento", din(m.faturamento), { detalhe: comparacao(m.faturamento, a.faturamento, anterior, true) })}
        ${m.lucro !== null && m.lucro !== undefined && layout.pode("estoque.custos")
          ? numero("Lucro", din(m.lucro), { classe: m.lucro < 0 ? "numero-fin--alerta" : "", detalhe: m.quantidade ? `média ${din(m.lucro / m.quantidade)} por carro` : "" })
          : ""}
        ${numero("Negociações em andamento", v.abertas, { href: "vendas.html" })}
      </div>

      <div class="painel-grade">
        <div class="painel-cartao painel-cartao--largo">
          <h3 class="painel-cartao__titulo">Carros vendidos por mês</h3>
          ${colunasMeses(v.ultimosMeses)}
        </div>
        <div class="painel-cartao">
          <h3 class="painel-cartao__titulo">Próximas entregas</h3>
          ${entregas}
        </div>
        <div class="painel-cartao">
          <h3 class="painel-cartao__titulo">Vendas por vendedor em ${nomeMes}</h3>
          ${barras(v.porVendedor, "Nenhuma venda concluída neste mês.")}
        </div>
        <div class="painel-cartao">
          <h3 class="painel-cartao__titulo">Como os clientes chegaram em ${nomeMes}</h3>
          ${barras(v.porOrigem, "Nenhuma venda concluída neste mês.")}
        </div>
      </div>
    </section>`;
}

function blocoEstoque(e) {
  const ranking = e.maisAntigos.length
    ? `<div class="table-responsive"><table class="table tabela-estoque tabela-ranking mb-0">
        <thead><tr>
          <th scope="col">Placa</th><th scope="col">Modelo</th>
          <th scope="col" class="text-end">Valor anunciado</th><th scope="col" class="text-end">No pátio</th>
        </tr></thead>
        <tbody>${e.maisAntigos.map((c) => `
          <tr data-href="veiculo.html?id=${c.id}" tabindex="0" role="link" aria-label="Abrir ${esc(c.nome)}">
            <td>${c.placa ? `<span class="placa-chip">${formato.placa(c.placa)}</span>` : '<span class="text-secondary">sem placa</span>'}</td>
            <td class="fw-semibold">${esc(c.nome)}</td>
            <td class="text-end text-nowrap">${c.preco ? din(c.preco) : '<span class="text-secondary">sem preço</span>'}</td>
            <td class="text-end text-nowrap fw-semibold ${c.dias > 60 ? "valor-falta" : ""}">${c.dias} ${c.dias === 1 ? "dia" : "dias"}</td>
          </tr>`).join("")}</tbody></table></div>`
    : '<p class="text-secondary small mb-0">Nenhum carro disponível.</p>';
  const aviso = e.paradosMais60 > 0
    ? `<span class="valor-falta small fw-normal">${e.paradosMais60} ${e.paradosMais60 === 1 ? "carro parado" : "carros parados"} há mais de 60 dias</span>` : "";

  return `
    <section class="painel-bloco" aria-labelledby="t-estoque">
      <h2 class="painel-bloco__titulo" id="t-estoque">Estoque</h2>
      <div class="numeros-fin">
        ${numero("Carros disponíveis", e.disponiveis, { href: "estoque.html" })}
        ${numero("Em negociação", e.emNegociacao, { href: "vendas.html" })}
        ${numero("Valor anunciado", din(e.valorAnunciado), { detalhe: e.custo !== null && e.custo !== undefined ? `custo dos próprios ${din(e.custo)}` : "" })}
      </div>
      <div class="painel-cartao">
        <h3 class="painel-cartao__titulo d-flex flex-wrap justify-content-between gap-2">Há mais tempo no pátio ${aviso}</h3>
        ${ranking}
      </div>
    </section>`;
}

// Linhas do ranking abrem o veículo
document.addEventListener("click", (ev) => {
  const tr = ev.target.closest("tr[data-href]");
  if (tr) location.href = tr.dataset.href;
});
document.addEventListener("keydown", (ev) => {
  const tr = ev.target.closest("tr[data-href]");
  if (tr && ev.key === "Enter") location.href = tr.dataset.href;
});

// ---------------------------------------------------------
// Início
// ---------------------------------------------------------
layout.iniciar().then(async (usuario) => {
  const primeiroNome = usuario.nome.split(" ")[0];
  $("saudacao").textContent = `Olá, ${primeiroNome}!`;

  const r = await api.get("/api/painel");
  if (!r.ok) {
    $("painel").innerHTML = "";
    $("alerta").textContent = api.mensagemDeErro(r, "Não foi possível carregar o painel.");
    $("alerta").classList.remove("d-none");
    return;
  }
  const p = r.dados;
  const [ano, mes, dia] = p.hoje.split("-").map(Number);
  $("data-hoje").textContent = `${dia} de ${MESES_LONGOS[mes - 1]} de ${ano}`;

  const blocos = [
    p.financeiro ? blocoFinanceiro(p.financeiro) : "",
    p.vendas ? blocoVendas(p.vendas, p.hoje) : "",
    p.estoque ? blocoEstoque(p.estoque) : "",
  ].join("");
  $("painel").innerHTML = blocos ||
    '<section class="painel-vazio"><p class="mb-0">Seu perfil ainda não tem acesso a estoque, vendas ou financeiro. Fale com o dono da loja.</p></section>';
});
