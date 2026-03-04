using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace ArmPsApp
{
    public partial class WorkersPage : ContentPage
    {
        private readonly Database _db;
        private readonly ObservableCollection<Worker> _workers = new();
        private CancellationTokenSource? _searchCts;

        public WorkersPage(Database db)
        {
            InitializeComponent();
            _db = db;

            // ВАЖЛИВО: тепер ListView
            WorkersList.ItemsSource = _workers;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadAsync(SearchEntry.Text);
        }

        private async Task LoadAsync(string? search)
        {
            try
            {
                var list = await _db.GetWorkersAsync(string.IsNullOrWhiteSpace(search) ? null : search);

                _workers.Clear();
                foreach (var w in list)
                    _workers.Add(w);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Помилка", ex.Message, "OK");
            }
        }

        // Автопошук
        private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
        {
            _searchCts?.Cancel();
            _searchCts = new CancellationTokenSource();
            var token = _searchCts.Token;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(250, token);
                    if (token.IsCancellationRequested) return;

                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        await LoadAsync(SearchEntry.Text);
                    });
                }
                catch (TaskCanceledException) { }
            });
        }

        private async void OnAddClicked(object? sender, EventArgs e)
        {
            var name = await DisplayPromptAsync("Додати працівника", "ПІБ:", "OK", "Скасувати");
            if (string.IsNullOrWhiteSpace(name)) return;

            var pos = await DisplayPromptAsync("Додати працівника", "Посада:", "OK", "Скасувати") ?? "";
            var phone = await DisplayPromptAsync("Додати працівника", "Телефон:", "OK", "Скасувати") ?? "";

            var salaryText = await DisplayPromptAsync("Додати працівника", "Зарплата:", "OK", "Скасувати", keyboard: Keyboard.Numeric);
            if (salaryText == null) return;

            if (!decimal.TryParse(salaryText.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var salary))
            {
                await DisplayAlertAsync("Помилка", "Некоректна зарплата.", "OK");
                return;
            }

            await _db.AddWorkerAsync(name.Trim(), pos.Trim(), phone.Trim(), salary);
            await LoadAsync(SearchEntry.Text);
        }

        private async void OnEditClicked(object? sender, EventArgs e)
        {
            var w = (sender as Microsoft.Maui.Controls.Button)?.CommandParameter as Worker;
            if (w == null) return;

            var name = await DisplayPromptAsync("Редагувати", "ПІБ:", "OK", "Скасувати", initialValue: w.Name);
            if (name == null) return;

            var pos = await DisplayPromptAsync("Редагувати", "Посада:", "OK", "Скасувати", initialValue: w.Position) ?? "";
            var phone = await DisplayPromptAsync("Редагувати", "Телефон:", "OK", "Скасувати", initialValue: w.Phone) ?? "";

            var salaryText = await DisplayPromptAsync("Редагувати", "Зарплата:", "OK", "Скасувати",
                initialValue: w.Salary.ToString(CultureInfo.InvariantCulture), keyboard: Keyboard.Numeric);

            if (salaryText == null) return;

            if (!decimal.TryParse(salaryText.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var salary))
            {
                await DisplayAlertAsync("Помилка", "Некоректна зарплата.", "OK");
                return;
            }

            await _db.UpdateWorkerAsync(w.WorkerId, name.Trim(), pos.Trim(), phone.Trim(), salary);
            await LoadAsync(SearchEntry.Text);
        }

        private async void OnFireClicked(object? sender, EventArgs e)
        {
            var w = (sender as Microsoft.Maui.Controls.Button)?.CommandParameter as Worker;
            if (w == null) return;

            var ok = await DisplayAlertAsync("Підтвердження",
                $"Звільнити працівника:\n{w.Name} ?", "Так", "Ні");
            if (!ok) return;

            await _db.FireWorkerAsync(w.WorkerId);

            // одразу прибираємо зі списку
            var toRemove = _workers.FirstOrDefault(x => x.WorkerId == w.WorkerId);
            if (toRemove != null)
                _workers.Remove(toRemove);
        }
    }
}