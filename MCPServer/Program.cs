using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Repositorio;

/*
 SERVIDOR MCP (Model Context Protocol)
 Lo arranca el cliente MCP del backend como un proceso hijo y se comunican por STDIO
 (entrada y salida estandar). Por eso NO se puede escribir nada con Console.WriteLine:
 los logs van a la salida de errores.

 La configuracion (modo de persistencia, cadena de conexion, ruta del DataSet) se lee
 del appsettings.json y el backend la puede sobreescribir con variables de entorno
 (Persistencia__Modo, Persistencia__CadenaConexion, Persistencia__RutaDataSet).
*/
var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables();

builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

// Misma capa de datos que la API (interfaces + DataSet + EF)
builder.Services.AddRepositorios(builder.Configuration);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()      // MCP por stdin/stdout
    .WithToolsFromAssembly()         // carpeta Tools
    .WithResourcesFromAssembly()     // carpeta Resources
    .WithPromptsFromAssembly();      // carpeta Prompts

await builder.Build().RunAsync();
