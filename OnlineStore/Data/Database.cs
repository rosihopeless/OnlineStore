
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using OnlineStore.Models;

namespace OnlineStore.Data;

public static class Database
{
    private static readonly string DatabasePath =
        Path.Combine(AppContext.BaseDirectory, "store.db");

    private static readonly string ConnectionString =
        $"Data Source={DatabasePath};Foreign Keys=True";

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
            SELECT 'Кроссовки Air',
                   'Повседневные кроссовки', 7990, 12, 1
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Кроссовки Air'
            );

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT 'Кеды Sport',
                   'Лёгкие текстильные кеды', 4590, 20, 2
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Кеды Sport'
            );

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT 'Туфли Classic',
                   'Классические туфли', 6290, 8, 3
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Туфли Classic'
            );

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT 'Стельки Comfort',
                   'Мягкие стельки для обуви', 590, 30, 4
            WHERE NOT EXISTS (
                SELECT 1 FROM products WHERE name = 'Стельки Comfort'
            );

            INSERT INTO products
                (name, description, price, stock_quantity, category_id)
            SELECT 'Крем для обуви',
                   'Средство для ухода за обувью', 450, 25, 4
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

        long count = Convert.ToInt64(checkCommand.ExecuteScalar());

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

    public static void RegisterCustomer(
        string fullName,
        string email,
        string password)
    {
        fullName = fullName.Trim();
        email = email.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Введите имя.");

        if (string.IsNullOrWhiteSpace(email) ||
            !email.Contains('@') ||
            email.StartsWith('@') ||
            email.EndsWith('@'))
        {
            throw new ArgumentException("Введите корректный email.");
        }

        if (password.Length < 8)
            throw new ArgumentException(
                "Пароль должен содержать минимум 8 символов.");

        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO users (full_name, email, password_hash, role)
            VALUES ($name, $email, $passwordHash, 'customer');
            """;

        command.Parameters.AddWithValue("$name", fullName);
        command.Parameters.AddWithValue("$email", email);
        command.Parameters.AddWithValue(
            "$passwordHash",
            HashPassword(password));

        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException(
                "Пользователь с таким email уже существует.");
        }
    }

    public static List<User> GetUsers()
    {
        var users = new List<User>();

        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT user_id, full_name, email, role
            FROM users
            ORDER BY full_name;
            """;

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            users.Add(new User
            {
                UserId = reader.GetInt32(0),
                FullName = reader.GetString(1),
                Email = reader.GetString(2),
                Role = reader.GetString(3)
            });
        }

        return users;
    }

    public static void UpdateUserRole(
        int targetUserId,
        string newRole,
        int actingAdminId)
    {
        if (newRole is not ("customer" or "manager" or "admin"))
            throw new ArgumentException("Недопустимая роль.");

        using var connection = GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        using var adminCheck = connection.CreateCommand();
        adminCheck.Transaction = transaction;
        adminCheck.CommandText = """
            SELECT role
            FROM users
            WHERE user_id = $id;
            """;
        adminCheck.Parameters.AddWithValue("$id", actingAdminId);

        if (adminCheck.ExecuteScalar()?.ToString() != "admin")
            throw new InvalidOperationException(
                "Изменять роли может только администратор.");

        using var currentRoleCommand = connection.CreateCommand();
        currentRoleCommand.Transaction = transaction;
        currentRoleCommand.CommandText = """
            SELECT role
            FROM users
            WHERE user_id = $id;
            """;
        currentRoleCommand.Parameters.AddWithValue("$id", targetUserId);

        object? currentRoleValue = currentRoleCommand.ExecuteScalar();

        if (currentRoleValue is null)
            throw new InvalidOperationException("Пользователь не найден.");

        string currentRole = currentRoleValue.ToString()!;

        if (currentRole == "admin" && newRole != "admin")
        {
            using var countCommand = connection.CreateCommand();
            countCommand.Transaction = transaction;
            countCommand.CommandText =
                "SELECT COUNT(*) FROM users WHERE role = 'admin';";

            long adminCount = Convert.ToInt64(countCommand.ExecuteScalar());

            if (adminCount <= 1)
                throw new InvalidOperationException(
                    "Нельзя понизить роль последнего администратора.");
        }

        using var updateCommand = connection.CreateCommand();
        updateCommand.Transaction = transaction;
        updateCommand.CommandText = """
            UPDATE users
            SET role = $role
            WHERE user_id = $id;
            """;
        updateCommand.Parameters.AddWithValue("$role", newRole);
        updateCommand.Parameters.AddWithValue("$id", targetUserId);
        updateCommand.ExecuteNonQuery();

        transaction.Commit();
    }

    public static void DeleteUser(int targetUserId, int actingAdminId)
    {
        if (targetUserId == actingAdminId)
            throw new InvalidOperationException(
                "Нельзя удалить собственную учётную запись.");

        using var connection = GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        using var adminCheck = connection.CreateCommand();
        adminCheck.Transaction = transaction;
        adminCheck.CommandText = """
            SELECT role
            FROM users
            WHERE user_id = $id;
            """;
        adminCheck.Parameters.AddWithValue("$id", actingAdminId);

        if (adminCheck.ExecuteScalar()?.ToString() != "admin")
            throw new InvalidOperationException(
                "Удалять пользователей может только администратор.");

        using var targetCommand = connection.CreateCommand();
        targetCommand.Transaction = transaction;
        targetCommand.CommandText = """
            SELECT role
            FROM users
            WHERE user_id = $id;
            """;
        targetCommand.Parameters.AddWithValue("$id", targetUserId);

        object? roleValue = targetCommand.ExecuteScalar();

        if (roleValue is null)
            throw new InvalidOperationException("Пользователь не найден.");

        if (roleValue.ToString() == "admin")
        {
            using var countCommand = connection.CreateCommand();
            countCommand.Transaction = transaction;
            countCommand.CommandText =
                "SELECT COUNT(*) FROM users WHERE role = 'admin';";

            long adminCount = Convert.ToInt64(countCommand.ExecuteScalar());

            if (adminCount <= 1)
                throw new InvalidOperationException(
                    "Нельзя удалить последнего администратора.");
        }

        using var deleteOrders = connection.CreateCommand();
        deleteOrders.Transaction = transaction;
        deleteOrders.CommandText = """
            DELETE FROM orders
            WHERE user_id = $id;
            """;
        deleteOrders.Parameters.AddWithValue("$id", targetUserId);
        deleteOrders.ExecuteNonQuery();

        using var deleteUser = connection.CreateCommand();
        deleteUser.Transaction = transaction;
        deleteUser.CommandText = """
            DELETE FROM users
            WHERE user_id = $id;
            """;
        deleteUser.Parameters.AddWithValue("$id", targetUserId);
        deleteUser.ExecuteNonQuery();

        transaction.Commit();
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
            throw new InvalidOperationException(
                "Выбранная категория не найдена.");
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

        long productCount = Convert.ToInt64(checkCommand.ExecuteScalar());

        if (productCount > 0)
            throw new InvalidOperationException(
                "Нельзя удалить категорию, в которой есть товары.");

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
            throw new ArgumentException(
                "Количество товара не может быть отрицательным.");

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

    public static void AddToCart(int userId, int productId, int quantity = 1)
    {
        if (quantity <= 0)
            throw new ArgumentException("Количество должно быть больше нуля.");

        using var connection = GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        using var userCommand = connection.CreateCommand();
        userCommand.Transaction = transaction;
        userCommand.CommandText = """
            SELECT role FROM users WHERE user_id = $userId;
            """;
        userCommand.Parameters.AddWithValue("$userId", userId);

        if (userCommand.ExecuteScalar()?.ToString() != "customer")
            throw new InvalidOperationException(
                "Добавлять товары в корзину могут только покупатели.");

        using var productCommand = connection.CreateCommand();
        productCommand.Transaction = transaction;
        productCommand.CommandText = """
            SELECT stock_quantity
            FROM products
            WHERE product_id = $productId AND is_active = 1;
            """;
        productCommand.Parameters.AddWithValue("$productId", productId);

        object? stockResult = productCommand.ExecuteScalar();

        if (stockResult is null)
            throw new InvalidOperationException("Товар не найден или недоступен.");

        int stock = Convert.ToInt32(stockResult);

        if (stock <= 0)
            throw new InvalidOperationException("Товара нет в наличии.");

        using var cartCommand = connection.CreateCommand();
        cartCommand.Transaction = transaction;
        cartCommand.CommandText = """
            INSERT OR IGNORE INTO carts (user_id) VALUES ($userId);
            """;
        cartCommand.Parameters.AddWithValue("$userId", userId);
        cartCommand.ExecuteNonQuery();

        using var existingCommand = connection.CreateCommand();
        existingCommand.Transaction = transaction;
        existingCommand.CommandText = """
            SELECT ci.quantity
            FROM cart_items ci
            INNER JOIN carts c ON c.cart_id = ci.cart_id
            WHERE c.user_id = $userId AND ci.product_id = $productId;
            """;
        existingCommand.Parameters.AddWithValue("$userId", userId);
        existingCommand.Parameters.AddWithValue("$productId", productId);

        object? existingResult = existingCommand.ExecuteScalar();
        int existingQuantity = existingResult is null
            ? 0
            : Convert.ToInt32(existingResult);

        if (existingQuantity + quantity > stock)
            throw new InvalidOperationException(
                $"На складе доступно только {stock} шт. В корзине уже {existingQuantity} шт.");

        using var itemCommand = connection.CreateCommand();
        itemCommand.Transaction = transaction;
        itemCommand.CommandText = """
            INSERT INTO cart_items (cart_id, product_id, quantity)
            SELECT cart_id, $productId, $quantity
            FROM carts
            WHERE user_id = $userId
            ON CONFLICT(cart_id, product_id)
            DO UPDATE SET quantity = quantity + excluded.quantity;
            """;
        itemCommand.Parameters.AddWithValue("$userId", userId);
        itemCommand.Parameters.AddWithValue("$productId", productId);
        itemCommand.Parameters.AddWithValue("$quantity", quantity);
        itemCommand.ExecuteNonQuery();

        transaction.Commit();
    }

    public static List<(
        int ProductId,
        string Name,
        decimal Price,
        int Quantity,
        int StockQuantity,
        decimal LineTotal)> GetCartItems(int userId)
    {
        var items = new List<(
            int ProductId,
            string Name,
            decimal Price,
            int Quantity,
            int StockQuantity,
            decimal LineTotal)>();

        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                p.product_id,
                p.name,
                p.price,
                ci.quantity,
                p.stock_quantity
            FROM carts c
            INNER JOIN cart_items ci ON ci.cart_id = c.cart_id
            INNER JOIN products p ON p.product_id = ci.product_id
            WHERE c.user_id = $userId
            ORDER BY p.name;
            """;
        command.Parameters.AddWithValue("$userId", userId);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            int productId = reader.GetInt32(0);
            string name = reader.GetString(1);
            decimal price = Convert.ToDecimal(reader.GetValue(2));
            int quantity = reader.GetInt32(3);
            int stock = reader.GetInt32(4);

            items.Add((
                productId,
                name,
                price,
                quantity,
                stock,
                price * quantity));
        }

        return items;
    }

    public static void UpdateCartItemQuantity(
        int userId,
        int productId,
        int quantity)
    {
        if (quantity <= 0)
        {
            RemoveCartItem(userId, productId);
            return;
        }

        using var connection = GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        using var checkCommand = connection.CreateCommand();
        checkCommand.Transaction = transaction;
        checkCommand.CommandText = """
            SELECT p.stock_quantity
            FROM products p
            INNER JOIN cart_items ci ON ci.product_id = p.product_id
            INNER JOIN carts c ON c.cart_id = ci.cart_id
            WHERE c.user_id = $userId
              AND p.product_id = $productId
              AND p.is_active = 1;
            """;
        checkCommand.Parameters.AddWithValue("$userId", userId);
        checkCommand.Parameters.AddWithValue("$productId", productId);

        object? stockResult = checkCommand.ExecuteScalar();

        if (stockResult is null)
            throw new InvalidOperationException(
                "Товар больше недоступен или отсутствует в корзине.");

        int stock = Convert.ToInt32(stockResult);

        if (quantity > stock)
            throw new InvalidOperationException(
                $"На складе доступно только {stock} шт.");

        using var updateCommand = connection.CreateCommand();
        updateCommand.Transaction = transaction;
        updateCommand.CommandText = """
            UPDATE cart_items
            SET quantity = $quantity
            WHERE product_id = $productId
              AND cart_id = (
                  SELECT cart_id FROM carts WHERE user_id = $userId
              );
            """;
        updateCommand.Parameters.AddWithValue("$quantity", quantity);
        updateCommand.Parameters.AddWithValue("$productId", productId);
        updateCommand.Parameters.AddWithValue("$userId", userId);

        if (updateCommand.ExecuteNonQuery() == 0)
            throw new InvalidOperationException(
                "Товар не найден в корзине.");

        transaction.Commit();
    }

    public static void RemoveCartItem(int userId, int productId)
    {
        using var connection = GetConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            DELETE FROM cart_items
            WHERE product_id = $productId
              AND cart_id = (
                  SELECT cart_id FROM carts WHERE user_id = $userId
              );
            """;
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$productId", productId);

        command.ExecuteNonQuery();
    }

    public static int Checkout(int userId, string deliveryAddress)
    {
        deliveryAddress = deliveryAddress.Trim();

        if (string.IsNullOrWhiteSpace(deliveryAddress))
            throw new ArgumentException("Введите адрес доставки.");

        using var connection = GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        using var userCommand = connection.CreateCommand();
        userCommand.Transaction = transaction;
        userCommand.CommandText = """
            SELECT role FROM users WHERE user_id = $userId;
            """;
        userCommand.Parameters.AddWithValue("$userId", userId);

        if (userCommand.ExecuteScalar()?.ToString() != "customer")
            throw new InvalidOperationException(
                "Оформлять заказы могут только покупатели.");

        using var cartCommand = connection.CreateCommand();
        cartCommand.Transaction = transaction;
        cartCommand.CommandText = """
            SELECT cart_id
            FROM carts
            WHERE user_id = $userId;
            """;
        cartCommand.Parameters.AddWithValue("$userId", userId);

        object? cartResult = cartCommand.ExecuteScalar();

        if (cartResult is null)
            throw new InvalidOperationException("Корзина пуста.");

        int cartId = Convert.ToInt32(cartResult);

        using var itemsCommand = connection.CreateCommand();
        itemsCommand.Transaction = transaction;
        itemsCommand.CommandText = """
            SELECT
                ci.product_id,
                ci.quantity,
                p.price,
                p.stock_quantity,
                p.is_active,
                p.name
            FROM cart_items ci
            INNER JOIN products p ON p.product_id = ci.product_id
            WHERE ci.cart_id = $cartId;
            """;
        itemsCommand.Parameters.AddWithValue("$cartId", cartId);

        var items = new List<(
            int ProductId,
            int Quantity,
            decimal Price,
            int Stock,
            int IsActive,
            string Name)>();

        using (var reader = itemsCommand.ExecuteReader())
        {
            while (reader.Read())
            {
                items.Add((
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    Convert.ToDecimal(reader.GetValue(2)),
                    reader.GetInt32(3),
                    reader.GetInt32(4),
                    reader.GetString(5)));
            }
        }

        if (items.Count == 0)
            throw new InvalidOperationException("Корзина пуста.");

        foreach (var item in items)
        {
            if (item.IsActive != 1)
                throw new InvalidOperationException(
                    $"Товар «{item.Name}» больше не продаётся.");

            if (item.Stock < item.Quantity)
                throw new InvalidOperationException(
                    $"Недостаточно товара «{item.Name}». Доступно: {item.Stock} шт.");
        }

        using var statusCommand = connection.CreateCommand();
        statusCommand.Transaction = transaction;
        statusCommand.CommandText = """
            SELECT status_id
            FROM order_statuses
            WHERE name = 'Новый';
            """;

        object? statusResult = statusCommand.ExecuteScalar();

        if (statusResult is null)
            throw new InvalidOperationException(
                "Не найден статус заказа «Новый».");

        int statusId = Convert.ToInt32(statusResult);

        using var orderCommand = connection.CreateCommand();
        orderCommand.Transaction = transaction;
        orderCommand.CommandText = """
            INSERT INTO orders (user_id, status_id, delivery_address)
            VALUES ($userId, $statusId, $address);
            SELECT last_insert_rowid();
            """;
        orderCommand.Parameters.AddWithValue("$userId", userId);
        orderCommand.Parameters.AddWithValue("$statusId", statusId);
        orderCommand.Parameters.AddWithValue("$address", deliveryAddress);

        int orderId = Convert.ToInt32(orderCommand.ExecuteScalar());

        foreach (var item in items)
        {
            using var stockCommand = connection.CreateCommand();
            stockCommand.Transaction = transaction;
            stockCommand.CommandText = """
                UPDATE products
                SET stock_quantity = stock_quantity - $quantity
                WHERE product_id = $productId
                  AND is_active = 1
                  AND stock_quantity >= $quantity;
                """;
            stockCommand.Parameters.AddWithValue("$quantity", item.Quantity);
            stockCommand.Parameters.AddWithValue("$productId", item.ProductId);

            if (stockCommand.ExecuteNonQuery() != 1)
                throw new InvalidOperationException(
                    $"Не удалось зарезервировать товар «{item.Name}». Повторите оформление заказа.");

            using var orderItemCommand = connection.CreateCommand();
            orderItemCommand.Transaction = transaction;
            orderItemCommand.CommandText = """
                INSERT INTO order_items
                    (order_id, product_id, quantity, unit_price)
                VALUES
                    ($orderId, $productId, $quantity, $price);
                """;
            orderItemCommand.Parameters.AddWithValue("$orderId", orderId);
            orderItemCommand.Parameters.AddWithValue("$productId", item.ProductId);
            orderItemCommand.Parameters.AddWithValue("$quantity", item.Quantity);
            orderItemCommand.Parameters.AddWithValue("$price", item.Price);
            orderItemCommand.ExecuteNonQuery();
        }

        using var clearCommand = connection.CreateCommand();
        clearCommand.Transaction = transaction;
        clearCommand.CommandText = """
            DELETE FROM cart_items WHERE cart_id = $cartId;
            """;
        clearCommand.Parameters.AddWithValue("$cartId", cartId);
        clearCommand.ExecuteNonQuery();

        transaction.Commit();

        return orderId;
    }
    public static List<(
    int OrderId,
    string CustomerName,
    string Email,
    string Status,
    string Address,
    string CreatedAt,
    decimal Total)> GetOrders()
{
    var orders = new List<(
        int OrderId,
        string CustomerName,
        string Email,
        string Status,
        string Address,
        string CreatedAt,
        decimal Total)>();

    using var connection = GetConnection();
    connection.Open();

    using var command = connection.CreateCommand();

    command.CommandText = """
        SELECT
            o.order_id,
            u.full_name,
            u.email,
            s.name,
            o.delivery_address,
            o.created_at,
            COALESCE(SUM(oi.quantity * oi.unit_price), 0)
        FROM orders AS o
        INNER JOIN users AS u ON u.user_id = o.user_id
        INNER JOIN order_statuses AS s ON s.status_id = o.status_id
        LEFT JOIN order_items AS oi ON oi.order_id = o.order_id
        GROUP BY
            o.order_id,
            u.full_name,
            u.email,
            s.name,
            o.delivery_address,
            o.created_at
        ORDER BY o.order_id DESC;
        """;

    using var reader = command.ExecuteReader();

    while (reader.Read())
    {
        orders.Add((
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            Convert.ToDecimal(reader.GetValue(6))));
    }

    return orders;
}

public static List<(int StatusId, string Name)> GetOrderStatuses()
{
    var statuses = new List<(int StatusId, string Name)>();

    using var connection = GetConnection();
    connection.Open();

    using var command = connection.CreateCommand();

    command.CommandText = """
        SELECT status_id, name
        FROM order_statuses
        ORDER BY status_id;
        """;

    using var reader = command.ExecuteReader();

    while (reader.Read())
    {
        statuses.Add((
            reader.GetInt32(0),
            reader.GetString(1)));
    }

    return statuses;
}

public static List<(
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal)> GetOrderItems(int orderId)
{
    var items = new List<(
        string ProductName,
        int Quantity,
        decimal UnitPrice,
        decimal LineTotal)>();

    using var connection = GetConnection();
    connection.Open();

    using var command = connection.CreateCommand();

    command.CommandText = """
        SELECT
            p.name,
            oi.quantity,
            oi.unit_price,
            oi.quantity * oi.unit_price
        FROM order_items AS oi
        INNER JOIN products AS p ON p.product_id = oi.product_id
        WHERE oi.order_id = $orderId
        ORDER BY oi.order_item_id;
        """;

    command.Parameters.AddWithValue("$orderId", orderId);

    using var reader = command.ExecuteReader();

    while (reader.Read())
    {
        items.Add((
            reader.GetString(0),
            reader.GetInt32(1),
            Convert.ToDecimal(reader.GetValue(2)),
            Convert.ToDecimal(reader.GetValue(3))));
    }

    return items;
}

public static void UpdateOrderStatus(int orderId, int statusId)
{
    using var connection = GetConnection();
    connection.Open();

    using var command = connection.CreateCommand();

    command.CommandText = """
        UPDATE orders
        SET status_id = $statusId
        WHERE order_id = $orderId
          AND EXISTS (
              SELECT 1
              FROM order_statuses
              WHERE status_id = $statusId
          );
        """;

    command.Parameters.AddWithValue("$orderId", orderId);
    command.Parameters.AddWithValue("$statusId", statusId);

    if (command.ExecuteNonQuery() == 0)
        throw new InvalidOperationException(
            "Заказ не найден или выбранный статус не существует.");
}

}
