// =========================================================
// Campos especiais usados em várias telas.
//
// Dinheiro: <input type="text" inputmode="numeric" data-moeda>
//   A pessoa digita só números e o valor vai se formando da direita para a esquerda,
//   como em app de banco: 4 → 0,04 · 450000 → 4.500,00
//   Limite padrão: 99.999.999,99 (mude com data-max-digitos).
// =========================================================
const campos = (() => {
  const formatador = new Intl.NumberFormat("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

  function formatarDigitos(digitos, maxDigitos) {
    const d = digitos.replace(/\D/g, "").replace(/^0+/, "").slice(0, maxDigitos);
    if (!d) return "";
    return formatador.format(Number(d) / 100);
  }

  /** Lê o valor do campo como número (4500.5) ou null se vazio. */
  function lerMoeda(el) {
    const d = el.value.replace(/\D/g, "");
    return d ? Number(d) / 100 : null;
  }

  /** Escreve um número (4500.5) no campo já formatado ("4.500,50"). */
  function escreverMoeda(el, valor) {
    el.value = valor === null || valor === undefined || valor === "" ? "" : formatador.format(Number(valor));
  }

  const ehMoeda = (el) => el?.dataset?.moeda !== undefined;

  document.addEventListener("input", (e) => {
    const el = e.target;
    if (!ehMoeda(el)) return;
    const max = Number(el.dataset.maxDigitos || 10);
    el.value = formatarDigitos(el.value, max);
    // Com a máscara, o cursor fica sempre no fim (o valor cresce da direita)
    el.setSelectionRange(el.value.length, el.value.length);
  });

  // Ao focar, cursor no fim
  document.addEventListener("focusin", (e) => {
    if (ehMoeda(e.target)) requestAnimationFrame(() => e.target.setSelectionRange(e.target.value.length, e.target.value.length));
  });

  // -------------------------------------------------------
  // Máscaras enquanto digita: <input data-mascara="telefone|cep|cpf|cnpj">
  // -------------------------------------------------------
  const digitos = (v) => String(v ?? "").replace(/\D/g, "");

  const mascaras = {
    telefone: (v) => {
      const d = digitos(v).slice(0, 11);
      if (d.length <= 2) return d;
      if (d.length <= 6) return `(${d.slice(0, 2)}) ${d.slice(2)}`;
      if (d.length <= 10) return `(${d.slice(0, 2)}) ${d.slice(2, 6)}-${d.slice(6)}`;
      return `(${d.slice(0, 2)}) ${d.slice(2, 7)}-${d.slice(7)}`;
    },
    cep: (v) => {
      const d = digitos(v).slice(0, 8);
      return d.length > 5 ? `${d.slice(0, 5)}-${d.slice(5)}` : d;
    },
    cpf: (v) => {
      const d = digitos(v).slice(0, 11);
      return d.replace(/(\d{3})(\d)/, "$1.$2").replace(/(\d{3})(\d)/, "$1.$2").replace(/(\d{3})(\d{1,2})$/, "$1-$2");
    },
    cnpj: (v) => {
      const d = digitos(v).slice(0, 14);
      return d.replace(/^(\d{2})(\d)/, "$1.$2").replace(/^(\d{2})\.(\d{3})(\d)/, "$1.$2.$3")
              .replace(/\.(\d{3})(\d)/, ".$1/$2").replace(/(\d{4})(\d)/, "$1-$2");
    },
  };

  function aplicarMascara(el) {
    const m = mascaras[el.dataset.mascara];
    if (m) el.value = m(el.value);
  }

  /** Reaplica as máscaras depois de preencher um formulário com dados da API. */
  const aplicarMascaras = (raiz = document) => raiz.querySelectorAll("[data-mascara]").forEach(aplicarMascara);

  document.addEventListener("input", (e) => { if (e.target.dataset?.mascara) aplicarMascara(e.target); });

  // -------------------------------------------------------
  // Filtros: o campo nem deixa digitar o que não faz sentido. <input data-filtro="...">
  // -------------------------------------------------------
  const filtros = {
    digitos: (v) => v.replace(/\D/g, ""),
    // RG: números, ponto, hífen e X (alguns estados usam X como dígito)
    rg: (v) => v.toUpperCase().replace(/[^0-9X.\-]/g, ""),
    // Órgão emissor: letras, barra, hífen e espaço (SSP/MS, DETRAN-MS)
    orgao: (v) => v.normalize("NFD").replace(/[̀-ͯ]/g, "").toUpperCase().replace(/[^A-Z/ \-]/g, ""),
    categoriaCnh: (v) => v.toUpperCase().replace(/[^A-E]/g, ""),
    uf: (v) => v.toUpperCase().replace(/[^A-Z]/g, ""),
    // Nome de pessoa: sem números nem símbolos (acentos, apóstrofo e hífen ok)
    nome: (v) => v.replace(/[^\p{L} '\-.]/gu, ""),
  };
  document.addEventListener("input", (e) => {
    const filtro = filtros[e.target.dataset?.filtro];
    if (!filtro) return;
    const depois = filtro(e.target.value);
    if (depois !== e.target.value) e.target.value = depois;
  });

  // Datas que não podem ser no futuro: o calendário já para em hoje. <input type="date" data-nao-futuro>
  const hoje = new Date();
  const hojeIso = `${hoje.getFullYear()}-${String(hoje.getMonth() + 1).padStart(2, "0")}-${String(hoje.getDate()).padStart(2, "0")}`;
  document.querySelectorAll("[data-nao-futuro]").forEach((el) => { el.max = hojeIso; });

  // -------------------------------------------------------
  // CPF / CNPJ (mesma regra do servidor, para avisar na hora)
  // -------------------------------------------------------
  function cpfValido(valor) {
    const d = digitos(valor);
    if (d.length !== 11 || /^(\d)\1+$/.test(d)) return false;
    const dv = (n) => {
      let soma = 0;
      for (let i = 0; i < n; i++) soma += Number(d[i]) * (n + 1 - i);
      const resto = soma % 11;
      return resto < 2 ? 0 : 11 - resto;
    };
    return dv(9) === Number(d[9]) && dv(10) === Number(d[10]);
  }

  function cnpjValido(valor) {
    const d = digitos(valor);
    if (d.length !== 14 || /^(\d)\1+$/.test(d)) return false;
    const dv = (pesos) => {
      const soma = pesos.reduce((s, p, i) => s + Number(d[i]) * p, 0);
      const resto = soma % 11;
      return resto < 2 ? 0 : 11 - resto;
    };
    return dv([5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) === Number(d[12])
        && dv([6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) === Number(d[13]);
  }

  // -------------------------------------------------------
  // CEP → endereço (ViaCEP, serviço gratuito). Passe os ids dos campos.
  // -------------------------------------------------------
  function ligarCep({ cep, logradouro, bairro, cidade, uf, numero, info }) {
    const el = (id) => document.getElementById(id);
    let ultimo = "";
    el(cep).addEventListener("input", async () => {
      const valor = digitos(el(cep).value);
      if (valor.length !== 8 || valor === ultimo) return;
      ultimo = valor;

      const aviso = el(info);
      aviso.textContent = "Buscando endereço…";
      aviso.classList.remove("text-danger");
      try {
        const resposta = await fetch(`https://viacep.com.br/ws/${valor}/json/`);
        const d = await resposta.json();
        if (d.erro) throw new Error("CEP não encontrado.");
        el(logradouro).value = d.logradouro || el(logradouro).value;
        el(bairro).value = d.bairro || el(bairro).value;
        el(cidade).value = d.localidade || "";
        el(uf).value = d.uf || "";
        aviso.textContent = "Endereço preenchido. Confira e informe o número.";
        el(numero).focus();
      } catch (erro) {
        aviso.textContent = erro.message === "CEP não encontrado." ? erro.message : "Não deu pra buscar o CEP agora. Preencha manualmente.";
        aviso.classList.add("text-danger");
      }
    });
  }

  return {
    lerMoeda, escreverMoeda, ehMoeda,
    digitos, mascaras, aplicarMascara, aplicarMascaras,
    cpfValido, cnpjValido, ligarCep,
  };
})();
