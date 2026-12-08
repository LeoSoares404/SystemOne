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
  };

  return {
    nomes,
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
