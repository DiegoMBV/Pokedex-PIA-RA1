using System.Speech.Synthesis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FrontendWPF.Views
{
    public partial class ChatbotView : UserControl
    {
        // Extra: la respuesta de la IA se puede escuchar por voz (text to speech de Windows)
        private static readonly SpeechSynthesizer _voz = CrearVoz();

        public ChatbotView()
        {
            InitializeComponent();
            AgregarMensaje("Chatbot", "¡Hola! Pregúntame lo que quieras sobre la Pokédex.", false);
            Loaded += (s, e) => txtPrompt.Focus();
        }

        private static SpeechSynthesizer CrearVoz()
        {
            var voz = new SpeechSynthesizer();
            var espanola = voz.GetInstalledVoices().FirstOrDefault(v => v.VoiceInfo.Culture.Name.StartsWith("es"));
            if (espanola != null) voz.SelectVoice(espanola.VoiceInfo.Name);
            return voz;
        }

        private async void Enviar_Click(object sender, RoutedEventArgs e) => await EnviarAsync();

        private async void txtPrompt_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) await EnviarAsync();
        }

        private async Task EnviarAsync()
        {
            string pregunta = txtPrompt.Text.Trim();
            if (pregunta.Length == 0) return;
            txtPrompt.Clear();
            AgregarMensaje("Usuario", pregunta, true);
            var pensando = AgregarMensaje("Chatbot", "pensando...", false);
            btnEnviar.IsEnabled = false;

            try
            {
                var r = await App.Api.PreguntarAsync(pregunta);
                panelMensajes.Children.Remove(pensando);
                string detalle = string.IsNullOrEmpty(r.Herramienta) ? $"enrutador: {r.Enrutador}" : $"enrutador: {r.Enrutador} · herramienta MCP: {r.Herramienta}";
                AgregarMensaje($"Chatbot  ({detalle})", r.Respuesta, false);
                if (chkVoz.IsChecked == true)
                {
                    _voz.SpeakAsyncCancelAll();
                    _voz.SpeakAsync(r.Respuesta);
                }
            }
            catch (Exception ex)
            {
                panelMensajes.Children.Remove(pensando);
                AgregarMensaje("Error", ex.Message, false);
            }
            finally { btnEnviar.IsEnabled = true; txtPrompt.Focus(); }
        }

        // Burbuja de mensaje: la del usuario a la izquierda y la del chatbot a la derecha (como el boceto)
        private Border AgregarMensaje(string quien, string texto, bool esUsuario)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = quien + ":", FontWeight = FontWeights.SemiBold, Foreground = Brushes.SlateGray, FontSize = 12 });
            panel.Children.Add(new TextBlock { Text = texto, TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 2, 0, 0) });

            var burbuja = new Border
            {
                Child = panel,
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(esUsuario ? 0 : 80, 4, esUsuario ? 80 : 0, 4),
                CornerRadius = new CornerRadius(10),
                Background = esUsuario ? new SolidColorBrush(Color.FromRgb(0xE0, 0xE7, 0xFF)) : new SolidColorBrush(Color.FromRgb(0xDC, 0xFC, 0xE7)),
                HorizontalAlignment = esUsuario ? HorizontalAlignment.Left : HorizontalAlignment.Right
            };
            panelMensajes.Children.Add(burbuja);
            scroll.ScrollToEnd();
            return burbuja;
        }
    }
}
