using FrontendMAUI.Views;

namespace FrontendMAUI
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            // La pagina de detalle se abre encima de la lista
            Routing.RegisterRoute("detalle", typeof(DetailPage));
        }
    }
}
