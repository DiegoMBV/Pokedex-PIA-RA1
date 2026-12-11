using ClienteApi;
using FrontendMAUI.Views;
using Microsoft.Extensions.Logging;

namespace FrontendMAUI
{
    public static class MauiProgram
    {
        // URL de la API (el backend). Desde Windows es localhost; en un movil Android seria 10.0.2.2
        public const string UrlApi = "http://localhost:5080";

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Un unico cliente de la API para toda la app (guarda el token JWT)
            builder.Services.AddSingleton(new ApiCliente(UrlApi));

            // Paginas registradas en el contenedor de dependencias
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<MasterPage>();
            builder.Services.AddTransient<DetailPage>();
            builder.Services.AddTransient<ChatPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif
            return builder.Build();
        }
    }
}
