// =========================================================
// Listagem de funcionários
// =========================================================
const campoBusca = document.getElementById("busca");
const campoSituacao = document.getElementById("filtro-situacao");
const corpo = document.getElementById("linhas");
const resumo = document.getElementById("resumo");

function textoComissao(f) {
  if (f.tipoComissao === "ValorFixo") return `${formato.dinheiro(f.valorComissao)} por carro`;
  if (f.tipoComissao === "Percentual") return `${formato.numero(f.valorComissao)}% da venda`;
  if (f.tipoComissao === "InformarNaVenda") return "na hora da venda";
  return '<span class="text-secondary">sem comissão</span>';
}

function linha(f) {
  return `
    <tr data-id="${f.id}" tabindex="0" role="link" aria-label="Abrir ${formato.escapar(f.nome)}">
      <td>
        <div class="fw-semibold">${formato.escapar(f.nome)}</div>
        <div class="small text-secondary d-md-none">${formato.escapar(f.cargo || "")}</div>
      </td>
      <td class="d-none d-md-table-cell">${formato.escapar(f.cargo || "—")}</td>
      <td class="text-nowrap">${f.celular ? formato.telefone(f.celular) : '<span class="text-secondary">—</span>'}</td>
      <td class="d-none d-lg-table-cell">${formato.data(f.dataAdmissao)}</td>
      ${layout.pode("funcionarios.salarios") ? `<td class="d-none d-md-table-cell text-nowrap">${textoComissao(f)}</td>` : ""}
      <td>${f.ativo ? '<span class="etiqueta etiqueta--disponivel">Trabalhando</span>' : '<span class="etiqueta etiqueta--devolvido">Desligado</span>'}</td>
    </tr>`;
}

async function carregar() {
  const p = new URLSearchParams({ situacao: campoSituacao.value });
  if (campoBusca.value.trim()) p.set("busca", campoBusca.value.trim());

  const r = await api.get(`/api/funcionarios?${p}`);
  if (!r.ok) {
    corpo.innerHTML = `<tr><td colspan="6" class="text-center text-danger py-5">
      ${formato.escapar(api.mensagemDeErro(r, "Não foi possível carregar os funcionários."))}</td></tr>`;
    return;
  }

  const { itens, ativos } = r.dados;
  resumo.innerHTML = `<div><strong>${ativos}</strong> ${ativos === 1 ? "pessoa trabalhando" : "pessoas trabalhando"} na loja</div>`;

  const filtrando = campoBusca.value.trim() || campoSituacao.value !== "ativos";
  corpo.innerHTML = itens.length
    ? itens.map(linha).join("")
    : `<tr><td colspan="6" class="vazio">${filtrando
        ? "Nenhum funcionário encontrado."
        : layout.pode("funcionarios.editar")
          ? 'Nenhum funcionário cadastrado. <a href="funcionario.html">Cadastre o primeiro</a>.'
          : "Nenhum funcionário cadastrado."}</td></tr>`;
}

const abrir = (tr) => { window.location.href = `funcionario.html?id=${tr.dataset.id}`; };
corpo.addEventListener("click", (e) => { const tr = e.target.closest("tr[data-id]"); if (tr) abrir(tr); });
corpo.addEventListener("keydown", (e) => { const tr = e.target.closest("tr[data-id]"); if (tr && e.key === "Enter") abrir(tr); });

let espera;
campoBusca.addEventListener("input", () => { clearTimeout(espera); espera = setTimeout(carregar, 300); });
campoSituacao.addEventListener("change", carregar);
document.getElementById("filtros").addEventListener("submit", (e) => { e.preventDefault(); carregar(); });

layout.iniciar().then(carregar);
