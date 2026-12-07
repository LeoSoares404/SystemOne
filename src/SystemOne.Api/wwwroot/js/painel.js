// =========================================================
// Painel
// =========================================================
layout.iniciar().then((usuario) => {
  const primeiroNome = usuario.nome.split(" ")[0];
  document.getElementById("saudacao").textContent = `Olá, ${primeiroNome}!`;
});
