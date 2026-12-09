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
