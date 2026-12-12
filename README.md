# HomeBudget — домашній бюджет

Облік доходів і витрат для домогосподарства з кількома користувачами: хто і коли вніс або змінив запис,
категорії доходів і витрат, підписаний журнал аудиту та постквантове шифрування персональних даних.

| Шар | Технології |
|---|---|
| Мова / платформа | C# / .NET 11 |
| Оркестрація | Aspire 17 (`AppHost` → PostgreSQL + pgAdmin → `migrations` → `api`) |
| БД | PostgreSQL, EF Core 11 + Npgsql, snake_case |
| Архітектура | Clean Architecture (Domain ← Application ← Infrastructure, Api) + CQRS із конвеєром декораторів (без MediatR) |
| Тести | xUnit v3 на Microsoft.Testing.Platform (Domain, Application) |
| Захист даних | ML-KEM-768, ML-DSA-65, SLH-DSA-SHA2-128s (BouncyCastle.Cryptography 2.7) + AES-256-GCM |
| Frontend | React 19 + TypeScript, Vite 8, TanStack Query 5, React Router 8, Recharts 3; Vitest |

## Структура

```
src/
  HomeBudget.AppHost/          Aspire: postgres → migrations → api → web
  HomeBudget.ServiceDefaults/  OpenTelemetry, health checks, resilience
  HomeBudget.Domain/           Сутності, value objects, інваріанти, інтерфейси репозиторіїв (без залежностей)
  HomeBudget.Application/      Шар бізнес-логіки
    Abstractions/              CQRS-контракти, Result/Failure, валідатори, порти (ICurrentUser, IBudgetReadStore, …)
    Behaviors/                 Декоратори конвеєра: журналювання → валідація → unit of work → обробник
    Common/                    Перевірка доступу до домогосподарства, пошук у межах домогосподарства
    Features/<Область>/        Один файл = Command/Query + Validator + Handler
  HomeBudget.Infrastructure/
    Persistence/               DbContext, конфігурації, інтерсептори, репозиторії, Migrations/
    Security/Pqc/              ML-KEM, ML-DSA, SLH-DSA, сховища майстер-ключів
    Security/KeyManagement/    Ключі даних (DEK), key ring, ініціалізатор
    Security/Encryption/       Шифрування полів AES-GCM, blind index (HMAC)
  HomeBudget.MigrationService/ Застосовує міграції й завершується (API чекає на нього)
  HomeBudget.Api/
    Common/                    Endpoints, відображення Result → ProblemDetails, автентифікація, планувальник
    Features/                  Тонкі HTTP-ендпоінти: по одному класу на область
  HomeBudget.Web/              Клієнт React / Vite
    src/api/                   Типи контрактів, HTTP-клієнт (X-User-Id, ProblemDetails → ApiError), ендпоінти
    src/session/               Сесія (запам'ятовані облікові записи), поточне домогосподарство і роль
    src/components/            Каркас із навігацією, UI-примітиви, форма транзакції, графіки, сповіщення
    src/pages/                 Огляд, транзакції, бюджети, регулярні платежі, звіти, категорії, учасники, аудит
    src/lib/                   Форматування (uk-UA), періоди, українські тексти помилок
tests/
  HomeBudget.Domain.Tests/       Інваріанти сутностей, бюджети, розклади регулярних платежів
  HomeBudget.Application.Tests/  Конвеєр, сценарії використання на in-memory фейках, розрахунки звітів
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
    CATEGORY ||--o| BUDGET : "місячний ліміт"
    HOUSEHOLD ||--o{ RECURRING_TRANSACTION : "має"
    CATEGORY ||--o{ RECURRING_TRANSACTION : "класифікує"
    USER ||--o{ RECURRING_TRANSACTION : "автор (owner)"
    RECURRING_TRANSACTION ||--o{ TRANSACTION : "згенерувала"
```

| Сутність | Призначення | Ключові правила |
|---|---|---|
| `User` | Людина, що вносить зміни | Ім'я та e-mail **зашифровані**; унікальність e-mail через HMAC blind index |
| `Household` | Спільний бюджет, агрегат для `HouseholdMember` | Ролі `Owner` / `Member` / `Viewer`; завжди лишається хоча б один власник |
| `Category` | Категорія доходу або витрати | Тип `Income`/`Expense`; один рівень вкладеності; архівується, а не видаляється |
| `Transaction` (абстрактна) | Рух коштів | `Money` (сума > 0, ISO 4217), дата, **зашифрована** нотатка, `RecordedBy`; soft delete |
| `Income` / `Expense` | Дохід / витрата (TPH) | Template Method: кожен тип приймає лише категорію свого типу. `Income.Source`, `Expense.Payee` — зашифровані; `Expense.PaymentMethod` |
| `Budget` | Місячний ліміт витрат категорії | Лише для активної категорії витрат; один бюджет на категорію; поріг попередження 1–100 % (типово 80) |
| `RecurringTransaction` | Шаблон регулярного доходу/витрати | Розклад `Daily/Weekly/Monthly/Yearly` з інтервалом 1–99 і необов'язковою датою завершення; пауза/відновлення; нотатка й контрагент **зашифровані** |
| `AuditEntry` | Хто, що, коли змінив | Old/new значення (зашифровані), підпис **ML-DSA-65**; таблиця лише для додавання (тригер БД) |
| `DataEncryptionKey` | Ключ шифрування даних | Зберігається лише ML-KEM-інкапсуляція + атестація **SLH-DSA** |

Кожна auditable-сутність має `created_at_utc / created_by_id / modified_at_utc / modified_by_id` і токен
конкурентності `xmin`. Ці поля заповнює `AuditingInterceptor` з поточного користувача — викликачі цього не роблять.

## Бізнес-логіка (шар Application)

Кожен сценарій — команда або запит із власним валідатором і обробником. Обробники не зберігають зміни самі:
конвеєр декораторів виконує `журналювання → валідація → unit of work (лише команди) → обробник`, тож команда
або повністю фіксується в одній транзакції БД разом із записами аудиту, або не змінює нічого.
Очікувані відмови повертаються як `Failure` (`Validation`, `NotFound`, `Conflict`, `Forbidden`, `Unauthorized`)
і перетворюються на ProblemDetails; кілька помилок валідації повертаються разом у полі `errors`.

| Область | Ключові правила |
|---|---|
| Доступ | Ролі `Viewer` ⊂ `Member` ⊂ `Owner`. Чужі домогосподарства й об'єкти повертають 404, а не 403 — їх існування не розкривається |
| Транзакції | Дата не раніше 2000-01-01 і не пізніше ніж завтра (заплановане — через регулярні платежі); видалена транзакція відновлюється |
| Категорії | Унікальна назва серед активних; архівація батьківської архівує й підкатегорії; відновлення підкатегорії неможливе, доки архівована батьківська |
| Бюджети | Бюджет батьківської категорії враховує витрати підкатегорій у валюті ліміту. Нова витрата повертає попередження `NearLimit`/`Exceeded`; статус місяця містить лінійний прогноз на кінець місяця |
| Регулярні платежі | Дати рахуються від дати початку (31 січня → 28 лютого → 31 березня, без зсуву). Генерація ідемпотентна (унікальний індекс шаблон + дата). Після паузи пропущені дати не дозаповнюються. Шаблон з архівованою категорією ставиться на паузу. `Member` керує своїми шаблонами, `Owner` — усіма |
| Учасники | Власник додає, змінює роль і видаляє учасників; учасник може вийти сам. Шаблони учасника, що вибув, ставляться на паузу. Завжди лишається хоча б один власник |
| Звіти | Суми різних валют ніколи не додаються. Динаміка по місяцях із нормою заощаджень і накопиченим балансом; структура витрат/доходів із часткою категорій і порівнянням з попереднім періодом такої ж довжини |

Фонова служба `RecurringTransactionsScheduler` у API щогодини (`RecurringTransactions:Interval`) генерує
транзакції за всіма шаблонами, у яких настала дата, від імені системи.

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

Потрібні Docker і Node.js 24+. Aspire піднімає PostgreSQL і pgAdmin, запускає `migrations`, потім `api`,
а після нього — `web` (Vite dev server; адреса API передається через `services__api__*`, запити `/api`
проксуються, тож CORS не потрібен). Адресу клієнта видно на дашборді Aspire.

Окремо від Aspire клієнт можна запустити так (API на `http://localhost:5000`):

```powershell
cd src/HomeBudget.Web; npm install; npm run dev
```

Автентифікація поки що лише для розробки: заголовок `X-User-Id: <guid користувача>`
(`POST /api/users` — анонімний). Поза Development API навмисно не стартує, доки не підключено OIDC/JWT.

### API (коротко)

| Метод | Шлях | Що робить |
|---|---|---|
| POST | `/api/users` | Реєстрація |
| GET | `/api/users/me` | Поточний користувач |
| POST/GET | `/api/households` | Створити / мої домогосподарства |
| PUT | `/api/households/{id}` | Перейменувати (Owner) |
| POST | `/api/households/{id}/leave` | Вийти з домогосподарства |
| GET/POST | `/api/households/{id}/members` | Учасники / додати за e-mail (Owner) |
| PUT/DELETE | `/api/households/{id}/members/{userId}` | Змінити роль / видалити учасника (Owner) |
| POST/GET | `/api/households/{id}/categories` | Створити (Owner) / список (`kind`, `includeArchived`) |
| PUT/DELETE | `/api/households/{id}/categories/{cid}` | Змінити / архівувати разом із підкатегоріями (Owner) |
| POST | `/api/households/{id}/categories/{cid}/restore` | Відновити з архіву (Owner) |
| POST | `/api/households/{id}/incomes`, `/expenses` | Внести дохід / витрату (Member+); витрата повертає `budgetAlert` |
| PUT/DELETE | `/api/households/{id}/transactions/{tid}` | Змінити / soft delete (Member+) |
| POST | `/api/households/{id}/transactions/{tid}/restore` | Відновити видалену (Member+) |
| GET | `/api/households/{id}/transactions` | Список (`from`, `to`, `kind`, `categoryId`, `deleted`, `take`) |
| GET/POST | `/api/households/{id}/budgets` | Стан бюджетів за місяць (`year`, `month`) / створити (Owner) |
| PUT/DELETE | `/api/households/{id}/budgets/{bid}` | Змінити ліміт і поріг / видалити (Owner) |
| GET/POST | `/api/households/{id}/recurring-transactions` | Шаблони з місячним навантаженням / створити (Member+) |
| PUT/DELETE | `/api/households/{id}/recurring-transactions/{rid}` | Змінити / видалити (автор або Owner) |
| POST | `/api/households/{id}/recurring-transactions/{rid}/pause`, `/resume` | Пауза / відновлення |
| POST | `/api/households/{id}/recurring-transactions/process` | Згенерувати належні транзакції зараз |
| GET | `/api/households/{id}/reports/summary?from&to` | Доходи, витрати й баланс за валютами та категоріями |
| GET | `/api/households/{id}/reports/trend?from&to` | Динаміка по місяцях (типово 12, максимум 36) |
| GET | `/api/households/{id}/reports/categories?from&to&kind` | Структура за категоріями з порівнянням з попереднім періодом |
| GET | `/api/households/{id}/audit` | Журнал змін із перевіркою підписів |

## Тести

```powershell
dotnet test --solution HomeBudget.slnx
```

```powershell
cd src/HomeBudget.Web; npm test
```

`global.json` вмикає Microsoft.Testing.Platform для `dotnet test`. Тести Application використовують
in-memory фейки репозиторіїв і справжній `HouseholdAccess`, тому перевіряють і правила доступу.

## Міграції

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/HomeBudget.Infrastructure --startup-project src/HomeBudget.Infrastructure --output-dir Persistence/Migrations
dotnet ef migrations script --project src/HomeBudget.Infrastructure --startup-project src/HomeBudget.Infrastructure
```

`AddBudgetsAndRecurringTransactions` додає таблиці `budgets` і `recurring_transactions` та зв'язок
згенерованих транзакцій із шаблоном.

`InitialCreate` створює схеми `budget` і `security`, усі таблиці, check-констрейнти, частковий унікальний індекс
активного DEK і тригери append-only для `budget.audit_entries`.

## Що далі

* Продакшн-автентифікація (OIDC/JWT) замість `X-User-Id`.
* Ротація DEK (модель уже підтримує кілька ключів: `keyId` у кожному шифротексті).
* Інтеграційні тести з Testcontainers для запитів читання (EF Core + PostgreSQL).
