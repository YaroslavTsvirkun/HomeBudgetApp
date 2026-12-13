using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace HomeBudget.Api.Tests;

public sealed class AuthenticationTests(ApiFactory factory)
{
    [Fact]
    public async Task RequestWithoutTokenIsRejected()
    {
        var response = await factory.CreateClient().Get("/api/households");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
    }

    public static TheoryData<string> InvalidTokens => new()
    {
        "wrong-signature",
        "wrong-audience",
        "expired",
        "not-a-jwt",
    };

    [Theory]
    [MemberData(nameof(InvalidTokens))]
    public async Task InvalidTokenIsRejected(string kind)
    {
        var account = TestAccount.Create("Олена");
        var token = kind switch
        {
            "wrong-signature" => ApiFactory.Token(account, key: new SymmetricSecurityKey(Encoding.UTF8.GetBytes("another-key-that-is-long-enough-0123456789"))),
            "wrong-audience" => ApiFactory.Token(account, audience: "another-api"),
            "expired" => ApiFactory.Token(account, expires: DateTime.UtcNow.AddMinutes(-6)),
            _ => "abc.def.ghi",
        };
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.Get("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task FirstRequestCreatesTheLocalUserFromTheToken()
    {
        var account = TestAccount.Create("Олена Демо");
        var client = factory.ClientFor(account);

        var first = await (await client.Get("/api/users/me")).ReadJsonAsync();
        var second = await (await client.Get("/api/users/me")).ReadJsonAsync();

        Assert.Equal("Олена Демо", first.GetProperty("displayName").GetString());
        Assert.Equal(account.Email, first.GetProperty("email").GetString());
        Assert.Equal(first.GetProperty("id").GetGuid(), second.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task RegistrationByIdIsGone()
    {
        var response = await factory.CreateClient().PostJsonAsync("/api/users", new { displayName = "Хтось", email = "x@example.test" });

        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotFound);
    }
}

public sealed class ResourceTests(ApiFactory factory)
{
    [Fact]
    public async Task CreatedResourcesPointToTheirOwnAddresses()
    {
        var client = factory.ClientFor(TestAccount.Create("Олена"));

        var household = await client.CreateAsync("/api/households", new { name = "Сім'я", baseCurrency = "UAH" });
        var h = household.AbsolutePath;
        var category = await client.CreateAsync($"{h}/categories", new { name = "Продукти", kind = "Expense" });
        var categoryId = (await (await client.Get(category)).ReadJsonAsync()).GetProperty("id").GetGuid();
        var expense = await client.CreateAsync($"{h}/expenses", new { categoryId, amount = 125.5m, occurredOn = Today, paymentMethod = "Card", payee = "Сільпо" });
        var budget = await client.CreateAsync($"{h}/budgets", new { categoryId, limit = 8000m });
        var recurring = await client.CreateAsync($"{h}/recurring-transactions",
            new { categoryId, amount = 300m, frequency = "Monthly", startsOn = Today, paymentMethod = "Card" });

        Assert.Matches(@"^/api/households/[0-9a-f-]{36}$", h);
        Assert.Equal("Сім'я", (await (await client.Get(household)).ReadJsonAsync()).GetProperty("name").GetString());
        Assert.Equal("Сільпо", (await (await client.Get(expense)).ReadJsonAsync()).GetProperty("counterparty").GetString());
        Assert.Equal(8000m, (await (await client.Get(budget)).ReadJsonAsync()).GetProperty("limit").GetDecimal());
        Assert.Equal("Продукти", (await (await client.Get(recurring)).ReadJsonAsync()).GetProperty("categoryName").GetString());
        Assert.StartsWith($"{h}/transactions/", expense.AbsolutePath, StringComparison.Ordinal);
        Assert.StartsWith($"{h}/budgets/", budget.AbsolutePath, StringComparison.Ordinal);
        Assert.StartsWith($"{h}/recurring-transactions/", recurring.AbsolutePath, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvalidInputIsReportedAsProblemDetails()
    {
        var client = factory.ClientFor(TestAccount.Create("Олена"));

        var response = await client.PostJsonAsync("/api/households", new { name = "", baseCurrency = "гривня" });
        var problem = await response.ReadJsonAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        var codes = problem.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("code").GetString()).ToList();
        Assert.Contains("household.name.invalid", codes);
        Assert.Contains("currency.invalid", codes);
    }

    [Fact]
    public async Task ViewerIsForbiddenAndOutsiderDoesNotSeeTheHousehold()
    {
        var owner = factory.ClientFor(TestAccount.Create("Власниця"));
        var viewerAccount = TestAccount.Create("Глядач");
        var viewer = factory.ClientFor(viewerAccount);
        var outsider = factory.ClientFor(TestAccount.Create("Сторонній"));
        await viewer.Get("/api/users/me");
        await outsider.Get("/api/users/me");
        var h = (await owner.CreateAsync("/api/households", new { name = "Сім'я", baseCurrency = "UAH" })).AbsolutePath;
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostJsonAsync($"{h}/members", new { email = viewerAccount.Email, role = "Viewer" })).StatusCode);

        var forbidden = await viewer.PostJsonAsync($"{h}/categories", new { name = "Кафе", kind = "Expense" });
        var readable = await viewer.Get($"{h}/categories");
        var hidden = await outsider.Get($"{h}/categories");

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal("application/problem+json", forbidden.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.OK, readable.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        Assert.Equal("household.not_found", (await hidden.ReadJsonAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task TransactionsArePagedByCursorWithTotalsOfTheWholePeriod()
    {
        var client = factory.ClientFor(TestAccount.Create("Олена"));
        var h = (await client.CreateAsync("/api/households", new { name = "Сім'я", baseCurrency = "UAH" })).AbsolutePath;
        var category = await client.CreateAsync($"{h}/categories", new { name = "Продукти", kind = "Expense" });
        var categoryId = (await (await client.Get(category)).ReadJsonAsync()).GetProperty("id").GetGuid();
        for (var i = 1; i <= 5; i++)
        {
            await client.CreateAsync($"{h}/expenses", new { categoryId, amount = 10m * i, occurredOn = Today, paymentMethod = "Cash" });
        }

        var first = await (await client.Get($"{h}/transactions?take=2")).ReadJsonAsync();
        var cursor = first.GetProperty("nextCursor").GetString();
        var second = await (await client.Get($"{h}/transactions?take=2&cursor={cursor}")).ReadJsonAsync();
        var broken = await client.Get($"{h}/transactions?cursor=broken!");

        Assert.Equal(2, first.GetProperty("items").GetArrayLength());
        Assert.Equal(150m, first.GetProperty("totals")[0].GetProperty("expenses").GetDecimal());
        Assert.Equal(5, first.GetProperty("totals")[0].GetProperty("count").GetInt32());
        Assert.NotEqual(first.GetProperty("items")[0].GetProperty("id").GetGuid(), second.GetProperty("items")[0].GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.BadRequest, broken.StatusCode);
        Assert.Contains("transactions.cursor.invalid", await broken.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenApiDescribesSummariesResponsesAndRouteOfSingleResources()
    {
        var document = await (await factory.CreateClient().Get("/openapi/v1.json")).ReadJsonAsync();

        var paths = document.GetProperty("paths");
        var getTransaction = paths.GetProperty("/api/households/{householdId}/transactions/{transactionId}").GetProperty("get");
        Assert.Equal("Одна транзакція", getTransaction.GetProperty("summary").GetString());
        var responses = getTransaction.GetProperty("responses");
        Assert.True(responses.TryGetProperty("200", out _));
        Assert.True(responses.TryGetProperty("401", out _));
        Assert.True(responses.TryGetProperty("404", out _));
        Assert.True(paths.GetProperty("/api/households/{householdId}/categories").GetProperty("post").GetProperty("responses").TryGetProperty("201", out _));
    }

    private static string Today => DateOnly.FromDateTime(DateTime.UtcNow).ToString("O", System.Globalization.CultureInfo.InvariantCulture);
}
