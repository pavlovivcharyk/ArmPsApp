using MySql.Data.MySqlClient;
using System.Data;

namespace ArmPsApp
{
    public class Database
    {
        private readonly string connectionString =
            "Server=localhost;Database=arm_sales;User ID=root;Password=Pavlo20088002@;";

        public MySqlConnection GetConnection()
        {
            var conn = new MySqlConnection(connectionString);
            conn.Open();
            return conn;
        }

        // -------------------- LOGIN --------------------
        public async Task<(string Login, string Role, int WorkerId)?> AuthenticateUserAsync(string login, string password)
        {
            using var conn = GetConnection();

            const string sql = @"
                SELECT login, role, IFNULL(worker_id,0) AS worker_id
                FROM users
                WHERE login = @login AND password = @pass
                LIMIT 1;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@login", login);
            cmd.Parameters.AddWithValue("@pass", password);

            using var r = await cmd.ExecuteReaderAsync();
            if (await r.ReadAsync())
            {
                return (
                    r.GetString("login"),
                    r.IsDBNull(r.GetOrdinal("role")) ? "" : r.GetString("role"),
                    r.GetInt32("worker_id")
                );
            }
            return null;
        }

        // -------------------- WORKERS --------------------
        public Task<List<Worker>> GetWorkersAsync(string? search)
            => GetWorkersAsync(search, includeInactive: false);

        public async Task<List<Worker>> GetWorkersAsync(string? search, bool includeInactive)
        {
            using var conn = GetConnection();

            var sql = @"
                SELECT worker_id, name, position, phone, salary, is_active
                FROM workers
                WHERE 1=1 ";

            if (!includeInactive)
                sql += " AND is_active = 1 ";

            if (!string.IsNullOrWhiteSpace(search))
                sql += " AND (name LIKE @q OR position LIKE @q) ";

            sql += " ORDER BY worker_id DESC;";

            using var cmd = new MySqlCommand(sql, conn);
            if (!string.IsNullOrWhiteSpace(search))
                cmd.Parameters.AddWithValue("@q", "%" + search.Trim() + "%");

            using var r = await cmd.ExecuteReaderAsync();
            var list = new List<Worker>();

            while (await r.ReadAsync())
            {
                list.Add(new Worker
                {
                    WorkerId = r.GetInt32("worker_id"),
                    Name = r.GetString("name"),
                    Position = r.IsDBNull(r.GetOrdinal("position")) ? "" : r.GetString("position"),
                    Phone = r.IsDBNull(r.GetOrdinal("phone")) ? "" : r.GetString("phone"),
                    Salary = r.IsDBNull(r.GetOrdinal("salary")) ? 0 : r.GetDecimal("salary"),
                    IsActive = r.IsDBNull(r.GetOrdinal("is_active")) ? true : r.GetInt32("is_active") == 1
                });
            }

            return list;
        }

        public async Task AddWorkerAsync(string name, string position, string phone, decimal salary)
        {
            using var conn = GetConnection();

            const string sql = @"
                INSERT INTO workers (name, position, phone, salary, is_active)
                VALUES (@name, @pos, @phone, @salary, 1);";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@name", name);
            cmd.Parameters.AddWithValue("@pos", string.IsNullOrWhiteSpace(position) ? (object)DBNull.Value : position);
            cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone);
            cmd.Parameters.AddWithValue("@salary", salary);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateWorkerAsync(int workerId, string name, string position, string phone, decimal salary)
        {
            using var conn = GetConnection();

            const string sql = @"
                UPDATE workers
                SET name=@name, position=@pos, phone=@phone, salary=@salary
                WHERE worker_id=@id;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", workerId);
            cmd.Parameters.AddWithValue("@name", name);
            cmd.Parameters.AddWithValue("@pos", string.IsNullOrWhiteSpace(position) ? (object)DBNull.Value : position);
            cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone);
            cmd.Parameters.AddWithValue("@salary", salary);
            await cmd.ExecuteNonQueryAsync();
        }

        // “Звільнити” = is_active = 0
        public async Task FireWorkerAsync(int workerId)
        {
            using var conn = GetConnection();
            const string sql = @"UPDATE workers SET is_active=0 WHERE worker_id=@id;";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", workerId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task RestoreWorkerAsync(int workerId)
        {
            using var conn = GetConnection();
            const string sql = @"UPDATE workers SET is_active=1 WHERE worker_id=@id;";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", workerId);
            await cmd.ExecuteNonQueryAsync();
        }

        // -------------------- SOFTWARE --------------------
        public async Task<List<Software>> GetSoftwareAsync(string? search)
        {
            using var conn = GetConnection();

            var sql = @"
                SELECT software_id, title, category, price, stock, barcode
                FROM software
                WHERE 1=1 ";

            if (!string.IsNullOrWhiteSpace(search))
                sql += " AND (title LIKE @q OR category LIKE @q) ";

            sql += " ORDER BY software_id DESC;";

            using var cmd = new MySqlCommand(sql, conn);
            if (!string.IsNullOrWhiteSpace(search))
                cmd.Parameters.AddWithValue("@q", "%" + search.Trim() + "%");

            using var r = await cmd.ExecuteReaderAsync();
            var list = new List<Software>();

            while (await r.ReadAsync())
            {
                list.Add(new Software
                {
                    SoftwareId = r.GetInt32("software_id"),
                    Title = r.GetString("title"),
                    Category = r.IsDBNull(r.GetOrdinal("category")) ? "" : r.GetString("category"),
                    Price = r.GetDecimal("price"),
                    Stock = r.IsDBNull(r.GetOrdinal("stock")) ? 0 : r.GetInt32("stock"),
                    Barcode = r.IsDBNull(r.GetOrdinal("barcode")) ? "" : r.GetString("barcode")
                });
            }

            return list;
        }

        public async Task AddSoftwareAsync(string title, string category, decimal price, int stock, string barcode)
        {
            using var conn = GetConnection();

            const string sql = @"
                INSERT INTO software (title, category, price, stock, barcode)
                VALUES (@t, @c, @p, @s, @b);";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@t", title);
            cmd.Parameters.AddWithValue("@c", string.IsNullOrWhiteSpace(category) ? (object)DBNull.Value : category);
            cmd.Parameters.AddWithValue("@p", price);
            cmd.Parameters.AddWithValue("@s", stock);
            cmd.Parameters.AddWithValue("@b", string.IsNullOrWhiteSpace(barcode) ? (object)DBNull.Value : barcode);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateSoftwareAsync(int id, string title, string category, decimal price, int stock, string barcode)
        {
            using var conn = GetConnection();

            const string sql = @"
                UPDATE software
                SET title=@t, category=@c, price=@p, stock=@s, barcode=@b
                WHERE software_id=@id;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@t", title);
            cmd.Parameters.AddWithValue("@c", string.IsNullOrWhiteSpace(category) ? (object)DBNull.Value : category);
            cmd.Parameters.AddWithValue("@p", price);
            cmd.Parameters.AddWithValue("@s", stock);
            cmd.Parameters.AddWithValue("@b", string.IsNullOrWhiteSpace(barcode) ? (object)DBNull.Value : barcode);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteSoftwareAsync(int id)
        {
            using var conn = GetConnection();
            const string sql = @"DELETE FROM software WHERE software_id=@id;";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        // -------------------- CUSTOMERS --------------------
        public async Task<List<Customer>> GetCustomersAsync()
        {
            using var conn = GetConnection();

            const string sql = @"
                SELECT customer_id, name, email, phone
                FROM customers
                ORDER BY name;";

            using var cmd = new MySqlCommand(sql, conn);
            using var r = await cmd.ExecuteReaderAsync();

            var list = new List<Customer>();
            while (await r.ReadAsync())
            {
                list.Add(new Customer
                {
                    CustomerId = r.GetInt32("customer_id"),
                    Name = r.GetString("name"),
                    Email = r.IsDBNull(r.GetOrdinal("email")) ? "" : r.GetString("email"),
                    Phone = r.IsDBNull(r.GetOrdinal("phone")) ? "" : r.GetString("phone")
                });
            }

            return list;
        }

        // -------------------- ORDERS LIST --------------------
        public async Task<List<OrderSummary>> GetOrdersAsync()
        {
            using var conn = GetConnection();

            const string sql = @"
                SELECT 
                    o.order_id,
                    o.customer_id,
                    c.name AS customer_name,
                    o.worker_id,
                    o.order_date,
                    o.status,
                    IFNULL(SUM(oi.quantity * oi.price), 0) AS total,
                    IFNULL(p.is_paid, 0) AS is_paid
                FROM orders o
                JOIN customers c ON c.customer_id = o.customer_id
                LEFT JOIN order_items oi ON oi.order_id = o.order_id
                LEFT JOIN payments p ON p.order_id = o.order_id
                GROUP BY o.order_id, o.customer_id, c.name, o.worker_id, o.order_date, o.status, p.is_paid
                ORDER BY o.order_date DESC, o.order_id DESC;";

            using var cmd = new MySqlCommand(sql, conn);
            using var r = await cmd.ExecuteReaderAsync();

            var list = new List<OrderSummary>();
            while (await r.ReadAsync())
            {
                list.Add(new OrderSummary
                {
                    OrderId = r.GetInt32("order_id"),
                    CustomerId = r.GetInt32("customer_id"),
                    CustomerName = r.GetString("customer_name"),
                    WorkerId = r.IsDBNull(r.GetOrdinal("worker_id")) ? 0 : r.GetInt32("worker_id"),
                    OrderDate = r.GetDateTime("order_date"),
                    Status = r.IsDBNull(r.GetOrdinal("status")) ? "" : r.GetString("status"),
                    Total = r.GetDecimal("total"),
                    IsPaid = r.GetInt32("is_paid") == 1
                });
            }

            return list;
        }

        // -------------------- CREATE ORDER (TX) --------------------
        public async Task<int> CreateOrderAsync(
            int customerId,
            int workerId,
            DateTime orderDate,
            string status,
            bool isPaid,
            List<OrderItemDraft> items)
        {
            if (items == null || items.Count == 0)
                throw new Exception("Додай хоча б 1 товар у замовлення.");

            using var conn = GetConnection();
            using var tx = await conn.BeginTransactionAsync();

            try
            {
                // check stock
                foreach (var it in items)
                {
                    const string chkSql = @"SELECT stock FROM software WHERE software_id=@id;";
                    using var chk = new MySqlCommand(chkSql, conn, (MySqlTransaction)tx);
                    chk.Parameters.AddWithValue("@id", it.SoftwareId);

                    var stockObj = await chk.ExecuteScalarAsync();
                    if (stockObj == null) throw new Exception("Товар не знайдений (software_id).");

                    var stock = Convert.ToInt32(stockObj);
                    if (it.Quantity <= 0) throw new Exception("Кількість має бути > 0.");
                    if (stock < it.Quantity)
                        throw new Exception($"Недостатньо на складі для '{it.SoftwareTitle}'. Є: {stock}, треба: {it.Quantity}");
                }

                // insert order
                const string orderSql = @"
                    INSERT INTO orders (customer_id, worker_id, order_date, status)
                    VALUES (@cid, @wid, @date, @status);
                    SELECT LAST_INSERT_ID();";

                using var orderCmd = new MySqlCommand(orderSql, conn, (MySqlTransaction)tx);
                orderCmd.Parameters.AddWithValue("@cid", customerId);
                orderCmd.Parameters.AddWithValue("@wid", workerId);
                orderCmd.Parameters.AddWithValue("@date", orderDate.Date);
                orderCmd.Parameters.AddWithValue("@status", status);

                int orderId = Convert.ToInt32(await orderCmd.ExecuteScalarAsync());

                // items + stock update
                foreach (var it in items)
                {
                    const string itemSql = @"
                        INSERT INTO order_items (order_id, software_id, quantity, price)
                        VALUES (@oid, @sid, @qty, @price);";

                    using var itemCmd = new MySqlCommand(itemSql, conn, (MySqlTransaction)tx);
                    itemCmd.Parameters.AddWithValue("@oid", orderId);
                    itemCmd.Parameters.AddWithValue("@sid", it.SoftwareId);
                    itemCmd.Parameters.AddWithValue("@qty", it.Quantity);
                    itemCmd.Parameters.AddWithValue("@price", it.Price);
                    await itemCmd.ExecuteNonQueryAsync();

                    const string stockSql = @"UPDATE software SET stock = stock - @qty WHERE software_id=@sid;";
                    using var stockCmd = new MySqlCommand(stockSql, conn, (MySqlTransaction)tx);
                    stockCmd.Parameters.AddWithValue("@qty", it.Quantity);
                    stockCmd.Parameters.AddWithValue("@sid", it.SoftwareId);
                    await stockCmd.ExecuteNonQueryAsync();
                }

                // payment (якщо є таблиця payments)
                const string paySql = @"
                    INSERT INTO payments (order_id, is_paid, paid_date)
                    VALUES (@oid, @paid, CASE WHEN @paid = 1 THEN NOW() ELSE NULL END)
                    ON DUPLICATE KEY UPDATE
                        is_paid = VALUES(is_paid),
                        paid_date = VALUES(paid_date);";

                using var payCmd = new MySqlCommand(paySql, conn, (MySqlTransaction)tx);
                payCmd.Parameters.AddWithValue("@oid", orderId);
                payCmd.Parameters.AddWithValue("@paid", isPaid ? 1 : 0);
                await payCmd.ExecuteNonQueryAsync();

                await tx.CommitAsync();
                return orderId;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        public async Task UpdateOrderStatusAsync(int orderId, string status)
        {
            using var conn = GetConnection();
            const string sql = @"UPDATE orders SET status=@s WHERE order_id=@id;";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@s", status);
            cmd.Parameters.AddWithValue("@id", orderId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteOrderAsync(int orderId)
        {
            using var conn = GetConnection();

            // 1) items
            using (var cmd = new MySqlCommand("DELETE FROM order_items WHERE order_id=@id;", conn))
            {
                cmd.Parameters.AddWithValue("@id", orderId);
                await cmd.ExecuteNonQueryAsync();
            }

            // 2) payments
            try
            {
                using var cmd2 = new MySqlCommand("DELETE FROM payments WHERE order_id=@id;", conn);
                cmd2.Parameters.AddWithValue("@id", orderId);
                await cmd2.ExecuteNonQueryAsync();
            }
            catch
            {
                // payments може не бути — ігноруємо
            }

            // 3) order
            using (var cmd3 = new MySqlCommand("DELETE FROM orders WHERE order_id=@id;", conn))
            {
                cmd3.Parameters.AddWithValue("@id", orderId);
                await cmd3.ExecuteNonQueryAsync();
            }
        }
        public async Task TogglePaymentAsync(int orderId)
        {
            using var conn = GetConnection();

            // якщо запису в payments ще нема — створимо як НЕ ОПЛАЧЕНО (0)
            const string ensureSql = @"
        INSERT INTO payments(order_id, is_paid, paid_date)
        VALUES (@id, 0, NULL)
        ON DUPLICATE KEY UPDATE order_id = order_id;";

            using (var ensureCmd = new MySqlCommand(ensureSql, conn))
            {
                ensureCmd.Parameters.AddWithValue("@id", orderId);
                await ensureCmd.ExecuteNonQueryAsync();
            }

            // перемикаємо: 0 -> 1, 1 -> 0
            // paid_date: якщо стало 1 -> NOW(), якщо стало 0 -> NULL
            const string toggleSql = @"
        UPDATE payments
        SET is_paid = CASE WHEN is_paid = 1 THEN 0 ELSE 1 END,
            paid_date = CASE WHEN is_paid = 1 THEN NULL ELSE NOW() END
        WHERE order_id = @id;";

            using var cmd = new MySqlCommand(toggleSql, conn);
            cmd.Parameters.AddWithValue("@id", orderId);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}