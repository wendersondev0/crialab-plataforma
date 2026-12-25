using System.Globalization;
using System.Text.Json;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Identidade;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CriaLab.Infrastructure.Seeding;

public static class DbSeeder
{
    private const string BancoDaApi = "crialab_api";
    private const string PrefixoDosBancosDeTeste = "crialab_api_teste";

    private static DateTime Utc(string valor) =>
        DateTime.SpecifyKind(DateTime.Parse(valor, CultureInfo.InvariantCulture), DateTimeKind.Utc);

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        await SeedCoreAsync(scope.ServiceProvider, forcar: false);
    }

    public static async Task RestaurarDemoAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        if (!env.IsDevelopment())
            throw new InvalidOperationException("Restauração da carga inicial só é permitida em Development.");

        var context = scope.ServiceProvider.GetRequiredService<ContextoAplicacao>();
        GarantirBancoDaApi(context);
        try
        {
            await context.Database.EnsureDeletedAsync();
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "3D000")
        {
        }

        await SeedCoreAsync(scope.ServiceProvider, forcar: true);
    }

    private static void GarantirBancoDaApi(ContextoAplicacao context)
    {
        var conexao = context.Database.GetConnectionString()
            ?? throw new InvalidOperationException("A connection string DefaultConnection não está configurada.");
        var nome = new Npgsql.NpgsqlConnectionStringBuilder(conexao).Database;
        if (nome is null || !(nome.Equals(BancoDaApi, StringComparison.OrdinalIgnoreCase) || nome.StartsWith(PrefixoDosBancosDeTeste, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("A restauração só apaga o banco crialab_api.");
    }

    private static async Task SeedCoreAsync(IServiceProvider services, bool forcar)
    {
        var context = services.GetRequiredService<ContextoAplicacao>();
        var userManager = services.GetRequiredService<UserManager<UsuarioAplicacao>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var desenvolvimento = services.GetRequiredService<IHostEnvironment>().IsDevelopment();
        if (desenvolvimento)
            GarantirBancoDaApi(context);

        await context.Database.MigrateAsync();

        await SeedRolesAsync(roleManager);
        var configuracao = services.GetRequiredService<IConfiguration>();
        var semAdministrador = (await userManager.GetUsersInRoleAsync(Papeis.Administrador)).Count == 0;
        if (semAdministrador)
        {
            await SeedAdministradorAsync(
                userManager,
                configuracao["Seed:AdministradorEmail"] ?? "crialab.dm@gmail.com",
                configuracao["Seed:AdministradorSenha"]
                    ?? throw new InvalidOperationException("Configure Seed:AdministradorSenha para criar o primeiro administrador."));
        }

        if (!forcar && await context.LojaIdentidades.AnyAsync())
        {
            if (desenvolvimento)
                await SeedClientesDemoAsync(userManager);
            await EnsureInsumosPlanilhaAsync(context);
            await EnsureMaquinasPlanilhaAsync(context);
            await EnsureImpressoesPlanilhaAsync(context);
            await EnsureParceirosLinksAsync(context);
            await EnsureEntregaLocalAsync(context);
            return;
        }

        SeedCatalogo(context);
        SeedConfiguracao(context);
        SeedMarketing(context);
        await SeedProdutosAsync(context);
        SeedOperacoes(context);
        SeedFinanceiro(context);
        SeedOrcamentoInterno(context);
        if (desenvolvimento)
            SeedAtendimento(context, await SeedClientesDemoAsync(userManager));
        await context.SaveChangesAsync();
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { Papeis.Usuario, Papeis.Administrador })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    private static async Task SeedAdministradorAsync(UserManager<UsuarioAplicacao> userManager, string email, string senha)
    {
        var admin = await userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new UsuarioAplicacao
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                NomeCompleto = "Administrador Cria Lab",
                TelefoneContato = "(27) 99653-0954",
                CriadoEm = DateTime.UtcNow
            };
            var criado = await userManager.CreateAsync(admin, senha);
            if (!criado.Succeeded)
                throw new InvalidOperationException("O administrador inicial não foi criado: " + string.Join(" ", criado.Errors.Select(x => x.Description)));
        }

        foreach (var papel in new[] { Papeis.Administrador, Papeis.Usuario })
        {
            if (!await userManager.IsInRoleAsync(admin, papel))
                await userManager.AddToRoleAsync(admin, papel);
        }
    }

    private static async Task<List<UsuarioAplicacao>> SeedClientesDemoAsync(UserManager<UsuarioAplicacao> userManager)
    {
        const string senhaTeste = "Teste@123!";
        var clientesDef = new (string Email, string Nome, string Tel)[]
        {
            ("cliente@crialab.local", "Cliente exemplo", "(27) 99999-0000"),
            ("ana.silva@teste.crialab.local", "Ana Silva", "(27) 98811-1001"),
            ("bruno.costa@teste.crialab.local", "Bruno Costa", "(27) 98822-2002"),
            ("camila.souza@teste.crialab.local", "Camila Souza", "(27) 98833-3003"),
            ("diego.ferreira@teste.crialab.local", "Diego Ferreira", "(27) 98844-4004"),
            ("elena.ramos@teste.crialab.local", "Elena Ramos", "(27) 98855-5005")
        };

        var clientes = new List<UsuarioAplicacao>();
        foreach (var (email, nome, tel) in clientesDef)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new UsuarioAplicacao
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    NomeCompleto = nome,
                    TelefoneContato = tel,
                    CriadoEm = DateTime.UtcNow
                };
                var senha = email == "cliente@crialab.local" ? "Cliente@123!" : senhaTeste;
                await userManager.CreateAsync(user, senha);
                await userManager.AddToRoleAsync(user, Papeis.Usuario);
            }
            else if (!await userManager.IsInRoleAsync(user, Papeis.Usuario))
            {
                await userManager.AddToRoleAsync(user, Papeis.Usuario);
            }
            clientes.Add(user);
        }

        return clientes;
    }

    private static void SeedCatalogo(ContextoAplicacao context)
    {
        context.LojaIdentidades.Add(new LojaIdentidade
        {
            Id = "principal",
            Nome = "Cria Lab DM",
            Site = "https://crialabdm.com.br",
            Cnpj = "68.914.190/0001-96",
            Email = "crialab.dm@gmail.com",
            Telefone = "(27) 99653-0954",
            Whatsapp = "https://wa.me/5527996530954",
            Instagram = "https://www.instagram.com/crialab.dm",
            Tiktok = "https://www.tiktok.com/@crialab.dm",
            Youtube = "https://www.youtube.com/@crialabdm",
            Shopee = "https://shopee.com.br/shop/1648584425",
            MercadoLivre = "https://www.mercadolivre.com.br/"
        });

        context.Categorias.AddRange(
            new Categoria { Id = "decoracao", Nome = "Decoração" },
            new Categoria { Id = "chaveiros", Nome = "Chaveiros" },
            new Categoria { Id = "utilidades", Nome = "Utilidades" },
            new Categoria { Id = "moldes", Nome = "Moldes" },
            new Categoria { Id = "pecas-sob-encomenda", Nome = "Peças sob encomenda" },
            new Categoria { Id = "pintura", Nome = "Pintura" });

        context.Modalidades.AddRange(
            new Modalidade
            {
                Id = "pronta-entrega",
                Nome = "Pronta Entrega",
                Resumo = "Peças já impressas e disponíveis para envio ou retirada.",
                Explicacao = "Escolha, pague e receba sem esperar a impressão. O estoque é o que está na mesa da oficina agora."
            },
            new Modalidade
            {
                Id = "sob-demanda",
                Nome = "Sob Demanda",
                Resumo = "O modelo já está definido; a peça é impressa depois do pedido.",
                Explicacao = "O desenho é o mesmo da vitrine. Depois da compra, a oficina imprime a sua unidade no prazo indicado."
            },
            new Modalidade
            {
                Id = "personalizado",
                Nome = "Personalizados",
                Resumo = "Feitos sob encomenda com as alterações que você pedir.",
                Explicacao = "Você envia referência e detalhes. O preço do card é uma média; o valor final sai no orçamento antes de produzir."
            });

        context.MenusAjuda.AddRange(
            new MenuAjuda { Id = "inicio", Texto = "Peças feitas uma a uma, da miniatura ao utilitário. Toque na foto para ver cores, prazo e frete." },
            new MenuAjuda { Id = "busca", Texto = "Filtre por texto, categoria temática, preço e ordenação. O link da busca pode ser compartilhado com os mesmos filtros." },
            new MenuAjuda { Id = "carrinho", Texto = "Revise quantidades e remova itens. O cupom e o frete entram no fechamento do pedido." },
            new MenuAjuda { Id = "checkout", Texto = "Informe CEP, escolha PAC, SEDEX ou Entrega Local, use cupom se tiver e confirme o pagamento simulado." },
            new MenuAjuda { Id = "conta", Texto = "Pedidos, orçamentos, favoritos e dados do cliente." },
            new MenuAjuda { Id = "contato", Texto = "Envie dúvida, sugestão, elogio, reclamação ou orçamento. A mensagem aparece na lista do admin." },
            new MenuAjuda { Id = "sobre", Texto = "Somos uma oficina de impressão 3D: peças prontas, sob demanda e personalizadas do seu jeito." },
            new MenuAjuda { Id = "produto", Texto = "Na ficha você escolhe cor e tamanho, calcula frete, abre Shopee ou Mercado Livre e compra ou pede orçamento." });
    }

    private static void SeedConfiguracao(ContextoAplicacao context)
    {
        context.ConfiguracoesLoja.Add(new ConfiguracaoLoja
        {
            Id = "default",
            FreteGratisAPartir = 200,
            DescontoAVista = 0.1m,
            Parcelas = 3,
            RepassarFrete = true,
            TaxaFalha = 0.05m,
            FreteCanal = 0,
            PrecoKwhAtual = 1.1193m
        });

        context.Cupons.Add(new Cupom { Id = "cup-oficina10", Codigo = "OFICINA10", Percentual = 0.1m, Ativo = true });

        context.FaixasCep.AddRange(
            new FaixaCep { De = 1000, Ate = 19999, Pac = 28.9m, PacDias = 8, Sedex = 46.5m, SedexDias = 3 },
            new FaixaCep { De = 20000, Ate = 28999, Pac = 24.5m, PacDias = 6, Sedex = 39.9m, SedexDias = 2 },
            new FaixaCep { De = 29000, Ate = 29999, Pac = 18.9m, PacDias = 5, Sedex = 32.4m, SedexDias = 2 },
            FaixaEntregaLocal(),
            new FaixaCep { De = 30000, Ate = 39999, Pac = 22.4m, PacDias = 7, Sedex = 36.8m, SedexDias = 3 },
            new FaixaCep { De = 40000, Ate = 69999, Pac = 31.2m, PacDias = 9, Sedex = 49.7m, SedexDias = 4 },
            new FaixaCep { De = 70000, Ate = 79999, Pac = 34.8m, PacDias = 8, Sedex = 55.3m, SedexDias = 3 },
            new FaixaCep { De = 80000, Ate = 89999, Pac = 33.1m, PacDias = 8, Sedex = 52.6m, SedexDias = 3 },
            new FaixaCep { De = 90000, Ate = 99999, Pac = 36.4m, PacDias = 9, Sedex = 58.9m, SedexDias = 4 });

        var tipos = new[]
        {
            "PLA", "PETG", "TPU", "NFC", "COPO", "VERNIZ", "LAMPADA_LED", "Argola", "IMA",
            "CAIXA P", "CAIXA M", "CAIXA G", "SACOLA KRAFT P", "SACOLA KRAFT G",
            "PAPEL_FOTOGRAFICO", "BARBANTE", "CARTAO", "FITA", "PLASTICO_BOLHA", "SACO_ZIP",
            "COLA", "SILICA", "SOQUETE_LED", "IMA_10"
        };
        for (var i = 0; i < tipos.Length; i++)
            context.TiposInsumoConfig.Add(new TipoInsumoConfig { Nome = tipos[i], Ordem = i });
    }

    private static void SeedMarketing(ContextoAplicacao context)
    {
        context.Depoimentos.AddRange(
            new Depoimento { Id = "dep-1", Autor = "Ana (exemplo)", Texto = "A peça chegou bem embalada e no tamanho que a gente combinou.", PodeAparecer = true },
            new Depoimento { Id = "dep-3", Autor = "Carlos (exemplo)", Texto = "Mandei a ideia por mensagem e recebi a peça pronta para usar. O acabamento ficou ótimo.", PodeAparecer = true },
            new Depoimento { Id = "dep-4", Autor = "Júlia (exemplo)", Texto = "Pedi com o nome do meu filho e ficou igual ao que eu imaginei. Já quero outra.", PodeAparecer = true },
            new Depoimento { Id = "dep-2", Autor = "Oficina vizinha", Texto = "Texto guardado, ainda sem publicação.", PodeAparecer = false });

        context.Parceiros.AddRange(
            new Parceiro { Id = "par-1", Nome = "Mercearia Vila Verde", Logo = "marca/parceiro-vila-verde.png", Url = "https://www.instagram.com/verdemerceariavila/", PodeAparecer = true },
            new Parceiro { Id = "par-2", Nome = "GoFit", Logo = "marca/parceiro-gofit.png", Url = "https://www.instagram.com/gofitacademiadm/", PodeAparecer = true });
    }

    private static async Task SeedProdutosAsync(ContextoAplicacao context)
    {
        var path = Path.Combine(PastaSeed.Raiz(), "seed-produtos.json");
        if (!File.Exists(path))
            return;

        var json = await File.ReadAllTextAsync(path);
        using var doc = JsonDocument.Parse(json);
        foreach (var element in doc.RootElement.EnumerateArray())
            context.Produtos.Add(MapProduto(element));
    }

    private static Produto MapProduto(JsonElement element)
    {
        var id = element.GetProperty("id").GetString() ?? Guid.NewGuid().ToString("N");
        var modalidade = element.TryGetProperty("modalidade", out var modEl) ? modEl.GetString() ?? "pronta-entrega" : "pronta-entrega";
        if (string.IsNullOrWhiteSpace(modalidade))
        {
            if (element.TryGetProperty("tipo", out var tipoEl) && tipoEl.GetString() == "personalizado")
                modalidade = "personalizado";
            else if (element.GetProperty("estoque").GetInt32() == 0)
                modalidade = "sob-demanda";
            else
                modalidade = "pronta-entrega";
        }

        DateOnly criadoEm = DateOnly.FromDateTime(DateTime.UtcNow);
        if (element.TryGetProperty("criadoEm", out var criadoEl))
            DateOnly.TryParse(criadoEl.GetString(), out criadoEm);

        var produto = new Produto
        {
            Id = id,
            Titulo = element.GetProperty("titulo").GetString() ?? "",
            Sessao = element.TryGetProperty("sessao", out var sessaoEl) ? sessaoEl.GetString() ?? "" : "",
            CategoriaId = element.GetProperty("categoria").GetString() ?? "decoracao",
            ModalidadeId = modalidade,
            Tipo = element.TryGetProperty("tipo", out var t) ? t.GetString() ?? "pronto" : "pronto",
            Descricao = element.TryGetProperty("descricao", out var d) ? d.GetString() ?? "" : "",
            Preco = element.GetProperty("preco").GetDecimal(),
            PrecoComparativo = element.TryGetProperty("precoComparativo", out var pc) ? pc.GetDecimal() : 0,
            PrecoArquivo = element.TryGetProperty("precoArquivo", out var pa) ? pa.GetDecimal() : 0,
            Estoque = element.TryGetProperty("estoque", out var e) ? e.GetInt32() : 0,
            Minimo = element.TryGetProperty("minimo", out var m) ? m.GetInt32() : 0,
            Medidas = element.TryGetProperty("medidas", out var med) ? med.GetString() ?? "" : "",
            Peso = element.TryGetProperty("peso", out var p) ? p.GetDecimal() : 0,
            Material = element.TryGetProperty("material", out var mat) ? mat.GetString() ?? "" : "",
            PrazoDias = element.TryGetProperty("prazoDias", out var pr) ? pr.GetInt32() : 5,
            ComArquivo = element.TryGetProperty("comArquivo", out var ca) && ca.GetBoolean(),
            Personalizavel = element.TryGetProperty("personalizavel", out var pe) && pe.GetBoolean(),
            Vendas = element.TryGetProperty("vendas", out var v) ? v.GetInt32() : 0,
            Nota = element.TryGetProperty("nota", out var n) ? n.GetDecimal() : 0,
            Oferta = element.TryGetProperty("oferta", out var o) && o.GetBoolean(),
            MaisVendido = element.TryGetProperty("maisVendido", out var mv) && mv.GetBoolean(),
            Situacao = element.TryGetProperty("situacao", out var s) ? s.GetString() ?? "publicado" : "publicado",
            AVista = !element.TryGetProperty("aVista", out var av) || av.GetBoolean(),
            CriadoEm = criadoEm
        };

        if (element.TryGetProperty("fotos", out var fotosEl) && fotosEl.ValueKind == JsonValueKind.Array)
        {
            var ordem = 0;
            foreach (var foto in fotosEl.EnumerateArray())
            {
                produto.Fotos.Add(new ProdutoFoto
                {
                    Arquivo = foto.TryGetProperty("arquivo", out var ar) ? ar.GetString() ?? "" : "",
                    Sessao = foto.TryGetProperty("sessao", out var se) ? se.GetString() ?? "" : "",
                    Legenda = foto.TryGetProperty("legenda", out var le) ? le.GetString() ?? "" : "",
                    Ordem = ordem++
                });
            }
        }

        if (element.TryGetProperty("etapas", out var etapasEl) && etapasEl.ValueKind == JsonValueKind.Array)
        {
            var ordemEtapa = 0;
            foreach (var etapa in etapasEl.EnumerateArray())
            {
                var etapaLocal = etapa.TryGetProperty("id", out var eid) ? eid.GetString() : null;
                if (string.IsNullOrWhiteSpace(etapaLocal))
                    etapaLocal = "etapa-" + ordemEtapa;
                produto.EtapasPersonalizacao.Add(new ProdutoEtapaPersonalizacao
                {
                    Id = id + "-" + etapaLocal,
                    Nome = etapa.TryGetProperty("nome", out var en) ? en.GetString() ?? "" : "",
                    Tipo = etapa.TryGetProperty("tipo", out var et) ? et.GetString() ?? "texto" : "texto",
                    Acresce = etapa.TryGetProperty("acresce", out var ac) ? ac.GetDecimal() : 0
                });
                ordemEtapa++;
            }
        }

        var cores = new List<(string Nome, string Hex)>();
        if (element.TryGetProperty("cores", out var coresEl) && coresEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var cor in coresEl.EnumerateArray())
            {
                var nome = cor.TryGetProperty("nome", out var cn) ? cn.GetString() ?? "" : "";
                var hex = cor.TryGetProperty("hex", out var ch) ? ch.GetString() ?? "#cccccc" : "#cccccc";
                if (!string.IsNullOrWhiteSpace(nome))
                {
                    produto.CoresLegado.Add(new ProdutoCorLegado { Nome = nome, Hex = hex });
                    cores.Add((nome, hex));
                }
            }
        }

        var tamanhos = new List<string>();
        if (element.TryGetProperty("tamanhos", out var tamEl) && tamEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var tam in tamEl.EnumerateArray())
            {
                var nome = tam.GetString() ?? "";
                if (!string.IsNullOrWhiteSpace(nome))
                {
                    produto.TamanhosLegado.Add(new ProdutoTamanhoLegado { Nome = nome });
                    tamanhos.Add(nome);
                }
            }
        }

        if (element.TryGetProperty("variacoes", out var varEl) && varEl.ValueKind == JsonValueKind.Array && varEl.GetArrayLength() > 0)
        {
            var ordemEixo = 0;
            foreach (var eixo in varEl.EnumerateArray())
            {
                var eixoLocal = eixo.TryGetProperty("id", out var veid) ? veid.GetString() : null;
                if (string.IsNullOrWhiteSpace(eixoLocal))
                    eixoLocal = "var-" + ordemEixo;
                var eixoId = id + "-" + eixoLocal;
                var eixoEntity = new VariacaoEixo
                {
                    Id = eixoId,
                    Nome = eixo.TryGetProperty("nome", out var vn) ? vn.GetString() ?? "Variação" : "Variação",
                    Tipo = eixo.TryGetProperty("tipo", out var vt) && vt.GetString() == "cor" ? "cor" : "texto",
                    Ordem = ordemEixo++
                };
                var ordemOpc = 0;
                if (eixo.TryGetProperty("opcoes", out var opcoesEl))
                {
                    foreach (var opc in opcoesEl.EnumerateArray())
                    {
                        var opcLocal = opc.TryGetProperty("id", out var oid) ? oid.GetString() : null;
                        if (string.IsNullOrWhiteSpace(opcLocal))
                            opcLocal = "opc-" + ordemOpc;
                        eixoEntity.Opcoes.Add(new VariacaoOpcao
                        {
                            Id = eixoId + "-" + opcLocal,
                            Nome = opc.TryGetProperty("nome", out var on) ? on.GetString() ?? "" : "",
                            Hex = opc.TryGetProperty("hex", out var oh) ? oh.GetString() ?? "#cccccc" : "#cccccc",
                            Ordem = ordemOpc++
                        });
                    }
                }
                produto.Variacoes.Add(eixoEntity);
            }
        }
        else
        {
            if (cores.Count > 0)
            {
                var eixoCor = new VariacaoEixo { Id = $"var-cor-{id}", Nome = "Cor", Tipo = "cor", Ordem = 0 };
                var i = 0;
                foreach (var (nome, hex) in cores)
                {
                    eixoCor.Opcoes.Add(new VariacaoOpcao { Id = $"cor-{id}-{i}", Nome = nome, Hex = hex, Ordem = i });
                    i++;
                }
                produto.Variacoes.Add(eixoCor);
            }

            var unico = tamanhos.Count == 1 && string.Equals(tamanhos[0], "único", StringComparison.OrdinalIgnoreCase);
            if (tamanhos.Count > 0 && !unico)
            {
                var eixoTam = new VariacaoEixo { Id = $"var-tam-{id}", Nome = "Tamanho", Tipo = "texto", Ordem = 1 };
                for (var i = 0; i < tamanhos.Count; i++)
                    eixoTam.Opcoes.Add(new VariacaoOpcao { Id = $"tam-{id}-{i}", Nome = tamanhos[i], Ordem = i });
                produto.Variacoes.Add(eixoTam);
            }
        }

        return produto;
    }

    private static void SeedOperacoes(ContextoAplicacao context)
    {
        context.Maquinas.AddRange(CriarMaquinasPlanilha());
        context.EstoqueInsumos.AddRange(CriarInsumosPlanilha());

        context.ImpressaoJobs.AddRange(CriarImpressoesPlanilha());
    }

    private static async Task EnsureImpressoesPlanilhaAsync(ContextoAplicacao context)
    {
        var existentes = await context.ImpressaoJobs.AsNoTracking().Select(x => x.Id).ToListAsync();
        var set = existentes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var faltando = CriarImpressoesPlanilha().Where(x => !set.Contains(x.Id)).ToList();
        if (faltando.Count == 0) return;
        context.ImpressaoJobs.AddRange(faltando);
        await context.SaveChangesAsync();
    }

    private static List<ImpressaoJob> CriarImpressoesPlanilha()
    {
        var agora = DateTime.UtcNow;
        return
        [
            new ImpressaoJob
            {
                Id = "imp-1",
                MaquinaId = "maq-bambu",
                ProdutoId = "",
                Titulo = "Peça em andamento — Bambu",
                PesoPrevisto = 40,
                Kwh = 0.4m,
                Inicio = agora.AddHours(-1),
                Fim = agora.AddHours(2),
                Status = "imprimindo"
            },
            new ImpressaoJob
            {
                Id = "imp-2",
                MaquinaId = "maq-kobra",
                ProdutoId = "",
                Titulo = "Peça em andamento — Kobra",
                PesoPrevisto = 18,
                Kwh = 0.3m,
                Inicio = agora.AddHours(-0.5),
                Fim = agora.AddHours(1.5),
                Status = "imprimindo"
            },
            new ImpressaoJob
            {
                Id = "imp-3",
                MaquinaId = "maq-bambu",
                ProdutoId = "",
                Titulo = "Peça na fila",
                PesoPrevisto = 80,
                Kwh = 0.6m,
                Inicio = agora.AddHours(2),
                Fim = agora.AddHours(5),
                Status = "na fila"
            },
            new ImpressaoJob
            {
                Id = "imp-4",
                MaquinaId = "maq-bambu",
                ProdutoId = "",
                Titulo = "Peça concluída",
                PesoPrevisto = 40,
                PesoReal = 42,
                Sucesso = true,
                Kwh = 0.35m,
                Inicio = agora.AddDays(-9),
                Fim = agora.AddDays(-9).AddHours(3),
                Status = "concluida"
            },
            new ImpressaoJob
            {
                Id = "imp-5",
                MaquinaId = "maq-kobra",
                ProdutoId = "",
                Titulo = "Peça com falha",
                PesoPrevisto = 18,
                PesoReal = 20,
                Sucesso = false,
                Motivo = "Descolou da mesa",
                Kwh = 0.12m,
                Inicio = agora.AddDays(-8),
                Fim = agora.AddDays(-8).AddHours(1),
                Status = "concluida"
            }
        ];
    }

    private static async Task EnsureInsumosPlanilhaAsync(ContextoAplicacao context)
    {
        var existentes = await context.EstoqueInsumos.AsNoTracking().Select(x => x.Id).ToListAsync();
        var set = existentes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var faltando = CriarInsumosPlanilha().Where(x => !set.Contains(x.Id)).ToList();
        if (faltando.Count == 0) return;
        context.EstoqueInsumos.AddRange(faltando);
        await context.SaveChangesAsync();
    }

    private static async Task EnsureMaquinasPlanilhaAsync(ContextoAplicacao context)
    {
        var existentes = await context.Maquinas.AsNoTracking().Select(x => x.Id).ToListAsync();
        var set = existentes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var faltando = CriarMaquinasPlanilha().Where(x => !set.Contains(x.Id)).ToList();
        if (faltando.Count == 0) return;
        context.Maquinas.AddRange(faltando);
        await context.SaveChangesAsync();
    }

    private static async Task EnsureParceirosLinksAsync(ContextoAplicacao context)
    {
        var links = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["par-1"] = "https://www.instagram.com/verdemerceariavila/",
            ["par-2"] = "https://www.instagram.com/gofitacademiadm/"
        };
        var parceiros = await context.Parceiros.Where(x => links.Keys.Contains(x.Id)).ToListAsync();
        var mudou = false;
        foreach (var p in parceiros)
        {
            if (!links.TryGetValue(p.Id, out var url) || string.Equals(p.Url, url, StringComparison.Ordinal))
                continue;
            p.Url = url;
            mudou = true;
        }
        if (mudou)
            await context.SaveChangesAsync();
    }

    private const string EntregaLocalDescricao =
        "Entrega realizada diretamente por nós na região atendida, com prazo reduzido e frete mais econômico em comparação aos Correios.";

    private static FaixaCep FaixaEntregaLocal() => new()
    {
        De = 29260,
        Ate = 29279,
        Pac = 18.9m,
        PacDias = 5,
        Sedex = 32.4m,
        SedexDias = 2,
        EntregaLocal = true,
        EntregaLocalPreco = 5m,
        EntregaLocalDias = 1,
        EntregaLocalDescricao = EntregaLocalDescricao
    };

    private static async Task EnsureEntregaLocalAsync(ContextoAplicacao context)
    {
        var faixa = await context.FaixasCep.FirstOrDefaultAsync(x => x.De == 29260 && x.Ate == 29279);
        if (faixa == null)
        {
            context.FaixasCep.Add(FaixaEntregaLocal());
            await context.SaveChangesAsync();
            return;
        }

        if (faixa.EntregaLocal && faixa.EntregaLocalPreco == 5m && !string.IsNullOrWhiteSpace(faixa.EntregaLocalDescricao))
            return;

        faixa.EntregaLocal = true;
        faixa.EntregaLocalPreco = 5m;
        if (faixa.EntregaLocalDias <= 0)
            faixa.EntregaLocalDias = 1;
        if (string.IsNullOrWhiteSpace(faixa.EntregaLocalDescricao))
            faixa.EntregaLocalDescricao = EntregaLocalDescricao;
        if (faixa.Pac <= 0)
        {
            faixa.Pac = 18.9m;
            faixa.PacDias = 5;
        }
        if (faixa.Sedex <= 0)
        {
            faixa.Sedex = 32.4m;
            faixa.SedexDias = 2;
        }
        await context.SaveChangesAsync();
    }

    private static List<Maquina> CriarMaquinasPlanilha() =>
    [
        new Maquina
        {
            Id = "maq-bambu",
            Nome = "Bambu Lab A1 com AMS Lite",
            Categoria = "impressora",
            Imagem = "marca/patrimonio/pat-bambu-a1.jpg",
            Watts = 150,
            DepreciacaoPorMinuto = 0.02m,
            ManutencaoPorMinuto = 0.01m,
            EnergiaPorMinuto = 0.005m,
            ControlaHora = true,
            CompraCompetencia = "2026-03",
            AdquiridoEm = DateOnly.Parse("2026-03-14"),
            CompraValor = 4437.66m,
            Marca = "Bambu Lab",
            Modelo = "A1 + AMS Lite",
            Serial = "A1-AMS-001",
            Local = "Mesa principal",
            Status = "ativa",
            Notas = "Impressora principal com troca automática de cores. Planilha: mensalidade energia em setembro."
        },
        new Maquina
        {
            Id = "maq-kobra",
            Nome = "Anycubic Kobra S1",
            Categoria = "impressora",
            Imagem = "marca/patrimonio/pat-kobra-s1.jpg",
            Watts = 200,
            DepreciacaoPorMinuto = 0.02m,
            ManutencaoPorMinuto = 0.01m,
            EnergiaPorMinuto = 0.005m,
            ControlaHora = true,
            CompraCompetencia = "2026-07",
            AdquiridoEm = DateOnly.Parse("2026-07-08"),
            CompraValor = 5359.93m,
            Marca = "Anycubic",
            Modelo = "Kobra S1",
            Serial = "KS1-002",
            Local = "Mesa secundária",
            Status = "ativa",
            Notas = "Câmara fechada para PETG e peças maiores."
        },
        new Maquina
        {
            Id = "maq-secador",
            Nome = "Secador de filamento",
            Categoria = "secador",
            Imagem = "marca/patrimonio/pat-secador.jpg",
            Watts = 85,
            DepreciacaoPorMinuto = 0.02m,
            ManutencaoPorMinuto = 0.01m,
            EnergiaPorMinuto = 0.005m,
            ControlaHora = true,
            AdquiridoEm = DateOnly.Parse("2026-02-20"),
            Marca = "Genérico",
            Modelo = "Box dryer",
            Local = "Prateleira de filamentos",
            Status = "ativa",
            Notas = "Usado antes de imprimir PETG e TPU."
        },
        new Maquina
        {
            Id = "maq-epson",
            Nome = "Epson EcoTank L3250",
            Categoria = "impressora-tinta",
            Imagem = "marca/patrimonio/pat-epson.jpg",
            CompraCompetencia = "2026-08",
            AdquiridoEm = DateOnly.Parse("2026-08-12"),
            CompraValor = 1071m,
            Marca = "Epson",
            Modelo = "EcoTank L3250",
            Serial = "L3250-01",
            Local = "Bancada de acabamento",
            Status = "ativa",
            Notas = "Etiquetas, recibos e artes auxiliares."
        },
        new Maquina
        {
            Id = "eq-secador-creality",
            Nome = "Secador Creality",
            Categoria = "secador",
            Imagem = "marca/patrimonio/pat-secador.jpg",
            CompraCompetencia = "2026-03",
            AdquiridoEm = DateOnly.Parse("2026-03-05"),
            CompraValor = 396.36m,
            Marca = "Creality",
            Modelo = "Space Pi",
            Local = "Prateleira de filamentos",
            Status = "ativa",
            Notas = "Backup do secador principal."
        },
        new Maquina
        {
            Id = "eq-macarico",
            Nome = "Maçarico mini portátil",
            Categoria = "ferramenta",
            Imagem = "marca/patrimonio/pat-macarico.jpg",
            CompraCompetencia = "2026-08",
            AdquiridoEm = DateOnly.Parse("2026-08-19"),
            CompraValor = 19.99m,
            Modelo = "Recarregável",
            Local = "Kit de acabamento",
            Status = "ativa",
            Notas = "Compra agosto/2026 na planilha de gastos."
        },
        new Maquina
        {
            Id = "eq-retifica",
            Nome = "Mini retífica sem fio",
            Categoria = "ferramenta",
            Imagem = "marca/patrimonio/pat-retifica.jpg",
            CompraCompetencia = "2026-03",
            AdquiridoEm = DateOnly.Parse("2026-03-12"),
            CompraValor = 101.14m,
            Modelo = "Sem fio",
            Local = "Kit de acabamento",
            Status = "ativa",
            Notas = "Compra março/2026 · lixa e remoção de suporte."
        },
        new Maquina
        {
            Id = "eq-paquimetro",
            Nome = "Paquímetro digital",
            Categoria = "ferramenta",
            Imagem = "marca/patrimonio/pat-pinca.jpg",
            CompraCompetencia = "2026-08",
            AdquiridoEm = DateOnly.Parse("2026-08-12"),
            CompraValor = 26.36m,
            Modelo = "Digital",
            Local = "Kit de mesa",
            Status = "ativa",
            Notas = "Medição de peças e moldes · agosto/2026."
        },
        new Maquina
        {
            Id = "eq-pinca",
            Nome = "Pinça",
            Categoria = "ferramenta",
            Imagem = "marca/patrimonio/pat-pinca.jpg",
            AdquiridoEm = DateOnly.Parse("2025-09-15"),
            Modelo = "Ponta fina",
            Local = "Kit de mesa",
            Status = "ativa",
            Notas = "Remoção de stringing e suporte fino."
        },
        new Maquina
        {
            Id = "eq-alicate",
            Nome = "Alicate",
            Categoria = "ferramenta",
            Imagem = "marca/patrimonio/pat-alicate.jpg",
            AdquiridoEm = DateOnly.Parse("2025-09-15"),
            Modelo = "Flush cutter",
            Local = "Kit de mesa",
            Status = "ativa",
            Notas = "Corte de sobras e brim."
        },
        new Maquina
        {
            Id = "eq-tomada",
            Nome = "Tomada inteligente",
            Categoria = "acessorio",
            Imagem = "marca/patrimonio/pat-tomada.jpg",
            AdquiridoEm = DateOnly.Parse("2026-01-22"),
            Modelo = "Wi-Fi plug",
            Local = "Circuito das impressoras",
            Status = "ativa",
            Notas = "Medição e corte de energia remoto."
        },
        new Maquina
        {
            Id = "eq-luminaria-garra",
            Nome = "Luminária de mesa com garra",
            Categoria = "acessorio",
            Imagem = "marca/patrimonio/pat-led.jpg",
            CompraCompetencia = "2026-09",
            AdquiridoEm = DateOnly.Parse("2026-09-01"),
            CompraValor = 32.995m,
            Modelo = "Garra",
            Local = "Bancada",
            Status = "ativa",
            Notas = "Compra setembro/2026 · usa lâmpada LED do estoque."
        },
        new Maquina
        {
            Id = "eq-caneta-rebarbador",
            Nome = "Caneta rebarbador",
            Categoria = "ferramenta",
            Imagem = "marca/patrimonio/pat-alicate.jpg",
            CompraCompetencia = "2026-03",
            AdquiridoEm = DateOnly.Parse("2026-03-14"),
            CompraValor = 25.49m,
            Modelo = "Rebarbador",
            Local = "Kit de acabamento",
            Status = "ativa",
            Notas = "Compra março/2026."
        }
    ];

    private static List<EstoqueInsumo> CriarInsumosPlanilha()
    {
        var lista = new List<EstoqueInsumo>();

        EstoqueInsumo Ins(
            string id, string nome, string unidade, decimal saldo, decimal minimo, string categoria,
            string imagem, string adquirido, string fornecedor, string origem,
            Action<EstoqueInsumo>? extra = null)
        {
            var item = new EstoqueInsumo
            {
                Id = id,
                Nome = nome,
                Unidade = unidade,
                Saldo = saldo,
                Minimo = minimo,
                Categoria = categoria,
                Imagem = imagem,
                AdquiridoEm = DateOnly.Parse(adquirido),
                Fornecedor = fornecedor,
                OrigemPlanilha = origem
            };
            extra?.Invoke(item);
            if (item.Cores.Count > 0)
                item.Saldo = item.Cores.Sum(c => c.Saldo);
            if (item.Variantes.Count > 0)
                item.Saldo = item.Variantes.Sum(v => v.Saldo);
            lista.Add(item);
            return item;
        }

        Ins("ins-pla", "PLA", "kg", 20.3m, 2, "filamento", "marca/patrimonio/pat-pla.jpg", "2026-03-01", "ELEGOO / F3D / Voolt3D", "Despesas e Receitas · filamentos mar–set/2026", i =>
        {
            i.Cores.Add(new InsumoCor { Id = "pla-preto", Nome = "Preto", Hex = "#1b2430", Saldo = 1.6m, Bobinas = 2 });
            i.Cores.Add(new InsumoCor { Id = "pla-branco", Nome = "Branco", Hex = "#f4efe6", Saldo = 1.8m, Bobinas = 2 });
            i.Cores.Add(new InsumoCor { Id = "pla-bronze", Nome = "Bronze", Hex = "#b87333", Saldo = 0.8m, Bobinas = 1 });
            i.Cores.Add(new InsumoCor { Id = "pla-verde", Nome = "Verde", Hex = "#2f9e44", Saldo = 1.2m, Bobinas = 2 });
            i.Cores.Add(new InsumoCor { Id = "pla-azul", Nome = "Azul", Hex = "#2563eb", Saldo = 1.1m, Bobinas = 1 });
            i.Cores.Add(new InsumoCor { Id = "pla-amarelo", Nome = "Amarelo", Hex = "#eab308", Saldo = 0.9m, Bobinas = 1 });
            i.Cores.Add(new InsumoCor { Id = "pla-cinza", Nome = "Cinza / Marble", Hex = "#94a3b8", Saldo = 0.7m, Bobinas = 1 });
        });

        Ins("ins-petg", "PETG", "kg", 14.5m, 2, "filamento", "marca/patrimonio/pat-petg.jpg", "2026-07-05", "Masterprint / 3d Print Pulse", "Despesas e Receitas · PETG jul–set/2026", i =>
        {
            i.Cores.Add(new InsumoCor { Id = "petg-branco", Nome = "Branco", Hex = "#f4efe6", Saldo = 2.5m, Bobinas = 3 });
            i.Cores.Add(new InsumoCor { Id = "petg-preto", Nome = "Preto", Hex = "#1b2430", Saldo = 3.2m, Bobinas = 4 });
            i.Cores.Add(new InsumoCor { Id = "petg-verde", Nome = "Verde", Hex = "#2f9e44", Saldo = 1.1m, Bobinas = 1 });
            i.Cores.Add(new InsumoCor { Id = "petg-gold", Nome = "Gold / Dourado", Hex = "#d4a017", Saldo = 1.8m, Bobinas = 2 });
            i.Cores.Add(new InsumoCor { Id = "petg-azul", Nome = "Azul", Hex = "#2563eb", Saldo = 1.0m, Bobinas = 1 });
            i.Cores.Add(new InsumoCor { Id = "petg-prata", Nome = "Prata", Hex = "#94a3b8", Saldo = 0.8m, Bobinas = 1 });
            i.Cores.Add(new InsumoCor { Id = "petg-vermelho", Nome = "Vermelho", Hex = "#dc2626", Saldo = 0.9m, Bobinas = 1 });
        });

        Ins("ins-tpu", "TPU 95A", "kg", 0.7m, 0.5m, "filamento", "marca/patrimonio/pat-tpu.jpg", "2026-06-10", "ELEGOO", "Despesas e Receitas · junho/2026", i =>
        {
            i.Cores.Add(new InsumoCor { Id = "tpu-preto", Nome = "Preto flex", Hex = "#111827", Saldo = 0.7m, Bobinas = 1 });
        });

        Ins("ins-nfc", "Tags NFC", "un", 42, 10, "eletronico", "marca/patrimonio/pat-nfc.jpg", "2026-09-01", "Mercado Livre", "kit 50 etiquetas · set/2026", i =>
        {
            i.Variantes.Add(new InsumoVariante { Id = "nfc-padrao", Nome = "Tag redonda", Saldo = 42, Unidade = "un" });
        });

        Ins("ins-lampada-led", "Lâmpada LED", "un", 5, 2, "eletronico", "marca/patrimonio/pat-led.jpg", "2026-09-17", "Shopee", "kit 5 peças + LED smart · set/2026", i =>
        {
            i.Variantes.Add(new InsumoVariante { Id = "led-kit", Nome = "LED para luminária", Saldo = 4, Unidade = "un" });
            i.Variantes.Add(new InsumoVariante { Id = "led-smart", Nome = "LED smart", Saldo = 1, Unidade = "un" });
        });

        Ins("ins-soquete", "Soquete flexível para lâmpada", "un", 1, 1, "eletronico", "marca/patrimonio/pat-led.jpg", "2026-06-15", "Shopee", "junho/2026");

        Ins("ins-copo", "Copo de alumínio 500 ml", "un", 8, 4, "acabamento", "marca/patrimonio/pat-copo.jpg", "2026-09-13", "Shopee", "10 un · set/2026");

        Ins("ins-argola", "Argola / elo de chaveiro", "un", 220, 40, "ferragem", "marca/patrimonio/pat-argola.jpg", "2026-03-15", "Mercado Livre / Shopee", "100 argolas mar/2026 + kit 150 jun/2026", i =>
        {
            i.Variantes.Add(new InsumoVariante { Id = "arg-simples", Nome = "Argola com corrente", Saldo = 80, Unidade = "un" });
            i.Variantes.Add(new InsumoVariante { Id = "arg-kit", Nome = "Kit prata + elo + lagosta", Saldo = 140, Unidade = "un" });
        });

        Ins("ins-ima-8", "Ímã neodímio 8×2 mm", "un", 180, 30, "ferragem", "marca/patrimonio/pat-ima.jpg", "2026-03-15", "Mercado Livre", "200 un mar/2026 + 50 un ago/2026");
        Ins("ins-ima-10", "Ímã neodímio 10×2 mm", "un", 40, 20, "ferragem", "marca/patrimonio/pat-ima.jpg", "2026-07-24", "Mercado Livre", "100 un jul/2026");

        Ins("ins-verniz", "Verniz / spray", "un", 6, 2, "acabamento", "marca/patrimonio/pat-pla.jpg", "2026-04-20", "Shopee / ML", "spray brilhante, fosco e Acrilex · abr–set/2026", i =>
        {
            i.Variantes.Add(new InsumoVariante { Id = "ver-bril", Nome = "Spray brilhante", Saldo = 3, Unidade = "un" });
            i.Variantes.Add(new InsumoVariante { Id = "ver-fosco", Nome = "Spray / potes fosco", Saldo = 3, Unidade = "un" });
        });

        Ins("ins-cola", "Cola", "un", 10, 3, "acabamento", "marca/patrimonio/pat-caixa.jpg", "2026-03-10", "Shopee / ML", "instantânea, universal e bastão · mar–jul/2026", i =>
        {
            i.Variantes.Add(new InsumoVariante { Id = "cola-inst", Nome = "Cola instantânea", Saldo = 4, Unidade = "un" });
            i.Variantes.Add(new InsumoVariante { Id = "cola-univ", Nome = "Kit universal + ativador", Saldo = 1, Unidade = "un" });
            i.Variantes.Add(new InsumoVariante { Id = "cola-bastao", Nome = "Bastão", Saldo = 5, Unidade = "un" });
        });

        Ins("ins-caixa-p", "Caixa P", "un", 38, 10, "embalagem", "marca/patrimonio/pat-caixa.jpg", "2026-08-10", "Mercado Livre", "50 caixas 16×11×6 · ago/2026");
        Ins("ins-caixa-m", "Caixa M", "un", 22, 8, "embalagem", "marca/patrimonio/pat-caixa.jpg", "2026-08-25", "Shopee", "25 caixas 19×12×12 · ago/2026");
        Ins("ins-caixa-g", "Caixa G", "un", 20, 8, "embalagem", "marca/patrimonio/pat-caixa.jpg", "2026-08-25", "Shopee", "25 caixas 20×20×10 · ago/2026");
        Ins("ins-sacola-p", "Sacola kraft P", "un", 40, 15, "embalagem", "marca/patrimonio/pat-caixa.jpg", "2026-07-18", "Shopee", "50 sacolas kraft P · jul/2026");
        Ins("ins-sacola-g", "Sacola kraft G", "un", 42, 15, "embalagem", "marca/patrimonio/pat-caixa.jpg", "2026-08-12", "Shopee", "50 unidades GG1 34×31×18 · ago/2026");
        Ins("ins-saco-zip", "Saco zip holográfico", "un", 80, 20, "embalagem", "marca/patrimonio/pat-bolha.jpg", "2026-09-09", "Shopee", "100 un 9×16 · set/2026");
        Ins("ins-plastico-bolha", "Plástico bolha", "m", 12, 3, "embalagem", "marca/patrimonio/pat-bolha.jpg", "2026-08-26", "Shopee", "30cm × 10m · ago/2026");
        Ins("ins-fita", "Fita adesiva de embalagem", "un", 4, 2, "embalagem", "marca/patrimonio/pat-fita.jpg", "2026-07-01", "Oficina", "Fechamento de caixas e sacolas", i =>
        {
            i.Variantes.Add(new InsumoVariante { Id = "fita-marrom", Nome = "Fita marrom", Saldo = 2, Unidade = "un" });
            i.Variantes.Add(new InsumoVariante { Id = "fita-transp", Nome = "Fita transparente", Saldo = 2, Unidade = "un" });
        });
        Ins("ins-barbante", "Barbante", "m", 42, 10, "embalagem", "marca/patrimonio/pat-argola.jpg", "2026-09-13", "Shopee", "50 m bicolor vermelho/branco · set/2026", i =>
        {
            i.Variantes.Add(new InsumoVariante { Id = "bar-bicolor", Nome = "Vermelho/branco", Saldo = 42, Unidade = "m" });
        });
        Ins("ins-papel-foto", "Papel fotográfico (cartão presente)", "un", 85, 20, "embalagem", "marca/patrimonio/pat-caixa.jpg", "2026-09-03", "Shopee", "100 folhas 180g Masterprint · set/2026", i =>
        {
            i.Variantes.Add(new InsumoVariante { Id = "foto-a4", Nome = "Folha A4 glossy 180g", Saldo = 70, Unidade = "un" });
            i.Variantes.Add(new InsumoVariante { Id = "foto-cartao", Nome = "Cartões de presente cortados", Saldo = 15, Unidade = "un" });
        });
        Ins("ins-cartao", "Cartão de presente / tag", "un", 80, 20, "embalagem", "marca/patrimonio/pat-caixa.jpg", "2026-05-01", "Oficina", "Parâmetro de orçamento (Base Orçamento)");
        Ins("ins-silica", "Sílica gel", "un", 2, 1, "acabamento", "marca/patrimonio/pat-secador.jpg", "2026-09-09", "Shopee", "sílica laranja · mar e set/2026");

        return lista;
    }

    private static void SeedFinanceiro(ContextoAplicacao context)
    {
        context.ContasFinanceiras.AddRange(
            new ContaFinanceira { Id = "conta-1", Tipo = "pagar", Descricao = "Energia / mensalidade máquinas (out/2026)", Valor = 90, Vencimento = DateOnly.Parse("2026-10-28") },
            new ContaFinanceira { Id = "conta-2", Tipo = "receber", Descricao = "Cliente — saldo moldes", Valor = 150, Vencimento = DateOnly.Parse("2026-10-22") },
            new ContaFinanceira { Id = "conta-3", Tipo = "receber", Descricao = "Edu — caminhão (parcial)", Valor = 120, Vencimento = DateOnly.Parse("2026-10-30"), Baixada = false },
            new ContaFinanceira { Id = "conta-4", Tipo = "pagar", Descricao = "Filamento PETG pedido aberto", Valor = 198.91m, Vencimento = DateOnly.Parse("2026-10-18"), Baixada = true });

        var lancamentos = PlanilhaSeedLoader.CarregarLancamentos();
        if (lancamentos.Count > 0)
            context.LancamentosFinanceiros.AddRange(lancamentos);
        else
        {
            context.LancamentosFinanceiros.AddRange(
                new LancamentoFinanceiro { Id = "lan-0001", Data = DateOnly.Parse("2026-09-02"), Competencia = "2026-09", Descricao = "Magno Carimbo de Biscoito com cortador", Categoria = "receita", Quantidade = 1, Valor = 15, Origem = "planilha" },
                new LancamentoFinanceiro { Id = "lan-0002", Data = DateOnly.Parse("2026-09-10"), Competencia = "2026-09", Descricao = "Cliente Parte dos Moldes", Categoria = "receita", Quantidade = 1, Valor = 150, Origem = "planilha" });
        }

        var energia = PlanilhaSeedLoader.CarregarEnergia();
        if (energia.Count > 0)
            context.FechamentosEnergia.AddRange(energia);

        context.ParametrosCusto.AddRange(
            new ParametroCusto { Id = "par-pla", Nome = "PLA", Unidade = "kg", Preco = 85, Travado = true },
            new ParametroCusto { Id = "par-petg", Nome = "PETG", Unidade = "kg", Preco = 65, Travado = true },
            new ParametroCusto { Id = "par-tpu", Nome = "TPU", Unidade = "kg", Preco = 80, Travado = true },
            new ParametroCusto { Id = "par-kraft-p", Nome = "Saco kraft pequeno", Unidade = "un", Preco = 0.5m, Travado = true },
            new ParametroCusto { Id = "par-kraft-g", Nome = "Saco kraft grande", Unidade = "un", Preco = 1.1286m, Travado = true },
            new ParametroCusto { Id = "par-ia", Nome = "Uso de IA", Unidade = "un", Preco = 2m, Travado = true });

        context.MargensCanal.AddRange(
            new MargemCanal { Id = "marketplace", Nome = "Revenda / Shopee", Percentual = 0.25m, Ativo = true },
            new MargemCanal { Id = "simples", Nome = "Simples", Percentual = 0.4m, Ativo = true },
            new MargemCanal { Id = "medio", Nome = "Médio", Percentual = 0.45m, Ativo = true },
            new MargemCanal { Id = "complexo", Nome = "Complexo", Percentual = 0.5m, Ativo = true },
            new MargemCanal { Id = "exclusivo", Nome = "Modelagem exclusiva", Percentual = 0.55m, Ativo = true });

        context.DescontosOrcamento.Add(new DescontoOrcamento { Id = "default", Recorrente = 0.05m, Volume = 0.05m });

        context.ReferenciasMaquina.Add(new ReferenciaMaquina { Id = "default", EnergiaPorMinuto = 0.005m, Depreciacao = 0.02m, Manutencao = 0.01m });

        context.NiveisPintura.AddRange(
            new NivelPintura { Id = "simples", Nome = "Simples", Percentual = 0.2m, Tempo = "cerca de 30 min", Cores = "até 2", Acabamento = "cor chapada" },
            new NivelPintura { Id = "medio", Nome = "Médio", Percentual = 0.4m, Tempo = "1 h a 2 h", Cores = "3 a 5", Acabamento = "sombreamento leve, máscara, lixa e primer" },
            new NivelPintura { Id = "complexo", Nome = "Complexo", Percentual = 0.6m, Tempo = "mais de 2 h", Cores = "mais de 5", Acabamento = "degradê, textura, aerógrafo, montagem" });

        context.FaixasMarketplace.AddRange(
            new FaixaMarketplace { Canal = "Shopee", De = 0, Ate = 79.99m, Percentual = 0.2m, Fixo = 4.5m },
            new FaixaMarketplace { Canal = "Shopee", De = 80, Ate = 99.99m, Percentual = 0.14m, Fixo = 16 },
            new FaixaMarketplace { Canal = "Shopee", De = 100, Ate = 199.99m, Percentual = 0.14m, Fixo = 20 },
            new FaixaMarketplace { Canal = "Shopee", De = 200, Ate = 499.99m, Percentual = 0.14m, Fixo = 26 },
            new FaixaMarketplace { Canal = "Shopee", De = 500, Ate = 999999, Percentual = 0.14m, Fixo = 26 });

        context.MetasFinanceiras.Add(new MetaFinanceira
        {
            Chave = "receita-2026-09",
            ValorJson = """{"meta":800,"notas":"Meta baseada no ritmo de set/2026 (R$ 621,50 realizados)"}"""
        });
    }

    private static void SeedOrcamentoInterno(ContextoAplicacao context)
    {
        var lista = PlanilhaSeedLoader.CarregarOrcamentos();
        if (lista.Count > 0)
        {
            context.OrcamentosInternos.AddRange(lista);
            return;
        }

        var orc = new OrcamentoInterno
        {
            Id = "orc-cachorro",
            Nome = "Cachorro branco",
            Material = "PLA",
            Minutos = 367,
            PesoG = 41.66m,
            MargemSite = 0.4m,
            PrecoKg = 85,
            PrecoKgOrigem = "travado",
            EnergiaPorMinuto = 0.005m,
            Depreciacao = 0.02m,
            Manutencao = 0.01m,
            TaxaFalha = 0.05m,
            Enviado = true,
            MaquinaId = "maq-bambu"
        };
        orc.Itens.Add(new OrcamentoItem { Nome = "Saco kraft pequeno", Quantidade = 0.5m, Preco = 0.5m });
        context.OrcamentosInternos.Add(orc);
    }

    private static void SeedAtendimento(ContextoAplicacao context, List<UsuarioAplicacao> clientes)
    {
        if (clientes.Count == 0) return;
        var c0 = clientes[0];
        var c1 = clientes.ElementAtOrDefault(1) ?? c0;
        var c2 = clientes.ElementAtOrDefault(2) ?? c0;
        var c3 = clientes.ElementAtOrDefault(3) ?? c0;
        var c4 = clientes.ElementAtOrDefault(4) ?? c0;
        var c5 = clientes.ElementAtOrDefault(5) ?? c0;

        context.MensagensContato.AddRange(
            new MensagemContato { Id = "msg-1", Tipo = "elogio", Nome = c0.NomeCompleto, Email = c0.Email!, Texto = "Gostei da peça que chegou — acabamento ótimo.", Status = "aberto", CriadoEm = Utc("2026-10-08T10:00") },
            new MensagemContato { Id = "msg-2", Tipo = "duvida", Nome = c1.NomeCompleto, Email = c1.Email!, Texto = "Vocês fazem molde de silicone a partir de modelo 3D?", Status = "em atendimento", CriadoEm = Utc("2026-10-12T14:20") },
            new MensagemContato { Id = "msg-3", Tipo = "orcamento", Nome = c2.NomeCompleto, Email = c2.Email!, Texto = "Quero orçar um suporte de fone personalizado com nome.", Status = "aberto", CriadoEm = Utc("2026-10-15T09:10") },
            new MensagemContato { Id = "msg-4", Tipo = "reclamacao", Nome = c3.NomeCompleto, Email = c3.Email!, Texto = "O frete demorou mais que o estimado no PAC.", Status = "resolvido", CriadoEm = Utc("2026-09-28T16:40") },
            new MensagemContato { Id = "msg-5", Tipo = "elogio", Nome = c4.NomeCompleto, Email = c4.Email!, Texto = "Os chaveiros da academia ficaram perfeitos.", Status = "resolvido", CriadoEm = Utc("2026-09-24T11:00") },
            new MensagemContato { Id = "msg-6", Tipo = "duvida", Nome = c5.NomeCompleto, Email = c5.Email!, Texto = "Dá para pintar a peça em degradê azul/branco?", Status = "aberto", CriadoEm = Utc("2026-10-18T18:05") });

        context.EnderecosCliente.AddRange(
            new EnderecoCliente { Id = "end-1", UsuarioId = c0.Id, Rotulo = "Casa", Cep = "29010000", Linha = "Rua das Impressoras, 10, Vitória/ES" },
            new EnderecoCliente { Id = "end-2", UsuarioId = c1.Id, Rotulo = "Apartamento", Cep = "29055000", Linha = "Av. Leitão da Silva, 200, Vitória/ES" },
            new EnderecoCliente { Id = "end-3", UsuarioId = c2.Id, Rotulo = "Trabalho", Cep = "29101000", Linha = "Rua Sete de Setembro, 55, Vila Velha/ES" },
            new EnderecoCliente { Id = "end-4", UsuarioId = c3.Id, Rotulo = "Casa", Cep = "29160000", Linha = "Rua das Palmeiras, 88, Serra/ES" },
            new EnderecoCliente { Id = "end-5", UsuarioId = c4.Id, Rotulo = "Casa", Cep = "29025000", Linha = "Rua Aleixo Netto, 312, Vitória/ES" });

        context.Pedidos.AddRange(
            new Pedido
            {
                Id = "ped-entregue",
                UsuarioId = c0.Id,
                Status = "entregue",
                CriadoEm = Utc("2026-09-20T15:00"),
                Subtotal = 89,
                DescontoAVista = 8.9m,
                Total = 80.1m,
                Forma = "pix",
                Endereco = "Rua das Impressoras, 10, Vitória/ES",
                Cep = "29010000",
                FreteNome = "Frete grátis",
                RepassarFrete = true,
                Nota = "revisada",
                Itens = { new PedidoItem { Id = "item-ent-1", ProdutoId = "sessao-2026-03-14", Titulo = "Peça da oficina — 14/03/2026", Tipo = "pronto", Fisico = true, Quantidade = 1, PrecoUnitario = 89 } },
                Os = new PedidoOs { Status = "concluida", InsumoBaixado = true }
            },
            new Pedido
            {
                Id = "ped-ana-1",
                UsuarioId = c1.Id,
                Status = "pago",
                CriadoEm = Utc("2026-10-05T12:30"),
                Subtotal = 64,
                FreteCobrado = 29.9m,
                Total = 93.9m,
                Forma = "cartao",
                Endereco = "Av. Leitão da Silva, 200, Vitória/ES",
                Cep = "29055000",
                FreteNome = "PAC",
                Nota = "pendente",
                Itens = { new PedidoItem { Id = "item-ana-1", ProdutoId = "sessao-2026-03-27", Titulo = "Peça da oficina — 27/03/2026", Tipo = "pronto", Fisico = true, Quantidade = 1, PrecoUnitario = 64 } },
                Os = new PedidoOs { Status = "em producao", InsumoBaixado = false }
            },
            new Pedido
            {
                Id = "ped-bruno-1",
                UsuarioId = c2.Id,
                Status = "aguardando pagamento",
                CriadoEm = Utc("2026-10-16T09:00"),
                Subtotal = 120,
                DescontoCupom = 12,
                Total = 108,
                Forma = "boleto",
                Endereco = "Rua Sete de Setembro, 55, Vila Velha/ES",
                Cep = "29101000",
                FreteNome = "Retirada",
                Cupom = "OFICINA10",
                Nota = "nao_aplicavel",
                Itens = { new PedidoItem { Id = "item-bru-1", ProdutoId = "sessao-2026-04-14", Titulo = "Peça da oficina — 14/04/2026", Tipo = "personalizado", Fisico = true, Quantidade = 1, PrecoUnitario = 120 } }
            },
            new Pedido
            {
                Id = "ped-camila-1",
                UsuarioId = c3.Id,
                Status = "enviado",
                CriadoEm = Utc("2026-09-30T17:20"),
                Subtotal = 52.5m,
                FreteCobrado = 0,
                Total = 52.5m,
                Forma = "pix",
                Endereco = "Rua das Palmeiras, 88, Serra/ES",
                Cep = "29160000",
                FreteNome = "Frete grátis",
                Nota = "pendente",
                Itens = { new PedidoItem { Id = "item-cam-1", ProdutoId = "sessao-2026-03-14", Titulo = "Chaveiros Academia GoFit", Tipo = "pronto", Fisico = true, Quantidade = 21, PrecoUnitario = 2.5m } },
                Os = new PedidoOs { Status = "concluida", InsumoBaixado = true }
            },
            new Pedido
            {
                Id = "ped-diego-1",
                UsuarioId = c4.Id,
                Status = "entregue",
                CriadoEm = Utc("2026-08-18T11:00"),
                Subtotal = 40,
                Total = 40,
                Forma = "pix",
                Endereco = "Rua Aleixo Netto, 312, Vitória/ES",
                Cep = "29025000",
                FreteNome = "Retirada",
                Nota = "revisada",
                Itens = { new PedidoItem { Id = "item-die-1", ProdutoId = "sessao-2026-03-14", Titulo = "Pikachu", Tipo = "pronto", Fisico = true, Quantidade = 1, PrecoUnitario = 40 } },
                Os = new PedidoOs { Status = "concluida", InsumoBaixado = true }
            });

        context.OrcamentosCliente.AddRange(
            new OrcamentoCliente { Id = "orc-cli-1", UsuarioId = c0.Id, ProdutoId = "sessao-2026-04-14", Titulo = "Peça personalizada — texto Cria", Status = "respondido", Detalhes = "Medida 8 cm, cor teal", ArquivoNome = "referencia.png", Valor = 180, CriadoEm = Utc("2026-10-02T11:00") },
            new OrcamentoCliente { Id = "orc-cli-2", UsuarioId = c0.Id, ProdutoId = "sessao-2026-03-27", Titulo = "Texto gravado", Status = "aguardando", Detalhes = "Ainda sem preço", CriadoEm = Utc("2026-10-10T09:30") },
            new OrcamentoCliente { Id = "orc-cli-3", UsuarioId = c1.Id, ProdutoId = "sessao-2026-04-14", Titulo = "Molde mamão", Status = "respondido", Detalhes = "PETG, 2 unidades", Valor = 95, CriadoEm = Utc("2026-09-18T10:00") },
            new OrcamentoCliente { Id = "orc-cli-4", UsuarioId = c2.Id, ProdutoId = "sessao-2026-03-14", Titulo = "Suporte fone com nome", Status = "aguardando", Detalhes = "Nome: Bruno", CriadoEm = Utc("2026-10-15T09:15") },
            new OrcamentoCliente { Id = "orc-cli-5", UsuarioId = c5.Id, ProdutoId = "sessao-2026-04-14", Titulo = "Animais Flexi", Status = "respondido", Detalhes = "Kit 3 peças coloridas", Valor = 75, CriadoEm = Utc("2026-10-08T16:00") });

        context.Avaliacoes.AddRange(
            new Avaliacao { Id = "ava-1", ProdutoId = "sessao-2026-03-14", PedidoId = "ped-entregue", Autor = c0.NomeCompleto, Nota = 5, Texto = "A peça chegou bem feita e na cor combinada.", FotoDoProduto = true },
            new Avaliacao { Id = "ava-2", ProdutoId = "sessao-2026-03-14", PedidoId = "ped-diego-1", Autor = c4.NomeCompleto, Nota = 5, Texto = "Pikachu ficou lindo, minha filha amou.", FotoDoProduto = true },
            new Avaliacao { Id = "ava-3", ProdutoId = "sessao-2026-03-27", PedidoId = "ped-ana-1", Autor = c1.NomeCompleto, Nota = 4, Texto = "Boa qualidade; só demorou um pouco na produção.", FotoDoProduto = false },
            new Avaliacao { Id = "ava-4", ProdutoId = "sessao-2026-03-14", PedidoId = "ped-camila-1", Autor = c3.NomeCompleto, Nota = 5, Texto = "Chaveiros iguais ao pedido, ótimo para a academia.", FotoDoProduto = true },
            new Avaliacao { Id = "ava-5", ProdutoId = "sessao-2026-04-14", Autor = "Visitante loja", Nota = 4, Texto = "Acabamento profissional nas peças personalizadas.", FotoDoProduto = false },
            new Avaliacao { Id = "ava-6", ProdutoId = "sessao-2026-04-14", Autor = c5.NomeCompleto, Nota = 5, Texto = "Flexi perfeito para presente.", FotoDoProduto = true });

        context.PerguntasProduto.AddRange(
            new PerguntaProduto { Id = "per-1", ProdutoId = "sessao-2026-03-14", Autor = c1.NomeCompleto, Texto = "Essa peça pode ser feita em PETG?", Resposta = "Sim, em PETG fica mais resistente. Posso orçar.", CriadoEm = Utc("2026-10-01T14:00") },
            new PerguntaProduto { Id = "per-2", ProdutoId = "sessao-2026-03-14", Autor = c2.NomeCompleto, Texto = "Tem nas cores preto e branco?", Resposta = "Temos preto, branco e outras sob consulta.", CriadoEm = Utc("2026-10-03T10:20") },
            new PerguntaProduto { Id = "per-3", ProdutoId = "sessao-2026-03-27", Autor = c3.NomeCompleto, Texto = "Serve como molde para chocolate?", Resposta = "", CriadoEm = Utc("2026-10-11T08:45") },
            new PerguntaProduto { Id = "per-4", ProdutoId = "sessao-2026-04-14", Autor = c4.NomeCompleto, Texto = "Dá para gravar um nome na base?", Resposta = "Sim, personalizamos com texto na base.", CriadoEm = Utc("2026-09-25T19:00") },
            new PerguntaProduto { Id = "per-5", ProdutoId = "sessao-2026-04-14", Autor = c5.NomeCompleto, Texto = "Qual o prazo médio para personalizados?", Resposta = "Em geral 5 a 10 dias úteis após aprovação do orçamento.", CriadoEm = Utc("2026-10-07T13:30") },
            new PerguntaProduto { Id = "per-6", ProdutoId = "sessao-2026-03-14", Autor = "Marina", Texto = "Vocês enviam para todo o Brasil?", Resposta = "", CriadoEm = Utc("2026-10-19T11:10") });

        var agora = DateTime.UtcNow;
        context.Favoritos.AddRange(
            new Favorito { UsuarioId = c1.Id, ProdutoId = "sessao-2026-03-14", CriadoEm = agora },
            new Favorito { UsuarioId = c1.Id, ProdutoId = "sessao-2026-04-14", CriadoEm = agora },
            new Favorito { UsuarioId = c2.Id, ProdutoId = "sessao-2026-03-27", CriadoEm = agora },
            new Favorito { UsuarioId = c5.Id, ProdutoId = "sessao-2026-04-14", CriadoEm = agora });
    }
}

