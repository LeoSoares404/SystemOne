// =========================================================
// Componente de documentos (enviar, listar, abrir, remover).
// Usado no veículo e no cliente. A página precisa ter os elementos:
//   #lista-arquivos, #area-envio, #arquivo-input, #arquivo-tipo
//
// const docs = criarDocumentos({
//   url: () => veiculoId ? `/api/veiculos/${veiculoId}/arquivos` : null,  // null = ainda não salvo
//   nomes: { Crlv: "CRLV", ... },
//   lista: () => veiculoAtual?.arquivos ?? [],
//   aoAtualizar: (dados) => { veiculoAtual = dados; ... },
//   erro: mostrarErro, sucesso: mostrarSucesso,
// });
// =========================================================
function criarDocumentos({ url, nomes, lista, aoAtualizar, erro, sucesso, podeEditar = () => true }) {
  const TIPOS_ACEITOS = ["application/pdf", "image/jpeg", "image/png", "image/webp"];
  const TAMANHO_MAXIMO = 15 * 1024 * 1024;
  const el = (id) => document.getElementById(id);
  let pendentes = []; // antes de salvar o cadastro, os arquivos esperam numa fila

  const tamanho = (bytes) =>
    bytes < 1024 * 1024
      ? `${Math.max(1, Math.round(bytes / 1024))} KB`
      : `${(bytes / 1024 / 1024).toFixed(1).replace(".", ",")} MB`;

  const icone = (tipoConteudo) =>
    tipoConteudo === "application/pdf" ? "bi-file-earmark-pdf" : "bi-file-earmark-image";

  function render() {
    const base = url();
    const enviados = lista().map((a) => `
      <li>
        <i class="bi ${icone(a.tipoConteudo)} lista-arquivos__icone" aria-hidden="true"></i>
        <div class="lista-arquivos__info">
          <a href="${base}/${a.id}" target="_blank" rel="noopener" class="fw-semibold">${nomes[a.tipo] || a.tipo}</a>
          <div class="small text-secondary text-truncate">
            ${formato.escapar(a.nomeOriginal)} · ${tamanho(a.tamanhoBytes)} · ${formato.dataHora(a.enviadoEm)}
          </div>
        </div>
        <a class="btn btn-link btn-sm p-0" href="${base}/${a.id}?baixar=true"
           aria-label="Baixar ${formato.escapar(a.nomeOriginal)}"><i class="bi bi-download" aria-hidden="true"></i></a>
        ${podeEditar() ? `<button type="button" class="btn btn-link btn-sm text-danger p-0" data-remover-arquivo="${a.id}"
                aria-label="Remover ${formato.escapar(a.nomeOriginal)}">Remover</button>` : ""}
      </li>`);

    const naFila = pendentes.map((p, i) => `
      <li class="lista-arquivos__pendente">
        <i class="bi ${icone(p.arquivo.type)} lista-arquivos__icone" aria-hidden="true"></i>
        <div class="lista-arquivos__info">
          <span class="fw-semibold">${nomes[p.tipo]}</span>
          <div class="small text-secondary text-truncate">
            ${formato.escapar(p.arquivo.name)} · ${tamanho(p.arquivo.size)} · será enviado ao salvar
          </div>
        </div>
        <button type="button" class="btn btn-link btn-sm text-danger p-0" data-remover-pendente="${i}">Tirar</button>
      </li>`);

    const itens = [...enviados, ...naFila];
    el("area-envio").classList.toggle("d-none", !podeEditar());
    el("lista-arquivos").innerHTML = itens.length
      ? itens.join("")
      : '<li class="text-secondary small lista-arquivos__vazio">Nenhum documento anexado.</li>';
  }

  function problema(arquivo) {
    if (!TIPOS_ACEITOS.includes(arquivo.type)) return `"${arquivo.name}": formato não aceito (use PDF, JPG, PNG ou WEBP).`;
    if (arquivo.size > TAMANHO_MAXIMO) return `"${arquivo.name}": passa de 15 MB.`;
    return null;
  }

  async function enviarUm(arquivo, tipo) {
    const dados = new FormData();
    dados.append("arquivo", arquivo);
    dados.append("tipo", tipo);
    const r = await api.enviarFormulario(url(), dados);
    if (r.ok) aoAtualizar(r.dados);
    return r;
  }

  async function receber(arquivos) {
    const tipo = el("arquivo-tipo").value;
    const erros = [];
    let enviados = 0;

    for (const arquivo of arquivos) {
      const p = problema(arquivo);
      if (p) { erros.push(p); continue; }

      if (!url()) { pendentes.push({ arquivo, tipo }); continue; }

      el("area-envio").classList.add("envio--enviando");
      const r = await enviarUm(arquivo, tipo);
      el("area-envio").classList.remove("envio--enviando");
      if (r.ok) enviados++;
      else erros.push(`"${arquivo.name}": ${api.mensagemDeErro(r, "não foi possível enviar.")}`);
    }

    render();
    if (erros.length) erro(erros.join(" "));
    else if (enviados) sucesso(enviados > 1 ? "Documentos enviados." : "Documento enviado.");
  }

  /** Depois de salvar um cadastro novo: envia a fila. Devolve as falhas. */
  async function enviarPendentes() {
    const falhas = [];
    for (const p of pendentes) {
      const r = await enviarUm(p.arquivo, p.tipo);
      if (!r.ok) falhas.push(`"${p.arquivo.name}" (${api.mensagemDeErro(r, "erro no envio")}).`);
    }
    pendentes = [];
    render();
    return falhas;
  }

  // ----- eventos -----
  el("arquivo-input").addEventListener("change", (e) => {
    receber([...e.target.files]);
    e.target.value = ""; // permite escolher o mesmo arquivo de novo
  });

  const area = el("area-envio");
  ["dragenter", "dragover"].forEach((ev) => area.addEventListener(ev, (e) => {
    e.preventDefault();
    area.classList.add("envio--arrastando");
  }));
  ["dragleave", "drop"].forEach((ev) => area.addEventListener(ev, (e) => {
    e.preventDefault();
    area.classList.remove("envio--arrastando");
  }));
  area.addEventListener("drop", (e) => receber([...e.dataTransfer.files]));

  el("lista-arquivos").addEventListener("click", async (e) => {
    const pendente = e.target.closest("[data-remover-pendente]");
    if (pendente) {
      pendentes.splice(Number(pendente.dataset.removerPendente), 1);
      render();
      return;
    }

    const botao = e.target.closest("[data-remover-arquivo]");
    if (!botao || !confirm("Remover este documento?")) return;

    const r = await api.requisitar("DELETE", `${url()}/${botao.dataset.removerArquivo}`);
    if (!r.ok) return erro(api.mensagemDeErro(r, "Não foi possível remover o documento."));
    aoAtualizar(r.dados);
    render();
    sucesso("Documento removido.");
  });

  return { render, enviarPendentes, temPendentes: () => pendentes.length > 0 };
}
