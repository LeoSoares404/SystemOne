namespace SystemOne.Infrastructure.Tenancy;

/// <summary>
/// Diz "de qual loja é a requisição atual".
/// Na API, a implementação lê a loja do token (JWT) do usuário logado.
/// Nos testes, dá pra usar uma implementação fixa.
/// </summary>
public interface ILojaAtual
{
    /// <summary>Null quando não há usuário logado (ex.: tela de login).</summary>
    Guid? LojaId { get; }
}
