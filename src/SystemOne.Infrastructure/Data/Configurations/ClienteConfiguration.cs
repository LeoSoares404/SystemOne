using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Clientes;
using SystemOne.Domain.Lojas;

namespace SystemOne.Infrastructure.Data.Configurations;

public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("Clientes");

        builder.Property(c => c.TipoPessoa).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Sexo).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.EstadoCivil).HasConversion<string>().HasMaxLength(20);

        builder.Property(c => c.Nome).HasMaxLength(150).IsRequired();
        builder.Property(c => c.NomeFantasia).HasMaxLength(150);
        builder.Property(c => c.CpfCnpj).HasMaxLength(14);
        builder.Property(c => c.Rg).HasMaxLength(20);
        builder.Property(c => c.RgOrgaoEmissor).HasMaxLength(20);
        builder.Property(c => c.CnhNumero).HasMaxLength(20);
        builder.Property(c => c.CnhCategoria).HasMaxLength(5);
        builder.Property(c => c.InscricaoEstadual).HasMaxLength(20);
        builder.Property(c => c.Profissao).HasMaxLength(80);
        builder.Property(c => c.Nacionalidade).HasMaxLength(40);
        builder.Property(c => c.Naturalidade).HasMaxLength(80);
        builder.Property(c => c.NomeMae).HasMaxLength(150);
        builder.Property(c => c.NomePai).HasMaxLength(150);
        builder.Property(c => c.Celular).HasMaxLength(20);
        builder.Property(c => c.TelefoneFixo).HasMaxLength(20);
        builder.Property(c => c.TelefoneComercial).HasMaxLength(20);
        builder.Property(c => c.Email).HasMaxLength(150);
        builder.Property(c => c.ChavePix).HasMaxLength(100);
        builder.Property(c => c.Observacoes).HasMaxLength(4000);

        builder.OwnsOne(c => c.Endereco, e => EnderecoConfiguration.Configurar(e));
        builder.Navigation(c => c.Endereco).IsRequired();

        // A ficha de financiamento é guardada inteira numa coluna JSON (jsonb no PostgreSQL):
        // é lida e gravada junto com o cliente e quase nunca é usada em filtros.
        builder.OwnsOne(c => c.Ficha, f =>
        {
            f.ToJson();
            f.OwnsOne(x => x.Conjuge);
            f.OwnsMany(x => x.Referencias);
        });
        builder.Navigation(c => c.Ficha).IsRequired();

        // O mesmo CPF/CNPJ não pode ser cadastrado duas vezes na mesma loja.
        builder.HasIndex(c => new { c.LojaId, c.CpfCnpj })
            .IsUnique()
            .HasFilter("\"CpfCnpj\" IS NOT NULL AND \"Excluido\" = false");
        builder.HasIndex(c => new { c.LojaId, c.Nome });

        builder.HasOne<Loja>().WithMany().HasForeignKey(c => c.LojaId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ClienteDocumentoConfiguration : IEntityTypeConfiguration<ClienteDocumento>
{
    public void Configure(EntityTypeBuilder<ClienteDocumento> builder)
    {
        builder.ToTable("ClienteDocumentos");
        builder.Property(d => d.Tipo).HasConversion<string>().HasMaxLength(30);
        builder.Property(d => d.Descricao).HasMaxLength(150);

        builder.HasOne<Cliente>()
            .WithMany(c => c.Documentos)
            .HasForeignKey(d => d.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Arquivo)
            .WithMany()
            .HasForeignKey(d => d.ArquivoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
