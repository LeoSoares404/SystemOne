using SystemOne.Domain.Comum;

namespace SystemOne.Domain.Usuarios;

/// <summary>
/// Vínculo de um usuário com uma loja: diz SE ele entra na loja e O QUE pode fazer nela.
/// - Dono: pode tudo, e ninguém tira isso dele.
/// - Demais: o que o Perfil permitir.
/// </summary>
public class UsuarioLoja : EntidadeDaLoja
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public bool Dono { get; set; }

    /// <summary>Obrigatório para quem não é dono.</summary>
    public Guid? PerfilId { get; set; }
    public Perfil? Perfil { get; set; }

    /// <summary>Desativado = não entra nesta loja (mas o histórico do que fez continua).</summary>
    public bool Ativo { get; set; } = true;

    /// <summary>Opcional: se o usuário também é funcionário (será ligado no módulo de funcionários).</summary>
    public Guid? FuncionarioId { get; set; }

    /// <summary>Empresas (CNPJ) da loja que este usuário vê no financeiro. Vazio = todas.</summary>
    public List<Guid> EmpresaIds { get; set; } = [];

    /// <summary>O que este vínculo pode fazer. Dono: tudo.</summary>
    public IReadOnlyCollection<string> PermissoesEfetivas() =>
        Dono ? Permissoes.Todas : (IReadOnlyCollection<string>?)Perfil?.Permissoes ?? [];
}
