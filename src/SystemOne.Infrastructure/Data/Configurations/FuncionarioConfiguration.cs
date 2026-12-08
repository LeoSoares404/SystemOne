using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Funcionarios;
using SystemOne.Domain.Lojas;

namespace SystemOne.Infrastructure.Data.Configurations;

public class FuncionarioConfiguration : IEntityTypeConfiguration<Funcionario>
{
    public void Configure(EntityTypeBuilder<Funcionario> builder)
    {
        builder.ToTable("Funcionarios");

        builder.Property(f => f.Nome).HasMaxLength(150).IsRequired();
        builder.Property(f => f.Cpf).HasMaxLength(11);
        builder.Property(f => f.Rg).HasMaxLength(20);
        builder.Property(f => f.RgOrgaoEmissor).HasMaxLength(20);
        builder.Property(f => f.Celular).HasMaxLength(20);
        builder.Property(f => f.Email).HasMaxLength(150);
        builder.Property(f => f.Cargo).HasMaxLength(60);
        builder.Property(f => f.Pis).HasMaxLength(11);
        builder.Property(f => f.CtpsNumero).HasMaxLength(20);
        builder.Property(f => f.CtpsSerie).HasMaxLength(10);
        builder.Property(f => f.SalarioFixo).HasPrecision(12, 2);
        builder.Property(f => f.TipoComissao).HasConversion<string>().HasMaxLength(20);
        builder.Property(f => f.ValorComissao).HasPrecision(12, 2);
        builder.Property(f => f.ChavePix).HasMaxLength(100);
        builder.Property(f => f.Banco).HasMaxLength(60);
        builder.Property(f => f.Agencia).HasMaxLength(10);
        builder.Property(f => f.Conta).HasMaxLength(20);
        builder.Property(f => f.Observacoes).HasMaxLength(4000);

        builder.OwnsOne(f => f.Endereco, e => EnderecoConfiguration.Configurar(e));
        builder.Navigation(f => f.Endereco).IsRequired();

        builder.HasIndex(f => new { f.LojaId, f.Cpf })
            .IsUnique()
            .HasFilter("\"Cpf\" IS NOT NULL AND \"Excluido\" = false");

        builder.HasOne<Loja>().WithMany().HasForeignKey(f => f.LojaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(f => f.Ferias).WithOne().HasForeignKey(x => x.FuncionarioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(f => f.Documentos).WithOne().HasForeignKey(x => x.FuncionarioId).OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(f => f.Ativo);
        builder.Ignore(f => f.RecebeComissao);
        builder.Ignore(f => f.TemComissaoPadrao);
    }
}

public class FeriasFuncionarioConfiguration : IEntityTypeConfiguration<FeriasFuncionario>
{
    public void Configure(EntityTypeBuilder<FeriasFuncionario> builder)
    {
        builder.ToTable("FeriasFuncionarios");
        builder.Property(f => f.Observacao).HasMaxLength(200);
        builder.Ignore(f => f.Dias);
    }
}

public class FuncionarioDocumentoConfiguration : IEntityTypeConfiguration<FuncionarioDocumento>
{
    public void Configure(EntityTypeBuilder<FuncionarioDocumento> builder)
    {
        builder.ToTable("FuncionarioDocumentos");
        builder.Property(d => d.Tipo).HasConversion<string>().HasMaxLength(30);
        builder.Property(d => d.Descricao).HasMaxLength(150);
        builder.HasOne(d => d.Arquivo).WithMany().HasForeignKey(d => d.ArquivoId).OnDelete(DeleteBehavior.Restrict);
    }
}
