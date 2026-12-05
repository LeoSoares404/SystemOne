// =========================================================
// Painel (temporário): mostra quem está logado e permite sair.
// =========================================================
(async () => {
  const r = await api.get("/api/auth/me");

  if (!r.ok) {
    window.location.replace("index.html");
    return;
  }

  const usuario = r.dados;
  document.getElementById("loja-nome").textContent = usuario.lojaNome;
  document.getElementById("usuario-nome").textContent = usuario.nome;
  document.getElementById("saudacao").textContent = `Olá, ${usuario.nome.split(" ")[0]}!`;
})();

document.getElementById("btn-sair").addEventListener("click", async () => {
  await api.post("/api/auth/logout");
  window.location.replace("index.html");
});
