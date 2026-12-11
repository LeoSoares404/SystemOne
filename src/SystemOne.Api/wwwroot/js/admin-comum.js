// =========================================================
// Admin da plataforma: menu lateral e topo (mesmo visual das lojas) e checagem de acesso
// =========================================================
const adminComum = (() => {
  // Menu lateral do admin (mesmo visual do sistema das lojas)
  const MENU = [
    { texto: "Visão geral", href: "admin-visao.html", icone: "speedometer2" },
    {
      secao: "Clientes", itens: [
        { texto: "Lista de clientes", href: "admin.html", icone: "shop", tambem: ["admin-loja.html"] },
        { texto: "Novo cliente", href: "admin.html?novo=1", icone: "plus-circle" },
      ],
    },
    {
      secao: "Cobrança", itens: [
        { texto: "Faturas do mês", href: "admin-cobranca.html", icone: "receipt" },
      ],
    },
    {
      secao: "Financeiro", itens: [
        { texto: "Despesas", href: "admin-financeiro.html", icone: "wallet2" },
        { texto: "Contas fixas", href: "admin-contas-fixas.html", icone: "arrow-repeat" },
      ],
    },
  ];

  /** Categorias das despesas da Origin. */
  const CATEGORIAS = {
    Servidor: "Servidor", Dominio: "Domínio", ApiConsultaPlaca: "API de consulta de placa",
    InteligenciaArtificial: "Inteligência artificial", Contabilidade: "Contabilidade", Impostos: "Impostos",
    Software: "Software e ferramentas", Marketing: "Marketing", Pessoal: "Pessoal", Outros: "Outros",
  };

  const esc = (t) => String(t ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));

  /** Item aberto: o href igual ao endereço atual (com ?), senão o da mesma página. */
  function itemAtual() {
    const arquivo = location.pathname.split("/").pop() || "admin-visao.html";
    const comBusca = arquivo + location.search;
    const todos = MENU.flatMap((m) => (m.itens ? m.itens : [m]));
    return todos.find((i) => i.href === comBusca)
      || todos.find((i) => i.href === arquivo)
      || todos.find((i) => (i.tambem || []).includes(arquivo));
  }

  function htmlItem(i, atual) {
    const ativo = i === atual;
    return `<li><a class="submenu__item${ativo ? " submenu__item--ativo" : ""}" href="${i.href}" ${ativo ? 'aria-current="page"' : ""}>
      <i class="bi bi-${i.icone}" aria-hidden="true"></i><span>${i.texto}</span></a></li>`;
  }

  function htmlMenu() {
    const atual = itemAtual();
    return MENU.map((m) => {
      if (!m.itens) return `<li><ul class="submenu">${htmlItem(m, atual)}</ul></li>`;
      const ativa = m.itens.includes(atual);
      return `<li class="menu__secao">
        <div class="menu__titulo${ativa ? " menu__titulo--ativo" : ""}"><span>${m.secao}</span></div>
        <ul class="submenu" aria-label="${m.secao}">${m.itens.map((i) => htmlItem(i, atual)).join("")}</ul>
      </li>`;
    }).join("");
  }

  /** Monta a casca (menu lateral + topo) em volta do conteúdo da página. */
  function montar(usuario) {
    document.querySelector(".topo-admin")?.remove();
    document.getElementById("nav-admin")?.remove();
    const conteudo = document.getElementById("conteudo-admin");
    conteudo.classList.remove("mx-auto");

    const casca = document.createElement("div");
    casca.className = "app";
    casca.innerHTML = `
      <aside class="lateral" id="lateral" aria-label="Menu do admin">
        <a class="lateral__marca" href="admin-visao.html" aria-label="Origin Systems - ir para a visão geral">
          <div class="placa placa--mini" aria-hidden="true">
            <div class="placa__faixa"></div>
            <div class="placa__texto">ORIGIN</div>
          </div>
        </a>
        <nav class="lateral__nav"><ul class="menu">${htmlMenu()}</ul></nav>
        <div class="lateral__usuario">
          <span class="avatar" aria-hidden="true">${esc((usuario.nome || "?").trim().charAt(0).toUpperCase())}</span>
          <span class="lateral__nome">${esc(usuario.nome)}<small>Administrador</small></span>
          <button type="button" id="btn-sair" class="lateral__sair" aria-label="Sair do sistema" title="Sair">
            <i class="bi bi-box-arrow-right" aria-hidden="true"></i>
          </button>
        </div>
      </aside>
      <div class="app__principal">
        <header class="topo">
          <button type="button" class="btn topo__menu" id="btn-menu" aria-controls="lateral" aria-expanded="false" aria-label="Abrir menu">
            <i class="bi bi-list" aria-hidden="true"></i>
          </button>
          <div class="topo__loja">Administração da plataforma</div>
          <span class="etiqueta-admin">Admin</span>
        </header>
      </div>
      <div class="app__fundo" id="app-fundo" hidden></div>`;
    casca.querySelector(".app__principal").appendChild(conteudo);
    document.body.prepend(casca);

    const lateral = casca.querySelector("#lateral");
    const botao = casca.querySelector("#btn-menu");
    const fundo = casca.querySelector("#app-fundo");
    const alternar = (abrir) => {
      lateral.classList.toggle("lateral--aberta", abrir);
      botao.setAttribute("aria-expanded", String(abrir));
      fundo.hidden = !abrir;
    };
    botao.addEventListener("click", () => alternar(!lateral.classList.contains("lateral--aberta")));
    fundo.addEventListener("click", () => alternar(false));
    document.addEventListener("keydown", (e) => { if (e.key === "Escape") alternar(false); });
    casca.querySelector("#btn-sair").addEventListener("click", async () => {
      await api.post("/api/auth/logout");
      window.location.replace("index.html");
    });
    document.body.classList.add("app-pronto");
  }

  /** Garante que só o admin da plataforma fique aqui e monta a tela. */
  async function iniciar() {
    const r = await api.get("/api/auth/me");
    if (!r.ok) { window.location.replace("index.html"); return null; }
    if (!r.dados.administradorPlataforma) { window.location.replace("painel.html"); return null; }
    montar(r.dados);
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

  /** Etiqueta da situação de uma despesa da Origin. */
  function etiquetaDespesa(d) {
    if (d.situacao === "Paga") return '<span class="etiqueta etiqueta--disponivel">Paga</span>';
    if (d.situacao === "Vencida") return `<span class="etiqueta etiqueta--atrasada">Atrasada · ${d.diasAtraso} ${d.diasAtraso === 1 ? "dia" : "dias"}</span>`;
    if (d.situacao === "VenceLogo") return `<span class="etiqueta etiqueta--reservado">${d.diasParaVencer === 0 ? "Vence hoje" : `Vence em ${d.diasParaVencer} ${d.diasParaVencer === 1 ? "dia" : "dias"}`}</span>`;
    return '<span class="etiqueta etiqueta--cancelada">Em dia</span>';
  }

  return { iniciar, etiquetaFatura, mesTexto, etiquetaDespesa, CATEGORIAS };
})();
