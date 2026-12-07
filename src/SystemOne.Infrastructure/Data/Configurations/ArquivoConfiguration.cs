using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Arquivos;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Veiculos;

namespace SystemOne.Infrastructure.Data.Configurations;

public class ArquivoConfiguration : IEntityTypeConfiguration<Arquivo>
{
    public void Configure(EntityTypeBuilder<Arquivo> builder)
    {
        builder.ToTable("Arquivos");
        builder.Property(a => a.NomeOriginal).HasMaxLength(255).IsRequired();
        builder.Property(a => a.Caminho).HasMaxLength(400).IsRequired();
        builder.Property(a => a.TipoConteudo).HasMaxLength(100).IsRequired();
        builder.Property(a => a.EnviadoPorNome).HasMaxLength(150);
        builder.HasIndex(a => a.Caminho).IsUnique();
        builder.HasOne<Loja>().WithMany().HasForeignKey(a => a.LojaId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class VeiculoArquivoConfiguration : IEntityTypeConfiguration<VeiculoArquivo>
{
    public void Configure(EntityTypeBuilder<VeiculoArquivo> builder)
    {
        builder.ToTable("VeiculoArquivos");
        builder.Property(v => v.Tipo).HasConversion<string>().HasMaxLength(30);
        builder.Property(v => v.Descricao).HasMaxLength(150);

        builder.HasOne<Veiculo>()
            .WithMany(v => v.Arquivos)
            .HasForeignKey(v => v.VeiculoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Arquivo)
            .WithMany()
            .HasForeignKey(v => v.ArquivoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
