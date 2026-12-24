using System.Text;
using CriaLab.Application;
using CriaLab.Application.Admin;
using CriaLab.Application.Comercio;
using CriaLab.Application.Conta;
using CriaLab.Application.Identidade;
using CriaLab.Domain.Identidade;
using CriaLab.Infrastructure.Admin;
using CriaLab.Infrastructure.Arquivos;
using CriaLab.Infrastructure.Comercio;
using CriaLab.Infrastructure.Conta;
using CriaLab.Infrastructure.Identidade;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CriaLab.Infrastructure;

public static class InjecaoInfraestrutura
{
    private const int TentativasAntesDoBloqueio = 5;
    private static readonly TimeSpan DuracaoDoBloqueio = TimeSpan.FromMinutes(15);

    public static IServiceCollection AddInfraestrutura(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataProtection();
        services.Configure<OpcoesJwt>(configuration.GetSection(OpcoesJwt.Secao));

        services.AddDbContext<ContextoAplicacao>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"))
                .UseSnakeCaseNamingConvention());

        services.AddIdentityCore<UsuarioAplicacao>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.Lockout.MaxFailedAccessAttempts = TentativasAntesDoBloqueio;
                options.Lockout.DefaultLockoutTimeSpan = DuracaoDoBloqueio;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ContextoAplicacao>()
            .AddErrorDescriber<DescritorErrosIdentidade>()
            .AddDefaultTokenProviders();

        var jwt = configuration.GetSection(OpcoesJwt.Secao).Get<OpcoesJwt>() ?? new OpcoesJwt();
        jwt.ExigirChaveSegura();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = jwt.Emissor,
                    ValidAudience = jwt.Publico,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Chave)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });

        services.AddScoped<IEmissorToken, EmissorToken>();
        services.AddScoped<ISessaoRefresh, SessaoRefresh>();
        services.AddScoped<ILeitorSql, LeitorSql>();
        services.AddScoped<IFavoritosUsuario, FavoritosUsuario>();
        services.AddScoped<IOrcamentosCliente, OrcamentosCliente>();
        services.AddScoped<IPerguntasProduto, PerguntasProduto>();
        services.AddScoped<IFreteProduto, FreteProduto>();
        services.AddScoped<ICheckoutLoja, CheckoutLoja>();
        services.AddScoped<IEnderecosConta, EnderecosConta>();
        services.AddScoped<IPedidosConta, PedidosContaLoja>();
        services.AddScoped<IOrcamentosConta, OrcamentosContaLoja>();
        services.AddScoped<IPerguntasConta, PerguntasContaLoja>();
        services.AddScoped<IProdutosAdmin, ProdutosAdmin>();
        services.AddScoped<IProdutoAdminEdicao, ProdutoAdminEdicao>();
        services.AddScoped<IPedidosAdmin, PedidosAdmin>();
        services.AddScoped<IOrdensServicoAdmin, OrdensServicoAdmin>();
        services.AddScoped<IOrcamentosInternosAdmin, OrcamentosInternosAdmin>();
        services.AddScoped<IFiscalAdmin, FiscalAdmin>();
        services.AddScoped<IMarketingAdmin, MarketingAdmin>();
        services.AddScoped<IAtendimentoAdmin, AtendimentoAdmin>();
        services.AddScoped<IPatrimonioAdmin, PatrimonioAdmin>();
        services.AddScoped<IImpressaoAdmin, ImpressaoAdmin>();
        services.AddScoped<IFinanceiroAdmin, FinanceiroAdmin>();
        services.AddScoped<IEnergiaAdmin, EnergiaAdmin>();
        services.AddScoped<ISistemaAdmin, SistemaAdmin>();
        services.AddScoped<IUsuariosAdmin, UsuariosAdmin>();
        services.AddScoped<IRecibos, Recibos>();
        services.AddScoped<IContatos, Contatos>();
        services.AddScoped<GravadorImagem>();
        return services;
    }
}
