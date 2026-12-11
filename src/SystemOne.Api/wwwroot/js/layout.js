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
  // "itens": opções do grupo, sempre abertas embaixo do título.
  const menu = [
    { id: "painel", texto: "Painel", href: "painel.html", icone: "speedometer2", pronto: true },
    { id: "placas", texto: "Consultar placa", href: "placas.html", icone: "search", pronto: true, permissao: "estoque.editar" },
    {
      id: "estoque", texto: "Estoque", icone: "car-front", pronto: true, permissao: "estoque.ver",
      itens: [
        { texto: "Veículos no pátio", href: "estoque.html", icone: "car-front" },
        { texto: "Cadastrar veículo", href: "veiculo.html", permissao: "estoque.editar", icone: "plus-circle" },
        { texto: "Vendidos", href: "estoque.html?situacao=Vendido", icone: "bag-check" },
      ],
    },
    {
      id: "vendas", texto: "Vendas", icone: "receipt", pronto: true, permissao: "vendas.ver",
      itens: [
        { texto: "Nova negociação", href: "venda.html", permissao: "vendas.negociar", icone: "cart-plus" },
        { texto: "Em andamento", href: "vendas.html", icone: "hourglass-split" },
        { texto: "Vendas concluídas", href: "vendas.html?situacao=concluidas", icone: "check2-circle" },
      ],
    },
    {
      id: "clientes", texto: "Clientes", icone: "people", pronto: true, permissao: "clientes.ver",
      itens: [
        { texto: "Lista de clientes", href: "clientes.html", icone: "people" },
        { texto: "Cadastrar cliente", href: "cliente.html", permissao: "clientes.editar", icone: "person-plus" },
      ],
    },
    {
      id: "funcionarios", texto: "Funcionários", icone: "person-badge", pronto: true, permissao: "funcionarios.ver",
      itens: [
        { texto: "Lista de funcionários", href: "funcionarios.html", icone: "person-badge" },
        { texto: "Cadastrar funcionário", href: "funcionario.html", permissao: "funcionarios.editar", icone: "person-plus" },
      ],
    },
    {
      id: "financeiro", texto: "Financeiro", icone: "cash-coin", pronto: true, permissao: "financeiro.ver",
      itens: [
        { texto: "Visão geral", href: "financeiro-visao.html", icone: "graph-up" },
        { texto: "Contas a receber", href: "financeiro.html?tipo=Receber", icone: "arrow-down-circle" },
        { texto: "Contas a pagar", href: "financeiro.html?tipo=Pagar", icone: "arrow-up-circle" },
        { texto: "Caixa e bancos", href: "caixa.html", icone: "bank" },
      ],
    },
    {
      id: "relatorios", texto: "Relatórios", icone: "file-earmark-bar-graph", pronto: true, permissao: "relatorios.ver",
      itens: [
        { texto: "Vendas", href: "relatorios.html?tipo=vendas", icone: "receipt" },
        { texto: "Comissões", href: "relatorios.html?tipo=comissoes", permissao: "funcionarios.salarios", icone: "percent" },
        { texto: "Estoque e custos", href: "relatorios.html?tipo=estoque", icone: "car-front" },
        { texto: "Fluxo de caixa", href: "relatorios.html?tipo=fluxo", icone: "bar-chart-line" },
      ],
    },
    {
      id: "configuracoes", texto: "Configurações", icone: "gear", pronto: true,
      permissao: ["configuracoes.usuarios", "configuracoes.loja"],
      itens: [
        { texto: "Dados da loja", href: "loja.html", permissao: "configuracoes.loja", icone: "shop" },
        { texto: "Contratos", href: "contratos.html", permissao: "configuracoes.loja", icone: "file-earmark-text" },
        { texto: "Usuários", href: "configuracoes.html", permissao: "configuracoes.usuarios", icone: "person-gear" },
        { texto: "Perfis e permissões", href: "configuracoes.html#perfis", permissao: "configuracoes.usuarios", icone: "shield-lock" },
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
          return `<li><span class="submenu__item submenu__item--breve"><i class="bi bi-${i.icone}" aria-hidden="true"></i><span>${i.texto}</span></span></li>`;
        }
        const ativo = i === atual;
        return `<li><a class="submenu__item${ativo ? " submenu__item--ativo" : ""}" href="${i.href}"
                       ${ativo ? 'aria-current="page"' : ""}><i class="bi bi-${i.icone}" aria-hidden="true"></i><span>${i.texto}</span></a></li>`;
      })
      .join("");
    return `<ul class="submenu" id="submenu-${item.id}" aria-label="${item.texto}">${subitens}</ul>`;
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

        // Grupo: título fixo (sem clicar) com as opções sempre abertas embaixo
        return `
          <li class="menu__secao">
            <div class="menu__titulo${ativo ? " menu__titulo--ativo" : ""}${item.pronto ? "" : " menu__item--breve"}">
              <span>${item.texto}</span>
              ${item.pronto ? "" : "<small>em breve</small>"}
            </div>
            ${htmlSubmenu(item, true)}
          </li>`;
      })
      .join("");
  }

  /** Seletor de empresa (CNPJ) no topo: só aparece quando o usuário vê mais de uma. Muda o financeiro. */
  function htmlSeletorEmpresa(usuario) {
    const empresas = usuario.empresas || [];
    if (empresas.length < 2) return "";
    const atual = usuario.empresaAtual || "todas";
    const opcoes = empresas.map((e) =>
      `<option value="${e.id}" ${e.id === atual ? "selected" : ""}>${escapar(e.nome)}</option>`).join("");
    return `
      <label class="topo__empresa" title="Empresa (CNPJ): muda o financeiro, as vendas e o painel. O estoque é das duas.">
        <span class="visually-hidden">Empresa</span>
        <i class="bi bi-buildings" aria-hidden="true"></i>
        <select id="seletor-empresa" class="form-select form-select-sm">
          ${opcoes}
          <option value="todas" ${atual === "todas" ? "selected" : ""}>${empresas.length === 2 ? "As duas" : "Todas"}</option>
        </select>
      </label>`;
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
        <nav class="lateral__nav">
          <ul class="menu">${htmlMenu(paginaAtiva)}</ul>
        </nav>
        <div class="lateral__usuario">
          <span class="avatar" aria-hidden="true">${escapar((usuario.nome || "?").trim().charAt(0).toUpperCase())}</span>
          <span class="lateral__nome">${escapar(usuario.nome)}<small>${escapar(usuario.perfil || "")}</small></span>
          <button type="button" id="btn-sair" class="lateral__sair" aria-label="Sair do sistema" title="Sair">
            <i class="bi bi-box-arrow-right" aria-hidden="true"></i>
          </button>
        </div>
      </aside>

      <div class="app__principal">
        <header class="topo">
          <button type="button" class="btn topo__menu" id="btn-menu"
                  aria-controls="lateral" aria-expanded="false" aria-label="Abrir menu">
            <i class="bi bi-list" aria-hidden="true"></i>
          </button>
          <div class="topo__loja">${escapar(usuario.lojaNome)}</div>
          ${htmlSeletorEmpresa(usuario)}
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


    casca.querySelector("#seletor-empresa")?.addEventListener("change", (e) => {
      try { localStorage.setItem(api.CHAVE_EMPRESA, e.target.value); } catch { /* sem armazenamento: fica na escolhida */ }
      window.location.reload();
    });

    casca.querySelector("#btn-sair").addEventListener("click", async () => {
      await api.post("/api/auth/logout");
      window.location.replace("index.html");
    });

    // Menu maior que a tela: rola até a opção aberta, para ela aparecer
    casca.querySelector('.lateral__nav [aria-current="page"]')?.scrollIntoView({ block: "nearest" });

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
      window.location.replace("admin-visao.html");
      return new Promise(() => {});
    }

    permissoes = new Set(r.dados.permissoes || []);
    usuarioAtual = r.dados;
    // Empresa guardada que o usuário não vê mais (tirada pelo dono): volta para o padrão
    const guardada = api.empresaEscolhida();
    if (guardada && guardada !== "todas" && !(r.dados.empresas || []).some((e) => e.id === guardada)) {
      try { localStorage.removeItem(api.CHAVE_EMPRESA); } catch { /* ok */ }
    }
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

  let usuarioAtual = null;
  /** Empresas (CNPJ) que o usuário vê; mais de uma = mostra as colunas/campos de "Loja". */
  const empresas = () => usuarioAtual?.empresas || [];
  const variasEmpresas = () => empresas().length > 1;
  /** Empresa escolhida no topo (null = todas). */
  const empresaAtual = () => usuarioAtual?.empresaAtual || null;

  return { iniciar, pode, aplicarPermissoes, somenteLeitura, atualizarMenu, empresas, variasEmpresas, empresaAtual };
})();
