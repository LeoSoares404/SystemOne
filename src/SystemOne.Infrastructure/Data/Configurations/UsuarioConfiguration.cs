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

        // Enum salvo como texto ("Dono", "Administrativo"): mais legível no banco.
        builder.Property(u => u.Perfil).HasConversion<string>().HasMaxLength(30);

        // Email é o login, então não pode repetir em lugar nenhum do sistema.
        builder.HasIndex(u => u.Email).IsUnique();

        builder.HasOne<Loja>()
            .WithMany()
            .HasForeignKey(u => u.LojaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
