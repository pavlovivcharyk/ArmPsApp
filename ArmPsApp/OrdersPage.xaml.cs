using System.Collections.ObjectModel;
using System.Linq;
using System.Collections.Generic;
namespace ArmPsApp
{
    public partial class OrdersPage : ContentPage
    {
        private readonly Database _db;

        // те, що показуємо на екрані
        private readonly ObservableCollection<OrderSummary> _orders = new();

        // повний список із БД (для фільтра по ID без перезаходу)
        private List<OrderSummary> _allOrders = new();

        public OrdersPage(Database db)
        {
            InitializeComponent();
            _db = db;
            OrdersCollection.ItemsSource = _orders;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            try
            {
                _allOrders = await _db.GetOrdersAsync();

                ApplyFilter(SearchIdEntry?.Text);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Помилка", ex.Message, "OK");
            }
        }

        private void ApplyFilter(string? text)
        {
            _orders.Clear();

            if (string.IsNullOrWhiteSpace(text))
            {
                foreach (var o in _allOrders)
                    _orders.Add(o);
                return;
            }

            var q = text.Trim();

            // фільтр по ID (частковий збіг: ввів "1" -> 1,10,11...)
            var filtered = _allOrders
                .Where(o => o.OrderId.ToString().Contains(q))
                .ToList();

            foreach (var o in filtered)
                _orders.Add(o);
        }

        private void OnSearchIdChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter(e.NewTextValue);
        }

        private async void OnCreateOrderClicked(object sender, EventArgs e)
        {
            try
            {
                // 1) Обрати клієнта
                var customers = await _db.GetCustomersAsync();
                if (customers.Count == 0)
                {
                    await DisplayAlertAsync("Помилка", "Немає клієнтів (таблиця customers порожня).", "OK");
                    return;
                }

                var custOptions = customers.Select(c => $"{c.CustomerId}: {c.Name}").ToArray();
                var chosenCust = await DisplayActionSheetAsync("Оберіть клієнта", "Скасувати", null, custOptions);
                if (string.IsNullOrWhiteSpace(chosenCust) || chosenCust == "Скасувати")
                    return;

                int customerId = int.Parse(chosenCust.Split(':')[0].Trim());

                // 2) WorkerId (поки руками)
                var workerText = await DisplayPromptAsync("Працівник", "Введіть worker_id:", "OK", "Скасувати", keyboard: Keyboard.Numeric);
                if (workerText == null) return;

                if (!int.TryParse(workerText.Trim(), out int workerId) || workerId <= 0)
                {
                    await DisplayAlertAsync("Помилка", "Невірний worker_id.", "OK");
                    return;
                }

                // 3) Статус
                var status = await DisplayActionSheetAsync("Статус", "Скасувати", null, "В обробці", "Виконано", "Скасовано");
                if (string.IsNullOrWhiteSpace(status) || status == "Скасувати") return;

                // 4) Оплата
                var paidPick = await DisplayActionSheetAsync("Оплата", "Скасувати", null, "Оплачено", "Не оплачено");
                if (string.IsNullOrWhiteSpace(paidPick) || paidPick == "Скасувати") return;
                bool isPaid = paidPick == "Оплачено";

                // 5) Додати товари
                // Якщо у тебе нема GetSoftwareForOrdersAsync — заміни на: await _db.GetSoftwareAsync(null);
                var software = await _db.GetSoftwareAsync(null);
                if (software.Count == 0)
                {
                    await DisplayAlertAsync("Помилка", "Немає товарів (таблиця software порожня).", "OK");
                    return;
                }

                var items = new List<OrderItemDraft>();

                while (true)
                {
                    // показуємо перші 30, щоб ActionSheet не був занадто довгий
                    var options = software
                        .Take(30)
                        .Select(s => $"{s.SoftwareId}: {s.Title} | {s.Price} | склад:{s.Stock}")
                        .ToArray();

                    var pick = await DisplayActionSheetAsync("Додати товар (Готово - завершити)", "Готово", null, options);
                    if (string.IsNullOrWhiteSpace(pick) || pick == "Готово")
                        break;

                    int softwareId = int.Parse(pick.Split(':')[0].Trim());
                    var selected = software.First(x => x.SoftwareId == softwareId);

                    var qtyText = await DisplayPromptAsync(
                        "Кількість",
                        $"Введіть кількість для '{selected.Title}' (склад {selected.Stock}):",
                        "OK", "Скасувати",
                        keyboard: Keyboard.Numeric);

                    if (qtyText == null) continue;

                    if (!int.TryParse(qtyText.Trim(), out int qty) || qty <= 0)
                    {
                        await DisplayAlertAsync("Помилка", "Кількість має бути > 0.", "OK");
                        continue;
                    }

                    // якщо товар вже доданий — сумуємо кількість
                    var existing = items.FirstOrDefault(i => i.SoftwareId == selected.SoftwareId);
                    if (existing != null)
                    {
                        existing.Quantity += qty;
                    }
                    else
                    {
                        items.Add(new OrderItemDraft
                        {
                            SoftwareId = selected.SoftwareId,
                            SoftwareTitle = selected.Title,
                            Price = selected.Price,
                            Quantity = qty
                        });
                    }
                }

                if (items.Count == 0)
                {
                    await DisplayAlertAsync("Помилка", "Ти не додав жодного товару.", "OK");
                    return;
                }

                // 6) Створити замовлення
                int newOrderId = await _db.CreateOrderAsync(customerId, workerId, DateTime.Today, status, isPaid, items);

                await DisplayAlertAsync("Готово", $"Замовлення створено. ID: {newOrderId}", "OK");

                // 7) Оновити список
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Помилка", ex.Message, "OK");
            }
        }

        private async void OnChangeStatusClicked(object sender, EventArgs e)
        {
            var order = (sender as Button)?.CommandParameter as OrderSummary;
            if (order == null) return;

            var status = await DisplayActionSheetAsync("Статус", "Скасувати", null, "В обробці", "Виконано", "Скасовано");
            if (string.IsNullOrWhiteSpace(status) || status == "Скасувати") return;

            try
            {
                await _db.UpdateOrderStatusAsync(order.OrderId, status);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Помилка", ex.Message, "OK");
            }
        }

        private async void OnMarkPaidClicked(object sender, EventArgs e)
        {
            var order = (sender as Button)?.CommandParameter as OrderSummary;
            if (order == null) return;

            try
            {
                await _db.TogglePaymentAsync(order.OrderId);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Помилка", ex.Message, "OK");
            }
        }

        private async void OnDeleteOrderClicked(object sender, EventArgs e)
        {
            var order = (sender as Button)?.CommandParameter as OrderSummary;
            if (order == null) return;

            var ok = await DisplayAlertAsync("Підтвердження", $"Видалити замовлення {order.OrderId}?", "Так", "Ні");
            if (!ok) return;

            try
            {
                await _db.DeleteOrderAsync(order.OrderId);

                // без перезаходу: прибираємо з локальних списків
                _allOrders = _allOrders.Where(x => x.OrderId != order.OrderId).ToList();
                ApplyFilter(SearchIdEntry?.Text);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Помилка", ex.Message, "OK");
            }
        }
    }
}