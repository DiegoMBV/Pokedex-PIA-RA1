using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ClienteApi;
using Modelo.Entidades;

namespace FrontendWPF.Views
{
    public partial class MasterView : UserControl
    {
        private readonly MainWindow _principal;
        private readonly DispatcherTimer _retardoBusqueda;
        private bool _cargandoTipos;

        public MasterView(MainWindow principal)
        {
            InitializeComponent();
            _principal = principal;

            // Espero 400 ms despues de escribir para no llamar a la API en cada tecla
            _retardoBusqueda = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _retardoBusqueda.Tick += async (s, e) => { _retardoBusqueda.Stop(); await CargarAsync(); };

            Loaded += async (s, e) => { await CargarTiposAsync(); await CargarAsync(); };
        }

        private async Task CargarTiposAsync()
        {
            _cargandoTipos = true;
            try
            {
                var tipos = await App.Api.ObtenerTiposAsync();
                cmbTipo.Items.Clear();
                cmbTipo.Items.Add("Todos los tipos");
                foreach (var t in tipos) cmbTipo.Items.Add(t);
                cmbTipo.SelectedIndex = 0;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
            finally { _cargandoTipos = false; }
        }

        private async Task CargarAsync()
        {
            txtCargando.Visibility = Visibility.Visible;
            try
            {
                string? tipo = cmbTipo.SelectedIndex > 0 ? cmbTipo.SelectedItem as string : null;
                var lista = await App.Api.ObtenerPokemonAsync(txtBuscar.Text, tipo);
                grid.ItemsSource = lista;
                txtContador.Text = $"{lista.Count} registros";
            }
            catch (ApiException ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
            catch (Exception ex) { MessageBox.Show($"No se puede conectar con la API: {ex.Message}", "Error"); }
            finally { txtCargando.Visibility = Visibility.Collapsed; }
        }

        private void Buscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            _retardoBusqueda.Stop();
            _retardoBusqueda.Start();
        }

        private async void Filtro_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_cargandoTipos && IsLoaded) await CargarAsync();
        }

        private void Nuevo_Click(object sender, RoutedEventArgs e) => _principal.MostrarDetalle(null);

        private void Editar_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is Pokemon p) _principal.MostrarDetalle(p);
        }

        private void Grid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (grid.SelectedItem is Pokemon p) _principal.MostrarDetalle(p);
        }

        private async void Eliminar_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not Pokemon p) return;
            if (MessageBox.Show($"¿Eliminar a {p.Nombre}?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            try
            {
                await App.Api.EliminarPokemonAsync(p.Id);
                await CargarAsync();
                await _principal.ActualizarEstadoAsync();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }
}
