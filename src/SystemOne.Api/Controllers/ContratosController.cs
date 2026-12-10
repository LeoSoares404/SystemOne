using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SystemOne.Api.Auth;
using SystemOne.Domain.Contratos;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Vendas;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Api.Controllers;

/// <summary>
/// Contratos: o texto de cada loja (Configurações › Contratos) e os dados para imprimir o contrato de uma venda.
/// </summary>
[ApiController]
[Route("api/contratos")]
public class ContratosController(SystemOneDbContext db, AcessoAtual acesso) : ControllerBase
{
    public class ModeloForm
    {
        [Required(ErrorMessage = "Informe o título do contrato.")][MaxLength(150)] public string Titulo { get; set; } = "";
        [MaxLength(2000)] public string? Abertura { get; set; }
        public List<string> Clausulas { get; set; } = [];
        [MaxLength(2000)] public string? Fechamento { get; set; }
        public bool Testemunhas { get; set; }
    }

    public record ModeloResponse(TipoContrato Tipo, string Titulo, string? Abertura, List<string> Clausulas,
        string? Fechamento, bool Testemunhas, bool Padrao);

    private static ModeloResponse Resposta(ModeloContrato m, bool padrao) =>
        new(m.Tipo, m.Titulo, m.Abertura, m.Clausulas, m.Fechamento, m.Testemunhas, padrao);

    /// <summary>O modelo da loja, ou o padrão se ela nunca salvou um.</summary>
    private async Task<(ModeloContrato Modelo, bool Padrao)> ModeloDaLoja(TipoContrato tipo)
    {
        var salvo = await db.ModelosContrato.AsNoTracking().FirstOrDefaultAsync(m => m.Tipo == tipo);
        return salvo is null ? (ModelosPadrao.Para(tipo), true) : (salvo, false);
    }

    // ===================== MODELO (Configurações) =====================

    [HttpGet("modelos/{tipo}")]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    public async Task<ActionResult<ModeloResponse>> ObterModelo(TipoContrato tipo)
    {
        if (tipo != TipoContrato.Venda) return NotFound();
        var (m, padrao) = await ModeloDaLoja(tipo);
        return Resposta(m, padrao);
    }

    [HttpPut("modelos/{tipo}")]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    public async Task<ActionResult<ModeloResponse>> SalvarModelo(TipoContrato tipo, ModeloForm form)
    {
        if (tipo != TipoContrato.Venda) return NotFound();

        var clausulas = form.Clausulas.Select(c => c.Trim()).Where(c => c.Length > 0).ToList();
        if (clausulas.Count == 0) return BadRequest(new { mensagem = "O contrato precisa de pelo menos uma cláusula." });
        if (clausulas.Count > 40) return BadRequest(new { mensagem = "Máximo de 40 cláusulas." });
        if (clausulas.Any(c => c.Length > 4000)) return BadRequest(new { mensagem = "Cada cláusula pode ter até 4.000 caracteres." });

        var modelo = await db.ModelosContrato.FirstOrDefaultAsync(m => m.Tipo == tipo);
        if (modelo is null)
        {
            modelo = new ModeloContrato { Tipo = tipo, Titulo = "" };
            db.ModelosContrato.Add(modelo);
        }
        modelo.Titulo = form.Titulo.Trim();
        modelo.Abertura = string.IsNullOrWhiteSpace(form.Abertura) ? null : form.Abertura.Trim();
        modelo.Clausulas = clausulas;
        modelo.Fechamento = string.IsNullOrWhiteSpace(form.Fechamento) ? null : form.Fechamento.Trim();
        modelo.Testemunhas = form.Testemunhas;

        await db.SaveChangesAsync();
        return Resposta(modelo, false);
    }

    /// <summary>Volta para o texto padrão do sistema.</summary>
    [HttpDelete("modelos/{tipo}")]
    [Permissao(Permissoes.ConfiguracoesLoja)]
    public async Task<ActionResult<ModeloResponse>> RestaurarPadrao(TipoContrato tipo)
    {
        if (tipo != TipoContrato.Venda) return NotFound();
        var modelo = await db.ModelosContrato.FirstOrDefaultAsync(m => m.Tipo == tipo);
        if (modelo is not null)
        {
            db.ModelosContrato.Remove(modelo);
            await db.SaveChangesAsync();
        }
        return Resposta(ModelosPadrao.Para(tipo), true);
    }

    // ===================== CONTRATO DE UMA VENDA =====================

    public record ParteContrato(string Nome, string? Documento, string? Rg, string? Telefone, string? Endereco, string? Cidade, string? Uf);

    public record VeiculoContrato(string Marca, string Modelo, int AnoFabricacao, int AnoModelo, string? Combustivel, string? Cor,
        string? Placa, string? Renavam, int? Km, string? Chassi, List<string> Opcionais);

    public record PagamentoContrato(FormaPagamento Forma, bool Sinal, decimal Valor, DateOnly Vencimento, bool Pago,
        DateOnly? DataPagamento, int? Parcelas, string? Financeira, string? Observacao);

    public record TrocaContrato(string Marca, string Modelo, string Ano, string? Placa, string? Cor, string? Renavam, string? Chassi,
        int? Km, decimal ValorAvaliado, decimal? SaldoDevedor);

    public record DespesaContrato(TipoDespesaVenda Tipo, string? Descricao, decimal Valor);

    public record ContratoVendaResponse(
        int Numero, StatusVenda Status, DateOnly Data, ParteContrato Loja, bool TemLogo, ParteContrato Comprador,
        VeiculoContrato Veiculo, decimal ValorVenda, decimal TotalCliente, List<DespesaContrato> DespesasComprador,
        List<PagamentoContrato> Pagamentos, List<TrocaContrato> Trocas, DateOnly? DataEntregaPrevista, string? Observacoes,
        ModeloResponse Modelo);

    /// <summary>Tudo o que vai no contrato. Não leva retorno, comissão nem lucro.</summary>
    [HttpGet("vendas/{vendaId:guid}")]
    [Permissao(Permissoes.VendasVer)]
    public async Task<ActionResult<ContratoVendaResponse>> ContratoDaVenda(Guid vendaId)
    {
        var venda = await db.Vendas.AsNoTracking()
            .Include(v => v.Despesas).Include(v => v.Pagamentos).Include(v => v.Trocas)
            .AsSplitQuery().FirstOrDefaultAsync(v => v.Id == vendaId);
        if (venda is null) return NotFound();

        var lojaId = (await acesso.ObterAsync())!.LojaId!.Value;
        var loja = await db.Lojas.AsNoTracking().FirstAsync(l => l.Id == lojaId);
        var c = await db.Clientes.AsNoTracking().IgnoreQueryFilters().FirstAsync(x => x.Id == venda.ClienteId);
        var v = await db.Veiculos.AsNoTracking().IgnoreQueryFilters().FirstAsync(x => x.Id == venda.VeiculoId);
        var (modelo, padrao) = await ModeloDaLoja(TipoContrato.Venda);
        // Quem vende é a empresa (CNPJ) do carro; sem empresa (dado antigo), a principal
        var empresaId = venda.EmpresaId ?? v.EmpresaId;
        var empresa = await db.Empresas.AsNoTracking()
            .Where(e => e.Id == empresaId || (empresaId == null && e.Principal)).FirstOrDefaultAsync();

        static string? Endereco(Domain.Comum.Endereco e)
        {
            var rua = string.Join(", ", new[] { e.Logradouro, e.Numero }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var partes = new[] { rua, e.Complemento, e.Bairro, e.Cep is { Length: 8 } cep ? $"CEP {cep[..5]}-{cep[5..]}" : null }
                .Where(x => !string.IsNullOrWhiteSpace(x));
            var texto = string.Join(" - ", partes);
            return texto.Length == 0 ? null : texto;
        }

        // Data do contrato: a da conclusão, ou da reserva, ou da negociação
        var data = venda.DataConclusao ?? venda.DataReserva ?? venda.DataNegociacao;

        return new ContratoVendaResponse(
            venda.Numero, venda.Status, data,
            empresa is not null
                ? new ParteContrato(empresa.RazaoSocial ?? empresa.Nome, empresa.Cnpj, null, empresa.Telefone ?? loja.Telefone,
                    Endereco(empresa.Endereco) ?? Endereco(loja.Endereco), empresa.Endereco.Cidade ?? loja.Endereco.Cidade,
                    empresa.Endereco.Uf ?? loja.Endereco.Uf)
                : new ParteContrato(loja.RazaoSocial ?? loja.NomeFantasia, loja.Cnpj, null, loja.Telefone, Endereco(loja.Endereco),
                    loja.Endereco.Cidade, loja.Endereco.Uf),
            loja.LogoArquivoId is not null,
            new ParteContrato(c.Nome, c.CpfCnpj, c.Rg, c.Celular ?? c.TelefoneFixo, Endereco(c.Endereco), c.Endereco.Cidade, c.Endereco.Uf),
            new VeiculoContrato(v.Marca, v.Modelo, v.AnoFabricacao, v.AnoModelo, v.Combustivel?.ToString(), v.Cor, v.Placa, v.Renavam,
                v.Km, v.Chassi, v.Opcionais),
            venda.ValorVenda, venda.TotalCliente,
            venda.Despesas.Where(d => !d.Excluido && d.Pagador == PagadorDespesaVenda.Cliente)
                .Select(d => new DespesaContrato(d.Tipo, d.Descricao, d.Valor)).ToList(),
            venda.Pagamentos.Where(p => !p.Excluido).OrderByDescending(p => p.Sinal).ThenBy(p => p.Vencimento).ThenBy(p => p.CriadoEm)
                .Select(p => new PagamentoContrato(p.Forma, p.Sinal, p.Valor, p.Vencimento, p.Pago, p.DataPagamento, p.Parcelas,
                    p.Financeira, p.Observacao)).ToList(),
            venda.Trocas.Where(t => !t.Excluido).OrderBy(t => t.CriadoEm)
                .Select(t => new TrocaContrato(t.Marca, t.Modelo, t.AnoFormatado, t.Placa, t.Cor, t.Renavam, t.Chassi, t.Km,
                    t.ValorAvaliado, t.SaldoDevedor)).ToList(),
            venda.DataEntregaPrevista, venda.Observacoes,
            Resposta(modelo, padrao));
    }
}
