using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Usuarios;

/// <summary>
/// Conjunto de permissões que o dono monta (ex.: "Financeiro") e atribui a vários usuários.
/// Mudou o perfil → muda para todo mundo que usa ele, na hora.
/// </summary>
public class Perfil : EntidadeDaLoja
{
    public required string Nome { get; set; }
    public string? Descricao { get; set; }

    /// <summary>Códigos do catálogo <see cref="Permissoes"/>, ex.: "estoque.ver".</summary>
    public List<string> Permissoes { get; set; } = [];

    /// <summary>Remove códigos desconhecidos e repetidos.</summary>
    public void Normalizar()
    {
        Nome = Nome.Trim();
        Descricao = string.IsNullOrWhiteSpace(Descricao) ? null : Descricao.Trim();
        Permissoes = Permissoes
            .Where(Usuarios.Permissoes.Existe)
            .Distinct()
            .OrderBy(p => p)
            .ToList();
    }
}
