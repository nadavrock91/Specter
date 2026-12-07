using Microsoft.Extensions.DependencyInjection;

namespace Specter
{
    public partial class App : Application
    {
        public App()
        {
            Services.AppStrings.Initialize();
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
