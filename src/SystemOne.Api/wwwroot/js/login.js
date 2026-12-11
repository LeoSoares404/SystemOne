// =========================================================
// Tela de login
// =========================================================
const form = document.getElementById("form-login");
const campoEmail = document.getElementById("email");
const campoSenha = document.getElementById("senha");
const campoLembrar = document.getElementById("lembrar");
const alerta = document.getElementById("alerta");
const botao = document.getElementById("btn-entrar");
const botaoMostrar = document.getElementById("mostrar-senha");

// Se já existe uma sessão válida, vai direto pro painel.
const destino = (usuario) => (usuario.administradorPlataforma ? "admin-visao.html" : "painel.html");

api.get("/api/auth/me").then((r) => {
  if (r.ok) window.location.replace(destino(r.dados));
});

botaoMostrar.addEventListener("click", () => {
  const mostrando = campoSenha.type === "text";
  campoSenha.type = mostrando ? "password" : "text";
  botaoMostrar.textContent = mostrando ? "Mostrar" : "Ocultar";
  botaoMostrar.setAttribute("aria-pressed", String(!mostrando));
  botaoMostrar.setAttribute("aria-label", mostrando ? "Mostrar senha" : "Ocultar senha");
});

function mostrarErro(texto) {
  alerta.textContent = texto;
  alerta.classList.remove("d-none");
}

function carregando(ativo) {
  botao.disabled = ativo;
  botao.querySelector(".spinner-border").classList.toggle("d-none", !ativo);
  botao.querySelector(".rotulo").textContent = ativo ? "Entrando…" : "Entrar";
}

form.addEventListener("submit", async (evento) => {
  evento.preventDefault();
  alerta.classList.add("d-none");

  const email = campoEmail.value.trim();
  const senha = campoSenha.value;

  if (!email || !senha) {
    mostrarErro("Preencha o e-mail e a senha.");
    (email ? campoSenha : campoEmail).focus();
    return;
  }

  carregando(true);
  try {
    const r = await api.post("/api/auth/login", { email, senha, lembrar: campoLembrar.checked });

    if (r.ok) {
      window.location.replace(destino(r.dados));
      return;
    }

    mostrarErro(api.mensagemDeErro(r, "Não foi possível entrar. Tente novamente."));
    campoSenha.value = "";
    campoSenha.focus();
  } catch {
    mostrarErro("Sem conexão com o servidor. Verifique a internet e tente de novo.");
  } finally {
    carregando(false);
  }
});
