using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace ArmPsApp
{
    public partial class SoftwarePage : ContentPage
    {
        private readonly Database _db;
        private readonly ObservableCollection<Software> _software = new();
        private CancellationTokenSource? _searchCts;

        public SoftwarePage(Database db)
        {
            InitializeComponent();
            _db = db;
            SoftwareList.ItemsSource = _software;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadAsync(SearchEntry.Text);
        }

        private async Task LoadAsync(string? search)
        {
            var list = await _db.GetSoftwareAsync(
                string.IsNullOrWhiteSpace(search) ? null : search);

            _software.Clear();
            foreach (var s in list)
                _software.Add(s);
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
                catch { }
            });
        }

        private async void OnAddClicked(object? sender, EventArgs e)
        {
            var title = await DisplayPromptAsync("Додати", "Назва:");
            if (string.IsNullOrWhiteSpace(title)) return;

            var category = await DisplayPromptAsync("Додати", "Категорія:") ?? "";
            var priceText = await DisplayPromptAsync("Додати", "Ціна:", keyboard: Keyboard.Numeric);
            var stockText = await DisplayPromptAsync("Додати", "Кількість:", keyboard: Keyboard.Numeric);
            var barcode = await DisplayPromptAsync("Додати", "Штрихкод:") ?? "";

            if (!decimal.TryParse(priceText?.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                return;

            if (!int.TryParse(stockText, out var stock))
                return;

            await _db.AddSoftwareAsync(title, category, price, stock, barcode);
            await LoadAsync(SearchEntry.Text);
        }

        private async void OnEditClicked(object? sender, EventArgs e)
        {
            var s = (sender as Microsoft.Maui.Controls.Button)?.CommandParameter as Software;
            if (s == null) return;

            var title = await DisplayPromptAsync("Редагувати", "Назва:", initialValue: s.Title);
            if (title == null) return;

            var category = await DisplayPromptAsync("Редагувати", "Категорія:", initialValue: s.Category) ?? "";
            var priceText = await DisplayPromptAsync("Редагувати", "Ціна:",
                initialValue: s.Price.ToString(CultureInfo.InvariantCulture),
                keyboard: Keyboard.Numeric);

            var stockText = await DisplayPromptAsync("Редагувати", "Кількість:",
                initialValue: s.Stock.ToString(),
                keyboard: Keyboard.Numeric);

            var barcode = await DisplayPromptAsync("Редагувати", "Штрихкод:", initialValue: s.Barcode) ?? "";

            if (!decimal.TryParse(priceText?.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                return;

            if (!int.TryParse(stockText, out var stock))
                return;

            await _db.UpdateSoftwareAsync(s.SoftwareId, title, category, price, stock, barcode);
            await LoadAsync(SearchEntry.Text);
        }

        private async void OnDeleteClicked(object? sender, EventArgs e)
        {
            var s = (sender as Microsoft.Maui.Controls.Button)?.CommandParameter as Software;
            if (s == null) return;

            var ok = await DisplayAlertAsync("Підтвердження",
                $"Видалити товар:\n{s.Title} ?", "Так", "Ні");

            if (!ok) return;

            await _db.DeleteSoftwareAsync(s.SoftwareId);

            var remove = _software.FirstOrDefault(x => x.SoftwareId == s.SoftwareId);
            if (remove != null)
                _software.Remove(remove);
        }
    }
}