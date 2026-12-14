var builder = DistributedApplication.CreateBuilder(args);

// Облікові дані адміністраторів PostgreSQL і Keycloak — параметри Aspire із секції Parameters конфігурації AppHost
// (сховище секретів, змінні середовища Parameters__<ім'я>, панель Aspire). Логіни за замовчуванням задано в appsettings.json.
// Пароль, якого не задано, Aspire генерує один раз і зберігає; імена паролів збігаються з тими, що Aspire створював сам,
// тож наявні томи відкриваються тими самими паролями. Сервіси читають ці значення лише під час першого створення тому.
var postgresUsername = builder.AddParameter("postgres-username")
    .WithDescription("Ім'я суперкористувача PostgreSQL.");
var postgresPassword = builder.AddParameter("postgres-password", AdminPassword(), secret: true, persist: true)
    .WithDescription("Пароль суперкористувача PostgreSQL.");
var keycloakUsername = builder.AddParameter("keycloak-username")
    .WithDescription("Ім'я адміністратора Keycloak (реалм master, консоль адміністрування).");
var keycloakPassword = builder.AddParameter("keycloak-password", AdminPassword(), secret: true, persist: true)
    .WithDescription("Пароль адміністратора Keycloak.");

var postgres = builder.AddPostgres("postgres", postgresUsername, postgresPassword)
    .WithDataVolume("homebudget-postgres-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin();

var database = postgres.AddDatabase("homebudgetdb");

// Локальний провайдер OpenID Connect. Порт фіксований, бо від нього залежать issuer токенів і адреси повернення клієнта;
// том зберігає облікові записи між запусками, а реалм імпортується лише під час першого старту.
var keycloak = builder.AddKeycloak("keycloak", 8080, keycloakUsername, keycloakPassword)
    .WithDataVolume("homebudget-keycloak-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithRealmImport("./Realms");

var migrations = builder.AddDotnetProject("migrations", "../HomeBudget.MigrationService/HomeBudget.MigrationService.csproj")
    .WithReference(database)
    .WaitFor(database);

var api = builder.AddDotnetProject("api", "../HomeBudget.Api/HomeBudget.Api.csproj")
    .WithReference(database)
    .WithReference(keycloak)
    .WaitFor(keycloak)
    .WaitForCompletion(migrations)
    .WithExternalHttpEndpoints();

// Порт клієнта фіксований: він зареєстрований у Keycloak як адреса повернення після входу й виходу.
builder.AddViteApp("web", "../HomeBudget.Web")
    .WithEndpoint("http", endpoint => endpoint.Port = 5173)
    .WithReference(api)
    .WithReference(keycloak)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();

// Без спецсимволів, щоб пароль без екранування вставлявся в рядки підключення й командний рядок;
// 24 символи з 56 можливих дають понад 128 біт ентропії.
static GenerateParameterDefault AdminPassword() => new() { MinLength = 24, Special = false };
