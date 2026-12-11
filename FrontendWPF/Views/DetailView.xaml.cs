using System.Windows;
using System.Windows.Controls;
using Modelo.Entidades;

namespace FrontendWPF.Views
{
    public partial class DetailView : UserControl
    {
        private readonly MainWindow _principal;
        private readonly Pokemon? _pokemon; // null = alta de uno nuevo

        public DetailView(MainWindow principal, Pokemon? pokemon)
        {
            InitializeComponent();
            _principal = principal;
            _pokemon = pokemon;
            Loaded += async (s, e) => await CargarAsync();
        }

        private async Task CargarAsync()
        {
            try
            {
                var tipos = await App.Api.ObtenerTiposAsync();
                cmbTipo1.ItemsSource = tipos;
                cmbTipo2.ItemsSource = new[] { "" }.Concat(tipos).ToList();
            }
            catch { /* si falla, se pueden escribir a mano */ }

            if (_pokemon == null)
            {
                txtTitulo.Text = "Nuevo Pokemon";
                btnEliminar.Visibility = Visibility.Hidden;
                txtGeneracion.Text = "1";
                return;
            }

            txtTitulo.Text = $"Editar {_pokemon.Nombre}";
            txtId.Text = _pokemon.Id.ToString();
            txtNumero.Text = _pokemon.Numero.ToString();
            txtNombre.Text = _pokemon.Nombre;
            cmbTipo1.Text = _pokemon.Tipo1;
            cmbTipo2.Text = _pokemon.Tipo2 ?? "";
            txtTotal.Text = _pokemon.Total.ToString();
            txtPS.Text = _pokemon.PS.ToString();
            txtAtaque.Text = _pokemon.Ataque.ToString();
            txtDefensa.Text = _pokemon.Defensa.ToString();
            txtAtqEsp.Text = _pokemon.AtaqueEspecial.ToString();
            txtDefEsp.Text = _pokemon.DefensaEspecial.ToString();
            txtVelocidad.Text = _pokemon.Velocidad.ToString();
            txtGeneracion.Text = _pokemon.Generacion.ToString();
            chkLegendario.IsChecked = _pokemon.Legendario;
        }

        private async void Guardar_Click(object sender, RoutedEventArgs e)
        {
            txtMensaje.Text = "";
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(cmbTipo1.Text) || !int.TryParse(txtNumero.Text, out int numero))
            {
                txtMensaje.Text = "Rellena el nombre, el numero y el tipo 1.";
                return;
            }

            var p = new Pokemon
            {
                Id = _pokemon?.Id ?? 0,
                Numero = numero,
                Nombre = txtNombre.Text.Trim(),
                Tipo1 = cmbTipo1.Text.Trim(),
                Tipo2 = string.IsNullOrWhiteSpace(cmbTipo2.Text) ? null : cmbTipo2.Text.Trim(),
                PS = Num(txtPS),
                Ataque = Num(txtAtaque),
                Defensa = Num(txtDefensa),
                AtaqueEspecial = Num(txtAtqEsp),
                DefensaEspecial = Num(txtDefEsp),
                Velocidad = Num(txtVelocidad),
                Generacion = Math.Max(1, Num(txtGeneracion)),
                Legendario = chkLegendario.IsChecked == true
            };

            btnGuardar.IsEnabled = false;
            try
            {
                if (_pokemon == null) await App.Api.CrearPokemonAsync(p);
                else await App.Api.ActualizarPokemonAsync(p);
                await _principal.ActualizarEstadoAsync();
                _principal.MostrarMaster();
            }
            catch (Exception ex) { txtMensaje.Text = ex.Message; }
            finally { btnGuardar.IsEnabled = true; }
        }

        private async void Eliminar_Click(object sender, RoutedEventArgs e)
        {
            if (_pokemon == null) return;
            if (MessageBox.Show($"¿Eliminar a {_pokemon.Nombre}?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            try
            {
                await App.Api.EliminarPokemonAsync(_pokemon.Id);
                await _principal.ActualizarEstadoAsync();
                _principal.MostrarMaster();
            }
            catch (Exception ex) { txtMensaje.Text = ex.Message; }
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e) => _principal.MostrarMaster();

        private static int Num(TextBox t) => int.TryParse(t.Text, out int n) ? n : 0;
    }
}
