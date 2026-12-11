using System.Windows;
using System.Windows.Controls;

namespace FrontendWPF.Views
{
    public partial class ConfiguracionView : UserControl
    {
        private readonly MainWindow _principal;

        public ConfiguracionView(MainWindow principal)
        {
            InitializeComponent();
            _principal = principal;
            Loaded += async (s, e) => await RefrescarAsync();
        }

        private async Task RefrescarAsync()
        {
            try
            {
                var estado = await App.Api.ObtenerEstadoAsync();
                txtEstado.Text = $"Persistencia actual: {estado.Persistencia} · Enrutador MCP: {estado.Enrutador} · {estado.TotalPokemon} Pokemon";
                rbConectado.IsChecked = estado.Persistencia == "Conectado";
                rbDesconectado.IsChecked = estado.Persistencia == "Desconectado";
            }
            catch (Exception ex) { Log(ex.Message); }
        }

        private async void ImportarMemoria_Click(object sender, RoutedEventArgs e) => await ImportarAsync("Desconectado");
        private async void ImportarMySql_Click(object sender, RoutedEventArgs e) => await ImportarAsync("Conectado");

        private async Task ImportarAsync(string destino)
        {
            Ocupado(true);
            Log($"Importando el CSV de Kaggle a {destino}...");
            try
            {
                var r = await App.Api.ImportarKaggleAsync(destino);
                Log($"OK: {r.Leidos} registros leidos, {r.Importados} importados en {r.Destino} ({r.Segundos} s)");
                await RefrescarAsync();
                await _principal.ActualizarEstadoAsync();
            }
            catch (Exception ex) { Log("ERROR: " + ex.Message); }
            finally { Ocupado(false); }
        }

        private async void Aplicar_Click(object sender, RoutedEventArgs e)
        {
            string modo = rbConectado.IsChecked == true ? "Conectado" : "Desconectado";
            Ocupado(true);
            try
            {
                var estado = await App.Api.CambiarPersistenciaAsync(modo);
                Log($"Persistencia cambiada a {estado.Persistencia} ({estado.TotalPokemon} Pokemon)");
                await RefrescarAsync();
                await _principal.ActualizarEstadoAsync();
            }
            catch (Exception ex) { Log("ERROR: " + ex.Message); }
            finally { Ocupado(false); }
        }

        private void Ocupado(bool si)
        {
            barra.Visibility = si ? Visibility.Visible : Visibility.Hidden;
            btnMemoria.IsEnabled = btnMySql.IsEnabled = !si;
        }

        private void Log(string texto) => txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {texto}{Environment.NewLine}");
    }
}
