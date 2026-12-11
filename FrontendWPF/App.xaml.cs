using System.Windows;
using ClienteApi;
using Microsoft.Extensions.Configuration;

namespace FrontendWPF
{
    // Opciones del frontend (seccion "Api" del appsettings.json)
    public class ApiOptions
    {
        public string UrlBase { get; set; } = "http://localhost:5080";
    }

    public partial class App : Application
    {
        // Cliente de la API compartido por todas las ventanas (guarda el token JWT)
        public static ApiCliente Api { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            IConfiguration config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .Build();
            var opciones = config.GetSection("Api").Get<ApiOptions>() ?? new ApiOptions();
            Api = new ApiCliente(opciones.UrlBase);

            base.OnStartup(e);
        }
    }
}
