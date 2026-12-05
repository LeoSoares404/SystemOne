namespace SystemOne.Domain.Usuarios;

public enum PerfilUsuario
{
    /// <summary>Acesso total, inclusive salários, financeiro e configurações da loja.</summary>
    Dono = 1,

    /// <summary>Operação do dia a dia: cadastros, vendas, contas.</summary>
    Administrativo = 2
}
