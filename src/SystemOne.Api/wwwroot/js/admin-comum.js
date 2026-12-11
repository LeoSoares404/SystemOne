// =========================================================
// Admin da plataforma: topo comum (abas, nome, sair) e checagem de acesso
// =========================================================
const adminComum = (() => {
  const ABAS = [
    { id: "visao", texto: "Visão geral", href: "admin-visao.html", icone: "speedometer2" },
    { id: "lojas", texto: "Lojas", href: "admin.html", icone: "shop" },
    { id: "cobranca", texto: "Cobrança", href: "admin-cobranca.html", icone: "receipt" },
  ];

  /** Monta as abas, liga o Sair e garante que só o admin da plataforma fique aqui. */
  async function iniciar(ativa) {
    const nav = document.getElementById("nav-admin");
    if (nav) {
      nav.innerHTML = ABAS.map((a) => `
        <a class="nav-admin__aba" href="${a.href}" ${a.id === ativa ? 'aria-current="page"' : ""}>
          <i class="bi bi-${a.icone}" aria-hidden="true"></i>${a.texto}</a>`).join("");
    }
    document.getElementById("btn-sair").addEventListener("click", async () => {
      await api.post("/api/auth/logout");
      window.location.replace("index.html");
    });
    const r = await api.get("/api/auth/me");
    if (!r.ok) { window.location.replace("index.html"); return null; }
    if (!r.dados.administradorPlataforma) { window.location.replace("painel.html"); return null; }
    document.getElementById("admin-nome").textContent = r.dados.nome;
    document.getElementById("conteudo-admin").hidden = false;
    return r.dados;
  }

  /** Etiqueta da situação da fatura. */
  function etiquetaFatura(situacao) {
    if (!situacao) return '<span class="text-secondary">sem fatura</span>';
    const classe = { Paga: "disponivel", Aberta: "reservado", Atrasada: "atrasada", Cancelada: "cancelada" }[situacao] || "reservado";
    return `<span class="etiqueta etiqueta--${classe}">${situacao}</span>`;
  }

  const mesTexto = (iso) => new Date(`${iso}T12:00:00`).toLocaleDateString("pt-BR", { month: "long", year: "numeric" });

  return { iniciar, etiquetaFatura, mesTexto };
})();
