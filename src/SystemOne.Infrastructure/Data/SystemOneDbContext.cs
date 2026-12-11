using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SystemOne.Domain.Arquivos;
using SystemOne.Domain.Clientes;
using SystemOne.Domain.Comum;
using SystemOne.Domain.Funcionarios;
using SystemOne.Domain.Lojas;
using SystemOne.Domain.Usuarios;
using SystemOne.Domain.Veiculos;
using SystemOne.Domain.Vendas;
using SystemOne.Infrastructure.Tenancy;

namespace SystemOne.Infrastructure.Data;

public class SystemOneDbContext : DbContext
{
    private readonly ILojaAtual _lojaAtual;

    public SystemOneDbContext(DbContextOptions<SystemOneDbContext> options, ILojaAtual lojaAtual)
        : base(options)
    {
        _lojaAtual = lojaAtual;
    }

    public DbSet<Loja> Lojas => Set<Loja>();
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<SystemOne.Domain.Assinaturas.FaturaLoja> FaturasLojas => Set<SystemOne.Domain.Assinaturas.FaturaLoja>();
    public DbSet<SystemOne.Domain.Plataforma.ContaFixa> ContasFixasPlataforma => Set<SystemOne.Domain.Plataforma.ContaFixa>();
    public DbSet<SystemOne.Domain.Plataforma.DespesaPlataforma> DespesasPlataforma => Set<SystemOne.Domain.Plataforma.DespesaPlataforma>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioLoja> UsuarioLojas => Set<UsuarioLoja>();
    public DbSet<Perfil> Perfis => Set<Perfil>();
    public DbSet<Veiculo> Veiculos => Set<Veiculo>();
    public DbSet<VeiculoDespesa> VeiculoDespesas => Set<VeiculoDespesa>();
    public DbSet<VeiculoHistorico> VeiculoHistoricos => Set<VeiculoHistorico>();
    public DbSet<VeiculoArquivo> VeiculoArquivos => Set<VeiculoArquivo>();
    public DbSet<Arquivo> Arquivos => Set<Arquivo>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<ClienteDocumento> ClienteDocumentos => Set<ClienteDocumento>();
    public DbSet<Funcionario> Funcionarios => Set<Funcionario>();
    public DbSet<FeriasFuncionario> FeriasFuncionarios => Set<FeriasFuncionario>();
    public DbSet<FuncionarioDocumento> FuncionarioDocumentos => Set<FuncionarioDocumento>();
    public DbSet<Venda> Vendas => Set<Venda>();
    public DbSet<VendaDespesa> VendaDespesas => Set<VendaDespesa>();
    public DbSet<VendaPagamento> VendaPagamentos => Set<VendaPagamento>();
    public DbSet<VendaTroca> VendaTrocas => Set<VendaTroca>();
    public DbSet<Domain.Contratos.ModeloContrato> ModelosContrato => Set<Domain.Contratos.ModeloContrato>();
    public DbSet<Domain.Financeiro.ContaFinanceira> ContasFinanceiras => Set<Domain.Financeiro.ContaFinanceira>();
    public DbSet<Domain.Financeiro.Lancamento> Lancamentos => Set<Domain.Financeiro.Lancamento>();
    public DbSet<ConsultaPlaca> ConsultasPlaca => Set<ConsultaPlaca>();

    /// <summary>
    /// Usado pelo filtro global. O EF Core reavalia esta propriedade a cada consulta,
    /// então cada requisição enxerga apenas a própria loja.
    /// </summary>
    private Guid? LojaIdAtual => _lojaAtual.LojaId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Carrega todas as classes IEntityTypeConfiguration<> desta pasta/projeto.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SystemOneDbContext).Assembly);

        // ===== MULTI-TENANT: filtro global =====
        // Para TODA entidade que herda de EntidadeDaLoja, aplica:
        //   WHERE LojaId = <loja do usuário logado> AND Excluido = false
        // Sem usuário logado (LojaIdAtual == null), nada é retornado.
        var metodo = typeof(SystemOneDbContext)
            .GetMethod(nameof(AplicarFiltroDaLoja), BindingFlags.NonPublic | BindingFlags.Instance)!;

        foreach (var tipo in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(EntidadeDaLoja).IsAssignableFrom(tipo.ClrType) && tipo.BaseType is null)
            {
                metodo.MakeGenericMethod(tipo.ClrType).Invoke(this, [modelBuilder]);
            }
        }

        base.OnModelCreating(modelBuilder);
    }

    private void AplicarFiltroDaLoja<T>(ModelBuilder modelBuilder) where T : EntidadeDaLoja
    {
        modelBuilder.Entity<T>().HasQueryFilter(e => e.LojaId == LojaIdAtual && !e.Excluido);
        modelBuilder.Entity<T>().HasIndex(e => e.LojaId);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PreencherCamposAutomaticos();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PreencherCamposAutomaticos();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Preenche datas e LojaId automaticamente, e transforma "excluir" em soft delete.
    /// </summary>
    private void PreencherCamposAutomaticos()
    {
        var agora = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<EntidadeBase>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CriadoEm = agora;

                    if (entry.Entity is EntidadeDaLoja daLoja)
                    {
                        if (daLoja.LojaId == Guid.Empty)
                        {
                            daLoja.LojaId = _lojaAtual.LojaId
                                ?? throw new InvalidOperationException(
                                    $"Tentativa de salvar {entry.Entity.GetType().Name} sem loja definida.");
                        }
                        else if (_lojaAtual.LojaId is { } lojaLogada && daLoja.LojaId != lojaLogada)
                        {
                            // Proteção extra: ninguém grava dado na loja dos outros.
                            throw new InvalidOperationException(
                                "Tentativa de salvar registro em outra loja.");
                        }
                    }
                    break;

                case EntityState.Modified:
                    entry.Entity.AtualizadoEm = agora;
                    break;

                case EntityState.Deleted when entry.Entity is EntidadeDaLoja excluir:
                    // Nunca apaga de verdade: marca como excluído.
                    entry.State = EntityState.Modified;
                    excluir.Excluido = true;
                    excluir.ExcluidoEm = agora;
                    excluir.AtualizadoEm = agora;
                    break;
            }
        }
    }
}
