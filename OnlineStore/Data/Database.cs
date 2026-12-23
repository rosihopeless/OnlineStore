using System.Security.Cryptography;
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
        SeedTestUsers();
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

    private const int PasswordIterations = 100_000;

    private static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            PasswordIterations,
            HashAlgorithmName.SHA256,
            32);

        return $"{PasswordIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        string[] parts = storedHash.Split('$');

        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out int iterations))
        {
            return false;
        }

        try
        {
            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] expectedHash = Convert.FromBase64String(parts[2]);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(
                actualHash,
                expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static void SeedTestUsers()
    {
        using var connection = GetConnection();
        connection.Open();

        EnsureTestUser(
            connection,
            "Тестовый покупатель",
            "customer@onlinestore.local",
            "Customer123!",
            "customer");

        EnsureTestUser(
            connection,
            "Тестовый менеджер",
            "manager@onlinestore.local",
            "Manager123!",
            "manager");

        EnsureTestUser(
            connection,
            "Тестовый администратор",
            "admin@onlinestore.local",
            "Admin123!",
            "admin");
    }

    private static void EnsureTestUser(
        SqliteConnection connection,
        string fullName,
        string email,
        string password,
        string role)
    {
        using var checkCommand = connection.CreateCommand();

        checkCommand.CommandText = """
            SELECT COUNT(*)
            FROM users
            WHERE email = $email COLLATE NOCASE;
            """;

        checkCommand.Parameters.AddWithValue("$email", email);

        long count = (long)checkCommand.ExecuteScalar()!;

        if (count > 0)
            return;

        using var insertCommand = connection.CreateCommand();

        insertCommand.CommandText = """
            INSERT INTO users (full_name, email, password_hash, role)
            VALUES ($fullName, $email, $passwordHash, $role);
            """;

        insertCommand.Parameters.AddWithValue("$fullName", fullName);
        insertCommand.Parameters.AddWithValue("$email", email);
        insertCommand.Parameters.AddWithValue(
            "$passwordHash",
            HashPassword(password));
        insertCommand.Parameters.AddWithValue("$role", role);

        insertCommand.ExecuteNonQuery();
    }

    public static User? AuthenticateUser(string email, string password)
    {
        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT user_id, full_name, email, password_hash, role
            FROM users
            WHERE email = $email COLLATE NOCASE
            LIMIT 1;
            """;

        command.Parameters.AddWithValue("$email", email.Trim());

        using var reader = command.ExecuteReader();

        if (!reader.Read())
            return null;

        int userId = reader.GetInt32(0);
        string fullName = reader.GetString(1);
        string userEmail = reader.GetString(2);
        string storedHash = reader.GetString(3);
        string role = reader.GetString(4);

        if (!VerifyPassword(password, storedHash))
            return null;

        return new User
        {
            UserId = userId,
            FullName = fullName,
            Email = userEmail,
            Role = role
        };
    }

    public static void AddProduct(
        string name,
        string description,
        decimal price,
        int stockQuantity,
        string category)
    {
        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT
                $name,
                $description,
                $price,
                $stockQuantity,
                category_id
            FROM categories
            WHERE name = $category;
            """;

        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$description", description.Trim());
        command.Parameters.AddWithValue("$price", price);
        command.Parameters.AddWithValue("$stockQuantity", stockQuantity);
        command.Parameters.AddWithValue("$category", category);

        if (command.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("Выбранная категория не найдена.");
    }

    public static void AddCategory(string name)
    {
        name = name.Trim();

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Введите название категории.");

        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            INSERT INTO categories (name)
            VALUES ($name);
            """;

        command.Parameters.AddWithValue("$name", name);
        command.ExecuteNonQuery();
    }

    public static void DeleteCategory(int categoryId)
    {
        using var connection = GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        using var checkCommand = connection.CreateCommand();
        checkCommand.Transaction = transaction;
        checkCommand.CommandText = """
            SELECT COUNT(*)
            FROM products
            WHERE category_id = $categoryId;
            """;
        checkCommand.Parameters.AddWithValue("$categoryId", categoryId);

        long productCount = (long)checkCommand.ExecuteScalar()!;

        if (productCount > 0)
        {
            throw new InvalidOperationException(
                "Нельзя удалить категорию, в которой есть товары.");
        }

        using var deleteCommand = connection.CreateCommand();
        deleteCommand.Transaction = transaction;
        deleteCommand.CommandText = """
            DELETE FROM categories
            WHERE category_id = $categoryId;
            """;
        deleteCommand.Parameters.AddWithValue("$categoryId", categoryId);

        int deleted = deleteCommand.ExecuteNonQuery();

        if (deleted == 0)
            throw new InvalidOperationException("Категория не найдена.");

        transaction.Commit();
    }

    public static List<(int CategoryId, string Name)> GetCategoryList()
    {
        var categories = new List<(int CategoryId, string Name)>();

        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT category_id, name
            FROM categories
            ORDER BY name;
            """;

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            categories.Add((
                reader.GetInt32(0),
                reader.GetString(1)));
        }

        return categories;
    }
        
public static void UpdateProduct(
    int productId,
    string name,
    string description,
    decimal price,
    int stockQuantity,
    string category)
{
    name = name.Trim();
    description = description.Trim();
    category = category.Trim();

    if (string.IsNullOrWhiteSpace(name))
        throw new ArgumentException("Введите название товара.");

    if (price <= 0)
        throw new ArgumentException("Цена должна быть больше нуля.");

    if (stockQuantity < 0)
        throw new ArgumentException("Количество товара не может быть отрицательным.");

    using var connection = GetConnection();
    connection.Open();

    using var command = connection.CreateCommand();

    command.CommandText = """
        UPDATE products
        SET name = $name,
            description = $description,
            price = $price,
            stock_quantity = $stockQuantity,
            category_id = (
                SELECT category_id
                FROM categories
                WHERE name = $category
            )
        WHERE product_id = $productId
          AND is_active = 1
          AND EXISTS (
              SELECT 1
              FROM categories
              WHERE name = $category
          );
        """;

    command.Parameters.AddWithValue("$productId", productId);
    command.Parameters.AddWithValue("$name", name);
    command.Parameters.AddWithValue("$description", description);
    command.Parameters.AddWithValue("$price", price);
    command.Parameters.AddWithValue("$stockQuantity", stockQuantity);
    command.Parameters.AddWithValue("$category", category);

    if (command.ExecuteNonQuery() == 0)
        throw new InvalidOperationException(
            "Товар не найден или выбранная категория не существует.");
}

public static void DeleteProduct(int productId)
{
    using var connection = GetConnection();
    connection.Open();

    using var command = connection.CreateCommand();

    command.CommandText = """
        UPDATE products
        SET is_active = 0
        WHERE product_id = $productId
          AND is_active = 1;
        """;

    command.Parameters.AddWithValue("$productId", productId);

    if (command.ExecuteNonQuery() == 0)
        throw new InvalidOperationException(
            "Товар не найден или уже удалён.");
}


}
