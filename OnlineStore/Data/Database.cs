using Microsoft.Data.Sqlite;
using OnlineStore.Models;

namespace OnlineStore.Data;

public static class Database
{
    private static readonly string DatabasePath =
        Path.Combine(AppContext.BaseDirectory, "store.db");

    private static readonly string ConnectionString =
        $"Data Source={DatabasePath}";

    public static SqliteConnection GetConnection()
    {
        return new SqliteConnection(ConnectionString);
    }

    public static void Initialize()
    {
        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS users (
                user_id INTEGER PRIMARY KEY AUTOINCREMENT,
                full_name TEXT NOT NULL,
                email TEXT NOT NULL UNIQUE,
                password_hash TEXT NOT NULL,
                role TEXT NOT NULL DEFAULT 'customer'
                    CHECK (role IN ('customer', 'manager', 'admin'))
            );

            CREATE TABLE IF NOT EXISTS categories (
                category_id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS products (
                product_id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                description TEXT NOT NULL DEFAULT '',
                price NUMERIC NOT NULL CHECK (price >= 0),
                stock_quantity INTEGER NOT NULL DEFAULT 0
                    CHECK (stock_quantity >= 0),
                category_id INTEGER NOT NULL
                    REFERENCES categories(category_id),
                is_active INTEGER NOT NULL DEFAULT 1
                    CHECK (is_active IN (0, 1))
            );

            CREATE TABLE IF NOT EXISTS carts (
                cart_id INTEGER PRIMARY KEY AUTOINCREMENT,
                user_id INTEGER NOT NULL UNIQUE
                    REFERENCES users(user_id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS cart_items (
                cart_item_id INTEGER PRIMARY KEY AUTOINCREMENT,
                cart_id INTEGER NOT NULL
                    REFERENCES carts(cart_id) ON DELETE CASCADE,
                product_id INTEGER NOT NULL
                    REFERENCES products(product_id),
                quantity INTEGER NOT NULL CHECK (quantity > 0),
                UNIQUE (cart_id, product_id)
            );

            CREATE TABLE IF NOT EXISTS order_statuses (
                status_id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS orders (
                order_id INTEGER PRIMARY KEY AUTOINCREMENT,
                user_id INTEGER NOT NULL REFERENCES users(user_id),
                status_id INTEGER NOT NULL
                    REFERENCES order_statuses(status_id),
                delivery_address TEXT NOT NULL,
                created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS order_items (
                order_item_id INTEGER PRIMARY KEY AUTOINCREMENT,
                order_id INTEGER NOT NULL
                    REFERENCES orders(order_id) ON DELETE CASCADE,
                product_id INTEGER NOT NULL REFERENCES products(product_id),
                quantity INTEGER NOT NULL CHECK (quantity > 0),
                unit_price NUMERIC NOT NULL CHECK (unit_price >= 0)
            );

            CREATE TABLE IF NOT EXISTS payments (
                payment_id INTEGER PRIMARY KEY AUTOINCREMENT,
                order_id INTEGER NOT NULL
                    REFERENCES orders(order_id) ON DELETE CASCADE,
                method TEXT NOT NULL,
                amount NUMERIC NOT NULL CHECK (amount >= 0),
                payment_status TEXT NOT NULL DEFAULT 'pending'
            );

            INSERT OR IGNORE INTO categories (category_id, name)
            VALUES
                (1, 'Кроссовки'),
                (2, 'Кеды'),
                (3, 'Туфли'),
                (4, 'Аксессуары');

            INSERT OR IGNORE INTO order_statuses (status_id, name)
            VALUES
                (1, 'Новый'),
                (2, 'В обработке'),
                (3, 'Отправлен'),
                (4, 'Доставлен'),
                (5, 'Отменён');

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT
                'Кроссовки Air',
                'Повседневные кроссовки',
                7990,
                12,
                1
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Кроссовки Air'
            );

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT
                'Кеды Sport',
                'Лёгкие текстильные кеды',
                4590,
                20,
                2
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Кеды Sport'
            );

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT
                'Туфли Classic',
                'Классические туфли',
                6290,
                8,
                3
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Туфли Classic'
            );

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT
                'Стельки Comfort',
                'Мягкие стельки для обуви',
                590,
                30,
                4
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Стельки Comfort'
            );

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT
                'Крем для обуви',
                'Средство для ухода за обувью',
                450,
                25,
                4
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Крем для обуви'
            );
            """;

        command.ExecuteNonQuery();
    }

    public static List<Product> GetProducts()
    {
        var products = new List<Product>();

        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT
                p.product_id,
                p.name,
                p.description,
                p.price,
                p.stock_quantity,
                c.name AS category
            FROM products AS p
            INNER JOIN categories AS c
                ON c.category_id = p.category_id
            WHERE p.is_active = 1
            ORDER BY p.product_id;
            """;

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            products.Add(new Product
            {
                ProductId = reader.GetInt32(0),
                Name = reader.GetString(1),
                Description = reader.GetString(2),
                Price = Convert.ToDecimal(reader.GetValue(3)),
                StockQuantity = reader.GetInt32(4),
                Category = reader.GetString(5)
            });
        }

        return products;
    }

    public static List<string> GetCategories()
    {
        var categories = new List<string>();

        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT name
            FROM categories
            ORDER BY name;
            """;

        using var reader = command.ExecuteReader();

        while (reader.Read())
            categories.Add(reader.GetString(0));

        return categories;
    }

}
