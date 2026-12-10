using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Financeiro;
using SystemOne.Domain.Lojas;

namespace SystemOne.Infrastructure.Data.Configurations;

public class ContaFinanceiraConfiguration : IEntityTypeConfiguration<ContaFinanceira>
{
    public void Configure(EntityTypeBuilder<ContaFinanceira> builder)
    {
        builder.ToTable("ContasFinanceiras");
        builder.Property(c => c.Nome).HasMaxLength(80).IsRequired();
        builder.Property(c => c.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.SaldoInicial).HasPrecision(14, 2);
        builder.HasIndex(c => new { c.LojaId, c.EmpresaId, c.Nome }).IsUnique().HasFilter("\"Excluido\" = false");
        builder.HasOne<Loja>().WithMany().HasForeignKey(c => c.LojaId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LancamentoConfiguration : IEntityTypeConfiguration<Lancamento>
{
    public void Configure(EntityTypeBuilder<Lancamento> builder)
    {
        builder.ToTable("Lancamentos");
        builder.Property(l => l.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Categoria).HasConversion<string>().HasMaxLength(30);
        builder.Property(l => l.Origem).HasConversion<string>().HasMaxLength(30);
        builder.Property(l => l.Forma).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Descricao).HasMaxLength(250).IsRequired();
        builder.Property(l => l.Favorecido).HasMaxLength(150);
        builder.Property(l => l.Observacao).HasMaxLength(500);
        builder.Property(l => l.Valor).HasPrecision(12, 2);
        builder.Property(l => l.ValorPago).HasPrecision(12, 2);

        builder.HasIndex(l => new { l.LojaId, l.Tipo, l.Pago, l.Vencimento });
        builder.HasIndex(l => l.VendaId);
        builder.HasIndex(l => l.VeiculoId);
        builder.HasIndex(l => new { l.LojaId, l.EmpresaId, l.Tipo, l.Pago });
        // Cada item de origem gera no máximo uma conta (a não ser que esteja excluída)
        builder.HasIndex(l => new { l.LojaId, l.Origem, l.OrigemId })
            .IsUnique().HasFilter("\"OrigemId\" IS NOT NULL AND \"Excluido\" = false");

        builder.HasOne<Loja>().WithMany().HasForeignKey(l => l.LojaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ContaFinanceira>().WithMany().HasForeignKey(l => l.ContaFinanceiraId).OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(l => l.Automatico);
        builder.Ignore(l => l.ValorEfetivo);
    }
}
