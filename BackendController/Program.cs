using System.Text;
using BackendController.Configuracion;
using BackendController.MCPClient;
using BackendController.MCPClient.Enrutadores;
using BackendController.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Repositorio;
using Repositorio.Configuracion;
using Serilog;

/*
 BACKEND: API REST en ASP.NET Core
  - Autenticacion JWT
  - Dos persistencias (DataSet desconectado y EF Code First + MySQL) detras de una interfaz
  - Cliente MCP que habla con el servidor MCP por stdio
  - Configuracion centralizada en appsettings.json con el patron Options
  - Logs con Serilog (consola + fichero en Logs/) -> punto extra
*/
var builder = WebApplication.CreateBuilder(args);

// ---------- Logging (extra): consola y fichero diario ----------
builder.Host.UseSerilog((contexto, configuracion) => configuracion
    .ReadFrom.Configuration(contexto.Configuration)
    .WriteTo.Console()
    .WriteTo.File("Logs/pokedex-.log", rollingInterval: RollingInterval.Day));

// ---------- Patron Options: cada seccion del appsettings.json a su clase ----------
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Seccion));
builder.Services.Configure<McpOptions>(builder.Configuration.GetSection(McpOptions.Seccion));
builder.Services.Configure<UsuarioInicialOptions>(builder.Configuration.GetSection(UsuarioInicialOptions.Seccion));

// ---------- Capa de datos (Repositorio) ----------
builder.Services.AddRepositorios(builder.Configuration);
builder.Services.AddSingleton<InicializadorDatos>();

// ---------- JWT ----------
var jwt = builder.Configuration.GetSection(JwtOptions.Seccion).Get<JwtOptions>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,          // comprueba la fecha de expiracion
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<TokenService>();

// ---------- MCP: cliente y enrutadores ----------
builder.Services.AddSingleton<EnrutadorReglas>();
builder.Services.AddHttpClient<EnrutadorLLM>();
builder.Services.AddSingleton<IEnrutador>(sp => sp.GetRequiredService<EnrutadorReglas>());
builder.Services.AddSingleton<IEnrutador>(sp => sp.GetRequiredService<EnrutadorLLM>());
builder.Services.AddSingleton<IEnrutador, EnrutadorHibrido>();
builder.Services.AddSingleton<ClienteMcpService>();

builder.Services.AddControllers();

// ---------- Swagger con boton "Authorize" para probar el JWT ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Pokedex API (Proyecto RA1)", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pega aqui el token que devuelve /api/auth/login"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseSwagger();
app.UseSwaggerUI();

app.UseRouting();
app.UseAuthentication();   // primero quien eres (lee el token)
app.UseAuthorization();    // luego que puedes hacer
app.MapControllers();

// Preparo la persistencia inicial (la del appsettings.json) al arrancar
var modoInicial = app.Services.GetRequiredService<SelectorRepositorio>().ModoActual;
try
{
    await app.Services.GetRequiredService<InicializadorDatos>().PrepararAsync(modoInicial);
}
catch (Exception ex)
{
    Log.Warning("No se pudo preparar la persistencia {Modo}: {Error}", modoInicial, ex.Message);
}
Log.Information("Pokedex API arrancada. Persistencia inicial: {Modo}", modoInicial);

app.Run();
