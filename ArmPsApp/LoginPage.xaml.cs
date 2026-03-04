namespace ArmPsApp
{
    public partial class LoginPage : ContentPage
    {
        private readonly Database _db;
        private readonly IServiceProvider _services;
        private readonly AppState _state;

        public LoginPage(Database db, IServiceProvider services, AppState state)
        {
            InitializeComponent();
            _db = db;
            _services = services;
            _state = state;
        }

        private async void OnLoginClicked(object? sender, EventArgs e)
        {
            var login = (LoginEntry.Text ?? "").Trim();
            var pass = (PasswordEntry.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(pass))
            {
                await DisplayAlertAsync("Помилка", "Введи логін і пароль.", "OK");
                return;
            }

            var user = await _db.AuthenticateUserAsync(login, pass);
            if (user == null)
            {
                await DisplayAlertAsync("Помилка", "Невірний логін або пароль.", "OK");
                return;
            }

            _state.Login = user.Value.Login;
            _state.Role = user.Value.Role;
            _state.WorkerId = user.Value.WorkerId;

            var menu = _services.GetRequiredService<MainMenuPage>();
            menu.RefreshUserInfo();

            await Navigation.PushAsync(menu);
        }
    }
}