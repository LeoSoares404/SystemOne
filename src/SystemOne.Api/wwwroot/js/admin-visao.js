// =========================================================
// Admin › Visão geral: a plataforma vista de quem cobra.
// Clientes (o acesso), seus CNPJs, mensalidade e consumo do mês (consultas de placa, comandos de voz da IA).
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;

function numero(rotulo, valor, detalhe = "", classe = "") {
  return `<div class="numero-fin ${classe}"><span class="numero-fin__rotulo">${rotulo}</span><strong>${valor}</strong>
    ${detalhe ? `<span class="numero-fin__detalhe">${detalhe}</span>` : ""}</div>`;
}

const plural = (n, um, varios) => `${n} ${n === 1 ? um : varios}`;

function consumo(qtd, valor) {
  return qtd ? `${formato.numero(qtd)}<div class="small text-secondary">${din(valor)}</div>` : '<span class="text-secondary">—</span>';
}

function linhasCliente(c) {
  const seteDias = Date.now() - 7 * 864e5;
  const antigo = c.ativa && (!c.ultimoAcesso || new Date(c.ultimoAcesso).getTime() < seteDias);
  const cab = `
    <tr class="linha-cliente">
      <th colspan="6" scope="rowgroup">
        <a href="admin-loja.html?id=${c.id}">${esc(c.nome)}</a>
        ${c.ativa ? "" : ' <span class="etiqueta etiqueta--devolvido">Bloqueado</span>'}
        <span class="linha-cliente__info">${[c.dono ? esc(c.dono) : null, plural(c.usuarios, "usuário", "usuários"),
          `<span class="${antigo ? "acesso-antigo" : ""}">último acesso ${c.ultimoAcesso ? formato.dataHora(c.ultimoAcesso) : "nunca"}</span>`]
          .filter(Boolean).join(" · ")}</span>
      </th>
    </tr>`;
  const empresas = c.empresas.map((e) => `
    <tr class="${e.ativa && c.ativa ? "" : "text-secondary"}">
      <td class="ps-4">
        <div class="fw-semibold">${esc(e.nome)}${e.ativa ? "" : ' <span class="etiqueta etiqueta--cancelada">Inativa</span>'}</div>
        <div class="small text-secondary">${e.cnpj ? `CNPJ ${formato.cnpj(e.cnpj)}` : "sem CNPJ"}</div>
      </td>
      <td class="text-end">${e.mensalidade ? din(e.mensalidade) : '<span class="text-secondary">sem cobrança</span>'}</td>
      <td class="text-end">${consumo(e.consultas, e.valorConsultas)}</td>
      <td class="text-end">${consumo(e.comandosVoz, e.valorComandosVoz)}</td>
      <td class="text-end fw-semibold">${e.previstoMes ? din(e.previstoMes) : "—"}</td>
      <td>${adminComum.etiquetaFatura(e.faturaMes)}
        ${e.emAtraso ? `<div class="small acesso-antigo">${din(e.emAtraso)} em atraso (${plural(e.diasAtraso, "dia", "dias")})</div>` : ""}</td>
    </tr>`).join("");
  return cab + (empresas || '<tr><td colspan="6" class="ps-4 text-secondary">Nenhuma empresa cadastrada.</td></tr>');
}

async function carregar() {
  const r = await api.get("/api/admin/visao-geral");
  if (!r.ok) {
    $("alerta").textContent = api.mensagemDeErro(r, "Não foi possível carregar a visão geral.");
    $("alerta").classList.remove("d-none");
    return;
  }
  const v = r.dados;
  $("titulo-lojas").textContent = `Clientes em ${adminComum.mesTexto(v.competencia)}`;
  $("numeros").innerHTML = [
    numero("Clientes ativos", v.clientesAtivos, `${plural(v.cnpjsCobrados, "CNPJ cobrado", "CNPJs cobrados")}${v.clientesBloqueados ? ` · ${v.clientesBloqueados} bloqueado(s)` : ""}`),
    numero("Mensalidades", din(v.receitaMensal), "soma por mês dos CNPJs ativos"),
    numero("Consumo do mês", din(v.consumoMes), `custo para nós ${din(v.custoConsumoMes)}`),
    numero("Previsto no mês", din(v.previstoMes), `recebido ${din(v.recebidoMes)}`),
    numero("Em atraso", din(v.emAtraso), v.cnpjsEmAtraso ? plural(v.cnpjsEmAtraso, "CNPJ", "CNPJs") : "ninguém atrasado", v.emAtraso ? "numero-fin--atencao" : ""),
    numero("Sem acesso há 7 dias", v.semAcesso7Dias, "clientes ativos", v.semAcesso7Dias ? "numero-fin--atencao" : ""),
  ].join("");
  $("linhas").innerHTML = v.clientes.length ? v.clientes.map(linhasCliente).join("")
    : '<tr><td colspan="6" class="vazio">Nenhum cliente ainda.</td></tr>';
}

adminComum.iniciar("visao").then((u) => { if (u) carregar(); });
