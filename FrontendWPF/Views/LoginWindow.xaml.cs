using System.Windows;
using System.Windows.Input;
using ClienteApi;

namespace FrontendWPF.Views
{
    // Pantalla de inicio de sesion: autentica contra la API y obtiene el token JWT
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            txtPassword.Focus();
        }

        private async void Login_Click(object sender, RoutedEventArgs e) => await Entrar(registro: false);
        private async void Registro_Click(object sender, RoutedEventArgs e) => await Entrar(registro: true);

        private async void txtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) await Entrar(registro: false);
        }

        private async Task Entrar(bool registro)
        {
            txtMensaje.Text = "";
            btnLogin.IsEnabled = btnRegistro.IsEnabled = false;
            Cursor = Cursors.Wait;
            try
            {
                // async/await: la ventana no se congela mientras se espera a la API
                if (registro) await App.Api.RegistrarAsync(txtUsuario.Text.Trim(), txtPassword.Password);
                else await App.Api.LoginAsync(txtUsuario.Text.Trim(), txtPassword.Password);

                new MainWindow().Show();
                Close();
            }
            catch (ApiException ex) { txtMensaje.Text = ex.Message; }
            catch (Exception ex) { txtMensaje.Text = $"No se puede conectar con la API: {ex.Message}"; }
            finally
            {
                btnLogin.IsEnabled = btnRegistro.IsEnabled = true;
                Cursor = null;
            }
        }
    }
}
