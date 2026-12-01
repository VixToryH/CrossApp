# CrossApp

## Предметна область

Бібліотека.

## Основні сутності

- Book — видання.
- BookCopy — конкретний примірник.
- Reader — читач.
- Loan — видача.

## Призначення застосунку

Система призначена для обліку видач примірників книг читачам і повернень.

## Структура проєкту

```text
CrossApp/
├── data/
│   ├── sample.csv
│   └── sample.json
├── src/
│   ├── Cli/
│   │   ├── Cli.csproj
│   │   ├── ConsoleSink.cs
│   │   ├── FileSink.cs
│   │   └── Program.cs
│   │
│   └── Core/
│       ├── Core.csproj
│       ├── Abstractions/
│       ├── Domain/
│       ├── Dto/
│       ├── Events/
│       ├── Import/
│       ├── Services/
│       │   └── LendingService.cs
│       ├── Storage/
│       ├── EnvironmentInfo.cs
│       └── SampleData.cs
│
├── CrossApp.slnx
├── README.md
└── .gitignore
```

- **`src/Core`** (`classlib`) — бібліотека класів із доменною логікою (сутності, інваріанти, сховища, сервіс, події, імпорт) та кодом для отримання інформації про середовище. Підтримує multi-targeting (`net8.0;net10.0`). Не містить `Console` і запису в лог-файли.

- **`src/Cli`** (`console app`) — консольний застосунок (`net10.0`), який залежить від `Core` через `ProjectReference` та відповідає за форматування, відображення даних і обробку подій (консоль, файли логів).

## Запуск

Збірка проєкту:

```powershell
dotnet build
```

Запуск застосунку:

```powershell
dotnet run --project src/Cli
```

Запуск у режимі JSON:

```powershell
dotnet run --project src/Cli -- --json
```

## Публікація

Виконано self-contained публікацію застосунку для двох RID:

- win-x64 — 80 381 152 байти (~80,38 MB)
- linux-x64 — 82 616 665 байтів (~82,62 MB)

Linux-версія більша на 2 235 513 байтів (~2,24 MB).

Також виконано framework-dependent публікацію для win-x64:

- win-x64 — 203 638 байтів (~0,204 MB).

## Порівняння публікацій

| RID | Режим | Розмір | Чи потрібен встановлений runtime |
|---|---|---:|---|
| win-x64 | self-contained | 80 381 152 байти (~80,38 MB) | Ні |
| linux-x64 | self-contained | 82 616 665 байтів (~82,62 MB) | Ні |
| win-x64 | framework-dependent | 203 638 байтів (~0,204 MB) | Так |

Self-contained публікація містить .NET runtime, тому має значно більший розмір. Framework-dependent публікація не містить runtime і потребує встановленої сумісної версії .NET.

## Multi-targeting

Проєкт `Core` підтримує дві цільові версії .NET: `net8.0` та `net10.0`.

У `Core.csproj` використано:

```xml
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>
```

Версія .NET SDK: 10.0.400.

## Залежності між проєктами

`Cli` використовує `Core` через `ProjectReference`.

Напрямок залежності:

```text
Cli → Core
```

`Core` не залежить від `Cli`.

## Запуск опублікованого застосунку

Self-contained версію для Windows було запущено безпосередньо з папки `publish`.

Основний виконуваний файл — `Cli.exe`.

## Доменна модель та інваріанти

### Перелік доменних інваріантів

1. **Обов'язковість текстових ключів:**
   * `Id`, `Isbn` та `Title` для `BookCopy` не можуть бути порожніми або містити лише пробіли (`ArgumentException`).
   * `Id`, `BookCopyId` та `ReaderId` для `Loan` обов'язкові (`ArgumentException`).
2. **Валідація часових меж:**
   * Дата видачі `IssuedOn` та дата повернення `ReturnedOn` не можуть бути в майбутньому (`ArgumentOutOfRangeException`).
   * Дата повернення `ReturnedOn` не може бути раніше дати видачі `IssuedOn` (`ArgumentOutOfRangeException`).
3. **Захист від повторної видачі:**
   * Неможливо видати примірник, який уже має статус виданого (`InvalidOperationException`).
4. **Контроль повернення:**
   * Неможливо повернути примірник, який знаходиться в бібліотеці і не видавався (`InvalidOperationException`).
   * Неможливо закрити видачу, яка вже закрита (`InvalidOperationException`).

## Сховища, події та сповіщення

### Сховища даних (`ILibraryStore`)

* **`InMemoryLibraryStore`** — зберігання даних у пам'яті (`ConcurrentDictionary`).
* **`FileLibraryStore`** — зчитування та збереження стану у JSON-файл на диску.
* **`CachingLibraryStore`** — декоратор для кешування результатів зчитування.
* **`StoreFactory`** — фабрика для зручного створення сховищ.

### Доменні події (`LendingService`)

Сервіс `LendingService` піднімає подію `event EventHandler<LibraryChangedEventArgs>? Changed` строго **після** успішної модифікації стану у сховищі. Подія піднімається в одному приватному методі `OnChanged` через `Changed?.Invoke(this, args)`.

Якщо інваріант сутності або сховище кинули виняток (дублікат id, повторна видача, неіснуючий id), подія не генерується.

Core лише повідомляє, що сталося. Спосіб обробки визначає Cli, тому в `src/Core` немає `Console` і запису у файли логів.

| Операція сервісу | Вид події |
|---|---|
| `AddBook` | `Added` |
| `ChangeBookStatus(..., Issued)` | `Issued` (`DueDate` = +14 днів) |
| `ChangeBookStatus(..., Available)` | `Returned` |

Аргументи події `LibraryChangedEventArgs` містять:

* `BookId` — ідентифікатор книги.
* `Kind` — тип зміни (`Added`, `Issued`, `Returned`).
* `ReaderId` — ідентифікатор читача.
* `DueDate` — граничний термін повернення.
* `At` — точний timestamp події.

### Підписники та механізми логування

1. **Обробники подій у CLI (`Program.cs`):**
   * Локальний метод `OnCatalogChanged` виводить рядок у консоль і дописує його у `logs/app.log`.
   * Лямбда-вираз із замиканням над `changes` рахує кількість подій.
   * Відписка через `-=`: після неї сервіс виконує операції «тихо» (`app.log` не змінюється), а лічильник-лямбда продовжує працювати.
2. **Канали сповіщень (`INotificationSink`), додаткове завдання:**
   * `ConsoleSink` та `FileSink` (реалізації в `Cli`) передаються в конструктор `LendingService` (ручний DI).
   * `FileSink` пише у `logs/sink.log`.
   * Збій одного sink не ламає операцію і не заважає іншим sinks (`try/catch` у `OnChanged`).
3. **Streaming-логування імпорту (`Action<string>`):**
   * Параметр `Action<string>? onSkipped` у `BookCsvImporter.Load` для миттєвого сповіщення про некоректні/пропущені рядки CSV.
4. **Фільтрація:**
   * Метод `Search(Func<BookCopy, bool> predicate)` для пошуку книг за довільними предикатами. Тут потрібне значення у відповідь, тому `Func`, а не подія.

### Подія проти sink

| | Подія (`Changed`) | Sink (`INotificationSink`) |
|---|---|---|
| Підключення | `+=` у Cli | через конструктор сервісу |
| Відписка | `-=` | неможлива, живе разом із сервісом |
| Сервіс знає про одержувачів | ні | так (тримає список) |
| Файл логу | `logs/app.log` | `logs/sink.log` |

### Логи

Каталог `logs` створюється кодом (`Directory.CreateDirectory`), шляхи будуються через `Path.Combine(AppContext.BaseDirectory, "logs", ...)`. Файли лежать поруч зі збіркою: `src/Cli/bin/Debug/net*/logs/`.

### Очікуваний результат сценарію сервісу

```text
Подій отримано: 2     (Added + Issued)
changes = 2           (після відмов події немає)
Подій отримано: 3     (після -=: операція виконана, app.log не змінився, лічильник +1)
```

### Відкладене виконання LINQ (Deferred Execution)

LINQ-запити з операторами `Where` чи `Select` лише формують дерево запиту, а безпосередній обхід джерела відбувається відкладено — під час виклику термінальних методів (`Count()`, `ToList()`). 

У Кроці 3 перший виклик `query.Count()` обходив список `source` і підраховував видані книги на момент виконання. Оскільки запит `query` зберігає посилання на `source`, після додавання елемента через `source.Add(...)` другий виклик `query.Count()` заново виконав обхід оновленої колекції та повернув більше значення. 

Остаточна фіксація результату відбувається за допомогою виклику `.ToList()` (матеріалізація), після чого очищення вихідного списку `source.Clear()` більше не впливає на зафіксований `snapshot.Count`.

### Порівняння LINQ Query Syntax та Method Syntax

У межах додаткового завдання один із звітів (`ByCategory`) було реалізовано у двох синтаксичних формах LINQ:

1. **Method Syntax (Fluent API):**
   ```csharp
   public static IReadOnlyList<GroupSummary> ByCategory(IEnumerable<BookCopy> source) =>
       source.GroupBy(b => b.Status.ToString(), StringComparer.OrdinalIgnoreCase)
             .Select(g => new GroupSummary(g.Key, g.Count(), g.Count()))
             .OrderByDescending(s => s.TotalQuantity)
             .ToList();
   ```
2. **Query Syntax:**
   ```csharp
   public static IReadOnlyList<GroupSummary> ByCategoryQuerySyntax(IEnumerable<BookCopy> source) =>
    (from book in source
     group book by book.Status.ToString() into statusGroup
     select new GroupSummary(
         Key: statusGroup.Key,
         Count: statusGroup.Count(),
         TotalQuantity: statusGroup.Count()
     ) into summary
     orderby summary.TotalQuantity descending
     select summary).ToList();
   ```


### Бенчмарк продуктивності LINQ (`Stopwatch`)

Проведено експериментальне вимірювання швидкодії LINQ-запиту на згенерованій колекції з **100 000 записів** (`BookCopy`).

Запуск вимірювання через CLI:

```powershell
dotnet run --project src/Cli -- report-benchmark
```

## Конфігурація, шляхи, JSON та Secrets 

Застосунок підтримує кросплатформну роботу зі шляхами (через `Path.Combine` та `AppContext.BaseDirectory`), багаторівневу конфігурацію та безпечне зберігання секретів поза Git-репозиторієм.

### Порядок джерел конфігурації (від найнижчого до найвищого пріоритету)
1. `appsettings.json` — базові налаштування (за замовчуванням профіль `Production`).
2. `appsettings.{CROSSAPP_ENVIRONMENT}.json` — налаштування конкретного середовища (за замовчуванням `Development`).
3. `User Secrets` — локальні секрети розробника (`secrets.json` у профілі користувача ОС).
4. Змінні середовища з префіксом `CROSSAPP_` (а також спрощена змінна `CROSSAPP_DATA_PATH`).
5. Аргументи командного рядка (`--Storage:DataPath=...`).

### Профілі середовища
* **`Development`** (`appsettings.Development.json`): використовується за замовчуванням. Рівень логування `Debug`, файл даних `items.dev.json`, термін видачі книг — `7` днів.
* **`Production`** (`appsettings.json`): активується при `CROSSAPP_ENVIRONMENT=Production`. Рівень логування `Warning`, файл даних `items.json`, термін видачі книг — `14` днів.

### Таблиця ключів конфігурації

| Ключ у `appsettings.json` | Змінна середовища | Значення за замовчуванням | Опис |
| :--- | :--- | :--- | :--- |
| `EnvironmentName` | `CROSSAPP_ENVIRONMENT` | `"Development"` | Назва активного профілю середовища |
| `Storage:DataPath` | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` | `"data"` | Каталог збереження JSON-файлу даних |
| `Storage:FileName` | `CROSSAPP_Storage__FileName` | `"items.json"` (`items.dev.json` у Dev) | Ім'я файлу сховища |
| `Logging:MinimumLevel` | `CROSSAPP_Logging__MinimumLevel` | `"Warning"` (`"Debug"` у Dev) | Мінімальний рівень логування |
| `Library:LoanDays` | `CROSSAPP_Library__LoanDays` | `14` (`7` у Dev) | Стандартний термін видачі книги (у днях) |
| `Integration:ApiKey` | `CROSSAPP_Integration__ApiKey` (або `user-secrets`) | *відсутній* | Секретний ключ інтеграції (не комітиться в Git) |

### Налаштування та запуск

#### 1. Ініціалізація локального секрету (`user-secrets`)
```bash
dotnet user-secrets init --project src/Cli
dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli
dotnet user-secrets list --project src/Cli
```

#### 2. Експорт та імпорт колекції в JSON
```bash
# Експорт даних у файл сховища (атомарний запис через .tmp + File.Move)
dotnet run --project src/Cli -- export

# Імпорт та перегляд даних із файлу сховища
dotnet run --project src/Cli -- import
```

#### 3. Перевизначення змінних середовища

**PowerShell (Windows):**
```powershell
$env:CROSSAPP_ENVIRONMENT = "Production"
$env:CROSSAPP_DATA_PATH = "C:\Temp\CrossAppData"
$env:CROSSAPP_Integration__ApiKey = "prod-secret-key-999"
dotnet run --project src/Cli -- export

# Очищення змінних після перевірки
Remove-Item Env:CROSSAPP_ENVIRONMENT, Env:CROSSAPP_DATA_PATH, Env:CROSSAPP_Integration__ApiKey
```

**bash (Linux / macOS):**
```bash
CROSSAPP_ENVIRONMENT=Production \
CROSSAPP_DATA_PATH=/tmp/crossapp_data \
CROSSAPP_Integration__ApiKey=prod-secret-key-999 \
dotnet run --project src/Cli -- export
```

## HTTP API 

Запуск API-сервера на зафіксованому порту `5080` (профіль `Development`):

```bash
dotnet run --project src/Api --urls http://localhost:5080

* Документація OpenAPI: `http://localhost:5080/openapi/v1.json`
* Інтерактивний інтерфейс Scalar UI: `http://localhost:5080/scalar/v1`

### Приклади запитів (Windows PowerShell — `curl.exe`)

```powershell
curl.exe -i http://localhost:5080/api/books
curl.exe -i -X POST http://localhost:5080/api/books -H "Content-Type: application/json" -d '{\"isbn\":\"978-0132350884\",\"title\":\"Clean Code\",\"isIssued\":false}'
curl.exe -i -X PUT http://localhost:5080/api/books/B-1A2B3C -H "Content-Type: application/json" -d '{\"isbn\":\"978-0132350884\",\"title\":\"Clean Code (2nd Edition)\",\"isIssued\":true}'
curl.exe -i -X DELETE http://localhost:5080/api/books/B-1A2B3C
curl.exe -i -X POST http://localhost:5080/api/books -H "Content-Type: application/json" -d '{\"isbn\":\"\",\"title\":\"\",\"isIssued\":false}'

dotnet test


* **Рядок підключення:** налаштовується у `src/Api/appsettings.json` за ключем `ConnectionStrings:AppDb` (за замовчуванням `Data Source=data/app.db`).
* **Створити нову міграцію:**
  `dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api`
* **Застосувати міграції до бази даних:**
  `dotnet ef database update --project src/Infrastructure --startup-project src/Api`
* **Скинути базу даних (видалити всі дані та таблиці):**
  `dotnet ef database drop --force --project src/Infrastructure --startup-project src/Api`
  Після цього виконати `dotnet ef database update ...` для чистого відтворення схеми.