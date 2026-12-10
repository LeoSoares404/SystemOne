// =========================================================
// Tela "Consultar placa": consulta avulsa (sem precisar abrir o cadastro do veículo).
// Mostra o resultado, avisa se o carro já está no estoque e leva os dados para o cadastro.
// =========================================================
const $ = (id) => document.getElementById(id);
let ultima = null;

function mostrarErro(texto) {
  $("alerta").textContent = texto;
  $("alerta").classList.toggle("d-none", !texto);
}

/** O carro dessa placa já está cadastrado na loja? (qualquer situação, inclusive vendido) */
async function veiculoDaPlaca(placa) {
  if (!layout.pode("estoque.ver")) return null;
  const r = await api.get(`/api/veiculos?${new URLSearchParams({ busca: placa, todos: "true" })}`);
  return r.ok ? r.dados.itens.find((v) => v.placa === placa) ?? null : null;
}

async function mostrarResultado(r) {
  ultima = r;
  const existente = await veiculoDaPlaca(r.placa);
  let acoes = "";
  if (existente) {
    acoes = `
      <a class="btn btn-outline-primary btn-sm" href="veiculo.html?id=${existente.id}">Abrir o veículo no estoque</a>
      <span class="small text-secondary">Essa placa já está cadastrada
        (${formato.escapar(existente.marca)} ${formato.escapar(existente.modelo)} · ${formato.escapar(formato.nomes.status?.[existente.status] ?? existente.status)}${existente.empresaNome && layout.variasEmpresas() ? ` · ${formato.escapar(existente.empresaNome)}` : ""}).</span>`;
  } else if (r.encontrado) {
    acoes = `
      <button type="button" class="btn btn-primary btn-sm" id="btn-cadastrar">Cadastrar no estoque com esses dados</button>
      <span class="small text-secondary">Confira depois: a base pode ter erros ou estar desatualizada.</span>`;
  }
  $("resultado").innerHTML = consultaPlaca.html(r, acoes);
}

async function consultar(placa) {
  mostrarErro("");
  const campo = $("placa").closest(".placa-campo");
  if (!consultaPlaca.valida(placa)) {
    campo.classList.add("placa-campo--invalida");
    $("placa").focus();
    return mostrarErro("Digite a placa no formato ABC1234 ou ABC1D23.");
  }
  campo.classList.remove("placa-campo--invalida");
  const botao = $("btn-consultar");
  botao.disabled = true;
  botao.innerHTML = '<span class="spinner-border spinner-border-sm me-1" aria-hidden="true"></span>Consultando…';
  const r = await consultaPlaca.consultar(placa);
  botao.disabled = false;
  botao.innerHTML = '<i class="bi bi-search me-1" aria-hidden="true"></i>Consultar';
  if (!r.ok) return mostrarErro(r.mensagem);
  await mostrarResultado(r.dados);
  carregarHistorico();
}

async function carregarHistorico() {
  const r = await api.get("/api/placas/consultas?dias=30");
  if (!r.ok) {
    $("historico").innerHTML = `<p class="text-secondary">${formato.escapar(api.mensagemDeErro(r, "Não foi possível carregar o histórico."))}</p>`;
    return;
  }
  const { itens, quantidade, total } = r.dados;
  $("resumo-historico").textContent = quantidade
    ? `${quantidade} ${quantidade === 1 ? "consulta" : "consultas"} · gasto ${formato.dinheiro(total)}`
    : "";
  if (!quantidade) {
    $("historico").innerHTML = '<p class="text-secondary">Nenhuma consulta nos últimos 30 dias.</p>';
    return;
  }
  const linhas = itens.map((c) => `
    <tr>
      <td><button type="button" class="link-placa" data-placa="${formato.escapar(c.placa)}"
                  title="Ver de novo${c.encontrado ? " (sem custo)" : ""}"><span class="placa-chip">${formato.placa(c.placa)}</span></button></td>
      <td>${formato.dataHora(c.consultadaEm)}</td>
      <td class="d-none d-md-table-cell">${formato.escapar(c.usuarioNome || "—")}</td>
      <td>${c.encontrado ? "Achada" : '<span class="text-secondary">Não achada</span>'}</td>
      <td class="text-end">${c.gratis ? "Grátis" : formato.dinheiro(c.preco)}</td>
    </tr>`).join("");
  $("historico").innerHTML = `
    <div class="tabela-cartao table-responsive">
      <table class="table tabela-consultas mb-0">
        <thead><tr><th>Placa</th><th>Quando</th><th class="d-none d-md-table-cell">Quem</th><th>Resultado</th><th class="text-end">Custo</th></tr></thead>
        <tbody>${linhas}</tbody>
      </table>
    </div>`;
}

// Digitando: só letras e números, em maiúsculas
$("placa").addEventListener("input", () => {
  const limpo = consultaPlaca.normalizar($("placa").value).slice(0, 7);
  if ($("placa").value !== limpo) $("placa").value = limpo;
  $("placa").closest(".placa-campo").classList.remove("placa-campo--invalida");
});

$("form-placa").addEventListener("submit", (e) => {
  e.preventDefault();
  consultar(consultaPlaca.normalizar($("placa").value));
});

$("resultado").addEventListener("click", (e) => {
  if (e.target.id !== "btn-cadastrar" || !ultima) return;
  try { sessionStorage.setItem(consultaPlaca.CHAVE_CADASTRO, JSON.stringify(ultima)); } catch { /* segue sem preencher */ }
  location.href = `veiculo.html?placa=${encodeURIComponent(ultima.placa)}`;
});

// Clicar numa placa do histórico consulta de novo (achada nos últimos 30 dias = sem custo)
$("historico").addEventListener("click", (e) => {
  const botao = e.target.closest("[data-placa]");
  if (!botao) return;
  $("placa").value = botao.dataset.placa;
  consultar(botao.dataset.placa);
  window.scrollTo({ top: 0, behavior: "smooth" });
});

layout.iniciar().then(async () => {
  if (!layout.pode("estoque.editar")) {
    window.location.replace("painel.html");
    return;
  }
  const s = await api.get("/api/placas/status");
  if (!(s.ok && s.dados.disponivel)) {
    $("form-placa").classList.add("d-none");
    $("indisponivel").classList.remove("d-none");
  } else if (s.dados.chaveDeTeste) {
    $("texto-placa").textContent = "Chave de TESTE: use as placas TST0001 (achada), TST0002 (não achada) ou TST0003 (fora do ar).";
  }
  carregarHistorico();
});
