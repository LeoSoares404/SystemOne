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
    }
}
