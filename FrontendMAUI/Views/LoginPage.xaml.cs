using ClienteApi;

namespace FrontendMAUI.Views
{
    public partial class LoginPage : ContentPage
    {
        private readonly ApiCliente _api;

        public LoginPage(ApiCliente api)
        {
            InitializeComponent();
            _api = api;
        }

        private async void Login_Clicked(object sender, EventArgs e) => await Entrar(false);
        private async void Registro_Clicked(object sender, EventArgs e) => await Entrar(true);

        private async Task Entrar(bool registro)
        {
            txtMensaje.Text = "";
            cargando.IsRunning = true;
            btnLogin.IsEnabled = btnRegistro.IsEnabled = false;
            try
            {
                if (registro) await _api.RegistrarAsync(txtUsuario.Text?.Trim() ?? "", txtPassword.Text ?? "");
                else await _api.LoginAsync(txtUsuario.Text?.Trim() ?? "", txtPassword.Text ?? "");
                await Shell.Current.GoToAsync("//master");
            }
            catch (Exception ex) { txtMensaje.Text = ex.Message; }
            finally
            {
                cargando.IsRunning = false;
                btnLogin.IsEnabled = btnRegistro.IsEnabled = true;
            }
        }
    }
}
