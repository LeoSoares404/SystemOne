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

  return { lerMoeda, escreverMoeda, ehMoeda };
})();
