# HomeBudget — домашній бюджет

Облік доходів і витрат для домогосподарства з кількома користувачами: хто і коли вніс або змінив запис,
категорії доходів і витрат, підписаний журнал аудиту та постквантове шифрування персональних даних.

| Шар | Технології |
|---|---|
| Мова / платформа | C# / .NET 11 |
| Оркестрація | Aspire 17 (`AppHost` → PostgreSQL + pgAdmin → `migrations` → `api`) |
| БД | PostgreSQL, EF Core 11 + Npgsql, snake_case |
| Архітектура | Vertical Slice + CQRS (власні `ICommand`/`IQuery`, без MediatR) |
| Захист даних | ML-KEM-768, ML-DSA-65, SLH-DSA-SHA2-128s (BouncyCastle.Cryptography 2.7) + AES-256-GCM |
| Frontend | React / Vite — ще не створено (див. «Що далі») |

## Структура

```
src/
  HomeBudget.AppHost/          Aspire: postgres → migrations → api
  HomeBudget.ServiceDefaults/  OpenTelemetry, health checks, resilience
  HomeBudget.Domain/           Сутності, value objects, інваріанти, інтерфейси репозиторіїв (без залежностей)
  HomeBudget.Infrastructure/
    Persistence/               DbContext, конфігурації, інтерсептори, репозиторії, Migrations/
    Security/Pqc/              ML-KEM, ML-DSA, SLH-DSA, сховища майстер-ключів
    Security/KeyManagement/    Ключі даних (DEK), key ring, ініціалізатор
    Security/Encryption/       Шифрування полів AES-GCM, blind index (HMAC)
  HomeBudget.MigrationService/ Застосовує міграції й завершується (API чекає на нього)
  HomeBudget.Api/
    Common/                    CQRS, Result, endpoints, автентифікація, доступ до домогосподарства
    Features/<Slice>/          Один файл = Command/Query + Handler + Endpoint
```

## Модель сутностей

```mermaid
erDiagram
    USER ||--o{ HOUSEHOLD_MEMBER : "входить до"
    HOUSEHOLD ||--|{ HOUSEHOLD_MEMBER : "має"
    HOUSEHOLD ||--o{ CATEGORY : "має"
    CATEGORY ||--o{ CATEGORY : "підкатегорії (1 рівень)"
    HOUSEHOLD ||--o{ TRANSACTION : "має"
    CATEGORY ||--o{ TRANSACTION : "класифікує"
    USER ||--o{ TRANSACTION : "вніс (recorded_by)"
    TRANSACTION ||--|| INCOME : "TPH kind=Income"
    TRANSACTION ||--|| EXPENSE : "TPH kind=Expense"
    USER ||--o{ AUDIT_ENTRY : "автор змін"
```

| Сутність | Призначення | Ключові правила |
|---|---|---|
| `User` | Людина, що вносить зміни | Ім'я та e-mail **зашифровані**; унікальність e-mail через HMAC blind index |
| `Household` | Спільний бюджет, агрегат для `HouseholdMember` | Ролі `Owner` / `Member` / `Viewer`; завжди лишається хоча б один власник |
| `Category` | Категорія доходу або витрати | Тип `Income`/`Expense`; один рівень вкладеності; архівується, а не видаляється |
| `Transaction` (абстрактна) | Рух коштів | `Money` (сума > 0, ISO 4217), дата, **зашифрована** нотатка, `RecordedBy`; soft delete |
| `Income` / `Expense` | Дохід / витрата (TPH) | Template Method: кожен тип приймає лише категорію свого типу. `Income.Source`, `Expense.Payee` — зашифровані; `Expense.PaymentMethod` |
| `AuditEntry` | Хто, що, коли змінив | Old/new значення (зашифровані), підпис **ML-DSA-65**; таблиця лише для додавання (тригер БД) |
| `DataEncryptionKey` | Ключ шифрування даних | Зберігається лише ML-KEM-інкапсуляція + атестація **SLH-DSA** |

Кожна auditable-сутність має `created_at_utc / created_by_id / modified_at_utc / modified_by_id` і токен
конкурентності `xmin`. Ці поля заповнює `AuditingInterceptor` з поточного користувача — викликачі цього не роблять.

## Захист даних (PQC)

```
Майстер-ключі (IPqcKeyStore)
 ├─ ML-KEM-768 ──► encapsulate ──► secret ──HKDF-SHA256──► DEK (AES-256)  ─► шифрування полів (AES-GCM)
 │                    │                                                   формат: ver | keyId | nonce | tag | ciphertext
 │                    └─► security.data_encryption_keys.encapsulation
 ├─ SLH-DSA-SHA2-128s ─► підпис запису DEK (виявлення підміни таблиці ключів)
 ├─ ML-DSA-65 ─────────► підпис кожного AuditEntry (перевіряється в GET /audit → signatureValid)
 └─ HKDF(ML-KEM seed) ─► HMAC-SHA256 blind index для пошуку за e-mail
```

* Під час старту `DataKeyRingInitializer` перевіряє атестацію SLH-DSA, розгортає всі DEK через ML-KEM
  і тримає їх лише в пам'яті. Якщо активного ключа немає — створює його.
* Шифрування прозоре: у конфігурації EF достатньо `.IsEncrypted()`.
* Чому три алгоритми: ML-KEM — обмін ключами (FIPS 203); ML-DSA — швидкий підпис для великої кількості записів
  аудиту (FIPS 204); SLH-DSA — консервативний хеш-підпис для довгоживучого ключового матеріалу (FIPS 205).
* Суми та дати **не** шифруються, щоб працювали агрегати й індекси.

**Майстер-ключі**

* Development: `Security:Pqc:KeySource = FileSystem` — генеруються в `src/HomeBudget.Api/.keys/` (у `.gitignore`).
* Production: `KeySource = Configuration` і `Security:Pqc:MlKemSeed / MlDsaSeed / SlhDsaPrivateKey` (base64)
  із секрет-сховища. Втрата майстер-ключа ML-KEM = втрата зашифрованих даних.

## Запуск

```powershell
dotnet run --project src/HomeBudget.AppHost
```

Потрібен Docker. Aspire піднімає PostgreSQL і pgAdmin, запускає `migrations`, а потім `api`.

Автентифікація поки що лише для розробки: заголовок `X-User-Id: <guid користувача>`
(`POST /api/users` — анонімний). Поза Development API навмисно не стартує, доки не підключено OIDC/JWT.

### API (коротко)

| Метод | Шлях | Що робить |
|---|---|---|
| POST | `/api/users` | Реєстрація |
| GET | `/api/users/me` | Поточний користувач |
| POST/GET | `/api/households` | Створити / мої домогосподарства |
| POST | `/api/households/{id}/members` | Додати учасника за e-mail (Owner) |
| POST/GET | `/api/households/{id}/categories` | Створити (Owner) / список |
| PUT/DELETE | `/api/households/{id}/categories/{cid}` | Змінити / архівувати (Owner) |
| POST | `/api/households/{id}/incomes`, `/expenses` | Внести дохід / витрату (Member+) |
| PUT/DELETE | `/api/households/{id}/transactions/{tid}` | Змінити / soft delete (Member+) |
| GET | `/api/households/{id}/transactions` | Список (фільтри `from`, `to`, `kind`, `categoryId`) |
| GET | `/api/households/{id}/summary?from&to` | Доходи, витрати й баланс за валютами та категоріями |
| GET | `/api/households/{id}/audit` | Журнал змін із перевіркою підписів |

## Міграції

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/HomeBudget.Infrastructure --startup-project src/HomeBudget.Infrastructure --output-dir Persistence/Migrations
dotnet ef migrations script --project src/HomeBudget.Infrastructure --startup-project src/HomeBudget.Infrastructure
```

`InitialCreate` створює схеми `budget` і `security`, усі таблиці, check-констрейнти, частковий унікальний індекс
активного DEK і тригери append-only для `budget.audit_entries`.

## Що далі

* Frontend на React / Vite (`frontend/`) і підключення до AppHost.
* Продакшн-автентифікація (OIDC/JWT) замість `X-User-Id`.
* Ротація DEK (модель уже підтримує кілька ключів: `keyId` у кожному шифротексті).
* Тести домену та інтеграційні тести з Testcontainers.
