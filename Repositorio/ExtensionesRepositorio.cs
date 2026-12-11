using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Repositorio.Configuracion;
using Repositorio.Interfaces;
using Repositorio.RepositorioDataSet;
using Repositorio.RepositorioEF;

namespace Repositorio
{
    // Registra en el contenedor de dependencias todo lo de la capa de datos (lo usan la API y el servidor MCP)
    public static class ExtensionesRepositorio
    {
        public static IServiceCollection AddRepositorios(this IServiceCollection services, IConfiguration configuracion)
        {
            // Patron Options: la seccion "Persistencia" del appsettings.json se mapea a PersistenciaOptions
            services.Configure<PersistenciaOptions>(configuracion.GetSection(PersistenciaOptions.Seccion));
            var opciones = configuracion.GetSection(PersistenciaOptions.Seccion).Get<PersistenciaOptions>() ?? new();

            // Entity Framework + MySQL (modo conectado)
            services.AddDbContextFactory<PokedexDbContext>(o =>
                o.UseMySql(opciones.CadenaConexion, PokedexDbContext.VersionMySql));

            // DataSet en memoria (modo desconectado)
            services.AddSingleton<ContextoDataSet>();

            // Todas las implementaciones de la interfaz. Para añadir otra persistencia basta con otra linea aqui.
            services.AddSingleton<IRepositorioPokemon, RepositorioPokemonDataSet>();
            services.AddSingleton<IRepositorioPokemon, RepositorioPokemonEF>();
            services.AddSingleton<IRepositorioUsuarios, RepositorioUsuariosDataSet>();
            services.AddSingleton<IRepositorioUsuarios, RepositorioUsuariosEF>();

            services.AddSingleton<SelectorRepositorio>();
            return services;
        }
    }
}
