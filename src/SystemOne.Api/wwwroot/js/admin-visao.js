// =========================================================
// Admin › Visão geral: como estão todas as lojas neste mês
// =========================================================
const $ = (id) => document.getElementById(id);
const esc = formato.escapar;
const din = formato.dinheiro;

function numero(rotulo, valor, detalhe = "", classe = "") {
  return `<div class="numero-fin ${classe}"><span class="numero-fin__rotulo">${rotulo}</span><strong>${valor}</strong>
    ${detalhe ? `<span class="numero-fin__detalhe">${detalhe}</span>` : ""}</div>`;
}

function linha(l) {
  const seteDias = Date.now() - 7 * 864e5;
  const antigo = !l.ultimoAcesso || new Date(l.ultimoAcesso).getTime() < seteDias;
  return `
    <tr class="${l.ativa ? "" : "text-secondary"}">
      <td>
        <a class="fw-semibold" href="admin-loja.html?id=${l.id}">${esc(l.nome)}</a>
        ${l.ativa ? "" : ' <span class="etiqueta etiqueta--devolvido">Bloqueada</span>'}
        <div class="small text-secondary">${[l.dono ? esc(l.dono) : null, [l.cidade, l.uf].filter(Boolean).map(esc).join("/") || null, `${l.usuarios} ${l.usuarios === 1 ? "usuário" : "usuários"}`].filter(Boolean).join(" · ")}</div>
      </td>
      <td class="d-none d-md-table-cell ${antigo && l.ativa ? "acesso-antigo" : ""}">${l.ultimoAcesso ? formato.dataHora(l.ultimoAcesso) : "nunca"}</td>
      <td class="text-end">${l.noPatio}</td>
      <td class="text-end d-none d-md-table-cell">${l.vendasMes}<div class="small text-secondary">${din(l.valorVendasMes)}</div></td>
      <td class="text-end d-none d-lg-table-cell">${l.consultasMes}<div class="small text-secondary">custo ${din(l.custoConsultasMes)}</div></td>
      <td class="text-end d-none d-lg-table-cell">${l.mensalidade ? din(l.mensalidade) : '<span class="text-secondary">sem cobrança</span>'}</td>
      <td>${adminComum.etiquetaFatura(l.faturaMes)}
        ${l.emAtraso ? `<div class="small acesso-antigo">${din(l.emAtraso)} em atraso (${l.diasAtraso} ${l.diasAtraso === 1 ? "dia" : "dias"})</div>` : ""}</td>
    </tr>`;
}

async function carregar() {
  const r = await api.get("/api/admin/visao-geral");
  if (!r.ok) {
    $("alerta").textContent = api.mensagemDeErro(r, "Não foi possível carregar a visão geral.");
    $("alerta").classList.remove("d-none");
    return;
  }
  const v = r.dados;
  $("titulo-lojas").textContent = `Lojas em ${adminComum.mesTexto(v.competencia)}`;
  $("numeros").innerHTML = [
    numero("Lojas ativas", v.lojasAtivas, v.lojasInativas ? `${v.lojasInativas} bloqueada(s)` : ""),
    numero("Receita mensal", din(v.receitaMensal), "soma das mensalidades das lojas ativas"),
    numero("Recebido no mês", din(v.recebidoMes), v.receberMes ? `falta ${din(v.receberMes)}` : ""),
    numero("Em atraso", din(v.emAtraso), v.lojasEmAtraso ? `${v.lojasEmAtraso} loja(s)` : "ninguém atrasado", v.emAtraso ? "numero-fin--atencao" : ""),
    numero("Consultas de placa", v.consultasMes, `custo ${din(v.custoConsultasMes)} no mês`),
    numero("Sem acesso há 7 dias", v.semAcesso7Dias, "lojas ativas", v.semAcesso7Dias ? "numero-fin--atencao" : ""),
  ].join("");
  $("linhas").innerHTML = v.lojas.length ? v.lojas.map(linha).join("")
    : '<tr><td colspan="7" class="vazio">Nenhuma loja ainda.</td></tr>';
}

adminComum.iniciar("visao").then((u) => { if (u) carregar(); });
