namespace SystemOne.Domain.Usuarios;

/// <summary>
/// Catálogo de permissões do sistema. Cada permissão é um código ("estoque.ver") usado:
/// - na API, para liberar ou bloquear cada ação: [Permissao(Permissoes.EstoqueEditar)]
/// - na tela, para mostrar ou esconder menus, botões e campos.
///
/// Para criar uma permissão nova: adicione a constante e um item em <see cref="Catalogo"/>.
/// </summary>
public static class Permissoes
{
    // ===== Estoque =====
    public const string EstoqueVer = "estoque.ver";
    public const string EstoqueEditar = "estoque.editar";
    public const string EstoqueExcluir = "estoque.excluir";
    public const string EstoqueCustos = "estoque.custos";

    // ===== Clientes =====
    public const string ClientesVer = "clientes.ver";
    public const string ClientesEditar = "clientes.editar";
    public const string ClientesExcluir = "clientes.excluir";
    public const string ClientesFicha = "clientes.ficha";

    // ===== Funcionários =====
    public const string FuncionariosVer = "funcionarios.ver";
    public const string FuncionariosEditar = "funcionarios.editar";
    public const string FuncionariosSalarios = "funcionarios.salarios";

    // ===== Vendas =====
    public const string VendasVer = "vendas.ver";
    public const string VendasNegociar = "vendas.negociar";
    public const string VendasConcluir = "vendas.concluir";
    public const string VendasCancelar = "vendas.cancelar";

    // ===== Financeiro =====
    public const string FinanceiroVer = "financeiro.ver";
    public const string FinanceiroLancar = "financeiro.lancar";
    public const string FinanceiroBaixar = "financeiro.baixar";

    // ===== Relatórios =====
    public const string RelatoriosVer = "relatorios.ver";

    // ===== Configurações =====
    public const string ConfiguracoesUsuarios = "configuracoes.usuarios";
    public const string ConfiguracoesLoja = "configuracoes.loja";

    public record Item(string Codigo, string Modulo, string Nome, string Descricao);

    /// <summary>Lista exibida na tela de perfis, na ordem em que aparece.</summary>
    public static readonly IReadOnlyList<Item> Catalogo =
    [
        new(EstoqueVer, "Estoque", "Ver veículos", "Ver a lista e a ficha dos veículos."),
        new(EstoqueEditar, "Estoque", "Cadastrar e editar", "Cadastrar veículos, alterar dados e enviar documentos."),
        new(EstoqueExcluir, "Estoque", "Excluir", "Tirar veículos do estoque."),
        new(EstoqueCustos, "Estoque", "Ver custo e lucro", "Ver preço de compra, despesas, custo, lucro e margem."),

        new(ClientesVer, "Clientes", "Ver clientes", "Ver a lista e o cadastro dos clientes."),
        new(ClientesEditar, "Clientes", "Cadastrar e editar", "Cadastrar clientes, alterar dados e enviar documentos."),
        new(ClientesExcluir, "Clientes", "Excluir", "Excluir clientes."),
        new(ClientesFicha, "Clientes", "Ficha de financiamento", "Ver e editar renda, cônjuge e referências."),

        new(FuncionariosVer, "Funcionários", "Ver funcionários", "Ver a lista e o cadastro dos funcionários."),
        new(FuncionariosEditar, "Funcionários", "Cadastrar e editar", "Cadastrar e alterar funcionários."),
        new(FuncionariosSalarios, "Funcionários", "Ver salário e comissão", "Ver e alterar salário, comissão e férias."),

        new(VendasVer, "Vendas", "Ver vendas", "Ver negociações e vendas."),
        new(VendasNegociar, "Vendas", "Negociar", "Abrir e editar negociações."),
        new(VendasConcluir, "Vendas", "Concluir venda", "Fechar a venda e gerar o contrato."),
        new(VendasCancelar, "Vendas", "Cancelar venda", "Cancelar negociações e vendas."),

        new(FinanceiroVer, "Financeiro", "Ver financeiro", "Ver contas a pagar e a receber."),
        new(FinanceiroLancar, "Financeiro", "Lançar contas", "Criar e editar contas a pagar e a receber."),
        new(FinanceiroBaixar, "Financeiro", "Dar baixa", "Registrar pagamentos e recebimentos."),

        new(RelatoriosVer, "Relatórios", "Ver relatórios", "Vendas, comissões, estoque e fluxo de caixa (custo e lucro só para quem vê custos; comissões só para quem vê salário e comissão)."),

        new(ConfiguracoesUsuarios, "Configurações", "Usuários e perfis", "Criar logins, perfis e definir permissões."),
        new(ConfiguracoesLoja, "Configurações", "Dados da loja e contratos", "Alterar endereço, telefone, logo e os textos dos contratos."),
    ];

    public static readonly IReadOnlyCollection<string> Todas = Catalogo.Select(p => p.Codigo).ToArray();

    private static readonly HashSet<string> Conjunto = [.. Todas];

    public static bool Existe(string codigo) => Conjunto.Contains(codigo);

    /// <summary>Perfis criados automaticamente em toda loja nova (o dono pode mudar ou apagar).</summary>
    public static readonly IReadOnlyList<(string Nome, string Descricao, string[] Permissoes)> PerfisPadrao =
    [
        ("Administrativo", "Cadastros e atendimento do dia a dia.",
            [EstoqueVer, EstoqueEditar, ClientesVer, ClientesEditar, ClientesFicha, FuncionariosVer, VendasVer, VendasNegociar]),

        ("Financeiro", "Contas, custos, comissões e salários.",
            [EstoqueVer, EstoqueCustos, ClientesVer, ClientesFicha, FuncionariosVer, FuncionariosSalarios,
             VendasVer, FinanceiroVer, FinanceiroLancar, FinanceiroBaixar, RelatoriosVer]),

        ("Vendas", "Atendimento ao cliente e negociação.",
            [EstoqueVer, ClientesVer, ClientesEditar, VendasVer, VendasNegociar]),
    ];
}
