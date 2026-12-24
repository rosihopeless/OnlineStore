# OnlineStore

OnlineStore — настольное приложение интернет-магазина обуви на C# и Windows Forms. Данные хранятся в SQLite.

## Запуск

1. Откройте `OnlineStore.slnx` в Visual Studio на Windows с установленным .NET 10 SDK.
2. Соберите и запустите проект `OnlineStore`.
3. При первом запуске приложение создаст файл `store.db` и добавит начальные категории, статусы, демонстрационные товары и тестовые учётные записи.

## Тестовые аккаунты

- Покупатель: `customer@onlinestore.local` / `Customer123!`
- Менеджер: `manager@onlinestore.local` / `Manager123!`
- Администратор: `admin@onlinestore.local` / `Admin123!`

Эти аккаунты предназначены для локальной проверки приложения.

## Основные возможности

- просмотр, поиск, фильтрация и сортировка товаров;
- корзина, изменение количества товаров и оформление заказов;
- вход пользователей с разными ролями;
- добавление и редактирование товаров;
- управление категориями и пользователями для администратора;
- просмотр заказов и изменение их статусов менеджером и администратором.

## База данных

Структура SQLite и код её начальной инициализации находятся в `OnlineStore/Data/Database.cs`. Файл базы `store.db` создаётся при запуске приложения. ER-диаграмма уже подготовлена и находится в `docs/diagram.png`.

![ER-диаграмма базы данных](docs/diagram.png)

В текущей версии таблицы создаются при инициализации базы. Описание преобразования ненормализованной структуры данных в нормализованную приведено в `docs/unnormalized-data.md`, `docs/normalization.md` и `docs/MIGRATIONS.md`.

## Скриншоты приложения

Скриншоты интерфейса размещаются в `docs/screenshots/`. Их имена и назначение указаны в [`docs/SCREENSHOTS.md`](docs/SCREENSHOTS.md).

## Документация

- [`docs/technical-specification.md`](docs/technical-specification.md) — техническое задание;
- [`docs/technology-stack.md`](docs/technology-stack.md) — описание выбранных технологий;
- [`docs/unnormalized-data.md`](docs/unnormalized-data.md) — пример исходных ненормализованных данных;
- [`docs/normalization.md`](docs/normalization.md) — описание нормализации данных;
- [`docs/MIGRATIONS.md`](docs/MIGRATIONS.md) — описание преобразования структуры данных и фактической инициализации SQLite;
- [`docs/TESTING.md`](docs/TESTING.md) — сценарии ручного тестирования;
- [`docs/SCREENSHOTS.md`](docs/SCREENSHOTS.md) — перечень скриншотов приложения;
- `docs/diagrams_src/` — исходники блок-схем в формате Graphviz;
- `docs/authorization.png`, `docs/update_product.png`, `docs/add_to_cart.png` — изображения блок-схем алгоритмов.

