using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Api.Financeiro;
using SystemOne.Domain.Financeiro;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Vendas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Financeiro: contas a pagar e a receber (manuais e automáticas), baixa/estorno e contas financeiras (caixa, bancos).
/// </summary>
[ApiController]
[Route("api/financeiro")]
[Permissao(Permissoes.FinanceiroVer)]
public class FinanceiroController(SystemOneDbContext db, SincronizadorFinanceiro sincronizador, AcessoAtual acesso) : ControllerBase
{
    // O financeiro de cada empresa (CNPJ) é separado: tudo aqui olha só as empresas escolhidas no topo.
    private async Task<Acesso> AcessoDoUsuario() => (await acesso.ObterAsync())!;

    private async Task<IQueryable<Lancamento>> Lancamentos()
    {
        var visiveis = (await AcessoDoUsuario()).EmpresasVisiveis.ToArray();
        return db.Lancamentos.Where(l => l.EmpresaId != null && visiveis.Contains(l.EmpresaId.Value));
    }

    private async Task<IQueryable<ContaFinanceira>> Caixas()
    {
        var visiveis = (await AcessoDoUsuario()).EmpresasVisiveis.ToArray();
        return db.ContasFinanceiras.Where(c => c.EmpresaId != null && visiveis.Contains(c.EmpresaId.Value));
    }

    // ===================== DTOs =====================

    public class LancamentoForm
    {
        public TipoLancamento Tipo { get; set; }
        public CategoriaLancamento Categoria { get; set; } = CategoriaLancamento.Outros;
        [Required(ErrorMessage = "Descreva a conta.")][MaxLength(250)] public string Descricao { get; set; } = "";
        [MaxLength(150)] public string? Favorecido { get; set; }
        [Range(0.01, 99_999_999, ErrorMessage = "Informe o valor.")] public decimal Valor { get; set; }
        [Required(ErrorMessage = "Informe o vencimento.")] public DateOnly? Vencimento { get; set; }
        /// <summary>Só na criação: gera uma conta por mês, dividindo o valor.</summary>
        [Range(1, 120, ErrorMessage = "Parcelas: de 1 a 120.")] public int? Parcelas { get; set; }
        /// <summary>Só na criação: em vez de dividir, repete o mesmo valor todo mês (aluguel, internet...).</summary>
        public bool Repetir { get; set; }
        [MaxLength(500)] public string? Observacao { get; set; }
        /// <summary>Empresa (CNPJ) da conta. Vazio: a escolhida no topo (ou a principal).</summary>
        public Guid? EmpresaId { get; set; }
    }

    public class BaixaForm
    {
        [Required(ErrorMessage = "Informe a data do pagamento.")] public DateOnly? Data { get; set; }
        [Range(0.01, 99_999_999, ErrorMessage = "Valor pago inválido.")] public decimal? ValorPago { get; set; }
        [Required(ErrorMessage = "Escolha a conta (caixa ou banco).")] public Guid? ContaFinanceiraId { get; set; }
        public FormaPagamento? Forma { get; set; }
    }

    public class ContaForm
    {
        [Required(ErrorMessage = "Informe o nome da conta.")][MaxLength(80)] public string Nome { get; set; } = "";
        public TipoContaFinanceira Tipo { get; set; } = TipoContaFinanceira.Banco;
        [Range(-99_999_999, 99_999_999, ErrorMessage = "Saldo inicial inválido.")] public decimal SaldoInicial { get; set; }
        public bool Padrao { get; set; }
        public bool Ativa { get; set; } = true;
        /// <summary>Empresa (CNPJ) dona do caixa/banco. Vazio: a escolhida no topo (ou a principal).</summary>
        public Guid? EmpresaId { get; set; }
    }

    public record LancamentoResponse(
        Guid Id, TipoLancamento Tipo, CategoriaLancamento Categoria, string Descricao, string? Favorecido,
        decimal Valor, DateOnly Vencimento, bool Pago, DateOnly? DataPagamento, decimal? ValorPago,
        Guid? ContaFinanceiraId, string? ContaNome, FormaPagamento? Forma, string? Observacao,
        OrigemLancamento Origem, bool Automatico, Guid? VendaId, int? VendaNumero, Guid? VeiculoId, bool Vencido,
        string? VeiculoPlaca, string? VeiculoNome, Guid? EmpresaId, string? EmpresaNome);

    public record TotaisLista(decimal EmAberto, decimal Vencido, decimal VenceHoje, decimal PagoNoPeriodo, int Quantidade);

    public record ListaResponse(IReadOnlyList<LancamentoResponse> Itens, TotaisLista Totais);

    public record ContaResponse(Guid Id, string Nome, TipoContaFinanceira Tipo, decimal SaldoInicial, decimal Saldo,
        bool Padrao, bool Ativa, int Movimentos, Guid? EmpresaId, string? EmpresaNome);

    public record ResumoResponse(decimal SaldoTotal, decimal ReceberHoje, decimal PagarHoje, decimal ReceberVencido,
        decimal PagarVencido, decimal Receber7Dias, decimal Pagar7Dias, IReadOnlyList<ContaResponse> Contas);

    private BadRequestObjectResult Erro(string mensagem) => BadRequest(new { mensagem });

    // ===================== LISTA =====================

    /// <param name="tipo">Receber ou Pagar.</param>
    /// <param name="situacao">abertas (padrão), vencidas, pagas ou todas.</param>
    /// <param name="de">Vencimento a partir de (ou pagamento, quando situação = pagas).</param>
    /// <param name="ate">Vencimento até (ou pagamento, quando situação = pagas).</param>
    [HttpGet("lancamentos")]
    public async Task<ListaResponse> Listar(TipoLancamento tipo, string situacao = "abertas", DateOnly? de = null,
        DateOnly? ate = null, string? busca = null, CategoriaLancamento? categoria = null, Guid? contaId = null)
    {
        var hoje = Relogio.Hoje();
        var q = (await Lancamentos()).AsNoTracking().Where(l => l.Tipo == tipo);

        if (categoria is not null) q = q.Where(l => l.Categoria == categoria);
        if (contaId is not null) q = q.Where(l => l.ContaFinanceiraId == contaId);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var padrao = $"%{busca.Trim()}%";
            // Placa também acha a conta (com ou sem traço): busca pelo veículo ligado a ela
            var placa = new string(busca.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            var veiculosDaPlaca = placa.Length >= 3
                ? db.Veiculos.Where(v => v.Placa != null && v.Placa.Contains(placa)).Select(v => v.Id)
                : db.Veiculos.Where(v => false).Select(v => v.Id);
            q = q.Where(l => EF.Functions.ILike(l.Descricao, padrao) || (l.Favorecido != null && EF.Functions.ILike(l.Favorecido, padrao))
                || (l.VeiculoId != null && veiculosDaPlaca.Contains(l.VeiculoId.Value)));
        }

        // Totais do tipo inteiro (não dependem do filtro de situação/período)
        var abertas = q.Where(l => !l.Pago);
        var emAberto = await abertas.SumAsync(l => (decimal?)l.Valor) ?? 0;
        var vencido = await abertas.Where(l => l.Vencimento < hoje).SumAsync(l => (decimal?)l.Valor) ?? 0;
        var venceHoje = await abertas.Where(l => l.Vencimento == hoje).SumAsync(l => (decimal?)l.Valor) ?? 0;

        q = situacao switch
        {
            "pagas" => q.Where(l => l.Pago),
            "vencidas" => q.Where(l => !l.Pago && l.Vencimento < hoje),
            "todas" => q,
            _ => q.Where(l => !l.Pago)
        };

        if (situacao == "pagas")
        {
            if (de is not null) q = q.Where(l => l.DataPagamento >= de);
            if (ate is not null) q = q.Where(l => l.DataPagamento <= ate);
        }
        else
        {
            if (de is not null) q = q.Where(l => l.Vencimento >= de);
            if (ate is not null) q = q.Where(l => l.Vencimento <= ate);
        }

        var ordenada = situacao == "pagas"
            ? q.OrderByDescending(l => l.DataPagamento).ThenBy(l => l.Descricao)
            : q.OrderBy(l => l.Vencimento).ThenBy(l => l.Descricao);
        var lista = await ordenada.Take(1000).ToListAsync();

        var pagoNoPeriodo = situacao == "pagas" ? lista.Sum(l => l.ValorEfetivo) : 0;
        var itens = await Respostas(lista);
        return new ListaResponse(itens, new TotaisLista(emAberto, vencido, venceHoje, pagoNoPeriodo, itens.Count));
    }

    [HttpGet("lancamentos/{id:guid}")]
    public async Task<ActionResult<LancamentoResponse>> Obter(Guid id)
    {
        var l = await (await Lancamentos()).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();
        return (await Respostas([l]))[0];
    }

    // ===================== CONTAS MANUAIS =====================

    /// <summary>Cria uma conta (ou várias, se for parcelada ou repetida todo mês).</summary>
    [HttpPost("lancamentos")]
    [Permissao(Permissoes.FinanceiroLancar)]
    public async Task<ActionResult<IReadOnlyList<LancamentoResponse>>> Criar(LancamentoForm form)
    {
        if (!Enum.IsDefined(form.Tipo)) return Erro("Escolha se é a pagar ou a receber.");
        var a = await AcessoDoUsuario();
        var empresaId = form.EmpresaId ?? a.EmpresaParaLancar;
        if (!a.VeEmpresa(empresaId)) return Erro("Escolha a empresa (CNPJ) da conta.");
        var quantidade = form.Parcelas ?? 1;
        var valores = form.Repetir
            ? Enumerable.Repeat(Math.Round(form.Valor, 2), quantidade).ToList()
            : Saldos.Parcelar(Math.Round(form.Valor, 2), quantidade);

        var criados = new List<Lancamento>();
        for (var i = 0; i < quantidade; i++)
        {
            var descricao = form.Descricao.Trim() + (quantidade > 1 ? $" ({i + 1}/{quantidade})" : "");
            var l = new Lancamento
            {
                Tipo = form.Tipo,
                Categoria = form.Categoria,
                Descricao = descricao.Length > 250 ? descricao[..250] : descricao,
                Favorecido = Limpar(form.Favorecido),
                Valor = valores[i],
                Vencimento = form.Vencimento!.Value.AddMonths(i),
                Observacao = Limpar(form.Observacao),
                EmpresaId = empresaId
            };
            db.Lancamentos.Add(l);
            criados.Add(l);
        }
        await db.SaveChangesAsync();
        return Ok(await Respostas(criados));
    }

    [HttpPut("lancamentos/{id:guid}")]
    [Permissao(Permissoes.FinanceiroLancar)]
    public async Task<ActionResult<LancamentoResponse>> Editar(Guid id, LancamentoForm form)
    {
        var l = await (await Lancamentos()).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();

        if (l.Automatico)
        {
            // Conta automática: valor e data vêm da origem. Aqui só a observação.
            l.Observacao = Limpar(form.Observacao);
        }
        else
        {
            l.Categoria = form.Categoria;
            l.Descricao = form.Descricao.Trim();
            l.Favorecido = Limpar(form.Favorecido);
            l.Valor = Math.Round(form.Valor, 2);
            l.Vencimento = form.Vencimento!.Value;
            l.Observacao = Limpar(form.Observacao);
            if (form.EmpresaId is { } novaEmpresa && novaEmpresa != l.EmpresaId)
            {
                if (l.Pago) return Erro("Conta já paga: estorne antes de trocar a empresa.");
                if (!(await AcessoDoUsuario()).VeEmpresa(novaEmpresa)) return Erro("Empresa não encontrada.");
                l.EmpresaId = novaEmpresa;
            }
        }
        await db.SaveChangesAsync();
        return (await Respostas([l]))[0];
    }

    [HttpDelete("lancamentos/{id:guid}")]
    [Permissao(Permissoes.FinanceiroLancar)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var l = await (await Lancamentos()).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();
        if (l.Automatico) return Erro("Esta conta foi criada pelo sistema. Altere ou remova na origem (venda ou despesa do carro).");
        if (l.Pago) return Erro("Conta já paga. Estorne o pagamento antes de excluir.");

        db.Lancamentos.Remove(l);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== BAIXA / ESTORNO =====================

    [HttpPost("lancamentos/{id:guid}/baixar")]
    [Permissao(Permissoes.FinanceiroBaixar)]
    public async Task<ActionResult<LancamentoResponse>> Baixar(Guid id, BaixaForm form)
    {
        var l = await (await Lancamentos()).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();
        if (l.Pago) return Erro("Esta conta já está paga.");
        if (form.Data > Relogio.Hoje()) return Erro("A data do pagamento não pode ser no futuro.");
        if (!await db.ContasFinanceiras.AnyAsync(c => c.Id == form.ContaFinanceiraId && c.Ativa && c.EmpresaId == l.EmpresaId))
            return Erro("Escolha um caixa ou banco da mesma empresa (CNPJ) da conta.");

        l.Baixar(form.Data!.Value, form.ValorPago, form.ContaFinanceiraId, form.Forma);
        await EspelharNaVenda(l);
        await db.SaveChangesAsync();
        return (await Respostas([l]))[0];
    }

    [HttpPost("lancamentos/{id:guid}/estornar")]
    [Permissao(Permissoes.FinanceiroBaixar)]
    public async Task<ActionResult<LancamentoResponse>> Estornar(Guid id)
    {
        var l = await (await Lancamentos()).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();
        if (!l.Pago) return Erro("Esta conta não está paga.");

        if (l.Origem == OrigemLancamento.VendaPagamento && l.OrigemId is { } pagamentoId)
        {
            var reservada = await db.VendaPagamentos
                .Where(p => p.Id == pagamentoId)
                .Join(db.Vendas, p => p.VendaId, v => v.Id, (p, v) => new { v.Status, v.Id })
                .FirstOrDefaultAsync();
            if (reservada?.Status == StatusVenda.Reservada &&
                !await db.VendaPagamentos.AnyAsync(p => p.VendaId == reservada.Id && p.Pago && p.Id != pagamentoId))
                return Erro("Este é o único valor recebido de uma venda reservada (o sinal). Para estornar, cancele a negociação.");
        }

        l.Estornar();
        await EspelharNaVenda(l);
        await db.SaveChangesAsync();
        return (await Respostas([l]))[0];
    }

    /// <summary>Recebimento de pagamento de venda: o "recebido" da venda acompanha o da conta.</summary>
    private async Task EspelharNaVenda(Lancamento l)
    {
        if (l.Origem != OrigemLancamento.VendaPagamento || l.OrigemId is null) return;
        var p = await db.VendaPagamentos.FirstOrDefaultAsync(x => x.Id == l.OrigemId);
        if (p is null) return;
        p.Pago = l.Pago;
        p.DataPagamento = l.DataPagamento;
    }

    // ===================== CONTAS FINANCEIRAS (caixa, bancos) =====================

    [HttpGet("contas")]
    public async Task<IReadOnlyList<ContaResponse>> Contas() => await ContasComSaldo(todas: true);

    [HttpPost("contas")]
    [Permissao(Permissoes.FinanceiroLancar)]
    public async Task<ActionResult<ContaResponse>> CriarConta(ContaForm form)
    {
        var a = await AcessoDoUsuario();
        var empresaId = form.EmpresaId ?? a.EmpresaParaLancar;
        if (!a.VeEmpresa(empresaId)) return Erro("Escolha a empresa (CNPJ) dona do caixa ou banco.");
        if (await db.ContasFinanceiras.AnyAsync(c => c.Nome == form.Nome.Trim() && c.EmpresaId == empresaId))
            return Erro("Já existe uma conta com esse nome nesta empresa.");
        var temPadrao = await db.ContasFinanceiras.AnyAsync(c => c.Padrao && c.EmpresaId == empresaId);
        var conta = new ContaFinanceira
        {
            Nome = form.Nome.Trim(), Tipo = form.Tipo, SaldoInicial = Math.Round(form.SaldoInicial, 2), Ativa = true, EmpresaId = empresaId
        };
        // A primeira conta da empresa vira a padrão automaticamente
        await DefinirPadrao(conta, form.Padrao || !temPadrao);
        db.ContasFinanceiras.Add(conta);
        await db.SaveChangesAsync();
        return (await ContasComSaldo(todas: true)).First(c => c.Id == conta.Id);
    }

    [HttpPut("contas/{id:guid}")]
    [Permissao(Permissoes.FinanceiroLancar)]
    public async Task<ActionResult<ContaResponse>> EditarConta(Guid id, ContaForm form)
    {
        var conta = await (await Caixas()).FirstOrDefaultAsync(c => c.Id == id);
        if (conta is null) return NotFound();
        if (await db.ContasFinanceiras.AnyAsync(c => c.Nome == form.Nome.Trim() && c.Id != id && c.EmpresaId == conta.EmpresaId))
            return Erro("Já existe uma conta com esse nome nesta empresa.");
        if (!form.Ativa && (form.Padrao || conta.Padrao))
            return Erro("A conta padrão não pode ser desativada. Escolha outra como padrão antes.");

        conta.Nome = form.Nome.Trim();
        conta.Tipo = form.Tipo;
        conta.SaldoInicial = Math.Round(form.SaldoInicial, 2);
        conta.Ativa = form.Ativa;
        if (form.Padrao) await DefinirPadrao(conta, true);
        await db.SaveChangesAsync();
        return (await ContasComSaldo(todas: true)).First(c => c.Id == conta.Id);
    }

    private async Task DefinirPadrao(ContaFinanceira conta, bool padrao)
    {
        if (!padrao) return;
        // Uma padrão por empresa
        foreach (var outra in await db.ContasFinanceiras.Where(c => c.Padrao && c.Id != conta.Id && c.EmpresaId == conta.EmpresaId).ToListAsync())
            outra.Padrao = false;
        conta.Padrao = true;
    }

    private async Task<List<ContaResponse>> ContasComSaldo(bool todas)
    {
        var contas = await (await Caixas()).AsNoTracking()
            .Where(c => todas || c.Ativa).OrderByDescending(c => c.Padrao).ThenBy(c => c.Nome).ToListAsync();
        var movimentos = await (await Lancamentos()).AsNoTracking()
            .Where(l => l.Pago && l.ContaFinanceiraId != null)
            .GroupBy(l => l.ContaFinanceiraId)
            .Select(g => new
            {
                ContaId = g.Key!.Value,
                Entradas = g.Where(l => l.Tipo == TipoLancamento.Receber).Sum(l => l.ValorPago ?? l.Valor),
                Saidas = g.Where(l => l.Tipo == TipoLancamento.Pagar).Sum(l => l.ValorPago ?? l.Valor),
                Quantidade = g.Count()
            }).ToDictionaryAsync(x => x.ContaId);

        var nomes = await NomesEmpresas();
        return contas.Select(c =>
        {
            var m = movimentos.GetValueOrDefault(c.Id);
            return new ContaResponse(c.Id, c.Nome, c.Tipo, c.SaldoInicial,
                c.SaldoInicial + (m?.Entradas ?? 0) - (m?.Saidas ?? 0), c.Padrao, c.Ativa, m?.Quantidade ?? 0,
                c.EmpresaId, c.EmpresaId is { } e ? nomes.GetValueOrDefault(e) : null);
        }).ToList();
    }

    private async Task<Dictionary<Guid, string>> NomesEmpresas() =>
        await db.Empresas.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Nome);



    // ===================== RESUMO / RECALCULAR =====================

    [HttpGet("resumo")]
    public async Task<ResumoResponse> Resumo()
    {
        var hoje = Relogio.Hoje();
        var semana = hoje.AddDays(7);
        var abertas = (await Lancamentos()).AsNoTracking().Where(l => !l.Pago);

        async Task<decimal> Soma(IQueryable<Lancamento> q) => await q.SumAsync(l => (decimal?)l.Valor) ?? 0;

        var contas = await ContasComSaldo(todas: false);
        return new ResumoResponse(
            contas.Sum(c => c.Saldo),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Receber && l.Vencimento == hoje)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Pagar && l.Vencimento == hoje)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Receber && l.Vencimento < hoje)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Pagar && l.Vencimento < hoje)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Receber && l.Vencimento > hoje && l.Vencimento <= semana)),
            await Soma(abertas.Where(l => l.Tipo == TipoLancamento.Pagar && l.Vencimento > hoje && l.Vencimento <= semana)),
            contas);
    }

    /// <summary>Refaz as contas automáticas a partir das vendas e despesas (seguro rodar mais de uma vez).</summary>
    [HttpPost("recalcular")]
    [Permissao(Permissoes.FinanceiroLancar)]
    public async Task<IActionResult> Recalcular()
    {
        var itens = await sincronizador.RecalcularTudoAsync();
        await db.SaveChangesAsync();
        return Ok(new { mensagem = $"Contas automáticas conferidas ({itens} vendas e despesas)." });
    }

    // ===================== VISÃO GERAL (dashboard) =====================

    public record MesFluxo(string Mes, decimal Entradas, decimal Saidas);
    public record CategoriaValor(CategoriaLancamento Categoria, decimal Valor);
    public record DiaPrevisto(DateOnly Data, decimal Saldo, decimal Entra, decimal Sai);
    public record VisaoGeralResponse(
        DateOnly De, DateOnly Ate, decimal SaldoAtual, int ContasAtivas,
        decimal Entradas, decimal Saidas, decimal EntradasAnterior, decimal SaidasAnterior,
        IReadOnlyList<MesFluxo> Meses, IReadOnlyList<CategoriaValor> SaidasPorCategoria,
        IReadOnlyList<CategoriaValor> EntradasPorCategoria,
        IReadOnlyList<DiaPrevisto> Previsao, decimal ReceberVencido, decimal PagarVencido);

    /// <summary>
    /// Caixa realizado (pela data em que foi pago/recebido) nos últimos N meses, comparado com os N meses antes,
    /// e o saldo previsto dia a dia nos próximos 30 dias.
    /// </summary>
    /// <param name="meses">1 (este mês), 3, 6 ou 12.</param>
    [HttpGet("visao-geral")]
    public async Task<VisaoGeralResponse> VisaoGeral(int meses = 6)
    {
        meses = meses is 1 or 3 or 6 or 12 ? meses : 6;
        var hoje = Relogio.Hoje();
        var inicioMes = new DateOnly(hoje.Year, hoje.Month, 1);
        var de = inicioMes.AddMonths(-(meses - 1));
        var deAnterior = de.AddMonths(-meses);
        // Período anterior do mesmo tamanho, até o mesmo dia do mês (comparação justa no mês corrente)
        var ateAnterior = hoje.AddMonths(-meses);

        var pagos = await (await Lancamentos()).AsNoTracking()
            .Where(l => l.Pago && l.DataPagamento >= deAnterior && l.DataPagamento <= hoje)
            .Select(l => new { l.Tipo, l.Categoria, Data = l.DataPagamento!.Value, Valor = l.ValorPago ?? l.Valor })
            .ToListAsync();
        var periodo = pagos.Where(l => l.Data >= de).ToList();
        var anterior = pagos.Where(l => l.Data < de && l.Data <= ateAnterior).ToList();

        var listaMeses = Enumerable.Range(0, meses).Select(i => de.AddMonths(i)).Select(m =>
        {
            var doMes = periodo.Where(l => l.Data >= m && l.Data < m.AddMonths(1)).ToList();
            return new MesFluxo($"{m.Year}-{m.Month:00}",
                doMes.Where(l => l.Tipo == TipoLancamento.Receber).Sum(l => l.Valor),
                doMes.Where(l => l.Tipo == TipoLancamento.Pagar).Sum(l => l.Valor));
        }).ToList();

        List<CategoriaValor> PorCategoria(TipoLancamento tipo) => periodo.Where(l => l.Tipo == tipo)
            .GroupBy(l => l.Categoria).Select(g => new CategoriaValor(g.Key, g.Sum(l => l.Valor)))
            .OrderByDescending(c => c.Valor).ToList();

        // Previsão: saldo de hoje + o que vence para receber − o que vence para pagar, dia a dia
        var contas = await ContasComSaldo(todas: false);
        var saldo = contas.Sum(c => c.Saldo);
        var fim = hoje.AddDays(30);
        var abertas = await (await Lancamentos()).AsNoTracking()
            .Where(l => !l.Pago && l.Vencimento <= fim)
            .Select(l => new { l.Tipo, l.Vencimento, l.Valor })
            .ToListAsync();
        var previsao = new List<DiaPrevisto>();
        var acumulado = saldo;
        for (var d = hoje; d <= fim; d = d.AddDays(1))
        {
            var dia = d;
            var entra = abertas.Where(l => l.Tipo == TipoLancamento.Receber && l.Vencimento == dia).Sum(l => l.Valor);
            var sai = abertas.Where(l => l.Tipo == TipoLancamento.Pagar && l.Vencimento == dia).Sum(l => l.Valor);
            acumulado += entra - sai;
            previsao.Add(new DiaPrevisto(dia, acumulado, entra, sai));
        }

        return new VisaoGeralResponse(
            de, hoje, saldo, contas.Count,
            periodo.Where(l => l.Tipo == TipoLancamento.Receber).Sum(l => l.Valor),
            periodo.Where(l => l.Tipo == TipoLancamento.Pagar).Sum(l => l.Valor),
            anterior.Where(l => l.Tipo == TipoLancamento.Receber).Sum(l => l.Valor),
            anterior.Where(l => l.Tipo == TipoLancamento.Pagar).Sum(l => l.Valor),
            listaMeses, PorCategoria(TipoLancamento.Pagar), PorCategoria(TipoLancamento.Receber), previsao,
            abertas.Where(l => l.Tipo == TipoLancamento.Receber && l.Vencimento < hoje).Sum(l => l.Valor),
            abertas.Where(l => l.Tipo == TipoLancamento.Pagar && l.Vencimento < hoje).Sum(l => l.Valor));
    }

    // ===================== RESUMO DE PAGAR / RECEBER =====================

    public record FavorecidoValor(string Nome, decimal Valor, int Quantidade);
    public record ContaAtrasada(Guid Id, string Descricao, string? Favorecido, decimal Valor, DateOnly Vencimento, int DiasAtraso,
        Guid? VendaId, int? VendaNumero, Guid? VeiculoId, string? VeiculoPlaca);
    public record ResumoTipoResponse(
        DateOnly De, decimal PagoNoPeriodo, decimal PagoAnterior, decimal EmAberto, int QuantidadeAberta,
        decimal Proximos7Dias, decimal Vencido, int QuantidadeVencida,
        IReadOnlyList<MesFluxo> Meses, IReadOnlyList<FavorecidoValor> PorFavorecido, IReadOnlyList<ContaAtrasada> Vencidas);

    /// <summary>
    /// Resumo de um lado só (a pagar OU a receber): o que foi pago no período, o que está aberto e o que está atrasado.
    /// No "a receber", a lista de vencidas é a lista de cobrança.
    /// </summary>
    [HttpGet("resumo-tipo")]
    public async Task<ResumoTipoResponse> ResumoTipo(TipoLancamento tipo, int meses = 6)
    {
        meses = meses is 1 or 3 or 6 or 12 ? meses : 6;
        var hoje = Relogio.Hoje();
        var inicioMes = new DateOnly(hoje.Year, hoje.Month, 1);
        var de = inicioMes.AddMonths(-(meses - 1));
        var deAnterior = de.AddMonths(-meses);
        var ateAnterior = hoje.AddMonths(-meses);

        var pagos = await (await Lancamentos()).AsNoTracking()
            .Where(l => l.Tipo == tipo && l.Pago && l.DataPagamento >= deAnterior && l.DataPagamento <= hoje)
            .Select(l => new { l.Categoria, l.Favorecido, Data = l.DataPagamento!.Value, Valor = l.ValorPago ?? l.Valor })
            .ToListAsync();
        var periodo = pagos.Where(l => l.Data >= de).ToList();

        var abertas = await (await Lancamentos()).AsNoTracking()
            .Where(l => l.Tipo == tipo && !l.Pago).ToListAsync();
        var vencidas = abertas.Where(l => l.Vencimento < hoje).OrderBy(l => l.Vencimento).ThenByDescending(l => l.Valor).ToList();

        var vendaIds = vencidas.Take(10).Where(l => l.VendaId != null).Select(l => l.VendaId!.Value).Distinct().ToList();
        var numeros = await db.Vendas.AsNoTracking().IgnoreQueryFilters()
            .Where(v => vendaIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Numero);
        var placasVencidas = await PlacasDosVeiculos(vencidas.Take(10).ToList());

        var listaMeses = Enumerable.Range(0, meses).Select(i => de.AddMonths(i)).Select(m =>
        {
            var valor = periodo.Where(l => l.Data >= m && l.Data < m.AddMonths(1)).Sum(l => l.Valor);
            return tipo == TipoLancamento.Receber
                ? new MesFluxo($"{m.Year}-{m.Month:00}", valor, 0)
                : new MesFluxo($"{m.Year}-{m.Month:00}", 0, valor);
        }).ToList();

        // Sem favorecido: agrupa pelo nome da categoria
        var porFavorecido = periodo
            .GroupBy(l => string.IsNullOrWhiteSpace(l.Favorecido) ? $"({NomeCategoria(l.Categoria)})" : l.Favorecido.Trim())
            .Select(g => new FavorecidoValor(g.Key, g.Sum(l => l.Valor), g.Count()))
            .OrderByDescending(f => f.Valor).Take(8).ToList();

        return new ResumoTipoResponse(
            de,
            periodo.Sum(l => l.Valor),
            pagos.Where(l => l.Data < de && l.Data <= ateAnterior).Sum(l => l.Valor),
            abertas.Sum(l => l.Valor), abertas.Count,
            abertas.Where(l => l.Vencimento >= hoje && l.Vencimento <= hoje.AddDays(7)).Sum(l => l.Valor),
            vencidas.Sum(l => l.Valor), vencidas.Count,
            listaMeses, porFavorecido,
            vencidas.Take(10).Select(l => new ContaAtrasada(l.Id, l.Descricao, l.Favorecido, l.Valor, l.Vencimento,
                hoje.DayNumber - l.Vencimento.DayNumber, l.VendaId,
                l.VendaId is { } vid && numeros.TryGetValue(vid, out var n) ? n : null,
                l.VeiculoId, l.VeiculoId is { } vei && placasVencidas.TryGetValue(vei, out var pv) ? pv.Placa : null)).ToList());
    }

    private static string NomeCategoria(CategoriaLancamento c) => c switch
    {
        CategoriaLancamento.VendaVeiculo => "venda de veículo",
        CategoriaLancamento.Financiamento => "financiamento",
        CategoriaLancamento.RetornoFinanceira => "retorno da financeira",
        CategoriaLancamento.OutrasReceitas => "outras receitas",
        CategoriaLancamento.Comissao => "comissão",
        CategoriaLancamento.DespesaVeiculo => "despesa de veículo",
        CategoriaLancamento.DespesaVenda => "despesa de venda",
        CategoriaLancamento.RepasseConsignado => "repasse de consignado",
        CategoriaLancamento.CompraVeiculo => "compra de veículo",
        CategoriaLancamento.Salarios => "salários",
        CategoriaLancamento.Aluguel => "aluguel",
        CategoriaLancamento.EnergiaAgua => "energia e água",
        CategoriaLancamento.TelefoneInternet => "telefone e internet",
        CategoriaLancamento.Impostos => "impostos",
        CategoriaLancamento.Marketing => "marketing",
        CategoriaLancamento.Manutencao => "manutenção da loja",
        CategoriaLancamento.Sistemas => "sistemas",
        _ => "outros"
    };

    // ===================== AUXILIARES =====================

    private static string? Limpar(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private async Task<List<LancamentoResponse>> Respostas(List<Lancamento> lista)
    {
        var hoje = Relogio.Hoje();
        var contaIds = lista.Where(l => l.ContaFinanceiraId != null).Select(l => l.ContaFinanceiraId!.Value).Distinct().ToList();
        var vendaIds = lista.Where(l => l.VendaId != null).Select(l => l.VendaId!.Value).Distinct().ToList();
        var contas = await (await Caixas()).AsNoTracking().IgnoreQueryFilters()
            .Where(c => contaIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nome);
        var vendas = await db.Vendas.AsNoTracking().IgnoreQueryFilters()
            .Where(v => vendaIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Numero);

        var veiculos = await PlacasDosVeiculos(lista);
        var empresas = await NomesEmpresas();

        return lista.Select(l => new LancamentoResponse(
            l.Id, l.Tipo, l.Categoria, l.Descricao, l.Favorecido, l.Valor, l.Vencimento, l.Pago, l.DataPagamento, l.ValorPago,
            l.ContaFinanceiraId, l.ContaFinanceiraId is { } cid ? contas.GetValueOrDefault(cid) : null, l.Forma, l.Observacao,
            l.Origem, l.Automatico, l.VendaId, l.VendaId is { } vid && vendas.TryGetValue(vid, out var n) ? n : null,
            l.VeiculoId, l.Vencido(hoje),
            l.VeiculoId is { } vei && veiculos.TryGetValue(vei, out var ve) ? ve.Placa : null,
            l.VeiculoId is { } vei2 && veiculos.TryGetValue(vei2, out var ve2) ? ve2.Nome : null,
            l.EmpresaId, l.EmpresaId is { } emp ? empresas.GetValueOrDefault(emp) : null)).ToList();
    }

    /// <summary>Placa e nome (marca + modelo) dos veículos ligados às contas, lidos do cadastro atual.</summary>
    private async Task<Dictionary<Guid, (string? Placa, string Nome)>> PlacasDosVeiculos(List<Lancamento> lista)
    {
        var ids = lista.Where(l => l.VeiculoId != null).Select(l => l.VeiculoId!.Value).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, (string? Placa, string Nome)>();
        var dados = await db.Veiculos.AsNoTracking().IgnoreQueryFilters()
            .Where(v => ids.Contains(v.Id)).Select(v => new { v.Id, v.Placa, v.Marca, v.Modelo }).ToListAsync();
        return dados.ToDictionary(v => v.Id, v => (v.Placa, $"{v.Marca} {v.Modelo}"));
    }
}
