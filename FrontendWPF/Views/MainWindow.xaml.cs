using System.Windows;
using Modelo.Entidades;

namespace FrontendWPF.Views
{
    // Ventana principal MDI (como el ejemplo 31_MDI_UserControls de clase)
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            txtUsuario.Text = $"Usuario: {App.Api.Usuario}  ·  token hasta {App.Api.Expira?.ToLocalTime():HH:mm}";
            MostrarMaster();
            _ = ActualizarEstadoAsync();
        }

        public void MostrarMaster() => Contenido.Content = new MasterView(this);
        public void MostrarDetalle(Pokemon? pokemon) => Contenido.Content = new DetailView(this, pokemon);

        private void Master_Click(object sender, RoutedEventArgs e) => MostrarMaster();
        private void Nuevo_Click(object sender, RoutedEventArgs e) => MostrarDetalle(null);
        private void Configuracion_Click(object sender, RoutedEventArgs e) => Contenido.Content = new ConfiguracionView(this);
        private void Chatbot_Click(object sender, RoutedEventArgs e) => Contenido.Content = new ChatbotView();

        private void CerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            App.Api.CerrarSesion();
            new LoginWindow().Show();
            Close();
        }

        // Barra de estado de abajo: persistencia, enrutador y numero de registros
        public async Task ActualizarEstadoAsync()
        {
            try
            {
                var e = await App.Api.ObtenerEstadoAsync();
                txtEstado.Text = $"Persistencia: {e.Persistencia}   |   Enrutador MCP: {e.Enrutador}   |   Pokemon: {e.TotalPokemon}";
            }
            catch (Exception ex) { txtEstado.Text = ex.Message; }
        }
    }
}
