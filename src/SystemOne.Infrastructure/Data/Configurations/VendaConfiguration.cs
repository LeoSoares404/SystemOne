using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Clientes;
using SystemOne.Domain.Funcionarios;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Veiculos;
using SystemOne.Domain.Vendas;

namespace SystemOne.Infrastructure.Data.Configurations;

public class VendaConfiguration : IEntityTypeConfiguration<Venda>
{
    public void Configure(EntityTypeBuilder<Venda> builder)
    {
        builder.ToTable("Vendas");

        builder.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(v => v.ValorVenda).HasPrecision(12, 2);
        builder.Property(v => v.ComissaoValor).HasPrecision(12, 2);
        builder.Property(v => v.MotivoCancelamento).HasMaxLength(500);
        builder.Property(v => v.Observacoes).HasMaxLength(2000);
        builder.Property(v => v.ObservacaoInterna).HasMaxLength(2000);
        builder.Property(v => v.Origem).HasMaxLength(60);

        // Número da venda não repete dentro da loja.
        builder.HasIndex(v => new { v.LojaId, v.Numero }).IsUnique();

        // Um carro só pode estar em UMA negociação aberta por vez.
        builder.HasIndex(v => new { v.LojaId, v.VeiculoId })
            .IsUnique()
            .HasFilter("\"Status\" IN ('EmNegociacao', 'Reservada') AND \"Excluido\" = false");

        builder.HasIndex(v => new { v.LojaId, v.Status });
        builder.HasIndex(v => v.ClienteId);

        builder.HasOne<Loja>().WithMany().HasForeignKey(v => v.LojaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Veiculo>().WithMany().HasForeignKey(v => v.VeiculoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Cliente>().WithMany().HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Funcionario>().WithMany().HasForeignKey(v => v.VendedorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(v => v.Despesas).WithOne().HasForeignKey(d => d.VendaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(v => v.Pagamentos).WithOne().HasForeignKey(p => p.VendaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(v => v.Trocas).WithOne().HasForeignKey(t => t.VendaId).OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(v => v.Aberta);
        builder.Ignore(v => v.TotalDespesasCliente);
        builder.Ignore(v => v.TotalDespesasLoja);
        builder.Ignore(v => v.TotalCliente);
        builder.Ignore(v => v.TotalTrocas);
        builder.Ignore(v => v.TotalPagamentos);
        builder.Ignore(v => v.TotalRecebido);
        builder.Ignore(v => v.Falta);
        builder.Ignore(v => v.TotalRetorno);
        builder.Ignore(v => v.TemSinalPago);
    }
}

public class VendaDespesaConfiguration : IEntityTypeConfiguration<VendaDespesa>
{
    public void Configure(EntityTypeBuilder<VendaDespesa> builder)
    {
        builder.ToTable("VendaDespesas");
        builder.Property(d => d.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Pagador).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Descricao).HasMaxLength(200);
        builder.Property(d => d.Valor).HasPrecision(12, 2);
    }
}

public class VendaPagamentoConfiguration : IEntityTypeConfiguration<VendaPagamento>
{
    public void Configure(EntityTypeBuilder<VendaPagamento> builder)
    {
        builder.ToTable("VendaPagamentos");
        builder.Property(p => p.Forma).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Valor).HasPrecision(12, 2);
        builder.Property(p => p.RetornoValor).HasPrecision(12, 2);
        builder.Property(p => p.RetornoPercentual).HasPrecision(5, 2);
        builder.Property(p => p.Financeira).HasMaxLength(100);
        builder.Property(p => p.Observacao).HasMaxLength(300);
        builder.HasIndex(p => new { p.LojaId, p.Vencimento });
    }
}

public class VendaTrocaConfiguration : IEntityTypeConfiguration<VendaTroca>
{
    public void Configure(EntityTypeBuilder<VendaTroca> builder)
    {
        builder.ToTable("VendaTrocas");
        builder.Property(t => t.Marca).HasMaxLength(60).IsRequired();
        builder.Property(t => t.Modelo).HasMaxLength(150).IsRequired();
        builder.Property(t => t.Placa).HasMaxLength(7);
        builder.Property(t => t.Cor).HasMaxLength(40);
        builder.Property(t => t.Renavam).HasMaxLength(11);
        builder.Property(t => t.Chassi).HasMaxLength(17);
        builder.Property(t => t.ValorAvaliado).HasPrecision(12, 2);
        builder.Property(t => t.SaldoDevedor).HasPrecision(12, 2);
        builder.Property(t => t.Observacao).HasMaxLength(300);
        builder.HasOne<Veiculo>().WithMany().HasForeignKey(t => t.VeiculoGeradoId).OnDelete(DeleteBehavior.Restrict);
        builder.Ignore(t => t.AnoFormatado);
    }
}

public class ModeloContratoConfiguration : IEntityTypeConfiguration<SystemOne.Domain.Contratos.ModeloContrato>
{
    public void Configure(EntityTypeBuilder<SystemOne.Domain.Contratos.ModeloContrato> builder)
    {
        builder.ToTable("ModelosContrato");
        builder.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Titulo).HasMaxLength(150).IsRequired();
        builder.Property(m => m.Abertura).HasMaxLength(2000);
        builder.Property(m => m.Fechamento).HasMaxLength(2000);
        builder.Property(m => m.Clausulas);
        // Um modelo de cada tipo por loja
        builder.HasIndex(m => new { m.LojaId, m.Tipo }).IsUnique().HasFilter("\"Excluido\" = false");
    }
}
