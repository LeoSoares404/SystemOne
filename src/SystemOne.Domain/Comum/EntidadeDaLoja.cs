namespace SystemOne.Domain.Comum;

/// <summary>
/// Base para tudo que PERTENCE a uma loja (multi-tenant):
/// veículos, clientes, funcionários, vendas, contas...
///
/// Regras importantes:
/// - O LojaId NUNCA vem do front-end. Ele é preenchido pelo DbContext
///   com a loja do usuário logado.
/// - Toda consulta já sai filtrada por LojaId e por Excluido == false
///   (Global Query Filter configurado no SystemOneDbContext).
/// </summary>
public abstract class EntidadeDaLoja : EntidadeBase
{
    public Guid LojaId { get; set; }

    /// <summary>Soft delete: o registro some das telas, mas continua no banco.</summary>
    public bool Excluido { get; set; }

    public DateTime? ExcluidoEm { get; set; }
}
