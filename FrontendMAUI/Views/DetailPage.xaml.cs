using ClienteApi;
using Modelo.Entidades;

namespace FrontendMAUI.Views
{
    // VISTA DETAIL (MAUI): insertar y editar. Recibe el Pokemon por la navegacion de Shell.
    public partial class DetailPage : ContentPage, IQueryAttributable
    {
        private readonly ApiCliente _api;
        private Pokemon _pokemon = new();

        public DetailPage(ApiCliente api)
        {
            InitializeComponent();
            _api = api;
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("Pokemon", out var valor) && valor is Pokemon p) _pokemon = p;
            bool nuevo = _pokemon.Id == 0;
            txtTitulo.Text = nuevo ? "Nuevo Pokemon" : $"‹ {_pokemon.Nombre}";
            btnEliminar.IsVisible = !nuevo;
            txtId.Text = nuevo ? "(nuevo)" : _pokemon.Id.ToString();
            txtNombre.Text = _pokemon.Nombre;
            txtNumero.Text = _pokemon.Numero == 0 ? "" : _pokemon.Numero.ToString();
            txtGeneracion.Text = _pokemon.Generacion.ToString();
            txtTipo1.Text = _pokemon.Tipo1;
            txtTipo2.Text = _pokemon.Tipo2;
            txtPS.Text = _pokemon.PS.ToString();
            txtAtaque.Text = _pokemon.Ataque.ToString();
            txtDefensa.Text = _pokemon.Defensa.ToString();
            txtAtqEsp.Text = _pokemon.AtaqueEspecial.ToString();
            txtDefEsp.Text = _pokemon.DefensaEspecial.ToString();
            txtVelocidad.Text = _pokemon.Velocidad.ToString();
            chkLegendario.IsChecked = _pokemon.Legendario;
        }

        private async void Guardar_Clicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtTipo1.Text) || !int.TryParse(txtNumero.Text, out int numero))
            {
                txtMensaje.Text = "Rellena nombre, numero y tipo 1.";
                return;
            }
            _pokemon.Nombre = txtNombre.Text.Trim();
            _pokemon.Numero = numero;
            _pokemon.Generacion = Math.Max(1, Num(txtGeneracion));
            _pokemon.Tipo1 = txtTipo1.Text.Trim();
            _pokemon.Tipo2 = string.IsNullOrWhiteSpace(txtTipo2.Text) ? null : txtTipo2.Text.Trim();
            _pokemon.PS = Num(txtPS);
            _pokemon.Ataque = Num(txtAtaque);
            _pokemon.Defensa = Num(txtDefensa);
            _pokemon.AtaqueEspecial = Num(txtAtqEsp);
            _pokemon.DefensaEspecial = Num(txtDefEsp);
            _pokemon.Velocidad = Num(txtVelocidad);
            _pokemon.Legendario = chkLegendario.IsChecked;
            try
            {
                if (_pokemon.Id == 0) await _api.CrearPokemonAsync(_pokemon);
                else await _api.ActualizarPokemonAsync(_pokemon);
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex) { txtMensaje.Text = ex.Message; }
        }

        private async void Eliminar_Clicked(object sender, EventArgs e)
        {
            if (!await DisplayAlert("Eliminar", $"¿Eliminar a {_pokemon.Nombre}?", "Sí", "No")) return;
            try
            {
                await _api.EliminarPokemonAsync(_pokemon.Id);
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex) { txtMensaje.Text = ex.Message; }
        }

        private async void Cancelar_Clicked(object sender, EventArgs e) => await Shell.Current.GoToAsync("..");

        private static int Num(Entry e) => int.TryParse(e.Text, out int n) ? n : 0;
    }
}
