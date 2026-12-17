# Проектирование

## Архитектура

Приложение использует ASP.NET Core MVC и Razor для страниц. Domain содержит правила учёта. Infrastructure реализует хранение через EF Core. Web содержит контроллеры, представления и настройку входа. Приложение работает с SQLite локально и PostgreSQL по строке подключения.

~~~mermaid
flowchart LR
    Visitor[Посетитель] --> Web[ASP.NET Core MVC]
    Employee[Сотрудник] --> Web
    Web --> Domain[Domain]
    Web --> Storage[Infrastructure]
    Storage --> Domain
    Storage --> DB[(SQLite / PostgreSQL)]
~~~

## Модель данных

~~~mermaid
erDiagram
    PRODUCT ||--o{ BATCH : contains
    PRODUCT ||--o{ RESERVATION : requested
    RESERVATION ||--|{ ALLOCATION : holds
    BATCH ||--o{ ALLOCATION : allocated
    RESERVATION ||--o| DISPENSE : records
    PRODUCT {
        int Id PK
        string Name
        string Category
        string Form
        long PriceKopecks
    }
    BATCH {
        int Id PK
        int ProductId FK
        string Series
        date ExpiresOn
        int Quantity
        int Reserved
        long Version
    }
    RESERVATION {
        int Id PK
        int ProductId FK
        int Quantity
        long UnitPriceKopecks
        string Status
        datetime CreatedAtUtc
    }
    ALLOCATION {
        int Id PK
        int ReservationId FK
        int BatchId FK
        int Quantity
    }
    DISPENSE {
        int Id PK
        int ReservationId FK
        datetime DispensedAtUtc
    }
~~~

## Переходы брони

~~~mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Confirmed
    Pending --> Cancelled
    Confirmed --> Cancelled
    Confirmed --> Completed
~~~

Создание выбирает партии по возрастанию срока и проверяет суммарный остаток. Изменения выполняются в транзакции. Версия партии защищает от одновременного изменения остатка. При отмене выделенные количества возвращаются в доступный остаток. При выдаче они списываются со склада и создаётся запись журнала.

