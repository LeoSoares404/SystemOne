# Origin Systems: Registro de decisões

Sistema de gestão (ERP vertical / DMS) para revendas de veículos, entregue como SaaS.
Primeiro cliente: **Castelo Automóveis** (hoje usa o CarSales).

## Por que o cliente trocaria
- O CarSales é caro → multi-tenant reduz o custo por cliente
- É feio → UI moderna é diferencial
- Falta financeiro integrado → venda gera contas a pagar/receber automaticamente

## Decisões técnicas

| # | Tema | Decisão | Motivo |
|---|------|---------|--------|
| 1 | Tipo de sistema | Web, SaaS | atualização única, acesso de qualquer lugar, receita recorrente |
| 2 | Arquitetura | Multi-tenant com banco compartilhado + `LojaId` | barato, cliente novo em minutos |
| 3 | Back-end | C# / ASP.NET Core Web API (.NET 10 LTS) | |
| 4 | Banco | PostgreSQL + Entity Framework Core | |
| 5 | Front-end | HTML + JavaScript + Bootstrap (por enquanto) | evoluir depois |
| 6 | Ids | `Guid` versão 7 | não dá pra adivinhar (LGPD) e mantém o índice ordenado |
| 7 | Isolamento entre lojas | Global Query Filter no EF + `LojaId` preenchido pelo servidor, nunca pelo front | evita o bug "esqueci de filtrar" |
| 8 | Exclusão | Soft delete (`Excluido`, `ExcluidoEm`) | histórico e auditoria |
| 9 | Anexos | Tabela `Arquivo` + tabelas de vínculo (`ClienteDocumento`, `VeiculoArquivo`, `VendaArquivo`) | um serviço de upload pra tudo, com FKs reais |
| 10 | Arquivos | Storage de objetos privado (pasta local em dev; S3/R2/Azure em produção), acesso por link temporário | não pesar o banco; LGPD |
| 11 | Usuário x Funcionário | Usuário faz login; Funcionário é cadastro de RH e pode nem ter login | vendedor pode não usar o sistema |
| 12 | Comissão | No cadastro do vendedor: tipo (fixo/percentual) + valor; copiada (snapshot) para a venda e editável nela | Castelo: R$250 fixo; outra loja: 5% |
| 14 | Login | E-mail + senha (hash com `PasswordHasher` do ASP.NET Identity) | padrão; e-mail serve para recuperar senha |
| 15 | Sessão | JWT guardado em cookie HttpOnly + SameSite=Strict, com a claim `loja_id` | o JavaScript não consegue ler o token (proteção contra XSS) |
| 16 | Força bruta | Limite de 5 tentativas de login por minuto por IP | |
| 17 | Identidade visual | Placa Mercosul como marca; azul da placa + grafite | ligada ao universo de revenda de veículos |
| 18 | Estoque | Uma tela organizada em blocos (essencial aberto, documentação/observações recolhíveis) em vez de 9 abas | cadastro mais rápido que o CarSales |
| 19 | FIPE | Consulta pela API pública parallelum, passando pela nossa API com cache de 12h | limite de consultas; trocar de fornecedor sem mexer no front |
| 20 | Datas de negócio | `DateOnly` (sem hora/fuso); "hoje" calculado no fuso de MS | evita erro de dia depois das 20h |
| 21 | Histórico do veículo | Gerado automaticamente a cada alteração relevante, com usuário | rastreabilidade sem digitação |
| 22 | Lucro do consignado | % de comissão da loja sobre o preço de venda, menos despesas pagas pela loja | o carro não é da loja |
| 23 | Arquivos | `ArquivoService` único; tipo detectado pelos bytes do arquivo (PDF, JPG, PNG, WEBP), até 15 MB; guardados em `dados-arquivos/` (fora do Git e do wwwroot) e servidos só pela API com login | segurança e LGPD |
| 24 | Situação do veículo | Não é editada no cadastro; muda pelo fluxo de negociação/venda | cadastrar ≠ negociar |
| 25 | Cliente | Cadastro básico (PF/PJ, contato, endereço) + ficha de financiamento opcional guardada em coluna JSON | rápido no dia a dia; completo quando vai financiar |
| 26 | CPF/CNPJ | Validados pelos dígitos verificadores (front e API), únicos por loja, guardados só com números | evita duplicidade e erro de digitação |
| 27 | Endereço | Busca pelo CEP no ViaCEP direto do navegador | gratuito, sem passar pela nossa API |
| 28 | Documentos | Componente `documentos.js` único para veículo e cliente | mesmo comportamento em todo o sistema |
| 29 | Acesso | Três níveis: administrador da plataforma (cria lojas e donos) → dono (pode tudo na loja) → equipe (por perfil) | cada loja decide quem vê o quê |
| 30 | Usuário x loja | Usuário é global; `UsuarioLoja` (vínculo) guarda loja, perfil e se é dono | o mesmo login poderá entrar em duas lojas (caso do Alex) sem refazer nada |
| 31 | Permissões | Perfis montados pelo dono a partir de um catálogo fixo (`Permissoes.cs`); "ver" separado de "mexer"; "ver custo e lucro" à parte | mudar um perfil vale para todos que usam |
| 32 | Onde a permissão é checada | No banco a cada requisição (`AcessoAtual`), não no token; API bloqueia com `[Permissao]`, a tela só esconde | tirar acesso vale na hora; a segurança está no servidor |
| 33 | Dados protegidos | Sem "ver custo e lucro": API não devolve compra, despesas, custo, lucro e margem, e não deixa apagar o preço de compra ao editar. Sem "ficha": mesma regra para a ficha de financiamento | esconder só na tela não protege |
| 34 | Funcionário | Cadastro de RH separado do login; PIS, CTPS e dados bancários opcionais; desligamento por data (não apaga) | histórico de vendas e comissões fica |
| 35 | Remuneração | Salário, comissão, dados bancários e férias protegidos pela permissão "Ver salário e comissão"; sem ela a API não devolve e não deixa apagar ao editar | mesmo padrão do custo do veículo |
| 36 | Campos compartilhados | Máscaras, filtros, CPF/CNPJ e CEP em `campos.js` | cliente e funcionário iguais |
| 37 | Comissão na venda | Salário opcional. Comissão: Sem comissão (não aparece como vendedor) · Informar na hora da venda · R$ fixo · %. Na negociação, o valor é sempre confirmado; R$/% vêm sugeridos | Castelo combina venda a venda; outras lojas usam fixo ou %; nem todo funcionário vende |
| 38 | Fluxo da venda | Em negociação → Reservada (exige sinal recebido) → Concluída (carro entregue) ou Cancelada. Abrir a negociação já tira o carro da vitrine ("Em negociação"); um carro só pode estar em uma negociação aberta | Como a Castelo trabalha: sinal segura o carro, restante na entrega |
| 39 | Carro na troca | Fica guardado na venda (VendaTroca) e só vira veículo do estoque ao concluir, como próprio, com o valor da troca como preço de compra. Cancelar venda concluída tira esses carros do estoque se ainda não foram negociados | Não sujar o estoque com carro de negociação que pode cair |
| 40 | Contas da venda | Total do cliente = valor + despesas que o cliente paga. Falta = total − trocas − pagamentos (precisa ser zero para concluir). Lucro = ganho do carro − despesas da loja na venda − comissão + retorno da financeira. Só quem tem "ver custo e lucro" vê o lucro | Uma regra só, testada no domínio |
| 41 | Dados da loja | Configurações › Dados da loja (permissão própria): razão social, CNPJ, endereço e logo — é o cabeçalho dos contratos | Contratos saem com os dados da loja logada |
| 42 | Retorno da financeira | Lançado em % sobre o valor financiado (até 20%); o sistema guarda o % e o valor bruto. O vendedor não ganha parte do retorno. Impostos sobre o retorno e o relatório do líquido do mês ficam no Financeiro | Pedido da Ana: ela calcula o líquido numa planilha |
| 43 | Formas de pagamento | Dinheiro, PIX, transferência, depósito, débito, crédito (em X vezes, um recebimento só), financiamento, boleto, cheque, nota promissória, outro. Boleto/cheque/promissória em várias vezes geram uma parcela por mês. Sem PIX parcelado | Igual ao uso da Castelo no CarSales |
| 44 | Origem e desconto | Negociação guarda como o cliente chegou (Instagram, OLX, indicação...). Desconto = anunciado (ou anunciado com troca) − valor da venda, mostrado na tela | Relatório de origem das vendas depois |
| 45 | Repasse do consignado | O dono do carro consignado recebe depois que a loja receber tudo do comprador | Resposta da Ana; entra no Financeiro |
| 46 | Contrato de venda | Página para imprimir/salvar PDF montada com os dados da venda (partes, veículo, valor por extenso, pagamento em texto, troca, despesas do comprador). Texto (título, abertura, cláusulas, fechamento, testemunhas) editável em Configurações › Contratos; padrão = contrato atual da Castelo. Sai como RASCUNHO antes de reservar. Retorno, comissão e lucro nunca vão no contrato | Castelo já usa esse texto; cada loja ajusta o seu |
| 47 | Financeiro: contas automáticas | Venda reservada ou concluída gera "a receber" para cada pagamento e para o retorno (bruto), e "a pagar" para cada despesa da venda. Na conclusão: comissão (vence no dia da entrega) e repasse do consignado (vence depois do último recebimento). Despesa de carro paga pela loja vira "a pagar". Muda a origem, muda a conta; o que já foi pago nunca é apagado | Respostas do Leo/Ana em 08/12 |
| 48 | Recebido sincronizado | Marcar "Recebido" na venda dá baixa na conta (na conta financeira padrão) e vice-versa. Estornar o único valor de uma venda reservada é bloqueado | Uma informação só, sem divergência |
| 49 | Caixa e bancos | Cada loja cadastra suas contas (caixa, bancos) com saldo inicial; toda baixa diz de qual conta saiu/entrou; saldo = inicial + recebidos − pagos. Uma conta é a padrão | Saldo por conta já na primeira versão |
| 50 | Contas manuais | Aluguel, luz, salários etc. com categoria; dá para lançar em X vezes dividindo o valor ou repetindo todo mês. Baixa com valor diferente guarda juros/desconto | Uso do dia a dia |
| 51 | Estoque: referências de preço | Lista mostra fabricante, preço anunciado, FIPE (com % acima/abaixo) e preço sugerido = custo (compra + despesas da loja) + margem desejada da loja, arredondado para cima nos R$ 100; avisa quando o anunciado está abaixo. Margem padrão 15%, editável em Dados da loja. Sugerido só para próprio com preço de compra e só para quem vê custos | Pedido do Leo em 09/12 |
| 52 | Visão geral do financeiro | Caixa realizado (pela data do pagamento) no período (mês, 3, 6 ou 12 meses) comparado com o período anterior: saldo, entrou, saiu, resultado, margem do caixa; entradas × saídas por mês; para onde foi e de onde veio o dinheiro (barras ordenadas, sem rosca); saldo previsto dia a dia nos próximos 30 dias (vencidos ficam fora e aparecem num aviso). Entradas azul #2f55b8, saídas laranja #d0762a (par validado para daltonismo) | Pedido do Leo em 09/12, inspirado num exemplo de dashboard |
| 53 | Resumo em Contas a pagar / a receber | No topo de cada lista (gráficos podem ser escondidos, a escolha fica no navegador): pago/recebido no período vs anterior, em aberto, próximos 7 dias, vencidas; pago/recebido por mês; para quem mais pagamos / de quem mais recebemos (por favorecido; sem favorecido agrupa pela categoria); tabela das 10 vencidas mais antigas com dias de atraso, Crítico (15+ dias) ou Atenção, e botão de baixa. No "a receber" é a lista de cobrança | Pedido do Leo em 10/12 |
| 54 | Consulta por placa | consultadeplaca.net API v1 (POST /lookups). Botão "Consultar placa" no cadastro do veículo, só no clique; mostra roubo/furto e restrições (alienação, administrativa, judicial) com destaque e "Preencher o cadastro" (marca, modelo/versão, anos, cor, combustível, tipo, FIPE). Chave só no servidor (ConsultaPlaca:ChaveApi; user-secrets no PC, variável ConsultaPlaca__ChaveApi no servidor). Idempotency-Key = loja+placa+dia (repetir no dia não cobra); mesma placa encontrada nos últimos 30 dias é reaproveitada do registro. Toda consulta fica registrada (ConsultasPlaca: quem, quando, preço) para conferir e cobrar das lojas. Guarda só dados do veículo (a consulta básica não traz dados pessoais) | LGPD + custo por consulta |
| 55 | Nome: Origin Systems | Nome da empresa e do sistema a partir de 10/12. Troca só no que o usuário vê (telas, títulos, documentos); o código continua SystemOne.* (namespaces, projetos, banco, cookie), porque trocar não muda nada para o cliente e arrisca build e migrations. Marca provisória: a placa em HTML com "ORIGIN" (faixa "SYSTEMS"); a logo antiga com "SYSTEM1" saiu. Pendente: conferir a marca no INPI (houve uma "Origin Systems" de jogos, depois da Electronic Arts) e a logo definitiva | Decisão do Leo |
| 13 | Produção | Banco gerenciado + réplica (disponibilidade) + backup automático com cópia externa (recuperação) | réplica não substitui backup |

## Regras de negócio levantadas
- Venda: cliente cadastrado antes; despesas por venda (IPVA, licenciamento...) com quem paga; múltiplas formas de pagamento, inclusive **um ou mais veículos na troca** e financiamento (com retorno da financeira).
- Veículo da troca entra no estoque com o valor de avaliação como custo.
- Contrato gerado automaticamente a partir dos modelos da loja.
- Documento com foto do cliente (RG/CNH) anexado ao cadastro, mantendo histórico.

## Pendências
- [ ] Funcionário: precisa de PIS, CTPS, dados bancários?
- [ ] Dono com duas lojas (Alex, dois CNPJ): modelo de dados pronto (vínculos); falta a escolha de loja no login — etapa separada
- [ ] Modelos de contrato (PDF) da Castelo
- [x] Castelo trabalha com consignado (sim)
- [ ] Castelo emite NF-e pelo CarSales? (Leo vai confirmar) — se sim, fase própria com serviço de emissão
- Fora por enquanto: investidor, multas, custo de pátio
- [ ] Consulta por placa (fornecedor pago, ex.: consultadeplaca.net) — Leo vai criar a conta e a chave
- [ ] Como o valor do carro da troca é definido
- [ ] Prints do CarSales

## Roteiro

### Agora: sistema da loja
1. [x] Login, multi-tenant, layout
2. [x] Estoque (veículos, despesas, documentos, FIPE)
3. [x] Clientes (cadastro, ficha de financiamento, documentos)
4. [x] Permissões (administrador da plataforma, dono, perfis, usuários)
5. [x] Funcionários / vendedores (comissão, salário, férias)
6. [~] Negociação / venda — feito: origem, desconto, retorno em %, parcelas, negociação, troca, despesas, pagamentos, reserva, conclusão, cancelamento, dados da loja. contrato de venda. Falta: contrato de compra (e consignação, aguardando Ana)
7. [~] Financeiro — feito: contas a pagar/receber, contas automáticas das vendas e despesas, caixa e bancos. Falta: retorno líquido com impostos (planilha da Ana + contador) e relatórios
8. [x] Painel — dinheiro (saldo, hoje, vencidos, 7 dias), vendas do mês (comparando com o mês anterior, lucro, por vendedor, origem, 6 meses, próximas entregas) e estoque (tempo no pátio, carros parados). Cada bloco respeita as permissões

#### 56. Tela "Consultar placa" no menu (10/12/2026)
- Item próprio logo abaixo do Painel (só para quem tem `estoque.editar`, o mesmo do botão no cadastro), para consultar sem abrir o cadastro do veículo.
- Usa a mesma API (`/api/placas/consulta`): mesmas regras de custo e reaproveitamento de 30 dias.
- Se a placa já está no estoque (qualquer situação), mostra o link para o veículo; se não, "Cadastrar no estoque com esses dados" abre o cadastro já preenchido.
- Embaixo, o histórico dos últimos 30 dias com o total gasto; clicar numa placa consulta de novo (achada = sem custo).
- O quadro do resultado virou peça comum (`js/consulta-placa.js`), usada pelas duas telas.

### 57. Paleta preto, azul e dourado (10/12/2026)
- Menu lateral, login, admin e tooltips em preto (`--preto` #111318); texto segue grafite.
- Azul-placa continua sendo a cor dos botões e da faixa da placa.
- Dourado (`--dourado` #c9a54c) só como detalhe: item ativo do menu, aro da placa no fundo preto, linha no topo dos cartões do Painel. Nunca texto em fundo claro (lê mal).
- Foco do teclado em dourado escuro (`--dourado-foco` #a07d24, contraste ≥ 3:1 no claro e no escuro).
- Avisos de "atenção" (alert-warning, vencidas, restrições, etiquetas em negociação/reservado) passaram a laranja, para não se confundirem com o dourado da marca.

### 58. Menu lateral com seções sempre abertas (10/12/2026)
- Sem setinha e sem abrir/fechar: cada seção (Estoque, Vendas…) é um título só em texto, com as opções embaixo.
- Cada opção tem o próprio ícone e fica alinhada à esquerda (mais fácil de achar com o olho).
- A seção da tela atual fica com o título dourado; a opção aberta ganha a faixa dourada.
- Usuário (inicial, nome, perfil e botão Sair) fica no rodapé do menu; o topo mostra só o nome da loja.
- Se a tela for baixa, só a lista rola (o usuário fica fixo embaixo) e ela já abre rolada até a opção atual.

### 59. Contas a pagar/receber: abas de situação (10/12/2026)
- A lista de seleção "Em aberto / Vencidas / Pagas / Todas" virou abas visíveis acima dos filtros: a conta paga sai de "Em aberto" e o usuário achava que tinha sumido.
- O bloco "Pago/Recebido no período" tem o link "Ver pagas/recebidas"; a mensagem depois da baixa diz em qual aba a conta passou a ficar.
- "Limpar busca e datas" aparece quando há filtro; lista vazia sugere a aba Todas.

### 60. Contas ligadas a veículo mostram a placa (10/12/2026)
- Toda conta com veículo (despesa do carro, comissão, recebimentos da venda) mostra a placa do cadastro do veículo numa coluna própria "Placa" (ao lado da Descrição; no celular, embaixo da descrição), como chip clicável que abre o veículo. Dois carros do mesmo modelo ficam fáceis de distinguir.
- A placa vem do cadastro na hora de mostrar (não fica gravada no texto): se a placa for cadastrada ou corrigida depois, a conta já mostra a certa. Veículo sem placa aparece com "sem placa".
- A busca das contas também acha pela placa (com ou sem traço).
- A placa saiu do texto da descrição das contas automáticas (o chip já mostra); as antigas se ajustam ao "conferir contas automáticas".

### 61. Duas empresas (CNPJ) na mesma loja: estoque junto, financeiro separado (10/12/2026)
Caso da Castelo (Alex): duas empresas no mesmo lugar.
- A loja continua sendo um tenant só; dentro dela, a tabela `Empresas` (nome, razão social, CNPJ, endereço). A primeira é a **principal**.
- Cada **veículo** tem `EmpresaId` (campo "Loja" no cadastro, só aparece com mais de uma empresa). O estoque mostra os carros de todas, com coluna "Loja".
- **Despesa do carro, venda, comissão, repasse e recebimentos** vão para a empresa do carro, não para a que está no topo. O contrato sai com o CNPJ dela. Carro da troca entra na empresa que vendeu.
- Trocar a empresa de um carro leva junto as contas em aberto dele (as pagas ficam onde o dinheiro entrou/saiu). Carro vendido não troca de empresa.
- **Seletor no topo** (Loja 1 / Loja 2 / As duas), guardado no navegador e enviado no cabeçalho `X-Empresa`. Muda: contas a pagar/receber, caixa e bancos, visão geral e os blocos de vendas e financeiro do Painel. "As duas" soma tudo.
- Caixa/banco é de uma empresa; a baixa só aceita caixa da mesma empresa da conta. Uma conta padrão por empresa.
- **Clientes e funcionários** são da loja (compartilhados). Lista de vendas mostra todas, com a empresa.
- **Usuário**: o dono marca quais empresas cada um vê (Configurações › Usuários). Nada marcado = todas. Dono vê todas.
- Ao subir a API, `EmpresasDaLoja.AjustarAsync` cria a principal de quem não tem (com os dados antigos da loja) e liga a ela tudo que estiver sem empresa.
- CNPJ, razão social e endereço saíram de "Dados da loja" e foram para cada empresa (a loja guarda só o nome do topo, logo e margem).

### 62. Relatórios (10/12/2026)
- Menu "Relatórios" com quatro: **Vendas do período**, **Comissões**, **Estoque e custos**, **Fluxo de caixa**. Permissão nova `relatorios.ver` (entra no perfil padrão Financeiro; perfis já existentes: o dono marca).
- Vendas, comissões e fluxo seguem a empresa escolhida no topo; estoque é da loja toda (com a empresa de cada carro).
- Custo e lucro só para quem tem "ver custo e lucro"; comissões só para quem tem "ver salário e comissão".
- Vendas: concluídas no período (data de conclusão), com lucro = venda − custo − despesas da loja − comissão + retorno.
- Comissões: por vendedor, venda a venda, com "paga/a pagar" vindo da conta da comissão.
- Fluxo de caixa: regime de caixa (contas pagas/recebidas pela data do pagamento), por mês e categoria, agrupado em vendas, outras receitas, compra/repasse, custos dos carros e vendas, despesas da loja; resultado e acumulado. Até 24 meses.
- Na tela: imprimir (A4 deitado, sem menu) ou salvar em PDF pelo navegador; "Baixar Excel" gera .xlsx no próprio navegador (ExcelJS pelo CDN): cabeçalho com loja/período, títulos em preto com linha dourada, seções em azul, totais em negrito, resultado destacado, zebra, R$ e datas formatados (zero vira "–"), colunas na largura certa, cabeçalho congelado, filtro nas listas, pronto para imprimir deitado, e uma aba "Resumo" com os números do topo.

### 63. Admin da plataforma: visão de quem cobra (11/12/2026, revisado)
- Admin com o mesmo menu lateral do sistema das lojas (preto e dourado): Visão geral; Clientes (lista, novo cliente); Cobrança (faturas do mês). Usuário e Sair no rodapé do menu.
- O admin não vê vendas, faturamento nem estoque das lojas: só o que interessa para cobrar.
- **Cliente** = um acesso ao sistema (a "loja" do sistema). Dentro dele, uma ou mais **empresas (CNPJ)**. Caso do Alex: um acesso, duas empresas.
- **Cada CNPJ tem o seu plano**: mensalidade, dia de vencimento (1 a 28), cobrar a partir de, preço por consulta de placa, preço por comando de voz da IA (para quando o app existir) e observação. Só o admin mexe; a loja não vê.
- **Uma fatura por CNPJ e mês** (`FaturasLojas`): mensalidade + consumo − desconto. Consumo = consultas de placa do mês × preço + comandos de voz × preço. Enquanto aberta, o consumo se atualiza; ao marcar paga, fecha. Pagamento marcado à mão (Pix, boleto...). Reabrir e cancelar.
- Consulta de placa entra na fatura da empresa que a fez: no cadastro do carro, a empresa dona do carro; na tela "Consultar placa", a escolhida no topo. Consultas antigas foram para a principal. Reaproveitadas (30 dias) não contam.
- Visão geral: clientes ativos e CNPJs cobrados, soma das mensalidades, consumo do mês (e o nosso custo real com o fornecedor), previsto e recebido no mês, em atraso, clientes sem acesso há 7 dias; lista por cliente com cada CNPJ: mensalidade, consultas, comandos de voz, previsto e situação da fatura.
- Detalhe do cliente: CNPJs com o plano e o consumo do mês (criar/editar), usuários (gerar senha nova, mostrada uma vez; ativar/desativar), faturas, dados de contato, bloquear/liberar.

### 64. Financeiro da plataforma no admin (11/12/2026)
- O admin ganhou **Financeiro**: Despesas (contas a pagar da Origin: servidor, domínio, API de placa, IA, contador...) e Contas fixas.
- **Conta fixa** (mensal ou anual, dia 1–28) gera sozinha as despesas até o fim do mês seguinte; mexer na conta fixa atualiza só as despesas futuras ainda não pagas. Apagar uma despesa gerada não faz ela voltar.
- Situação de cada despesa: Em dia, Vence em até 7 dias, Atrasada, Paga. Atrasadas aparecem em aviso no topo.
- Resultado do mês = faturas pagas pelos clientes − despesas pagas. O custo real da API de placa no mês aparece como referência.
- Tabelas próprias (ContasFixasPlataforma, DespesasPlataforma), fora do filtro de loja: só o administrador da plataforma vê.

## Antes de subir para produção
- [ ] Consulta de placa: teste com chave de produção (cdp_live_) com algumas placas reais (20 primeiras grátis), depois trava de IP do servidor e limite de gasto diário na chave.

## Depois: guardado para não perder o foco
- **Duas lojas com o mesmo login** (Alex, dois CNPJ): escolher a loja no login. Leo vai explicar como funciona.
- **Consulta por placa** (fornecedor pago): aguardando a chave da API.
- **NF-e**: confirmar se a Castelo emite pelo CarSales.
- **Cobrança das lojas (área do admin):**
  - mensagem "acesso da loja suspenso, fale com o suporte" no login de loja bloqueada
  - aviso de mensalidade em aberto antes do bloqueio
  - bloqueio parcial (somente leitura e exportação) em vez de total, por causa da LGPD (confirmar com advogado)
  - controle de planos, vencimentos e pagamentos; painel do admin com lojas em dia e atrasadas
- **Suporte pelo admin**: redefinir senha do dono, ver os usuários de cada loja.
- Investidor, multas, custo de pátio (pouco usados na Castelo).
