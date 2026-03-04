namespace ArmPsApp
{
    public partial class App : Application
    {
        private readonly IServiceProvider _services;

        public App(IServiceProvider services)
        {
            InitializeComponent();
            _services = services;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var login = _services.GetRequiredService<LoginPage>();
            return new Window(new NavigationPage(login));
        }
    }
}