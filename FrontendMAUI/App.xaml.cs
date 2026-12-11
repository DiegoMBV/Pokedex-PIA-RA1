namespace FrontendMAUI
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            // Tema claro siempre (si Windows esta en modo oscuro las etiquetas salian blancas)
            UserAppTheme = AppTheme.Light;
            MainPage = new AppShell();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var ventana = base.CreateWindow(activationState);
            ventana.Title = "Pokedex MAUI";
            ventana.Width = 480;
            ventana.Height = 820;
            return ventana;
        }
    }
}
