using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SystemOne.Domain.Comum;

namespace SystemOne.Infrastructure.Data.Configurations;

/// <summary>
/// Configuração única do Endereço, reaproveitada por toda entidade que tiver um.
/// Uso:
///   builder.OwnsOne(x => x.Endereco, e => EnderecoConfiguration.Configurar(e));
///   builder.Navigation(x => x.Endereco).IsRequired();
/// </summary>
public static class EnderecoConfiguration
{
    public static void Configurar<TDono>(OwnedNavigationBuilder<TDono, Endereco> e) where TDono : class
    {
        e.Property(x => x.Cep).HasMaxLength(8);
        e.Property(x => x.Logradouro).HasMaxLength(200);
        e.Property(x => x.Numero).HasMaxLength(20);
        e.Property(x => x.Complemento).HasMaxLength(100);
        e.Property(x => x.Bairro).HasMaxLength(100);
        e.Property(x => x.Cidade).HasMaxLength(100);
        e.Property(x => x.Uf).HasMaxLength(2);
    }
}
