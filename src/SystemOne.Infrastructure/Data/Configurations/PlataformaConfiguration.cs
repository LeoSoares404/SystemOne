using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Plataforma;

namespace SystemOne.Infrastructure.Data.Configurations;

/// <summary>Financeiro da própria Origin Systems (admin da plataforma). Sem filtro de loja.</summary>
public class ContaFixaConfiguration : IEntityTypeConfiguration<ContaFixa>
{
    public void Configure(EntityTypeBuilder<ContaFixa> builder)
    {
        builder.ToTable("ContasFixasPlataforma");
        builder.HasQueryFilter(c => !c.Excluido);
        builder.Property(c => c.Descricao).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Fornecedor).HasMaxLength(150);
        builder.Property(c => c.Categoria).HasConversion<string>().HasMaxLength(40);
        builder.Property(c => c.Frequencia).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Valor).HasPrecision(12, 2);
        builder.Property(c => c.Observacao).HasMaxLength(500);
    }
}

public class DespesaPlataformaConfiguration : IEntityTypeConfiguration<DespesaPlataforma>
{
    public void Configure(EntityTypeBuilder<DespesaPlataforma> builder)
    {
        builder.ToTable("DespesasPlataforma");
        builder.HasQueryFilter(d => !d.Excluido);
        builder.Property(d => d.Descricao).HasMaxLength(150).IsRequired();
        builder.Property(d => d.Fornecedor).HasMaxLength(150);
        builder.Property(d => d.Categoria).HasConversion<string>().HasMaxLength(40);
        builder.Property(d => d.Valor).HasPrecision(12, 2);
        builder.Property(d => d.ValorPago).HasPrecision(12, 2);
        builder.Property(d => d.FormaPagamento).HasMaxLength(50);
        builder.Property(d => d.Observacao).HasMaxLength(500);
        builder.HasOne<ContaFixa>().WithMany().HasForeignKey(d => d.ContaFixaId).OnDelete(DeleteBehavior.Restrict);
        // Uma despesa por conta fixa e vencimento (a geração automática pode rodar várias vezes)
        builder.HasIndex(d => new { d.ContaFixaId, d.Vencimento }).IsUnique()
            .HasFilter("\"ContaFixaId\" IS NOT NULL AND \"Excluido\" = false");
        builder.HasIndex(d => new { d.Paga, d.Vencimento });
    }
}
