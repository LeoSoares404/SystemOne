// =========================================================
// Funções comuns para conversar com a API.
// O login fica num cookie HttpOnly, então o JavaScript nunca toca no token:
// o navegador envia o cookie sozinho em cada requisição.
// =========================================================
const api = {
  async requisitar(metodo, url, corpo) {
    const resposta = await fetch(url, {
      method: metodo,
      credentials: "same-origin",
      headers: corpo ? { "Content-Type": "application/json" } : {},
      body: corpo ? JSON.stringify(corpo) : undefined,
    });

    let dados = null;
    const tipo = resposta.headers.get("content-type") || "";
    if (tipo.includes("json")) dados = await resposta.json();

    return { ok: resposta.ok, status: resposta.status, dados };
  },

  post(url, corpo) { return this.requisitar("POST", url, corpo); },

  /** Envia arquivo(s) como formulário multipart. O navegador monta o cabeçalho sozinho. */
  async enviarFormulario(url, formData) {
    const resposta = await fetch(url, { method: "POST", credentials: "same-origin", body: formData });
    const tipo = resposta.headers.get("content-type") || "";
    const dados = tipo.includes("json") ? await resposta.json() : null;
    return { ok: resposta.ok, status: resposta.status, dados };
  },
  get(url) { return this.requisitar("GET", url); },

  /** Pega a mensagem de erro que a API mandou, seja qual for o formato. */
  mensagemDeErro(resultado, padrao) {
    const d = resultado.dados;
    if (resultado.status === 429) return "Muitas tentativas. Aguarde um minuto e tente de novo.";
    if (d?.mensagem) return d.mensagem;
    if (d?.errors) return Object.values(d.errors).flat().join(" ");
    if (d?.detail) return d.detail;
    return padrao;
  },
};
