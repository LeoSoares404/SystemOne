using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Usuarios;

namespace SystemOne.Infrastructure.Data.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");

        builder.Property(u => u.Nome).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(150).IsRequired();
        builder.Property(u => u.SenhaHash).IsRequired();

        // E-mail é o login: não pode repetir em lugar nenhum do sistema.
        builder.HasIndex(u => u.Email).IsUnique();

        builder.HasMany(u => u.Vinculos)
            .WithOne(v => v.Usuario)
            .HasForeignKey(v => v.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class UsuarioLojaConfiguration : IEntityTypeConfiguration<UsuarioLoja>
{
    public void Configure(EntityTypeBuilder<UsuarioLoja> builder)
    {
        builder.ToTable("UsuarioLojas");

        // Uma pessoa tem no máximo um vínculo (ativo) com cada loja.
        builder.HasIndex(v => new { v.LojaId, v.UsuarioId })
            .IsUnique()
            .HasFilter("\"Excluido\" = false");

        builder.HasOne<Loja>().WithMany().HasForeignKey(v => v.LojaId).OnDelete(DeleteBehavior.Restrict);

        // Empresas que o usuário vê. Lista vazia = todas (os vínculos que já existiam entram vazios).
        builder.Property(v => v.EmpresaIds).HasDefaultValueSql("'{}'::uuid[]");

        builder.HasOne(v => v.Perfil)
            .WithMany()
            .HasForeignKey(v => v.PerfilId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PerfilConfiguration : IEntityTypeConfiguration<Perfil>
{
    public void Configure(EntityTypeBuilder<Perfil> builder)
    {
        builder.ToTable("Perfis");
        builder.Property(p => p.Nome).HasMaxLength(60).IsRequired();
        builder.Property(p => p.Descricao).HasMaxLength(200);
        builder.Property(p => p.Permissoes); // text[] no PostgreSQL

        builder.HasIndex(p => new { p.LojaId, p.Nome })
            .IsUnique()
            .HasFilter("\"Excluido\" = false");

        builder.HasOne<Loja>().WithMany().HasForeignKey(p => p.LojaId).OnDelete(DeleteBehavior.Restrict);
    }
}
