// =========================================================
// Contrato de venda para imprimir / salvar em PDF
//   contrato.html?venda=<id>
// =========================================================
const params = new URLSearchParams(location.search);
const vendaId = params.get("venda");
const folha = document.getElementById("folha");
const esc = formato.escapar;
const din = formato.dinheiro;

const MESES = ["janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"];
const dataPorExtenso = (iso) => {
  const [a, m, d] = iso.split("-").map(Number);
  return `${String(d).padStart(2, "0")} de ${MESES[m - 1]} de ${a}`;
};

const ORDINAIS = ["Primeira", "Segunda", "Terceira", "Quarta", "Quinta", "Sexta", "Sétima", "Oitava", "Nona"];
const DEZENAS_ORD = ["", "Décima", "Vigésima", "Trigésima", "Quadragésima"];
function ordinal(n) {
  const d = Math.floor(n / 10), u = n % 10;
  return [DEZENAS_ORD[d], u ? ORDINAIS[u - 1] : ""].filter(Boolean).join(" ");
}

/** "R$ 5.000,00 (cinco mil reais)" */
const valorEscrito = (v) => `${din(v)} (${formato.extenso(v)})`;

const campo = (rotulo, valor, classe = "") =>
  `<div class="${classe}"><dt>${rotulo}</dt><dd>${valor ? esc(String(valor)) : '<span class="vazio">—</span>'}</dd></div>`;

// ---------------------------------------------------------
// Pagamento em texto corrido, uma linha por parte
// ---------------------------------------------------------
function linhaPagamento(p) {
  const forma = formato.nomes.formaPagamento[p.forma];
  let texto;
  if (p.forma === "Financiamento") {
    texto = `${valorEscrito(p.valor)} por financiamento${p.financeira ? ` junto a ${esc(p.financeira)}` : ""}`;
  } else if (p.forma === "CartaoCredito" && p.parcelas > 1) {
    texto = `${valorEscrito(p.valor)} em cartão de crédito, em ${p.parcelas} vezes`;
  } else {
    texto = `${valorEscrito(p.valor)} em ${p.forma === "Pix" ? "PIX" : forma.toLowerCase()}`;
  }
  if (p.observacao) texto += ` (${esc(p.observacao)})`;
  texto += p.pago ? `, pago em ${formato.data(p.dataPagamento)}` : `, com vencimento em ${formato.data(p.vencimento)}`;
  return `<li>${p.sinal ? "<strong>Sinal de negócio:</strong> " : ""}${texto}.</li>`;
}

function linhaTroca(t) {
  const dados = [
    `${esc(t.marca)} ${esc(t.modelo)}, ano/modelo ${esc(t.ano)}`,
    t.cor && `cor ${esc(t.cor)}`,
    t.placa && `placa ${formato.placa(t.placa)}`,
    t.renavam && `RENAVAM ${esc(t.renavam)}`,
    t.chassi && `chassi ${esc(t.chassi)}`,
    t.km != null && `${formato.numero(t.km)} km`,
  ].filter(Boolean).join(", ");
  const saldo = t.saldoDevedor ? ` Saldo de financiamento informado sobre este veículo: ${valorEscrito(t.saldoDevedor)}.` : "";
  return `<li><strong>Veículo dado como parte do pagamento:</strong> ${dados}, recebido pelo valor de ${valorEscrito(t.valorAvaliado)}.${saldo}</li>`;
}

// ---------------------------------------------------------
// O que falta para o contrato sair completo (só na tela)
// ---------------------------------------------------------
function avisos(c) {
  const faltas = [];
  const pago = c.pagamentos.reduce((s, p) => s + p.valor, 0) + c.trocas.reduce((s, t) => s + t.valorAvaliado, 0);
  const diferenca = Math.round((c.totalCliente - pago) * 100) / 100;
  if (diferenca > 0) faltas.push(`Faltam ${din(diferenca)} no pagamento: o contrato vai sair com o pagamento incompleto.`);
  if (diferenca < 0) faltas.push(`Os pagamentos passam ${din(-diferenca)} do total. Confira os valores.`);
  if (!c.comprador.documento) faltas.push("CPF/CNPJ do comprador.");
  if (!c.comprador.endereco) faltas.push("Endereço do comprador.");
  if (!c.loja.documento || !c.loja.endereco) faltas.push('CNPJ e endereço da loja (em Configurações › Dados da loja).');
  if (!c.veiculo.placa || !c.veiculo.renavam || !c.veiculo.chassi) faltas.push("Placa, RENAVAM e chassi do veículo.");
  if (c.status === "EmNegociacao") faltas.unshift("A negociação ainda não foi reservada nem concluída: o contrato sai como RASCUNHO.");

  const caixa = document.getElementById("avisos");
  caixa.hidden = faltas.length === 0;
  caixa.innerHTML = faltas.length ? `<strong>Antes de imprimir, confira:</strong><ul>${faltas.map((f) => `<li>${f}</li>`).join("")}</ul>` : "";
}

// ---------------------------------------------------------
// Monta a folha
// ---------------------------------------------------------
function montar(c) {
  const m = c.modelo, v = c.veiculo, comp = c.comprador, loja = c.loja;
  const cidadeLoja = loja.cidade || "";
  const marca = c.status === "EmNegociacao" ? "RASCUNHO" : c.status === "Cancelada" ? "CANCELADA" : "";
  document.title = `Contrato venda nº ${c.numero} · ${comp.nome}`;

  const cidadeUf = (p) => [p.cidade, p.uf].filter(Boolean).join("/");
  const opcionais = v.opcionais?.length ? v.opcionais.join(", ") : "";
  const combustivel = v.combustivel ? formato.nomes.combustivel[v.combustivel] ?? v.combustivel : "";

  const despesas = c.despesasComprador.length
    ? `<ul class="pagamento">${c.despesasComprador.map((d) =>
        `<li>${formato.nomes.despesaVenda[d.tipo]}${d.descricao ? ` (${esc(d.descricao)})` : ""}: ${din(d.valor)}, por conta do COMPRADOR.</li>`).join("")}</ul>
       <p class="valor"><strong>Total a pagar:</strong> ${valorEscrito(c.totalCliente)}</p>`
    : "";

  const pagamento = [...c.pagamentos.filter((p) => p.sinal).map(linhaPagamento),
                     ...c.trocas.map(linhaTroca),
                     ...c.pagamentos.filter((p) => !p.sinal).map(linhaPagamento)];

  folha.innerHTML = `
    ${marca ? `<div class="marca" aria-hidden="true">${marca}</div>` : ""}
    <div class="cabeca">
      <div>${c.temLogo ? `<img class="cabeca__logo" src="/api/loja/logo" alt="${esc(loja.nome)}">` : `<div class="cabeca__loja">${esc(loja.nome)}</div>`}</div>
      <div class="cabeca__data">${esc(cidadeLoja)}${cidadeLoja ? ", " : ""}${dataPorExtenso(c.data)}</div>
    </div>

    <h1 class="titulo">${esc(m.titulo)}</h1>
    <p class="numero">Venda nº ${c.numero}</p>

    <section class="secao">
      <h2 class="secao__titulo">VENDEDOR</h2>
      <dl class="campos">
        ${campo("Nome", loja.nome, "largo")}${campo("CNPJ", formato.documento(loja.documento))}
        ${campo("Endereço", loja.endereco, "largo")}${campo("Fone", loja.telefone && formato.telefone(loja.telefone))}
        ${campo("Cidade", cidadeUf(loja), "inteiro")}
      </dl>
    </section>

    <section class="secao">
      <h2 class="secao__titulo">COMPRADOR</h2>
      <dl class="campos">
        ${campo("Nome", comp.nome, "largo")}${campo("CPF/CNPJ", formato.documento(comp.documento))}
        ${campo("Doc. identidade", comp.rg)}${campo("Fone", comp.telefone && formato.telefone(comp.telefone))}
        ${campo("Cidade", cidadeUf(comp))}
        ${campo("Endereço", comp.endereco, "inteiro")}
      </dl>
    </section>

    <section class="secao">
      <h2 class="secao__titulo">VEÍCULO</h2>
      <dl class="campos">
        ${campo("Modelo", v.modelo, "largo")}${campo("Marca", v.marca)}
        ${campo("Ano/Modelo", `${v.anoFabricacao}/${v.anoModelo}`)}${campo("Combustível", combustivel)}${campo("Cor", v.cor)}
        ${campo("Placa", formato.placa(v.placa))}${campo("RENAVAM", v.renavam)}${campo("Km", v.km != null ? formato.numero(v.km) : "")}
        ${campo("Chassi", v.chassi, "inteiro")}
        ${opcionais ? campo("Opcionais", opcionais, "inteiro") : ""}
      </dl>
    </section>

    ${c.observacoes ? `<section class="secao"><h2 class="secao__titulo">OBSERVAÇÕES</h2><p style="margin:0;white-space:pre-line">${esc(c.observacoes)}</p></section>` : ""}

    <section class="secao">
      <h2 class="secao__titulo">VALOR E PAGAMENTO</h2>
      <p class="valor"><strong>Valor de venda:</strong> ${valorEscrito(c.valorVenda)}</p>
      ${despesas}
      ${pagamento.length ? `<ul class="pagamento">${pagamento.join("")}</ul>` : '<p class="vazio">Forma de pagamento não lançada.</p>'}
      ${c.dataEntregaPrevista ? `<p style="margin:1mm 0 0">Entrega do veículo prevista para ${formato.data(c.dataEntregaPrevista)}.</p>` : ""}
    </section>

    <section class="texto">
      ${m.abertura ? `<p>${esc(m.abertura)}</p>` : ""}
      ${m.clausulas.map((cl, i) => `<p><strong>Cláusula ${ordinal(i + 1)}:</strong> ${esc(cl)}</p>`).join("")}
      ${m.fechamento ? `<p>${esc(m.fechamento)}</p>` : ""}
    </section>

    <p class="local">${esc(cidadeLoja)}${cidadeLoja ? ", " : ""}${dataPorExtenso(c.data)}.</p>

    <div class="assinaturas">
      <div class="assinatura"><strong>${esc(loja.nome)}</strong>VENDEDOR</div>
      <div class="assinatura"><strong>${esc(comp.nome)}</strong>COMPRADOR${comp.documento ? ` · ${formato.documento(comp.documento)}` : ""}</div>
      ${m.testemunhas ? `
        <div class="assinatura testemunha">Testemunha 1<br>Nome:<br>CPF:</div>
        <div class="assinatura testemunha">Testemunha 2<br>Nome:<br>CPF:</div>` : ""}
    </div>`;

  avisos(c);
  document.getElementById("btn-imprimir").disabled = false;
}

async function iniciar() {
  const me = await api.get("/api/auth/me");
  if (!me.ok) return location.replace("index.html");
  if (!vendaId) {
    folha.innerHTML = '<p class="erro">Abra o contrato pela negociação.</p>';
    return;
  }
  document.getElementById("voltar").href = `venda.html?id=${vendaId}`;

  const r = await api.get(`/api/contratos/vendas/${vendaId}`);
  if (!r.ok) {
    folha.innerHTML = `<p class="erro">${esc(api.mensagemDeErro(r, r.status === 404 ? "Venda não encontrada." : "Não foi possível montar o contrato."))}</p>`;
    return;
  }
  montar(r.dados);
}

document.getElementById("btn-imprimir").addEventListener("click", () => window.print());
iniciar();
