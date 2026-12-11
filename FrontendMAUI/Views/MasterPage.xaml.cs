using System.Collections.ObjectModel;
using ClienteApi;
using Modelo.Entidades;

namespace FrontendMAUI.Views
{
    /*
     VISTA MASTER (MAUI)
     Lazy Loading: no se descargan los 800 Pokemon de golpe. Se piden paginas de 20 y,
     cuando el usuario llega cerca del final de la lista, se carga la siguiente pagina.
    */
    public partial class MasterPage : ContentPage
    {
        private const int TamanoPagina = 20;
        private readonly ApiCliente _api;
        private readonly ObservableCollection<Pokemon> _pokemons = new();
        private int _pagina = 0;
        private int _total = int.MaxValue;
        private bool _cargando;
        private bool _soloLegendarios;
        private CancellationTokenSource? _retardo;

        public MasterPage(ApiCliente api)
        {
            InitializeComponent();
            _api = api;
            lista.ItemsSource = _pokemons;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await RecargarAsync();
        }

        private async Task RecargarAsync()
        {
            _pokemons.Clear();
            _pagina = 0;
            _total = int.MaxValue;
            await CargarSiguientePaginaAsync();
        }

        private async Task CargarSiguientePaginaAsync()
        {
            if (_cargando || _pokemons.Count >= _total) return;
            _cargando = true;
            cargando.IsRunning = true;
            try
            {
                if (_soloLegendarios)
                {
                    // filtro de legendarios: se piden todos y se filtran con LINQ
                    var todos = await _api.ObtenerPokemonAsync(buscador.Text);
                    var legend = todos.Where(p => p.Legendario).ToList();
                    _pokemons.Clear();
                    foreach (var p in legend) _pokemons.Add(p);
                    _total = legend.Count;
                }
                else
                {
                    _pagina++;
                    var (datos, total) = await _api.ObtenerPaginaAsync(_pagina, TamanoPagina, buscador.Text);
                    _total = total;
                    foreach (var p in datos) _pokemons.Add(p);
                }
                txtContador.Text = $"{_pokemons.Count} de {_total} cargados";
            }
            catch (Exception ex) { await DisplayAlert("Error", ex.Message, "OK"); }
            finally
            {
                _cargando = false;
                cargando.IsRunning = false;
            }
        }

        private async void Lista_RemainingItemsThresholdReached(object sender, EventArgs e) => await CargarSiguientePaginaAsync();

        // Por si la rueda del raton no llega a disparar el evento anterior
        private async void CargarMas_Clicked(object sender, EventArgs e) => await CargarSiguientePaginaAsync();

        private async void Buscar_Pressed(object sender, EventArgs e) => await RecargarAsync();

        private async void Buscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            // espera 400 ms despues de escribir
            _retardo?.Cancel();
            _retardo = new CancellationTokenSource();
            try
            {
                await Task.Delay(400, _retardo.Token);
                await RecargarAsync();
            }
            catch (TaskCanceledException) { }
        }

        private async void Filtro_Clicked(object sender, EventArgs e)
        {
            _soloLegendarios = sender == btnLegend;
            btnLegend.BackgroundColor = Color.FromArgb(_soloLegendarios ? "#2563EB" : "#94A3B8");
            btnTodos.BackgroundColor = Color.FromArgb(_soloLegendarios ? "#94A3B8" : "#2563EB");
            await RecargarAsync();
        }

        private async void Lista_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not Pokemon p) return;
            lista.SelectedItem = null;
            await Shell.Current.GoToAsync("detalle", new Dictionary<string, object> { ["Pokemon"] = p });
        }

        private async void Nuevo_Clicked(object sender, EventArgs e) =>
            await Shell.Current.GoToAsync("detalle", new Dictionary<string, object> { ["Pokemon"] = new Pokemon { Generacion = 1 } });

        private async void Salir_Clicked(object sender, EventArgs e)
        {
            _api.CerrarSesion();
            await Shell.Current.GoToAsync("//login");
        }

        private async void Eliminar_Invoked(object sender, EventArgs e) =>
            await EliminarAsync((sender as BindableObject)?.BindingContext as Pokemon);

        private async void EliminarBoton_Clicked(object sender, EventArgs e) =>
            await EliminarAsync((sender as BindableObject)?.BindingContext as Pokemon);

        private async Task EliminarAsync(Pokemon? p)
        {
            if (p == null) return;
            if (!await DisplayAlert("Eliminar", $"¿Eliminar a {p.Nombre}?", "Sí", "No")) return;
            try
            {
                await _api.EliminarPokemonAsync(p.Id);
                _pokemons.Remove(p);
                _total--;
                txtContador.Text = $"{_pokemons.Count} de {_total} cargados";
            }
            catch (Exception ex) { await DisplayAlert("Error", ex.Message, "OK"); }
        }
    }
}
