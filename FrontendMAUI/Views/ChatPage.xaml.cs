using ClienteApi;

namespace FrontendMAUI.Views
{
    // PANTALLA MCP (MAUI): consultas en lenguaje natural
    public partial class ChatPage : ContentPage
    {
        private readonly ApiCliente _api;

        public ChatPage(ApiCliente api)
        {
            InitializeComponent();
            _api = api;
            Agregar("Chatbot", "¡Hola! Pregúntame sobre la Pokédex.", false);
        }

        private async void Enviar_Clicked(object sender, EventArgs e)
        {
            string pregunta = txtPrompt.Text?.Trim() ?? "";
            if (pregunta.Length == 0) return;
            txtPrompt.Text = "";
            Agregar("Usuario", pregunta, true);
            var pensando = Agregar("Chatbot", "pensando...", false);
            btnEnviar.IsEnabled = false;
            try
            {
                var r = await _api.PreguntarAsync(pregunta);
                panelMensajes.Remove(pensando);
                Agregar($"Chatbot ({r.Enrutador}{(string.IsNullOrEmpty(r.Herramienta) ? "" : " · " + r.Herramienta)})", r.Respuesta, false);
            }
            catch (Exception ex)
            {
                panelMensajes.Remove(pensando);
                Agregar("Error", ex.Message, false);
            }
            finally { btnEnviar.IsEnabled = true; }
        }

        private Border Agregar(string quien, string texto, bool usuario)
        {
            var burbuja = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                Stroke = Colors.Transparent,
                BackgroundColor = Color.FromArgb(usuario ? "#E0E7FF" : "#DCFCE7"),
                Padding = new Thickness(10, 6),
                Margin = new Thickness(usuario ? 0 : 40, 0, usuario ? 40 : 0, 0),
                HorizontalOptions = usuario ? LayoutOptions.Start : LayoutOptions.End,
                Content = new VerticalStackLayout
                {
                    Children =
                    {
                        new Label { Text = quien + ":", FontSize = 11, TextColor = Colors.SlateGray },
                        new Label { Text = texto, FontSize = 14 }
                    }
                }
            };
            panelMensajes.Add(burbuja);
            _ = scroll.ScrollToAsync(burbuja, ScrollToPosition.End, true);
            return burbuja;
        }
    }
}
