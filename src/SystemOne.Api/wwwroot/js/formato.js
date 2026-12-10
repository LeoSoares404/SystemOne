// =========================================================
// Formatação e textos comuns (dinheiro, datas, nomes dos enums).
// =========================================================
const formato = (() => {
  const moeda = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });
  const numero = new Intl.NumberFormat("pt-BR");

  const nomes = {
    status: { Disponivel: "Disponível", Reservado: "Em negociação", Vendido: "Vendido", Devolvido: "Devolvido" },
    operacao: { Proprio: "Próprio", Consignado: "Consignado" },
    tipo: { Automovel: "Automóvel", Motocicleta: "Motocicleta", Caminhonete: "Caminhonete", Caminhao: "Caminhão", Outro: "Outro" },
    combustivel: { Flex: "Flex", Gasolina: "Gasolina", Etanol: "Etanol", Diesel: "Diesel", Gnv: "GNV", Hibrido: "Híbrido", Eletrico: "Elétrico" },
    cambio: { Manual: "Manual", Automatico: "Automático", Automatizado: "Automatizado", Cvt: "CVT" },
    categoriaDespesa: {
      Mecanica: "Mecânica", Funilaria: "Funilaria", Pintura: "Pintura", Pneus: "Pneus",
      Documentacao: "Documentação", Lavagem: "Lavagem", Vistoria: "Vistoria", Combustivel: "Combustível", Outros: "Outros",
    },
    pagador: { Loja: "Loja", Proprietario: "Proprietário" },
    statusVenda: { EmNegociacao: "Em negociação", Reservada: "Reservada", Concluida: "Concluída", Cancelada: "Cancelada" },
    formaPagamento: {
      Dinheiro: "Dinheiro", Pix: "PIX", Transferencia: "Transferência", CartaoDebito: "Cartão de débito",
      CartaoCredito: "Cartão de crédito", Financiamento: "Financiamento", Boleto: "Boleto", Cheque: "Cheque",
      Deposito: "Depósito", NotaPromissoria: "Nota promissória", Outro: "Outro",
    },
    despesaVenda: {
      Transferencia: "Transferência", Ipva: "IPVA", Licenciamento: "Licenciamento", Vistoria: "Vistoria",
      Despachante: "Despachante", Multas: "Multas", Outros: "Outros",
    },
    pagadorVenda: { Loja: "Loja paga", Cliente: "Cliente paga" },
    categoriaLancamento: {
      VendaVeiculo: "Venda de veículo", Financiamento: "Financiamento", RetornoFinanceira: "Retorno da financeira",
      OutrasReceitas: "Outras receitas", Comissao: "Comissão", DespesaVeiculo: "Despesa de veículo",
      DespesaVenda: "Despesa de venda", RepasseConsignado: "Repasse de consignado", CompraVeiculo: "Compra de veículo",
      Salarios: "Salários", Aluguel: "Aluguel", EnergiaAgua: "Energia e água", TelefoneInternet: "Telefone e internet",
      Impostos: "Impostos", Marketing: "Marketing", Manutencao: "Manutenção da loja", Sistemas: "Sistemas", Outros: "Outros",
    },
    tipoConta: { Caixa: "Caixa", Banco: "Banco", Outra: "Outra" },
  };

  // ---------- Valor por extenso (contratos): 1234.5 → "mil, duzentos e trinta e quatro reais e cinquenta centavos"
  const UNIDADES = ["", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove", "dez", "onze", "doze",
    "treze", "quatorze", "quinze", "dezesseis", "dezessete", "dezoito", "dezenove"];
  const DEZENAS = ["", "", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa"];
  const CENTENAS = ["", "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos"];

  /** 0–999 por extenso. */
  function ate999(n) {
    if (n === 0) return "";
    if (n === 100) return "cem";
    const c = Math.floor(n / 100), r = n % 100;
    const partes = [];
    if (c) partes.push(CENTENAS[c]);
    if (r < 20) { if (r) partes.push(UNIDADES[r]); }
    else {
      const d = Math.floor(r / 10), u = r % 10;
      partes.push(u ? `${DEZENAS[d]} e ${UNIDADES[u]}` : DEZENAS[d]);
    }
    return partes.join(" e ");
  }

  /** Número inteiro por extenso (até centenas de bilhões). */
  function inteiroPorExtenso(n) {
    if (n === 0) return "zero";
    const grupos = [];
    let resto = n;
    while (resto > 0) { grupos.push(resto % 1000); resto = Math.floor(resto / 1000); }
    const nomes = [["", ""], ["mil", "mil"], ["milhão", "milhões"], ["bilhão", "bilhões"]];
    const textos = [];
    for (let i = grupos.length - 1; i >= 0; i--) {
      const g = grupos[i];
      if (!g) continue;
      let t = i === 1 && g === 1 ? "mil" : ate999(g) + (i ? " " + nomes[i][g === 1 ? 0 : 1] : "");
      textos.push({ t, g, i });
    }
    // "e" antes do último grupo quando ele é < 100 ou centena redonda (mil e cem, mil e vinte); senão só espaço
    return textos.map((x, k) => {
      if (k === 0) return x.t;
      const ultimo = k === textos.length - 1 && x.i === 0;
      return (ultimo && (x.g < 100 || x.g % 100 === 0) ? " e " : " ") + x.t;
    }).join("");
  }

  function extenso(valor) {
    const centavosTotal = Math.round(Number(valor || 0) * 100);
    const reais = Math.floor(centavosTotal / 100), centavos = centavosTotal % 100;
    const milhaoRedondo = reais >= 1_000_000 && reais % 1_000_000 === 0;
    const partes = [];
    if (reais) partes.push(`${inteiroPorExtenso(reais)}${milhaoRedondo ? " de" : ""} ${reais === 1 ? "real" : "reais"}`);
    if (centavos) partes.push(`${inteiroPorExtenso(centavos)} ${centavos === 1 ? "centavo" : "centavos"}`);
    return partes.length ? partes.join(" e ") : "zero reais";
  }

  return {
    nomes,
    extenso,
    dinheiro: (v) => (v === null || v === undefined || v === "" ? "—" : moeda.format(v)),
    numero: (v) => (v === null || v === undefined || v === "" ? "—" : numero.format(v)),
    percentual: (v) => (v === null || v === undefined ? "—" : `${numero.format(v)}%`),
    /** "2026-12-07" → "07/12/2026" (sem passar por Date, pra não sofrer com fuso). */
    data: (iso) => {
      if (!iso) return "—";
      const [a, m, d] = iso.slice(0, 10).split("-");
      return `${d}/${m}/${a}`;
    },
    /** Data de um instante (ex.: criadoEm) no fuso do navegador: "07/12/2026" */
    diaDe: (iso) => (iso ? new Date(iso).toLocaleDateString("pt-BR") : "—"),
    dataHora: (iso) => (iso ? new Date(iso).toLocaleString("pt-BR", { dateStyle: "short", timeStyle: "short" }) : "—"),
    /** Placa no padrão visual: ABC1D23 → ABC1D23, ABC1234 → ABC-1234 */
    placa: (p) => (!p ? "" : /^[A-Z]{3}[0-9]{4}$/.test(p) ? `${p.slice(0, 3)}-${p.slice(3)}` : p),
    cnpj: (c) => (!c || c.length !== 14 ? c || "" : `${c.slice(0, 2)}.${c.slice(2, 5)}.${c.slice(5, 8)}/${c.slice(8, 12)}-${c.slice(12)}`),
    /** CPF/CNPJ formatado: 52998224725 → 529.982.247-25 */
    documento: (d) => {
      const n = String(d ?? "").replace(/\D/g, "");
      if (n.length === 11) return n.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, "$1.$2.$3-$4");
      if (n.length === 14) return n.replace(/(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})/, "$1.$2.$3/$4-$5");
      return n;
    },
    /** Telefone: 67999998888 → (67) 99999-8888 */
    telefone: (t) => {
      const n = String(t ?? "").replace(/\D/g, "");
      if (n.length === 11) return n.replace(/(\d{2})(\d{5})(\d{4})/, "($1) $2-$3");
      if (n.length === 10) return n.replace(/(\d{2})(\d{4})(\d{4})/, "($1) $2-$3");
      return n;
    },
    cep: (c) => {
      const n = String(c ?? "").replace(/\D/g, "");
      return n.length === 8 ? `${n.slice(0, 5)}-${n.slice(5)}` : n;
    },
    hojeIso: () => {
      const d = new Date();
      return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
    },
    escapar: (texto) => {
      const div = document.createElement("div");
      div.textContent = texto ?? "";
      return div.innerHTML;
    },
  };
})();
