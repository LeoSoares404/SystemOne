using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Api.Comum;
using SystemOne.Api.Financeiro;
using SystemOne.Api.Vendas;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Veiculos;
using SystemOne.Domain.Vendas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Negociações de venda: cliente + carro + vendedor/comissão + despesas + pagamentos + carros na troca.
/// Fluxo: Em negociação → (sinal) Reservada → Concluída (entregue). Pode ser cancelada.
/// </summary>
[ApiController]
[Route("api/vendas")]
[Permissao(Permissoes.VendasVer)]
public partial class VendasController(SystemOneDbContext db, AcessoAtual acesso, SincronizadorFinanceiro financeiro) : ControllerBase
{
    [GeneratedRegex("^[A-Z]{3}[0-9][A-Z0-9][0-9]{2}$")]
    private static partial Regex PlacaValida();

    private Task<bool> VerCustos() => acesso.PodeAsync(Permissoes.EstoqueCustos);

    // ===================== LISTAGEM =====================

    /// <param name="situacao">abertas (padrão: em negociação + reservadas), concluidas, canceladas ou todas.</param>
    /// <param name="busca">Nº da venda, nome/CPF do cliente, placa ou modelo.</param>
    [HttpGet]
    /// <param name="veiculoId">Só as vendas deste carro (usado na ficha do veículo).</param>
    public async Task<VendaListaResponse> Listar(string? busca, Guid? veiculoId, string situacao = "abertas")
    {
        var query = db.Vendas.AsNoTracking()
            .Include(v => v.Despesas).Include(v => v.Pagamentos).Include(v => v.Trocas)
            .AsSplitQuery().AsQueryable();

        query = situacao switch
        {
            "concluidas" => query.Where(v => v.Status == StatusVenda.Concluida),
            "canceladas" => query.Where(v => v.Status == StatusVenda.Cancelada),
            "todas" => query,
            _ => query.Where(v => v.Status == StatusVenda.EmNegociacao || v.Status == StatusVenda.Reservada)
        };

        if (veiculoId is not null)
            query = query.Where(v => v.VeiculoId == veiculoId);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim();
            var padrao = $"%{termo}%";
            var codigo = new string(termo.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            var digitos = new string(termo.Where(char.IsDigit).ToArray());
            int.TryParse(termo.TrimStart('#', 'n', 'º', ' '), out var numero);

            query = query.Where(v =>
                (numero > 0 && v.Numero == numero) ||
                db.Clientes.Any(c => c.Id == v.ClienteId &&
                    (EF.Functions.ILike(c.Nome, padrao) || (digitos.Length >= 3 && c.CpfCnpj != null && c.CpfCnpj.Contains(digitos)))) ||
                db.Veiculos.Any(x => x.Id == v.VeiculoId &&
                    ((codigo.Length >= 3 && x.Placa != null && x.Placa.Contains(codigo)) || EF.Functions.ILike(x.Modelo, padrao))));
        }

        var vendas = await query.OrderByDescending(v => v.Numero).Take(300).ToListAsync();

        var veiculoIds = vendas.Select(v => v.VeiculoId).ToHashSet();
        var clienteIds = vendas.Select(v => v.ClienteId).ToHashSet();
        var vendedorIds = vendas.Where(v => v.VendedorId != null).Select(v => v.VendedorId!.Value).ToHashSet();

        var veiculos = await db.Veiculos.AsNoTracking().IgnoreQueryFilters()
            .Where(x => veiculoIds.Contains(x.Id)).Include(x => x.Despesas).ToDictionaryAsync(x => x.Id);
        var clientes = await db.Clientes.AsNoTracking().IgnoreQueryFilters()
            .Where(c => clienteIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nome);
        var vendedores = await db.Funcionarios.AsNoTracking().IgnoreQueryFilters()
            .Where(f => vendedorIds.Contains(f.Id)).ToDictionaryAsync(f => f.Id, f => f.Nome);

        var custos = await VerCustos();
        var empresas = await db.Empresas.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Nome);
        var itens = vendas.Select(v =>
        {
            var carro = veiculos[v.VeiculoId];
            return new VendaListaItem(
                v.Id, v.Numero, v.Status, v.DataNegociacao, v.DataEntregaPrevista, v.DataConclusao,
                clientes.GetValueOrDefault(v.ClienteId, "—"),
                $"{carro.Marca} {carro.Modelo} {carro.AnoFormatado}", carro.Placa,
                v.VendedorId is { } vid ? vendedores.GetValueOrDefault(vid) : null,
                v.ValorVenda, v.TotalCliente, v.Falta,
                custos ? LucroDa(v, carro) : null,
                v.EmpresaId is { } emp ? empresas.GetValueOrDefault(emp) : null);
        }).ToList();

        return new VendaListaResponse(itens, itens.Count);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VendaDetalhe>> Obter(Guid id)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        return await Detalhe(venda);
    }

    /// <summary>Funcionários ativos que recebem comissão (para escolher o vendedor).</summary>
    [HttpGet("vendedores")]
    public async Task<IReadOnlyList<VendedorOpcao>> Vendedores() =>
        (await db.Funcionarios.AsNoTracking()
            .Where(f => f.DataDesligamento == null && f.TipoComissao != Domain.Funcionarios.TipoComissao.Nenhuma)
            .OrderBy(f => f.Nome).ToListAsync())
        .Select(f => new VendedorOpcao(f.Id, f.Nome, f.Cargo, f.TipoComissao, f.ValorComissao))
        .ToList();

    // ===================== CRIAR =====================

    [Permissao(Permissoes.VendasNegociar)]
    [HttpPost]
    public async Task<ActionResult<VendaDetalhe>> Criar(NovaVendaForm form)
    {
        var veiculo = await db.Veiculos.FirstOrDefaultAsync(v => v.Id == form.VeiculoId);
        if (veiculo is null) return Erro("Veículo não encontrado.");
        if (veiculo.Status != StatusVeiculo.Disponivel)
        {
            var aberta = await db.Vendas.Where(v => v.VeiculoId == veiculo.Id && (v.Status == StatusVenda.EmNegociacao || v.Status == StatusVenda.Reservada))
                .Select(v => (int?)v.Numero).FirstOrDefaultAsync();
            return Erro(aberta is not null
                ? $"Este veículo já está na negociação nº {aberta}."
                : "Só dá para negociar um veículo disponível.");
        }
        if (!await db.Clientes.AnyAsync(c => c.Id == form.ClienteId)) return Erro("Cliente não encontrado.");

        var hoje = Relogio.Hoje();
        var venda = new Venda
        {
            Numero = (await db.Vendas.IgnoreQueryFilters()
                .Where(v => v.LojaId == veiculo.LojaId).MaxAsync(v => (int?)v.Numero) ?? 0) + 1,
            VeiculoId = veiculo.Id,
            ClienteId = form.ClienteId!.Value,
            ValorVenda = veiculo.PrecoVenda ?? 0,
            DataNegociacao = hoje
        };
        db.Vendas.Add(venda);

        veiculo.Status = StatusVeiculo.Reservado;
        veiculo.DataNegociacao = hoje;
        Historico(veiculo.Id, $"Negociação nº {venda.Numero} aberta.");

        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Obter), new { id = venda.Id }, await Detalhe((await Carregar(venda.Id))!));
    }

    // ===================== EDITAR =====================

    [Permissao(Permissoes.VendasNegociar)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<VendaDetalhe>> Editar(Guid id, VendaForm form)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Venda concluída ou cancelada não pode ser alterada.");

        if (!await db.Clientes.AnyAsync(c => c.Id == form.ClienteId))
            ModelState.AddModelError(nameof(form.ClienteId), "Cliente não encontrado.");

        if (form.VendedorId is { } vendedorId)
        {
            var vendedor = await db.Funcionarios.AsNoTracking().FirstOrDefaultAsync(f => f.Id == vendedorId);
            if (vendedor is null || !vendedor.Ativo)
                ModelState.AddModelError(nameof(form.VendedorId), "Vendedor não encontrado ou desligado.");
        }
        else if (form.ComissaoValor > 0)
            ModelState.AddModelError(nameof(form.ComissaoValor), "Escolha o vendedor para lançar comissão.");

        if (form.ComissaoValor > form.ValorVenda)
            ModelState.AddModelError(nameof(form.ComissaoValor), "A comissão não pode ser maior que o valor da venda.");

        var dataNegociacao = form.DataNegociacao ?? venda.DataNegociacao;
        if (dataNegociacao > Relogio.Hoje())
            ModelState.AddModelError(nameof(form.DataNegociacao), "A data da negociação não pode ser no futuro.");
        if (form.DataEntregaPrevista is { } entrega && entrega < dataNegociacao)
            ModelState.AddModelError(nameof(form.DataEntregaPrevista), "A entrega não pode ser antes da negociação.");

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        venda.ClienteId = form.ClienteId!.Value;
        venda.VendedorId = form.VendedorId;
        venda.ComissaoValor = Math.Round(form.ComissaoValor, 2);
        venda.ValorVenda = Math.Round(form.ValorVenda, 2);
        venda.DataNegociacao = dataNegociacao;
        venda.DataEntregaPrevista = form.DataEntregaPrevista;
        venda.Origem = form.Origem;
        venda.Observacoes = form.Observacoes;
        venda.ObservacaoInterna = form.ObservacaoInterna;
        venda.Normalizar();

        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    // ===================== DESPESAS =====================

    [Permissao(Permissoes.VendasNegociar)]
    [HttpPost("{id:guid}/despesas")]
    public async Task<ActionResult<VendaDetalhe>> AdicionarDespesa(Guid id, DespesaVendaForm form)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Venda concluída ou cancelada não pode ser alterada.");
        if (form.Tipo == TipoDespesaVenda.Outros && string.IsNullOrWhiteSpace(form.Descricao))
            return Erro("Descreva a despesa.");

        // Add no DbSet (o Id já vem preenchido; pela coleção o EF acharia que é UPDATE).
        db.VendaDespesas.Add(new VendaDespesa
        {
            VendaId = id, Tipo = form.Tipo, Valor = Math.Round(form.Valor, 2), Pagador = form.Pagador,
            Descricao = string.IsNullOrWhiteSpace(form.Descricao) ? null : form.Descricao.Trim()
        });
        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    [Permissao(Permissoes.VendasNegociar)]
    [HttpDelete("{id:guid}/despesas/{itemId:guid}")]
    public async Task<ActionResult<VendaDetalhe>> RemoverDespesa(Guid id, Guid itemId)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Venda concluída ou cancelada não pode ser alterada.");
        var item = venda.Despesas.FirstOrDefault(d => d.Id == itemId);
        if (item is null) return NotFound();

        db.VendaDespesas.Remove(item);
        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe((await Carregar(id))!);
    }

    // ===================== PAGAMENTOS =====================

    [Permissao(Permissoes.VendasNegociar)]
    [HttpPost("{id:guid}/pagamentos")]
    public async Task<ActionResult<VendaDetalhe>> AdicionarPagamento(Guid id, PagamentoForm form)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Venda concluída ou cancelada não pode ser alterada.");
        if (ValidarPagamento(form) is { } erro) return Erro(erro);

        // Boleto, cheque e promissória em várias vezes: uma parcela por mês, cada uma com a sua data.
        var quantidade = form.Forma is FormaPagamento.Boleto or FormaPagamento.Cheque or FormaPagamento.NotaPromissoria
            ? form.Parcelas ?? 1 : 1;
        if (quantidade > 1 && (form.Sinal || form.Pago))
            return Erro("Parcelas não podem ser lançadas como sinal ou já recebidas. Lance o sinal separado.");

        var total = Math.Round(form.Valor, 2);
        var valorParcela = Math.Floor(total / quantidade * 100m) / 100m;
        var observacao = string.IsNullOrWhiteSpace(form.Observacao) ? null : form.Observacao.Trim();
        for (var i = 0; i < quantidade; i++)
        {
            var pagamento = new VendaPagamento { VendaId = id };
            AplicarPagamento(form, pagamento);
            if (quantidade > 1)
            {
                // centavos que sobram da divisão vão na última parcela
                pagamento.Valor = i == quantidade - 1 ? total - valorParcela * (quantidade - 1) : valorParcela;
                pagamento.Vencimento = form.Vencimento!.Value.AddMonths(i);
                var texto = $"Parcela {i + 1}/{quantidade}" + (observacao is null ? "" : $" · {observacao}");
                pagamento.Observacao = texto.Length > 300 ? texto[..300] : texto;
            }
            db.VendaPagamentos.Add(pagamento);
        }
        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    /// <summary>Edita a parcela. Em venda concluída, só dá para marcar como recebida (o resto fica travado).</summary>
    [Permissao(Permissoes.VendasNegociar)]
    [HttpPut("{id:guid}/pagamentos/{itemId:guid}")]
    public async Task<ActionResult<VendaDetalhe>> EditarPagamento(Guid id, Guid itemId, PagamentoForm form)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (venda.Status == StatusVenda.Cancelada) return Erro("Venda cancelada não pode ser alterada.");
        var item = venda.Pagamentos.FirstOrDefault(p => p.Id == itemId);
        if (item is null) return NotFound();
        if (ValidarPagamento(form) is { } erro) return Erro(erro);

        if (venda.Aberta)
            AplicarPagamento(form, item);
        else
        {
            item.Pago = form.Pago;
            item.DataPagamento = form.Pago ? form.DataPagamento ?? Relogio.Hoje() : null;
        }

        if (venda.Status == StatusVenda.Reservada && !venda.TemSinalPago)
            return Erro("A venda está reservada: precisa continuar com pelo menos um valor recebido (o sinal).");

        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    [Permissao(Permissoes.VendasNegociar)]
    [HttpDelete("{id:guid}/pagamentos/{itemId:guid}")]
    public async Task<ActionResult<VendaDetalhe>> RemoverPagamento(Guid id, Guid itemId)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Venda concluída ou cancelada não pode ser alterada.");
        var item = venda.Pagamentos.FirstOrDefault(p => p.Id == itemId);
        if (item is null) return NotFound();

        if (venda.Status == StatusVenda.Reservada && item.Pago &&
            !venda.Pagamentos.Any(p => p.Id != itemId && !p.Excluido && p.Pago))
            return Erro("Este é o sinal da reserva. Para tirá-lo, cancele a negociação.");

        db.VendaPagamentos.Remove(item);
        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe((await Carregar(id))!);
    }

    // ===================== TROCA =====================

    [Permissao(Permissoes.VendasNegociar)]
    [HttpPost("{id:guid}/trocas")]
    public async Task<ActionResult<VendaDetalhe>> AdicionarTroca(Guid id, TrocaForm form)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Venda concluída ou cancelada não pode ser alterada.");

        var troca = new VendaTroca { VendaId = id, Marca = "", Modelo = "" };
        if (await AplicarTroca(form, troca, venda) is { } erro) return Erro(erro);
        db.VendaTrocas.Add(troca);
        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    [Permissao(Permissoes.VendasNegociar)]
    [HttpPut("{id:guid}/trocas/{itemId:guid}")]
    public async Task<ActionResult<VendaDetalhe>> EditarTroca(Guid id, Guid itemId, TrocaForm form)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Venda concluída ou cancelada não pode ser alterada.");
        var troca = venda.Trocas.FirstOrDefault(t => t.Id == itemId);
        if (troca is null) return NotFound();

        if (await AplicarTroca(form, troca, venda) is { } erro) return Erro(erro);
        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    [Permissao(Permissoes.VendasNegociar)]
    [HttpDelete("{id:guid}/trocas/{itemId:guid}")]
    public async Task<ActionResult<VendaDetalhe>> RemoverTroca(Guid id, Guid itemId)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Venda concluída ou cancelada não pode ser alterada.");
        var troca = venda.Trocas.FirstOrDefault(t => t.Id == itemId);
        if (troca is null) return NotFound();

        db.VendaTrocas.Remove(troca);
        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe((await Carregar(id))!);
    }

    // ===================== RESERVAR / CONCLUIR / CANCELAR =====================

    /// <summary>Cliente deu sinal: carro reservado para ele.</summary>
    [Permissao(Permissoes.VendasNegociar)]
    [HttpPost("{id:guid}/reservar")]
    public async Task<ActionResult<VendaDetalhe>> Reservar(Guid id)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (venda.Status != StatusVenda.EmNegociacao) return Erro("Só dá para reservar uma venda em negociação.");
        if (!venda.TemSinalPago)
            return Erro("Para reservar, lance o sinal nos pagamentos e marque como recebido.");

        venda.Status = StatusVenda.Reservada;
        venda.DataReserva = Relogio.Hoje();
        Historico(venda.VeiculoId, $"Reservado na venda nº {venda.Numero} (sinal recebido).");
        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    /// <summary>
    /// Carro entregue. O veículo vira "Vendido" e cada carro da troca entra no estoque
    /// como próprio e disponível, com o valor avaliado como preço de compra.
    /// </summary>
    [Permissao(Permissoes.VendasConcluir)]
    [HttpPost("{id:guid}/concluir")]
    public async Task<ActionResult<VendaDetalhe>> Concluir(Guid id)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (!venda.Aberta) return Erro("Esta venda já foi concluída ou cancelada.");

        var erros = new List<string>();
        if (venda.ValorVenda <= 0) erros.Add("Informe o valor da venda.");
        if (venda.Falta > 0) erros.Add($"Faltam {Dinheiro(venda.Falta)} nos pagamentos para fechar o total.");
        if (venda.Falta < 0) erros.Add($"Os pagamentos passam {Dinheiro(-venda.Falta)} do total. Confira os valores.");

        var cliente = await db.Clientes.AsNoTracking().FirstAsync(c => c.Id == venda.ClienteId);
        if (string.IsNullOrWhiteSpace(cliente.CpfCnpj))
            erros.Add("O cliente precisa ter CPF/CNPJ no cadastro para sair no contrato.");

        var trocas = venda.Trocas.Where(t => !t.Excluido).ToList();
        foreach (var t in trocas.Where(t => t.Placa != null))
            if (await db.Veiculos.AnyAsync(v => v.Placa == t.Placa))
                erros.Add($"O carro da troca {t.Placa} já está cadastrado no estoque.");

        if (erros.Count > 0) return Erro(string.Join(" ", erros));

        var hoje = Relogio.Hoje();
        venda.Status = StatusVenda.Concluida;
        venda.DataConclusao = hoje;

        var veiculo = await db.Veiculos.FirstAsync(v => v.Id == venda.VeiculoId);
        veiculo.Status = StatusVeiculo.Vendido;
        veiculo.DataVenda = hoje;
        Historico(veiculo.Id, $"Vendido na venda nº {venda.Numero} para {cliente.Nome} por {Dinheiro(venda.ValorVenda)}.");

        foreach (var t in trocas)
        {
            var novo = new Veiculo
            {
                EmpresaId = veiculo.EmpresaId, // o carro da troca entra na empresa que vendeu
                Operacao = OperacaoVeiculo.Proprio,
                Status = StatusVeiculo.Disponivel,
                Marca = t.Marca,
                Modelo = t.Modelo,
                AnoFabricacao = t.AnoFabricacao,
                AnoModelo = t.AnoModelo,
                Placa = t.Placa,
                Cor = t.Cor,
                Km = t.Km,
                Renavam = t.Renavam,
                Chassi = t.Chassi,
                PrecoCompra = t.ValorAvaliado,
                DataEntrada = hoje,
                ProprietarioAnteriorNome = cliente.Nome,
                DocumentoEmOutroNome = true,
                ObservacaoCompra = $"Recebido na troca da venda nº {venda.Numero}." +
                    (t.SaldoDevedor is > 0 ? $" Saldo devedor informado: {Dinheiro(t.SaldoDevedor.Value)}." : "") +
                    (t.Observacao is null ? "" : $" {t.Observacao}")
            };
            novo.Normalizar();
            db.Veiculos.Add(novo);
            t.VeiculoGeradoId = novo.Id;
            Historico(novo.Id, $"Entrou no estoque pela troca da venda nº {venda.Numero} ({Dinheiro(t.ValorAvaliado)}).");
        }

        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    /// <summary>
    /// Cancela. Negociação aberta: o carro volta a ficar disponível.
    /// Venda concluída (precisa de permissão própria): o carro volta e os carros da troca saem do estoque,
    /// desde que ainda não tenham sido vendidos/negociados.
    /// </summary>
    [Permissao(Permissoes.VendasNegociar)]
    [HttpPost("{id:guid}/cancelar")]
    public async Task<ActionResult<VendaDetalhe>> Cancelar(Guid id, CancelarForm form)
    {
        var venda = await Carregar(id);
        if (venda is null) return NotFound();
        if (venda.Status == StatusVenda.Cancelada) return Erro("Esta venda já está cancelada.");

        var veiculo = await db.Veiculos.FirstAsync(v => v.Id == venda.VeiculoId);

        if (venda.Status == StatusVenda.Concluida)
        {
            if (!await acesso.PodeAsync(Permissoes.VendasCancelar))
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { mensagem = "Você não tem permissão para cancelar uma venda concluída." });

            var geradosIds = venda.Trocas.Where(t => !t.Excluido && t.VeiculoGeradoId != null)
                .Select(t => t.VeiculoGeradoId!.Value).ToList();
            var gerados = await db.Veiculos.Where(v => geradosIds.Contains(v.Id)).ToListAsync();
            if (gerados.Any(g => g.Status != StatusVeiculo.Disponivel))
                return Erro("Um carro que entrou nesta troca já foi negociado ou vendido. Cancele aquela venda primeiro.");

            foreach (var g in gerados)
            {
                Historico(g.Id, $"Removido do estoque: venda nº {venda.Numero} cancelada.");
                db.Veiculos.Remove(g);
            }
            veiculo.DataVenda = null;
        }

        veiculo.Status = StatusVeiculo.Disponivel;
        veiculo.DataNegociacao = null;
        Historico(veiculo.Id, $"Venda nº {venda.Numero} cancelada: {form.Motivo.Trim()}");

        venda.Status = StatusVenda.Cancelada;
        venda.DataCancelamento = Relogio.Hoje();
        venda.MotivoCancelamento = form.Motivo.Trim();

        await financeiro.SincronizarVendaAsync(venda);
        await db.SaveChangesAsync();
        return await Detalhe(venda);
    }

    // ===================== AUXILIARES =====================

    private Task<Venda?> Carregar(Guid id) =>
        db.Vendas
            .Include(v => v.Despesas)
            .Include(v => v.Pagamentos)
            .Include(v => v.Trocas)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

    /// <summary>Lucro da loja: próprio = venda − custo; consignado = % da loja − despesas da loja com o carro.</summary>
    internal static decimal? LucroDa(Venda venda, Veiculo carro)
    {
        decimal ganho;
        if (carro.Operacao == OperacaoVeiculo.Consignado)
            ganho = venda.ValorVenda * (carro.ComissaoLojaPercentual ?? 0) / 100m - carro.TotalDespesasLoja;
        else if (carro.PrecoCompra is null)
            return null; // sem preço de compra não dá para saber
        else
            ganho = venda.ValorVenda - carro.CustoTotal;
        return Math.Round(venda.Lucro(ganho), 2);
    }

    private async Task<VendaDetalhe> Detalhe(Venda v)
    {
        var carro = await db.Veiculos.AsNoTracking().IgnoreQueryFilters()
            .Include(x => x.Despesas).FirstAsync(x => x.Id == v.VeiculoId);
        var cliente = await db.Clientes.AsNoTracking().IgnoreQueryFilters().FirstAsync(c => c.Id == v.ClienteId);
        var vendedor = v.VendedorId is null ? null
            : await db.Funcionarios.AsNoTracking().IgnoreQueryFilters()
                .Where(f => f.Id == v.VendedorId).Select(f => f.Nome).FirstOrDefaultAsync();
        var custos = await VerCustos();

        return new VendaDetalhe(
            v.Id, v.Numero, v.Status,
            new VeiculoDaVenda(carro.Id, carro.Operacao, carro.Status, carro.Marca, carro.Modelo, carro.AnoFormatado,
                carro.Placa, carro.Cor, carro.Km, carro.PrecoVenda, carro.PrecoVendaComTroca, carro.ValorFipe,
                custos ? carro.CustoTotal : null, custos ? carro.ComissaoLojaPercentual : null),
            new ClienteDaVenda(cliente.Id, cliente.Nome, cliente.CpfCnpj, cliente.Celular, cliente.Endereco.Cidade, cliente.Endereco.Uf),
            v.VendedorId, vendedor, v.ComissaoValor, v.ValorVenda,
            v.Origem, v.DataNegociacao, v.DataReserva, v.DataEntregaPrevista, v.DataConclusao,
            v.DataCancelamento, v.MotivoCancelamento, v.Observacoes, v.ObservacaoInterna,
            v.Despesas.Where(d => !d.Excluido).OrderBy(d => d.CriadoEm)
                .Select(d => new DespesaVendaResponse(d.Id, d.Tipo, d.Descricao, d.Valor, d.Pagador)).ToList(),
            v.Pagamentos.Where(p => !p.Excluido).OrderByDescending(p => p.Sinal).ThenBy(p => p.Vencimento).ThenBy(p => p.CriadoEm)
                .Select(p => new PagamentoResponse(p.Id, p.Forma, p.Sinal, p.Valor, p.Vencimento, p.Pago, p.DataPagamento,
                    p.Parcelas, p.Financeira, p.RetornoPercentual, p.RetornoValor, p.Observacao)).ToList(),
            v.Trocas.Where(t => !t.Excluido).OrderBy(t => t.CriadoEm)
                .Select(t => new TrocaResponse(t.Id, t.Marca, t.Modelo, t.AnoFabricacao, t.AnoModelo, t.AnoFormatado, t.Placa,
                    t.Cor, t.Km, t.Renavam, t.Chassi, t.ValorAvaliado, t.SaldoDevedor, t.Observacao, t.VeiculoGeradoId)).ToList(),
            new TotaisVenda(v.ValorVenda, v.TotalDespesasCliente, v.TotalDespesasLoja, v.TotalCliente,
                v.TotalTrocas, v.TotalPagamentos, v.TotalRecebido, v.Falta, v.TotalRetorno, v.ComissaoValor,
                custos ? LucroDa(v, carro) : null),
            v.EmpresaId,
            v.EmpresaId is { } emp ? await db.Empresas.AsNoTracking().Where(e => e.Id == emp).Select(e => e.Nome).FirstOrDefaultAsync() : null);
    }

    private static string? ValidarPagamento(PagamentoForm f)
    {
        if (!Enum.IsDefined(f.Forma)) return "Escolha a forma de pagamento.";
        if (f.Forma == FormaPagamento.Financiamento && string.IsNullOrWhiteSpace(f.Financeira))
            return "Informe a financeira/banco do financiamento.";
        if (f.Forma != FormaPagamento.Financiamento && f.RetornoPercentual is > 0)
            return "Retorno só existe em financiamento.";
        if (f.Pago && f.DataPagamento is { } dp && dp > Relogio.Hoje())
            return "A data em que foi recebido não pode ser no futuro.";
        return null;
    }

    private static void AplicarPagamento(PagamentoForm f, VendaPagamento p)
    {
        p.Forma = f.Forma;
        p.Sinal = f.Sinal;
        p.Valor = Math.Round(f.Valor, 2);
        p.Vencimento = f.Vencimento!.Value;
        p.Pago = f.Pago;
        p.DataPagamento = f.Pago ? f.DataPagamento ?? Relogio.Hoje() : null;
        p.Parcelas = f.Forma == FormaPagamento.CartaoCredito ? f.Parcelas : null;
        p.Financeira = f.Forma == FormaPagamento.Financiamento ? f.Financeira!.Trim() : null;
        p.RetornoPercentual = f.Forma == FormaPagamento.Financiamento && f.RetornoPercentual is > 0 ? Math.Round(f.RetornoPercentual.Value, 2) : null;
        p.RetornoValor = p.RetornoPercentual is { } pct ? Math.Round(p.Valor * pct / 100m, 2) : null;
        p.Observacao = string.IsNullOrWhiteSpace(f.Observacao) ? null : f.Observacao.Trim();
    }

    private async Task<string?> AplicarTroca(TrocaForm f, VendaTroca t, Venda venda)
    {
        static string? Codigo(string? s) =>
            string.IsNullOrWhiteSpace(s) ? null : new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

        var placa = Codigo(f.Placa);
        var chassi = Codigo(f.Chassi);
        var renavam = string.IsNullOrWhiteSpace(f.Renavam) ? null : new string(f.Renavam.Where(char.IsDigit).ToArray());

        if (f.AnoModelo < f.AnoFabricacao || f.AnoModelo > f.AnoFabricacao + 1)
            return "O ano do modelo deve ser igual ao de fabricação ou o ano seguinte.";
        if (f.AnoFabricacao > Relogio.Hoje().Year + 1) return "Ano de fabricação inválido.";
        if (placa is not null && !PlacaValida().IsMatch(placa)) return "Placa inválida. Use o formato ABC1234 ou ABC1D23.";
        if (chassi is not null && chassi.Length != 17) return "O chassi deve ter 17 caracteres.";
        if (renavam is not null && renavam.Length is < 9 or > 11) return "Renavam inválido.";
        if (placa is not null && venda.Trocas.Any(x => x.Id != t.Id && !x.Excluido && x.Placa == placa))
            return $"O carro {placa} já está nesta troca.";
        if (placa is not null && await db.Veiculos.AnyAsync(v => v.Placa == placa))
            return $"Já existe um veículo com a placa {placa} no estoque.";

        t.Marca = f.Marca.Trim().ToUpperInvariant();
        t.Modelo = f.Modelo.Trim();
        t.AnoFabricacao = f.AnoFabricacao;
        t.AnoModelo = f.AnoModelo;
        t.Placa = placa;
        t.Chassi = chassi;
        t.Renavam = renavam;
        t.Cor = string.IsNullOrWhiteSpace(f.Cor) ? null : f.Cor.Trim();
        t.Km = f.Km;
        t.ValorAvaliado = Math.Round(f.ValorAvaliado, 2);
        t.SaldoDevedor = f.SaldoDevedor is > 0 ? Math.Round(f.SaldoDevedor.Value, 2) : null;
        t.Observacao = string.IsNullOrWhiteSpace(f.Observacao) ? null : f.Observacao.Trim();
        return null;
    }

    private BadRequestObjectResult Erro(string mensagem) => BadRequest(new { mensagem });

    private static string Dinheiro(decimal valor) => valor.ToString("C", new System.Globalization.CultureInfo("pt-BR"));

    private void Historico(Guid veiculoId, string descricao)
    {
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var usuarioId);
        db.VeiculoHistoricos.Add(new VeiculoHistorico
        {
            VeiculoId = veiculoId,
            Data = DateTime.UtcNow,
            Descricao = descricao,
            UsuarioId = usuarioId == Guid.Empty ? null : usuarioId,
            UsuarioNome = User.FindFirst(ClaimTypes.Name)?.Value
        });
    }
}
