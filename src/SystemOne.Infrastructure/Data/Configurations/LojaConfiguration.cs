using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Lojas;

namespace SystemOne.Infrastructure.Data.Configurations;

public class LojaConfiguration : IEntityTypeConfiguration<Loja>
{
    public void Configure(EntityTypeBuilder<Loja> builder)
    {
        builder.ToTable("Lojas");

        builder.Property(l => l.NomeFantasia).HasMaxLength(150).IsRequired();
        builder.Property(l => l.RazaoSocial).HasMaxLength(200);
        builder.Property(l => l.Cnpj).HasMaxLength(14);
        builder.Property(l => l.InscricaoEstadual).HasMaxLength(20);
        builder.Property(l => l.Telefone).HasMaxLength(20);
        builder.Property(l => l.Email).HasMaxLength(150);
        builder.Property(l => l.MargemDesejadaPercentual).HasPrecision(5, 2).HasDefaultValue(15m);

        builder.HasIndex(l => l.Cnpj).IsUnique();

        builder.OwnsOne(l => l.Endereco, e => EnderecoConfiguration.Configurar(e));
        builder.Navigation(l => l.Endereco).IsRequired();
    }
}

public class EmpresaConfiguration : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        builder.ToTable("Empresas");

        builder.Property(e => e.Nome).HasMaxLength(150).IsRequired();
        builder.Property(e => e.RazaoSocial).HasMaxLength(200);
        builder.Property(e => e.Cnpj).HasMaxLength(14);
        builder.Property(e => e.InscricaoEstadual).HasMaxLength(20);
        builder.Property(e => e.Telefone).HasMaxLength(20);
        builder.Property(e => e.Email).HasMaxLength(150);

        // Mesmo CNPJ não se repete dentro da loja
        builder.HasIndex(e => new { e.LojaId, e.Cnpj }).IsUnique().HasFilter("\"Excluido\" = false AND \"Cnpj\" IS NOT NULL");
        builder.HasIndex(e => e.LojaId);

        builder.OwnsOne(e => e.Endereco, en => EnderecoConfiguration.Configurar(en));
        builder.Navigation(e => e.Endereco).IsRequired();

        // Assinatura do CNPJ
        builder.Property(e => e.Mensalidade).HasPrecision(12, 2).HasDefaultValue(0m);
        builder.Property(e => e.DiaVencimento).HasDefaultValue(10);
        builder.Property(e => e.PrecoConsultaPlaca).HasPrecision(8, 2).HasDefaultValue(0m);
        builder.Property(e => e.PrecoComandoVoz).HasPrecision(8, 2).HasDefaultValue(0m);
        builder.Property(e => e.ObservacaoCobranca).HasMaxLength(500);
    }
}

public class FaturaLojaConfiguration : IEntityTypeConfiguration<SystemOne.Domain.Assinaturas.FaturaLoja>
{
    public void Configure(EntityTypeBuilder<SystemOne.Domain.Assinaturas.FaturaLoja> builder)
    {
        builder.ToTable("FaturasLojas");
        builder.HasQueryFilter(f => !f.Excluido);
        builder.Property(f => f.Mensalidade).HasPrecision(12, 2);
        builder.Property(f => f.PrecoConsultaPlaca).HasPrecision(8, 2);
        builder.Property(f => f.PrecoComandoVoz).HasPrecision(8, 2);
        builder.Property(f => f.Desconto).HasPrecision(12, 2);
        builder.Property(f => f.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(f => f.FormaPagamento).HasMaxLength(50);
        builder.Property(f => f.Observacao).HasMaxLength(500);
        builder.HasOne<Loja>().WithMany().HasForeignKey(f => f.LojaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Empresa>().WithMany().HasForeignKey(f => f.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        // Uma fatura por empresa (CNPJ) e mês
        builder.HasIndex(f => new { f.EmpresaId, f.Competencia }).IsUnique().HasFilter("\"Excluido\" = false");
        builder.HasIndex(f => new { f.LojaId, f.Competencia });
        builder.HasIndex(f => new { f.Status, f.Vencimento });
    }
}
