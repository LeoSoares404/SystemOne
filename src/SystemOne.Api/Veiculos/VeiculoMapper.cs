using System.Globalization;
using SystemOne.Domain.Veiculos;

namespace SystemOne.Api.Veiculos;

/// <summary>Converte entre o formulário (DTO) e a entidade, e descreve o que mudou para o histórico.</summary>
public static class VeiculoMapper
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    public static void Aplicar(VeiculoForm f, Veiculo v, DateOnly hoje)
    {
        v.Operacao = f.Operacao;
        v.Tipo = f.Tipo;
        v.Marca = f.Marca;
        v.Modelo = f.Modelo;
        v.AnoFabricacao = f.AnoFabricacao;
        v.AnoModelo = f.AnoModelo;
        v.Combustivel = f.Combustivel;
        v.Cambio = f.Cambio;
        v.Carroceria = Limpar(f.Carroceria);
        v.Cor = Limpar(f.Cor);
        v.Portas = f.Portas;
        v.Km = f.Km;
        v.Potencia = Limpar(f.Potencia);
        v.Cilindradas = Limpar(f.Cilindradas);
        v.NumeroMotor = Limpar(f.NumeroMotor);
        v.Placa = f.Placa;
        if (f.EmpresaId is not null) v.EmpresaId = f.EmpresaId;
        v.Chassi = f.Chassi;
        v.Renavam = f.Renavam;
        v.NumeroCrv = Limpar(f.NumeroCrv);
        v.CodigoSegurancaCrv = Limpar(f.CodigoSegurancaCrv);
        v.FipeCodigo = Limpar(f.FipeCodigo);
        v.ValorFipe = f.ValorFipe;
        v.FipeReferencia = Limpar(f.FipeReferencia);
        v.PrecoCompra = f.PrecoCompra;
        v.PrecoVenda = f.PrecoVenda;
        v.PrecoVendaComTroca = f.PrecoVendaComTroca;
        v.ComissaoLojaPercentual = f.Operacao == OperacaoVeiculo.Consignado ? f.ComissaoLojaPercentual : null;
        v.DataEntrada = f.DataEntrada ?? (v.DataEntrada == default ? hoje : v.DataEntrada);
        v.IpvaAno = f.IpvaAno;
        v.IpvaValor = f.IpvaValor;
        v.LicenciamentoValor = f.LicenciamentoValor;
        v.IpvaPago = f.IpvaPago;
        v.ProprietarioAnteriorNome = Limpar(f.ProprietarioAnteriorNome);
        v.DocumentoEmOutroNome = f.DocumentoEmOutroNome;
        v.DocumentoTransferidoParaLoja = f.DocumentoTransferidoParaLoja;
        v.Opcionais = f.Opcionais ?? [];
        v.UnicoDono = f.UnicoDono;
        v.Blindado = f.Blindado;
        v.Alienado = f.Alienado;
        v.GarantiaFabrica = f.GarantiaFabrica;
        v.RevisoesEmConcessionaria = f.RevisoesEmConcessionaria;
        v.Adaptado = f.Adaptado;
        v.Localizacao = Limpar(f.Localizacao);
        v.ObservacaoAnuncio = Limpar(f.ObservacaoAnuncio);
        v.ObservacaoInterna = Limpar(f.ObservacaoInterna);
        v.ObservacaoDocumentacao = Limpar(f.ObservacaoDocumentacao);
        v.ObservacaoCompra = Limpar(f.ObservacaoCompra);

        v.Normalizar();
    }

    public static VeiculoDetalheResponse ParaDetalhe(Veiculo v, DateOnly hoje, bool verCustos)
    {
        var r = ParaDetalheCompleto(v, hoje);
        if (verCustos) return r;

        // Sem a permissão "ver custo e lucro": apaga tudo que revela quanto a loja pagou/gastou.
        r.PodeVerCustos = false;
        r.PrecoCompra = null;
        r.TotalDespesasLoja = null;
        r.TotalDespesasProprietario = null;
        r.CustoTotal = null;
        r.LucroPrevisto = null;
        r.MargemPercentual = null;
        r.Despesas = [];
        r.Historico = r.Historico
            .Where(h => !h.Descricao.StartsWith("Preço de compra") && !h.Descricao.StartsWith("Despesa"))
            .ToList();
        return r;
    }

    private static VeiculoDetalheResponse ParaDetalheCompleto(Veiculo v, DateOnly hoje) => new()
    {
        PodeVerCustos = true,
        Id = v.Id,
        Operacao = v.Operacao,
        Status = v.Status,
        Tipo = v.Tipo,
        Marca = v.Marca,
        Modelo = v.Modelo,
        AnoFabricacao = v.AnoFabricacao,
        AnoModelo = v.AnoModelo,
        Combustivel = v.Combustivel,
        Cambio = v.Cambio,
        Carroceria = v.Carroceria,
        Cor = v.Cor,
        Portas = v.Portas,
        Km = v.Km,
        Potencia = v.Potencia,
        Cilindradas = v.Cilindradas,
        NumeroMotor = v.NumeroMotor,
        Placa = v.Placa,
        EmpresaId = v.EmpresaId,
        Chassi = v.Chassi,
        Renavam = v.Renavam,
        NumeroCrv = v.NumeroCrv,
        CodigoSegurancaCrv = v.CodigoSegurancaCrv,
        FipeCodigo = v.FipeCodigo,
        ValorFipe = v.ValorFipe,
        FipeReferencia = v.FipeReferencia,
        PrecoCompra = v.PrecoCompra,
        PrecoVenda = v.PrecoVenda,
        PrecoVendaComTroca = v.PrecoVendaComTroca,
        ComissaoLojaPercentual = v.ComissaoLojaPercentual,
        DataEntrada = v.DataEntrada,
        DataNegociacao = v.DataNegociacao,
        DataVenda = v.DataVenda,
        IpvaAno = v.IpvaAno,
        IpvaValor = v.IpvaValor,
        LicenciamentoValor = v.LicenciamentoValor,
        IpvaPago = v.IpvaPago,
        ProprietarioAnteriorNome = v.ProprietarioAnteriorNome,
        DocumentoEmOutroNome = v.DocumentoEmOutroNome,
        DocumentoTransferidoParaLoja = v.DocumentoTransferidoParaLoja,
        Opcionais = v.Opcionais,
        UnicoDono = v.UnicoDono,
        Blindado = v.Blindado,
        Alienado = v.Alienado,
        GarantiaFabrica = v.GarantiaFabrica,
        RevisoesEmConcessionaria = v.RevisoesEmConcessionaria,
        Adaptado = v.Adaptado,
        Localizacao = v.Localizacao,
        ObservacaoAnuncio = v.ObservacaoAnuncio,
        ObservacaoInterna = v.ObservacaoInterna,
        ObservacaoDocumentacao = v.ObservacaoDocumentacao,
        ObservacaoCompra = v.ObservacaoCompra,

        AnoFormatado = v.AnoFormatado,
        TotalDespesasLoja = v.TotalDespesasLoja,
        TotalDespesasProprietario = v.TotalDespesasProprietario,
        CustoTotal = v.CustoTotal,
        LucroPrevisto = v.LucroPrevisto,
        MargemPercentual = v.MargemPercentual,
        DiasEmEstoque = v.DiasEmEstoque(hoje),
        Despesas = v.Despesas
            .Where(d => !d.Excluido) // a despesa recém-removida ainda pode estar na memória do EF
            .OrderByDescending(d => d.Data)
            .Select(d => new DespesaResponse(d.Id, d.Data, d.Categoria, d.Descricao, d.Valor, d.Pagador))
            .ToList(),
        Historico = v.Historico
            .OrderByDescending(h => h.Data)
            .Select(h => new HistoricoResponse(h.Data, h.Descricao, h.UsuarioNome))
            .ToList(),
        Arquivos = v.Arquivos
            .Where(a => !a.Excluido)
            .OrderBy(a => a.Tipo).ThenByDescending(a => a.CriadoEm)
            .Select(a => new ArquivoVeiculoResponse(
                a.Id, a.Tipo, a.Descricao, a.Arquivo.NomeOriginal, a.Arquivo.TipoConteudo,
                a.Arquivo.TamanhoBytes, a.CriadoEm, a.Arquivo.EnviadoPorNome))
            .ToList(),
    };

    public static string Nome(TipoArquivoVeiculo t) => t switch
    {
        TipoArquivoVeiculo.Crlv => "CRLV",
        TipoArquivoVeiculo.Atpv => "CRV / ATPV",
        TipoArquivoVeiculo.LaudoVistoria => "Laudo de vistoria",
        TipoArquivoVeiculo.NotaFiscal => "Nota fiscal",
        TipoArquivoVeiculo.Procuracao => "Procuração",
        TipoArquivoVeiculo.Foto => "Foto",
        _ => "Outro documento"
    };

    /// <summary>"Fotografia" dos campos que interessam ao histórico, já formatados.</summary>
    public static Dictionary<string, string> Fotografar(Veiculo v) => new()
    {
        ["Status"] = Nome(v.Status),
        ["Operação"] = Nome(v.Operacao),
        ["Marca/modelo"] = $"{v.Marca} {v.Modelo}",
        ["Ano"] = v.AnoFormatado,
        ["Placa"] = v.Placa ?? "-",
        ["Chassi"] = v.Chassi ?? "-",
        ["Cor"] = v.Cor ?? "-",
        ["Km"] = v.Km?.ToString("N0", PtBr) ?? "-",
        ["Preço de compra"] = Dinheiro(v.PrecoCompra),
        ["Preço de venda"] = Dinheiro(v.PrecoVenda),
        ["Preço com troca"] = Dinheiro(v.PrecoVendaComTroca),
        ["Comissão da loja"] = v.ComissaoLojaPercentual is { } c ? $"{c.ToString("0.##", PtBr)}%" : "-",
        ["Data de entrada"] = v.DataEntrada.ToString("dd/MM/yyyy"),
        ["Localização"] = v.Localizacao ?? "-",
        ["IPVA pago"] = v.IpvaPago ? "Sim" : "Não",
        ["Documento transferido para a loja"] = v.DocumentoTransferidoParaLoja ? "Sim" : "Não",
    };

    /// <summary>Lista frases como "Preço de venda: R$ 45.900,00 → R$ 44.900,00".</summary>
    public static List<string> Diferencas(Dictionary<string, string> antes, Dictionary<string, string> depois) =>
        antes.Where(a => depois.TryGetValue(a.Key, out var novo) && novo != a.Value)
             .Select(a => $"{a.Key}: {a.Value} → {depois[a.Key]}")
             .ToList();

    public static string Dinheiro(decimal? valor) => valor is { } v ? v.ToString("C", PtBr) : "-";

    public static string Nome(StatusVeiculo s) => s switch
    {
        StatusVeiculo.Disponivel => "Disponível",
        StatusVeiculo.Reservado => "Em negociação",
        StatusVeiculo.Vendido => "Vendido",
        StatusVeiculo.Devolvido => "Devolvido",
        _ => s.ToString()
    };

    public static string Nome(OperacaoVeiculo o) => o == OperacaoVeiculo.Consignado ? "Consignado" : "Próprio";

    public static string Nome(CategoriaDespesa c) => c switch
    {
        CategoriaDespesa.Mecanica => "Mecânica",
        CategoriaDespesa.Documentacao => "Documentação",
        CategoriaDespesa.Combustivel => "Combustível",
        _ => c.ToString()
    };

    private static string? Limpar(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
