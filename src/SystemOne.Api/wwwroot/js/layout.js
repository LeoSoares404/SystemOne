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
  // "permissao": só aparece para quem tem a permissão (o dono tem todas).
  // "itens": submenu que abre ao clicar no grupo.
  const menu = [
    { id: "painel", texto: "Painel", href: "painel.html", icone: "speedometer2", pronto: true },
    { id: "placas", texto: "Consultar placa", href: "placas.html", icone: "search", pronto: true, permissao: "estoque.editar" },
    {
      id: "estoque", texto: "Estoque", icone: "car-front", pronto: true, permissao: "estoque.ver",
      itens: [
        { texto: "Veículos no pátio", href: "estoque.html" },
        { texto: "Cadastrar veículo", href: "veiculo.html", permissao: "estoque.editar" },
        { texto: "Vendidos", href: "estoque.html?situacao=Vendido" },
      ],
    },
    {
      id: "vendas", texto: "Vendas", icone: "receipt", pronto: true, permissao: "vendas.ver",
      itens: [
        { texto: "Nova negociação", href: "venda.html", permissao: "vendas.negociar" },
        { texto: "Em andamento", href: "vendas.html" },
        { texto: "Vendas concluídas", href: "vendas.html?situacao=concluidas" },
      ],
    },
    {
      id: "clientes", texto: "Clientes", icone: "people", pronto: true, permissao: "clientes.ver",
      itens: [
        { texto: "Lista de clientes", href: "clientes.html" },
        { texto: "Cadastrar cliente", href: "cliente.html", permissao: "clientes.editar" },
      ],
    },
    {
      id: "funcionarios", texto: "Funcionários", icone: "person-badge", pronto: true, permissao: "funcionarios.ver",
      itens: [
        { texto: "Lista de funcionários", href: "funcionarios.html" },
        { texto: "Cadastrar funcionário", href: "funcionario.html", permissao: "funcionarios.editar" },
      ],
    },
    {
      id: "financeiro", texto: "Financeiro", icone: "cash-coin", pronto: true, permissao: "financeiro.ver",
      itens: [
        { texto: "Visão geral", href: "financeiro-visao.html" },
        { texto: "Contas a receber", href: "financeiro.html?tipo=Receber" },
        { texto: "Contas a pagar", href: "financeiro.html?tipo=Pagar" },
        { texto: "Caixa e bancos", href: "caixa.html" },
      ],
    },
    {
      id: "configuracoes", texto: "Configurações", icone: "gear", pronto: true,
      permissao: ["configuracoes.usuarios", "configuracoes.loja"],
      itens: [
        { texto: "Dados da loja", href: "loja.html", permissao: "configuracoes.loja" },
        { texto: "Contratos", href: "contratos.html", permissao: "configuracoes.loja" },
        { texto: "Usuários", href: "configuracoes.html", permissao: "configuracoes.usuarios" },
        { texto: "Perfis e permissões", href: "configuracoes.html#perfis", permissao: "configuracoes.usuarios" },
      ],
    },
  ];

  let permissoes = new Set();
  /** true se o usuário logado tem a permissão. Ex.: layout.pode("estoque.editar") */
  const pode = (codigo) => permissoes.has(codigo);
  /** Item de menu: "permissao" pode ser uma ou uma lista (basta ter uma delas). */
  const podeItem = (p) => !p || [].concat(p).some(pode);

  function escapar(texto) {
    const div = document.createElement("div");
    div.textContent = texto ?? "";
    return div.innerHTML;
  }

  /** O subitem que corresponde à página aberta agora (compara arquivo, ?filtros e #aba). */
  function subitemAtual(itens) {
    const arquivo = location.pathname.split("/").pop() || "index.html";
    const busca = new URLSearchParams(location.search);
    // Filtros que mudam o item do menu (ex.: vendas.html?situacao=concluidas, financeiro.html?tipo=Pagar)
    const filtro = ["situacao", "tipo"].find((k) => busca.has(k));
    const local = arquivo + (filtro ? `?${filtro}=${busca.get(filtro)}` : "") + location.hash;
    // "Cadastrar" só fica marcado no cadastro NOVO (sem ?id=): editando um, marca só o grupo.
    if (busca.has("id")) return null;
    return itens.find((i) => i.href === local)
        ?? (location.hash ? null : itens.find((i) => i.href === arquivo + location.hash));
  }

  function htmlSubmenu(item, aberto) {
    const atual = subitemAtual(item.itens);
    const subitens = item.itens
      .filter((i) => podeItem(i.permissao))
      .map((i) => {
        if (!item.pronto || !i.href) {
          return `<li><span class="submenu__item submenu__item--breve">${i.texto}</span></li>`;
        }
        const ativo = i === atual;
        return `<li><a class="submenu__item${ativo ? " submenu__item--ativo" : ""}" href="${i.href}"
                       ${ativo ? 'aria-current="page"' : ""}>${i.texto}</a></li>`;
      })
      .join("");
    return `<ul class="submenu" id="submenu-${item.id}" ${aberto ? "" : "hidden"}>${subitens}</ul>`;
  }

  function htmlMenu(paginaAtiva) {
    return menu
      .filter((item) => podeItem(item.permissao))
      .map((item) => {
        const ativo = item.id === paginaAtiva;

        // Item simples (sem submenu)
        if (!item.itens) {
          return `
            <li>
              <a class="menu__item${ativo ? " menu__item--ativo" : ""}" href="${item.href}"
                 ${ativo ? 'aria-current="page"' : ""}>
                <i class="bi bi-${item.icone}" aria-hidden="true"></i>
                <span>${item.texto}</span>
              </a>
            </li>`;
        }

        // Grupo com submenu: começa aberto se for o módulo da página atual
        return `
          <li>
            <button type="button" class="menu__item menu__grupo${ativo ? " menu__item--ativo" : ""}${item.pronto ? "" : " menu__item--breve"}"
                    aria-expanded="${ativo}" aria-controls="submenu-${item.id}" data-grupo="${item.id}">
              <i class="bi bi-${item.icone}" aria-hidden="true"></i>
              <span>${item.texto}</span>
              ${item.pronto ? '<i class="bi bi-chevron-down menu__seta" aria-hidden="true"></i>' : "<small>em breve</small>"}
            </button>
            ${htmlSubmenu(item, ativo)}
          </li>`;
      })
      .join("");
  }

  /** Abre/fecha um grupo. Abrir um fecha os outros (como um acordeão). */
  function alternarGrupo(botao) {
    const abrir = botao.getAttribute("aria-expanded") !== "true";
    document.querySelectorAll(".menu__grupo").forEach((b) => {
      const deste = b === botao;
      const fica = deste ? abrir : false;
      b.setAttribute("aria-expanded", String(fica));
      document.getElementById(b.getAttribute("aria-controls")).hidden = !fica;
    });
  }

  function montar(usuario) {
    const paginaAtiva = document.body.dataset.pagina;
    const conteudo = document.getElementById("conteudo");

    const casca = document.createElement("div");
    casca.className = "app";
    casca.innerHTML = `
      <aside class="lateral" id="lateral" aria-label="Menu principal">
        <a class="lateral__marca" href="painel.html" aria-label="Origin Systems - ir para o painel">
          <div class="placa placa--mini" aria-hidden="true">
            <div class="placa__faixa"></div>
            <div class="placa__texto">ORIGIN</div>
          </div>
        </a>
        <nav>
          <ul class="menu">${htmlMenu(paginaAtiva)}</ul>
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
              <small>${escapar(usuario.perfil || "")}</small>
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

    casca.querySelector(".menu").addEventListener("click", (e) => {
      const grupo = e.target.closest(".menu__grupo");
      if (grupo) alternarGrupo(grupo);
    });

    casca.querySelector("#btn-sair").addEventListener("click", async () => {
      await api.post("/api/auth/logout");
      window.location.replace("index.html");
    });

    document.body.classList.add("app-pronto");
  }

  /** Esconde tudo que tiver data-permissao="codigo" e o usuário não puder. */
  function aplicarPermissoes(raiz = document) {
    raiz.querySelectorAll("[data-permissao]").forEach((el) => {
      if (el === document.body) return; // a permissão da página é tratada em iniciar()
      if (!pode(el.dataset.permissao)) el.classList.add("d-none");
    });
  }

  /** Deixa um formulário só para leitura (quem pode ver mas não pode editar). */
  function somenteLeitura(form, aviso) {
    form.querySelectorAll("input, select, textarea").forEach((el) => { el.disabled = true; });
    form.querySelectorAll("[data-edicao]").forEach((el) => el.classList.add("d-none"));
    form.querySelectorAll("a.btn").forEach((a) => { if (a.textContent.trim() === "Cancelar") a.textContent = "Voltar"; });
    if (aviso) {
      const p = document.createElement("div");
      p.className = "alert alert-secondary";
      p.textContent = aviso;
      form.prepend(p);
    }
  }

  /** Página que o usuário não pode ver: troca o conteúdo por uma explicação. */
  function semPermissao() {
    document.getElementById("conteudo").innerHTML = `
      <div class="painel-vazio mt-4">
        <h1 class="h5">Você não tem acesso a esta tela</h1>
        <p>Se precisar, peça ao dono da loja para liberar no seu perfil. <a href="painel.html">Voltar ao painel</a></p>
      </div>`;
  }

  /**
   * Confere a sessão, monta o layout e devolve o usuário logado.
   * Se a página tiver <body data-permissao="...">, confere também a permissão.
   */
  async function iniciar() {
    const r = await api.get("/api/auth/me");
    if (!r.ok) {
      window.location.replace("index.html");
      return new Promise(() => {}); // nunca resolve: a página já está saindo
    }
    if (r.dados.administradorPlataforma) {
      window.location.replace("admin.html");
      return new Promise(() => {});
    }

    permissoes = new Set(r.dados.permissoes || []);
    montar(r.dados);
    aplicarPermissoes();

    const exigida = document.body.dataset.permissao;
    if (exigida && !pode(exigida)) {
      semPermissao();
      return new Promise(() => {}); // o resto da página não roda
    }
    return r.dados;
  }

  /** Recalcula qual subitem do menu fica destacado (para telas que mudam o endereço sem recarregar). */
  function atualizarMenu() {
    menu.filter((m) => m.itens).forEach((m) => {
      const atual = subitemAtual(m.itens);
      document.querySelectorAll(`#submenu-${m.id} a.submenu__item`).forEach((a) => {
        const ativo = atual && a.getAttribute("href") === atual.href;
        a.classList.toggle("submenu__item--ativo", !!ativo);
        if (ativo) a.setAttribute("aria-current", "page"); else a.removeAttribute("aria-current");
      });
    });
  }

  return { iniciar, pode, aplicarPermissoes, somenteLeitura, atualizarMenu };
})();
