using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Veiculos;

namespace SystemOne.Infrastructure.Data.Configurations;

public class VeiculoConfiguration : IEntityTypeConfiguration<Veiculo>
{
    public void Configure(EntityTypeBuilder<Veiculo> builder)
    {
        builder.ToTable("Veiculos");

        // Enums como texto: o banco fica legível ("Consignado" em vez de 2).
        builder.Property(v => v.Operacao).HasConversion<string>().HasMaxLength(20);
        builder.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(v => v.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(v => v.Combustivel).HasConversion<string>().HasMaxLength(20);
        builder.Property(v => v.Cambio).HasConversion<string>().HasMaxLength(20);

        builder.Property(v => v.Marca).HasMaxLength(60).IsRequired();
        builder.Property(v => v.Modelo).HasMaxLength(150).IsRequired();
        builder.Property(v => v.Carroceria).HasMaxLength(40);
        builder.Property(v => v.Cor).HasMaxLength(40);
        builder.Property(v => v.Potencia).HasMaxLength(20);
        builder.Property(v => v.Cilindradas).HasMaxLength(20);
        builder.Property(v => v.NumeroMotor).HasMaxLength(40);
        builder.Property(v => v.Placa).HasMaxLength(7);
        builder.Property(v => v.Chassi).HasMaxLength(17);
        builder.Property(v => v.Renavam).HasMaxLength(11);
        builder.Property(v => v.NumeroCrv).HasMaxLength(20);
        builder.Property(v => v.CodigoSegurancaCrv).HasMaxLength(20);
        builder.Property(v => v.FipeCodigo).HasMaxLength(10);
        builder.Property(v => v.FipeReferencia).HasMaxLength(40);
        builder.Property(v => v.ProprietarioAnteriorNome).HasMaxLength(150);
        builder.Property(v => v.Localizacao).HasMaxLength(80);

        // Dinheiro sempre com 2 casas decimais.
        builder.Property(v => v.ValorFipe).HasPrecision(12, 2);
        builder.Property(v => v.PrecoCompra).HasPrecision(12, 2);
        builder.Property(v => v.PrecoVenda).HasPrecision(12, 2);
        builder.Property(v => v.PrecoVendaComTroca).HasPrecision(12, 2);
        builder.Property(v => v.IpvaValor).HasPrecision(12, 2);
        builder.Property(v => v.LicenciamentoValor).HasPrecision(12, 2);
        builder.Property(v => v.ComissaoLojaPercentual).HasPrecision(5, 2);

        // Lista de opcionais vira um array de texto no PostgreSQL (text[]).
        builder.Property(v => v.Opcionais);

        // Mesma placa não pode estar duas vezes no estoque da mesma loja
        // (o filtro deixa recadastrar a placa de um veículo excluído).
        builder.HasIndex(v => new { v.LojaId, v.Placa })
            .IsUnique()
            .HasFilter("\"Placa\" IS NOT NULL AND \"Excluido\" = false");

        builder.HasIndex(v => new { v.LojaId, v.Status });

        builder.HasOne<Loja>().WithMany().HasForeignKey(v => v.LojaId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(v => v.Despesas).WithOne().HasForeignKey(d => d.VeiculoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(v => v.Historico).WithOne().HasForeignKey(h => h.VeiculoId).OnDelete(DeleteBehavior.Restrict);

        // Propriedades calculadas: não viram colunas.
        builder.Ignore(v => v.AnoFormatado);
        builder.Ignore(v => v.TotalDespesasLoja);
        builder.Ignore(v => v.TotalDespesasProprietario);
        builder.Ignore(v => v.CustoTotal);
        builder.Ignore(v => v.LucroPrevisto);
        builder.Ignore(v => v.MargemPercentual);
    }
}

public class VeiculoDespesaConfiguration : IEntityTypeConfiguration<VeiculoDespesa>
{
    public void Configure(EntityTypeBuilder<VeiculoDespesa> builder)
    {
        builder.ToTable("VeiculoDespesas");
        builder.Property(d => d.Categoria).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Pagador).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Descricao).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Valor).HasPrecision(12, 2);
    }
}

public class VeiculoHistoricoConfiguration : IEntityTypeConfiguration<VeiculoHistorico>
{
    public void Configure(EntityTypeBuilder<VeiculoHistorico> builder)
    {
        builder.ToTable("VeiculoHistoricos");
        builder.Property(h => h.Descricao).HasMaxLength(500).IsRequired();
        builder.Property(h => h.UsuarioNome).HasMaxLength(150);
        builder.HasIndex(h => new { h.VeiculoId, h.Data });
    }
}

public class ConsultaPlacaConfiguration : IEntityTypeConfiguration<ConsultaPlaca>
{
    public void Configure(EntityTypeBuilder<ConsultaPlaca> builder)
    {
        builder.ToTable("ConsultasPlaca");
        builder.Property(c => c.Placa).HasMaxLength(7).IsRequired();
        builder.Property(c => c.UsuarioNome).HasMaxLength(150);
        builder.Property(c => c.Preco).HasPrecision(10, 2);
        builder.Property(c => c.IdFornecedor).HasMaxLength(60);
        builder.Property(c => c.Dados).HasColumnType("jsonb");
        builder.HasIndex(c => new { c.LojaId, c.Placa, c.ConsultadaEm });
        builder.HasIndex(c => new { c.LojaId, c.ConsultadaEm });
    }
}
