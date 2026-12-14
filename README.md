# HomeBudget — домашній бюджет

Облік доходів і витрат для домогосподарства з кількома користувачами: хто і коли вніс або змінив запис,
категорії доходів і витрат, підписаний журнал аудиту та постквантове шифрування персональних даних.

| Шар | Технології |
|---|---|
| Мова / платформа | C# / .NET 11 |
| Оркестрація | Aspire 17 (`AppHost` → PostgreSQL + pgAdmin, Keycloak → `migrations` → `api` → `web`) |
| Автентифікація | OpenID Connect (Keycloak): клієнт — Authorization Code + PKCE (oidc-client-ts), API — JWT Bearer |
| БД | PostgreSQL, EF Core 11 + Npgsql, snake_case |
| Архітектура | Clean Architecture (Domain ← Application ← Infrastructure, Api) + CQRS із конвеєром декораторів (без MediatR) |
| Тести | xUnit v3 на Microsoft.Testing.Platform: Domain, Application, Infrastructure і API (Testcontainers, WebApplicationFactory); покриття в CI |
| Захист даних | ML-KEM-768, ML-DSA-65, SLH-DSA-SHA2-128s (BouncyCastle.Cryptography 2.7) + AES-256-GCM |
| Frontend | React 19 + TypeScript, Vite 8, TanStack Query 5, React Router 8, Recharts 3; PWA, світла й темна теми, адаптивний макет від 375 px |
| Якість клієнта | oxlint із перевірками за типами (oxlint-tsgolint), Vitest + Testing Library + MSW, наскрізні тести Playwright проти Aspire |

## Структура

```
src/
  HomeBudget.AppHost/          Aspire: postgres, keycloak → migrations → api → web; Realms/ — реалм Keycloak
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
    src/api/                   Типи контрактів, HTTP-клієнт (Bearer-токен, ProblemDetails → ApiError), ендпоінти
    src/auth/                  Клієнт OpenID Connect (oidc-client-ts) за інтерфейсом AuthClient
    src/session/               Сесія: токен, профіль із /users/me, поточне домогосподарство і роль
    src/components/            Каркас із навігацією, UI-примітиви, форма транзакції, графіки, сповіщення
    src/pages/                 Огляд, транзакції, бюджети, регулярні платежі, звіти, категорії, учасники, аудит
    src/lib/                   Форматування (uk-UA), періоди, українські тексти помилок
tests/
  HomeBudget.Domain.Tests/          Інваріанти сутностей, грошей і валют, бюджети, розклади регулярних платежів
  HomeBudget.Application.Tests/     Конвеєр, сценарії використання на in-memory фейках, вхід через провайдера, курсор
  HomeBudget.Infrastructure.Tests/  PostgreSQL у контейнері: міграції, шифрування, курсор, звіти, soft delete, аудит
  HomeBudget.Api.Tests/             WebApplicationFactory: JWT, коди відповідей, problem details, Location, OpenAPI
  coverage.settings.xml             Що враховується в покритті коду
scripts/check-coverage.cs           Нижні межі покриття для CI (file-based app)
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

#### Облікові дані адміністраторів

Логін і пароль суперкористувача PostgreSQL і адміністратора Keycloak — параметри Aspire (секція `Parameters`
конфігурації AppHost). На дашборді Aspire вони видні як ресурси-параметри; паролі там приховані.

| Параметр | Що задає | За замовчуванням |
|---|---|---|
| `postgres-username` | Суперкористувач PostgreSQL (з ним підключаються `migrations`, `api`, pgAdmin) | `postgres` (`appsettings.json`) |
| `postgres-password` | Його пароль | генерується під час першого запуску й зберігається |
| `keycloak-username` | Адміністратор Keycloak (реалм `master`, консоль `https://localhost:8080/admin`) | `admin` (`appsettings.json`) |
| `keycloak-password` | Його пароль | генерується під час першого запуску й зберігається |

Задати власні значення можна так:

* **Дашборд Aspire**: ресурс-параметр → поле значення → «Set parameter»; з позначкою «Save to user secrets»
  значення зберігається для наступних запусків. Там само видно згенерований пароль (після підтвердження показу).
* **Змінні середовища** перед запуском AppHost — вони мають перевагу над збереженими значеннями:

  ```powershell
  ${env:Parameters__keycloak-username} = "superadmin"; ${env:Parameters__keycloak-password} = "<пароль>"
  ```

* **Файл сховища Aspire** `%USERPROFILE%\.aspire\secrets\homebudget-apphost-3f8a6c27\Development.json`
  (ключі `Parameters:postgres-password` тощо). `dotnet user-secrets` тут не допоможе: значення зі сховища Aspire
  мають перевагу над ним.

> PostgreSQL і Keycloak читають ці значення лише під час першого створення тому (`homebudget-postgres-data`,
> `homebudget-keycloak-data`). Для вже створеного тому новий пароль треба також змінити в самому сервісі
> (`ALTER ROLE ... PASSWORD` у PostgreSQL, обліковий запис у консолі Keycloak) або видалити том — тоді дані
> й облікові записи створяться заново. Інакше `api` не підключиться до бази з новим паролем.

Окремо від Aspire клієнт можна запустити так (API на `http://localhost:5000`):

```powershell
cd src/HomeBudget.Web; npm install; npm run dev
```

### Автентифікація

Вхід і реєстрація відбуваються в Keycloak (контейнер Aspire, `https://localhost:8080` із сертифікатом розробника .NET, реалм `homebudget`
з `src/HomeBudget.AppHost/Realms/homebudget-realm.json`; облікові записи демо-користувачів — там само).

* Клієнт (`homebudget-web`, публічний) отримує токени за Authorization Code + PKCE, оновлює токен доступу
  refresh-токеном до закінчення строку дії й повторює запит після 401; вихід завершує сесію і в Keycloak.
* API приймає лише токени доступу з issuer реалму, audience `homebudget-api` і чинним підписом. Адресу реалму
  дає Aspire (`services:keycloak`) або `Authentication:Oidc:Authority`; без неї API не стартує.
* Під час першого запиту користувача `LocalUserClaimsTransformation` знаходить локальний запис за `sub`
  або створює його (`SignInExternalUser`); користувача, що існував до Keycloak, прив'язує лише за підтвердженим e-mail.
* Порти Keycloak (8080) і клієнта (5173) фіксовані: від них залежать issuer і адреси повернення.

### API (коротко)

| Метод | Шлях | Що робить |
|---|---|---|
| GET | `/api/users/me` | Поточний користувач (перший запит створює його з токена) |
| POST/GET | `/api/households` | Створити / мої домогосподарства |
| GET/PUT | `/api/households/{id}` | Одне домогосподарство / перейменувати (Owner) |
| POST | `/api/households/{id}/leave` | Вийти з домогосподарства |
| GET/POST | `/api/households/{id}/members` | Учасники / додати за e-mail (Owner) |
| PUT/DELETE | `/api/households/{id}/members/{userId}` | Змінити роль / видалити учасника (Owner) |
| POST/GET | `/api/households/{id}/categories` | Створити (Owner) / список (`kind`, `includeArchived`) |
| GET/PUT/DELETE | `/api/households/{id}/categories/{cid}` | Одна категорія / змінити / архівувати разом із підкатегоріями (Owner) |
| POST | `/api/households/{id}/categories/{cid}/restore` | Відновити з архіву (Owner) |
| POST | `/api/households/{id}/incomes`, `/expenses` | Внести дохід / витрату (Member+); витрата повертає `budgetAlert` |
| GET/PUT/DELETE | `/api/households/{id}/transactions/{tid}` | Одна транзакція / змінити / soft delete (Member+) |
| POST | `/api/households/{id}/transactions/{tid}/restore` | Відновити видалену (Member+) |
| GET | `/api/households/{id}/transactions` | Сторінка (`from`, `to`, `kind`, `categoryId`, `deleted`, `take`, `cursor`) → `items`, `nextCursor`, `totals` за всім фільтром |
| GET/POST | `/api/households/{id}/budgets` | Стан бюджетів за місяць (`year`, `month`) / створити (Owner) |
| GET/PUT/DELETE | `/api/households/{id}/budgets/{bid}` | Один ліміт / змінити ліміт і поріг / видалити (Owner) |
| GET/POST | `/api/households/{id}/recurring-transactions` | Шаблони з місячним навантаженням / створити (Member+) |
| GET/PUT/DELETE | `/api/households/{id}/recurring-transactions/{rid}` | Один шаблон / змінити / видалити (автор або Owner) |
| POST | `/api/households/{id}/recurring-transactions/{rid}/pause`, `/resume` | Пауза / відновлення |
| POST | `/api/households/{id}/recurring-transactions/process` | Згенерувати належні транзакції зараз |
| GET | `/api/households/{id}/reports/summary?from&to` | Доходи, витрати й баланс за валютами та категоріями |
| GET | `/api/households/{id}/reports/trend?from&to` | Динаміка по місяцях (типово 12, максимум 36) |
| GET | `/api/households/{id}/reports/categories?from&to&kind` | Структура за категоріями з порівнянням з попереднім періодом |
| GET | `/api/households/{id}/audit` | Журнал змін із перевіркою підписів |

`201 Created` повертає `Location` на GET створеного ресурсу (іменовані маршрути, `CreatedAtRoute`).
Опис для OpenAPI (`/openapi/v1.json` у Development) має підсумки, типи відповідей і коди problem details.

## Тести

```powershell
dotnet test --solution HomeBudget.slnx
```

```powershell
cd src/HomeBudget.Web; npm run lint; npm test
```

`npm run lint` — oxlint із правилами, що спираються на типи TypeScript (`--type-aware`): зокрема
`no-floating-promises` і `no-misused-promises`; будь-яке попередження в CI — помилка. Компонентні тести рендерять
увесь застосунок із роутером у пам'яті й підробленим API на MSW (`src/test/server.ts`), для кожної сторінки є
основний сценарій і сценарій помилки.

### Наскрізні тести (Playwright)

```powershell
cd src/HomeBudget.Web; npx playwright install chromium; npm run test:e2e
```

Сценарії в `src/HomeBudget.Web/e2e` проходять через справжній API, PostgreSQL і Keycloak:
реєстрація й вхід, створення домогосподарства й категорії, витрата понад ліміт, регулярний платіж
із дозаповненням минулих дат, фільтри в адресі, робота з діалогом лише з клавіатури та екран телефона 375 px.
Якщо AppHost уже запущено, Playwright використовує його; інакше запускає `dotnet run --project src/HomeBudget.AppHost`
сам (потрібен Docker). Кожен прогін реєструє нових тестових користувачів у локальному Keycloak, а кожен тест
працює у власному домогосподарстві. У CI це окремий workflow `e2e.yml` для PR у `main`.

`global.json` вмикає Microsoft.Testing.Platform для `dotnet test`. Тести Application використовують
in-memory фейки репозиторіїв і справжній `HouseholdAccess`, тому перевіряють і правила доступу.
Тести Infrastructure і API запускають PostgreSQL через Testcontainers, тож потрібен Docker; токени в тестах API
підписує тестовий ключ, а перевірка JWT лишається справжньою.

Покриття коду (як у CI, з нижніми межами для Domain 80 % і Application 70 %):

```powershell
dotnet test --solution HomeBudget.slnx -- --coverage --coverage-output-format cobertura --coverage-settings tests/coverage.settings.xml
dotnet run scripts/check-coverage.cs -- TestResults HomeBudget.Domain=80 HomeBudget.Application=70
```

## Клієнт: тема, експорт, PWA

* **Тема.** Перемикач «Тема» в бічній панелі: «Як у системі» (за `prefers-color-scheme`), «Світла», «Темна».
  Кольори задано змінними CSS через `light-dark()`, вибір зберігається в `localStorage` і застосовується до першого рендеру.
* **Експорт CSV.** Кнопка «Експорт CSV» на сторінці транзакцій вивантажує всі операції поточного фільтра (усі сторінки API),
  у форматі для Excel з українською локаллю: роздільник `;`, десяткова кома, UTF-8 з BOM. Значення, що починаються
  з `=`, `+`, `-`, `@`, отримують апостроф, щоб табличний редактор не виконав їх як формулу.
* **PWA.** Маніфест і service worker (`public/sw.js`) працюють лише у збірці для розгортання (`npm run build; npm run preview`).
  Застосунок можна встановити на телефон; без мережі він відкривається й показує останні завантажені дані
  (відповіді `GET /api/*` за стратегією «спершу мережа»), а банер попереджає, що зміни недоступні.
  Збережені відповіді API видаляються під час виходу та коли в браузері входить інший користувач.
* **Телефон.** До 768 px бічна панель стає висувним меню, таблиці транзакцій і регулярних платежів — картками,
  решта таблиць прокручується із закріпленою першою колонкою, діалоги займають увесь екран, цілі дотику — від 44 px.
* **Збій сторінки.** Межа помилок показує повідомлення з кнопкою «Оновити сторінку», навігація лишається доступною.
  Якщо після оновлення застосунку не завантажився фрагмент коду сторінки, сторінка один раз перезавантажується сама
  (повтор не частіше ніж раз на хвилину, щоб не зациклитися).

## Міграції

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/HomeBudget.Infrastructure --startup-project src/HomeBudget.Infrastructure --output-dir Persistence/Migrations
dotnet ef migrations script --project src/HomeBudget.Infrastructure --startup-project src/HomeBudget.Infrastructure
```

`AddUserExternalSubject` додає `users.external_subject` (ідентифікатор облікового запису в Keycloak)
з частковим унікальним індексом.

`AddBudgetsAndRecurringTransactions` додає таблиці `budgets` і `recurring_transactions` та зв'язок
згенерованих транзакцій із шаблоном.

`InitialCreate` створює схеми `budget` і `security`, усі таблиці, check-констрейнти, частковий унікальний індекс
активного DEK і тригери append-only для `budget.audit_entries`.

## Що далі

* Ротація DEK (модель уже підтримує кілька ключів: `keyId` у кожному шифротексті).
