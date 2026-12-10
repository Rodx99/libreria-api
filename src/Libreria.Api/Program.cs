using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Libreria.Api;
using Libreria.Application;
using Libreria.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

services.AddApplication().AddInfrastructure();
services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
services.AddProblemDetails();
services.AddExceptionHandler<ManejadorDeErrores>();
services.AddHealthChecks();

services.AddOptions<JwtOptions>().BindConfiguration("Jwt")
    .Validate(j => System.Text.Encoding.UTF8.GetByteCount(j.Key) >= JwtOptions.LargoMinimoClave,
        $"'Jwt:Key' debe tener al menos {JwtOptions.LargoMinimoClave} bytes.")
    .ValidateOnStart();
services.AddSingleton<ITokenService, TokenService>();

services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((o, jwt) =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Value.Issuer,
            ValidAudience = jwt.Value.Audience,
            IssuerSigningKey = jwt.Value.ClaveSimetrica(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "email",
            RoleClaimType = "role"
        };
        // Un JWT firmado no basta: si el usuario fue desactivado, el token deja de valer en ese momento.
        o.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var usuarios = ctx.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
                var activo = int.TryParse(ctx.Principal?.FindFirst("sub")?.Value, out var id)
                    && await usuarios.EstaActivoAsync(id, ctx.HttpContext.RequestAborted);
                if (!activo) ctx.Fail("La cuenta está desactivada.");
            }
        };
    });

// Todo exige token salvo lo marcado con [AllowAnonymous].
services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http => PorIp(http, "RateLimit:General", 100));
    o.AddPolicy(Politicas.Login, http => PorIp(http, "RateLimit:Login", 10));
});

services.AddEndpointsApiExplorer();
services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Librería API", Version = "v1" });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pega el token que devuelve /api/auth/login."
    });
    o.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = []
    });
    o.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Libreria.Api.xml"));
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

await app.Services.InicializarAsync();
await app.RunAsync();

static RateLimitPartition<string> PorIp(HttpContext http, string clave, int porDefecto)
{
    var limite = http.RequestServices.GetRequiredService<IConfiguration>().GetValue(clave, porDefecto);
    var ip = http.Connection.RemoteIpAddress?.ToString() ?? "desconocida";
    return RateLimitPartition.GetFixedWindowLimiter(ip,
        _ => new FixedWindowRateLimiterOptions { PermitLimit = limite, Window = TimeSpan.FromMinutes(1) });
}

internal static class Politicas
{
    public const string Login = "login";
}

public partial class Program;
