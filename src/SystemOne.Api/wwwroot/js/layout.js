// =========================================================
// Layout comum de todas as telas internas: topo + menu lateral.
//
// Uso em cada página:
//   <body class="tela-app" data-pagina="painel">
//     <main id="conteudo"> ...conteúdo da tela... </main>
//   <script src="js/api.js"></script>
//   <script src="js/layout.js"></script>
//   <script> layout.iniciar().then(usuario => { ... }) </script>
// =========================================================
const layout = (() => {
  // Itens do menu. "pronto: false" aparece desabilitado até o módulo existir.
  // "perfis" restringe quem vê o item (sem a chave, todos veem).
  const menu = [
    { id: "painel",        texto: "Painel",        href: "painel.html",        icone: "speedometer2", pronto: true },
    { id: "estoque",       texto: "Estoque",       href: "estoque.html",       icone: "car-front",    pronto: false },
    { id: "vendas",        texto: "Vendas",        href: "vendas.html",        icone: "receipt",      pronto: false },
    { id: "clientes",      texto: "Clientes",      href: "clientes.html",      icone: "people",       pronto: false },
    { id: "funcionarios",  texto: "Funcionários",  href: "funcionarios.html",  icone: "person-badge", pronto: false },
    { id: "financeiro",    texto: "Financeiro",    href: "financeiro.html",    icone: "cash-coin",    pronto: false },
    { id: "configuracoes", texto: "Configurações", href: "configuracoes.html", icone: "gear",         pronto: false, perfis: ["Dono"] },
  ];

  function escapar(texto) {
    const div = document.createElement("div");
    div.textContent = texto ?? "";
    return div.innerHTML;
  }

  function htmlMenu(paginaAtiva, perfil) {
    return menu
      .filter((item) => !item.perfis || item.perfis.includes(perfil))
      .map((item) => {
        const ativo = item.id === paginaAtiva;
        if (!item.pronto) {
          return `
            <li>
              <span class="menu__item menu__item--breve" aria-disabled="true">
                <i class="bi bi-${item.icone}" aria-hidden="true"></i>
                <span>${item.texto}</span>
                <small>em breve</small>
              </span>
            </li>`;
        }
        return `
          <li>
            <a class="menu__item${ativo ? " menu__item--ativo" : ""}" href="${item.href}"
               ${ativo ? 'aria-current="page"' : ""}>
              <i class="bi bi-${item.icone}" aria-hidden="true"></i>
              <span>${item.texto}</span>
            </a>
          </li>`;
      })
      .join("");
  }

  function montar(usuario) {
    const paginaAtiva = document.body.dataset.pagina;
    const conteudo = document.getElementById("conteudo");

    const casca = document.createElement("div");
    casca.className = "app";
    casca.innerHTML = `
      <aside class="lateral" id="lateral" aria-label="Menu principal">
        <a class="lateral__marca" href="painel.html" aria-label="SystemOne - ir para o painel">
          <div class="placa placa--mini">
            <div class="placa__faixa"></div>
            <div class="placa__texto">SYSTEM1</div>
          </div>
        </a>
        <nav>
          <ul class="menu">${htmlMenu(paginaAtiva, usuario.perfil)}</ul>
        </nav>
      </aside>

      <div class="app__principal">
        <header class="topo">
          <button type="button" class="btn topo__menu" id="btn-menu"
                  aria-controls="lateral" aria-expanded="false" aria-label="Abrir menu">
            <i class="bi bi-list" aria-hidden="true"></i>
          </button>
          <div class="topo__loja">${escapar(usuario.lojaNome)}</div>
          <div class="topo__usuario">
            <span class="topo__nome">${escapar(usuario.nome)}
              <small>${usuario.perfil === "Dono" ? "Dono" : "Administrativo"}</small>
            </span>
            <button type="button" id="btn-sair" class="btn btn-outline-secondary btn-sm">Sair</button>
          </div>
        </header>
      </div>
      <div class="app__fundo" id="app-fundo" hidden></div>`;

    // Move o conteúdo da página pra dentro da área principal.
    casca.querySelector(".app__principal").appendChild(conteudo);
    document.body.prepend(casca);

    // Menu no celular
    const lateral = casca.querySelector("#lateral");
    const botaoMenu = casca.querySelector("#btn-menu");
    const fundo = casca.querySelector("#app-fundo");
    const alternarMenu = (abrir) => {
      lateral.classList.toggle("lateral--aberta", abrir);
      botaoMenu.setAttribute("aria-expanded", String(abrir));
      fundo.hidden = !abrir;
    };
    botaoMenu.addEventListener("click", () => alternarMenu(!lateral.classList.contains("lateral--aberta")));
    fundo.addEventListener("click", () => alternarMenu(false));
    document.addEventListener("keydown", (e) => { if (e.key === "Escape") alternarMenu(false); });

    casca.querySelector("#btn-sair").addEventListener("click", async () => {
      await api.post("/api/auth/logout");
      window.location.replace("index.html");
    });

    document.body.classList.add("app-pronto");
  }

  /** Confere a sessão, monta o layout e devolve o usuário logado. */
  async function iniciar() {
    const r = await api.get("/api/auth/me");
    if (!r.ok) {
      window.location.replace("index.html");
      return new Promise(() => {}); // nunca resolve: a página já está saindo
    }
    montar(r.dados);
    return r.dados;
  }

  return { iniciar };
})();
