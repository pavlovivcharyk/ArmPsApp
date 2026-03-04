namespace ArmPsApp
{
    public partial class MainMenuPage : ContentPage
    {
        private readonly IServiceProvider _services;
        private readonly AppState _state;

        public MainMenuPage(IServiceProvider services, AppState state)
        {
            InitializeComponent();
            _services = services;
            _state = state;
        }

        public void RefreshUserInfo()
        {
            UserInfoLabel.Text = $"Користувач: {_state.Login} | Роль: {_state.Role} | worker_id: {_state.WorkerId}";
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            RefreshUserInfo();
        }

        private async void OnWorkersClicked(object? sender, EventArgs e)
        {
            var page = _services.GetRequiredService<WorkersPage>();
            await Navigation.PushAsync(page);
        }

        private async void OnSoftwareClicked(object? sender, EventArgs e)
        {
            var page = _services.GetRequiredService<SoftwarePage>();
            await Navigation.PushAsync(page);
        }

        private async void OnOrdersClicked(object? sender, EventArgs e)
        {
            var page = _services.GetRequiredService<OrdersPage>();
            await Navigation.PushAsync(page);
        }

        private async void OnLogoutClicked(object? sender, EventArgs e)
        {
            _state.Clear();
            await Navigation.PopToRootAsync();
        }
    }
}