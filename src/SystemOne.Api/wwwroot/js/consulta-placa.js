// =========================================================
// Consulta de placa: peças comuns da tela "Consultar placa" e do cadastro do veículo.
// Cada consulta custa: só roda no clique; a mesma placa achada é reaproveitada por 30 dias (sem custo).
// =========================================================
const consultaPlaca = (() => {
  /** Tira traço/espaço e põe em maiúsculas. */
  const normalizar = (texto) => (texto || "").replace(/[^a-z0-9]/gi, "").toUpperCase();
  /** Formato antigo (ABC1234) ou Mercosul (ABC1D23). */
  const valida = (placa) => /^[A-Z]{3}[0-9][A-Z0-9][0-9]{2}$/.test(placa);

  /** Chave usada para levar o resultado da tela de consulta até o cadastro do veículo. */
  const CHAVE_CADASTRO = "origin-consulta-placa";

  /** Monta o quadro do resultado. "acoes" é o HTML dos botões embaixo (cada tela põe os seus). */
  function html(r, acoes = "") {
    if (!r.encontrado) {
      return `<div class="consulta-placa consulta-placa--vazia">
        <strong>Placa ${formato.placa(r.placa)} não encontrada.</strong>
        A base não tem dados desse veículo. ${r.gratis ? "" : "A consulta é cobrada mesmo assim."}</div>`;
    }
    const d = r.dados;
    const restr = d.restricoes;
    // Alertas primeiro: roubo/furto e restrições mudam a decisão de comprar
    const alertas = [];
    if (d.rouboFurto === true) alertas.push('<li class="alerta-placa alerta-placa--critico"><i class="bi bi-exclamation-octagon" aria-hidden="true"></i> Consta registro de <strong>roubo ou furto</strong>.</li>');
    if (restr) {
      const lista = [
        restr.alienacaoFiduciaria && "alienação fiduciária (financiamento a quitar)",
        restr.administrativa && "restrição administrativa",
        restr.judicial && "restrição judicial",
      ].filter(Boolean);
      if (lista.length) alertas.push(`<li class="alerta-placa alerta-placa--atencao"><i class="bi bi-exclamation-triangle" aria-hidden="true"></i> Restrições: ${lista.join(", ")}.</li>`);
    }
    const semRestricao = d.rouboFurto === false && restr && !restr.alienacaoFiduciaria && !restr.administrativa && !restr.judicial;
    const naoInformado = d.rouboFurto == null || !restr;

    const e = formato.escapar;
    const linhas = [
      ["Marca", d.marca && e(d.marca)], ["Modelo", d.modelo && e(d.modelo)],
      ["Ano", d.anoFabricacao ? `${d.anoFabricacao}/${d.anoModelo ?? d.anoFabricacao}` : null],
      ["Cor", d.cor && e(d.cor)],
      ["Combustível", d.combustivel ? e(formato.nomes.combustivel?.[d.combustivel] ?? d.combustivel) : d.combustivelOriginal && e(d.combustivelOriginal)],
      ["Cidade", d.cidade ? e(`${d.cidade}${d.uf ? `/${d.uf}` : ""}`) : null],
      ["FIPE", d.fipe?.valor ? `${formato.dinheiro(d.fipe.valor)}${d.fipe.codigo ? ` · ${e(d.fipe.codigo)}` : ""}` : null],
    ].filter(([, v]) => v);

    return `
      <div class="consulta-placa">
        <div class="consulta-placa__topo">
          <span class="placa-chip">${formato.placa(r.placa)}</span>
          <span class="small text-secondary">${r.reaproveitada
            ? `Consulta de ${formato.dataHora(r.consultadaEm)}${r.consultadaPor ? ` por ${e(r.consultadaPor)}` : ""}, reaproveitada (sem custo)`
            : `Consultada agora${r.gratis ? " (grátis)" : r.preco ? ` · ${formato.dinheiro(r.preco)}` : ""}`}${r.chaveDeTeste ? " · <strong>chave de TESTE</strong>" : ""}</span>
        </div>
        ${alertas.length ? `<ul class="alertas-placa">${alertas.join("")}</ul>` : ""}
        ${semRestricao ? '<p class="small valor-ok mb-2"><i class="bi bi-check-circle" aria-hidden="true"></i> Sem roubo/furto e sem restrições informadas pela base.</p>' : ""}
        ${naoInformado ? '<p class="small text-secondary mb-2">A base não informou roubo/furto ou restrições (isso não quer dizer que não existam).</p>' : ""}
        <dl class="consulta-placa__dados">${linhas.map(([k, v]) => `<div><dt>${k}</dt><dd>${v}</dd></div>`).join("")}</dl>
        ${acoes ? `<div class="d-flex flex-wrap gap-2 align-items-center">${acoes}</div>` : ""}
      </div>`;
  }

  /** Chama a API. Devolve { ok, dados } ou { ok:false, mensagem }. */
  /** empresaId: quem paga a consulta (no cadastro do carro, a empresa dona dele). Vazio: a escolhida no topo. */
  async function consultar(placa, empresaId = null) {
    const r = await api.post("/api/placas/consulta", { placa, empresaId: empresaId || null });
    return r.ok ? r : { ok: false, mensagem: api.mensagemDeErro(r, "Não foi possível consultar a placa.") };
  }

  return { normalizar, valida, html, consultar, CHAVE_CADASTRO };
})();
