namespace Cropper.Blazor.MAUI.Net11
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new MainPage()) { Title = "Cropper.Blazor.MAUI.Net11" };
        }
    }
}
