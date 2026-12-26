using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Tokseed.Tests;

public sealed class CatalogTests : IDisposable
{
    private const string AdminEmail = "test-admin@example.test";
    private const string AdminPassword = "ExampleAdmin123";
    private readonly string directory = Directory.CreateTempSubdirectory("tokseed-tests-").FullName;

    private WebApplicationFactory<Program> CreateApp() => new WebApplicationFactory<Program>()
        .WithWebHostBuilder(host => host.UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:Catalog", $"Data Source={Path.Combine(directory, "test.db")};Pooling=False;Foreign Keys=True")
            .UseSetting("Admin:Email", AdminEmail).UseSetting("Admin:Password", AdminPassword));

    [Fact]
    public async Task CategoriesAndProductsSupportCrudAndRestrictCategoryDeletion()
    {
        await using var app = CreateApp();
        using var client = await OpenClient(app);
        var category = await Create(client, "/api/categories", new { name = "Clothing", description = "Vintage" });
        var product = await Create(client, "/api/products", Product("Jacket", 85.99m, category));

        Assert.Equal("Clothing", (await Read(client, $"/api/categories/{category}")).GetProperty("name").GetString());
        Assert.Single((await Read(client, "/api/categories")).EnumerateArray());
        Assert.Equal(85.99m, (await Read(client, $"/api/products/{product}")).GetProperty("price").GetDecimal());
        Assert.Single((await Read(client, "/api/products")).EnumerateArray());
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsJsonAsync($"/api/categories/{category}", new { name = "Coats" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsJsonAsync($"/api/products/{product}", Product("Leather jacket", 90.01m, category))).StatusCode);
        Assert.Equal("Coats", (await Read(client, $"/api/products/{product}")).GetProperty("categoryName").GetString());
        Assert.Equal("Leather jacket", (await Read(client, $"/api/products/{product}")).GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync($"/api/categories/{category}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/products/{product}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/categories/{category}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/products/{product}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/categories/{category}")).StatusCode);
    }

    [Fact]
    public async Task InvalidInputReturnsProblemDetails()
    {
        await using var app = CreateApp();
        using var client = await OpenClient(app);
        var category = await Create(client, "/api/categories", new { name = "Accessories" });
        foreach (var input in new[]
        {
            Product("Bag", 0m, category), Product("Bag", -1m, category), Product("Bag", 20.001m, category),
            Product("  ", 20m, category), Product("Bag", 20m, 999), Product("Bag", 20m, category, "Broken")
        })
        {
            var response = await client.PostAsJsonAsync("/api/products", input);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/categories", new { name = "" })).StatusCode);
        foreach (var query in new[] { "minPrice=10&maxPrice=9", "page=0", "pageSize=101", "sort=old", "condition=9" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/products?" + query)).StatusCode);
    }

    [Fact]
    public async Task CombinesFiltersWithExactPriceOrderingAndPagination()
    {
        await using var app = CreateApp();
        using var client = await OpenClient(app);
        var clothing = await Create(client, "/api/categories", new { name = "Clothing" });
        var bags = await Create(client, "/api/categories", new { name = "Bags" });
        await Create(client, "/api/products", Product("Studio coat", 10.01m, clothing));
        await Create(client, "/api/products", Product("Studio jacket", 10.02m, clothing));
        await Create(client, "/api/products", Product("Studio bag", 10.02m, bags));
        await Create(client, "/api/products", Product("Studio shirt", 10.02m, clothing, "New"));
        await Create(client, "/api/products", Product("Jacket", 10.02m, clothing));

        var response = await client.GetAsync($"/api/products?search=STUDIO&condition=Used&categoryId={clothing}&minPrice=10.01&maxPrice=10.02&sort=price_desc&page=2&pageSize=1");
        Assert.Equal("2", Assert.Single(response.Headers.GetValues("X-Total-Count")));
        var items = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(10.01m, Assert.Single(items.EnumerateArray()).GetProperty("price").GetDecimal());
        Assert.Equal(5, (await Read(client, "/api/products")).GetArrayLength());
    }

    [Fact]
    public async Task DataPersistsAcrossHostRestarts()
    {
        int category;
        await using (var app = CreateApp())
        using (var client = await OpenClient(app))
            category = await Create(client, "/api/categories", new { name = "Books" });

        await using var restarted = CreateApp();
        using var restartedClient = await OpenClient(restarted);
        Assert.Equal("Books", (await Read(restartedClient, $"/api/categories/{category}")).GetProperty("name").GetString());
    }

    [Fact]
    public async Task WritesRequireTheRightAccountAndAntiforgeryToken()
    {
        await using var app = CreateApp();
        using var admin = await OpenClient(app);
        using var seller = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        var category = await Create(admin, "/api/categories", new { name = "Books" });
        var adminProduct = await Create(admin, "/api/products", Product("Art book", 20m, category));
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await seller.PostAsJsonAsync("/api/products", Product("Art book", 20m, category))).StatusCode);

        await SetCsrfHeader(seller);
        var registration = await seller.PostAsJsonAsync("/api/auth/register",
            new { name = "Bookseller", email = "seller@example.test", password = "ExampleSeller123", confirmPassword = "ExampleSeller123" });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        await SetCsrfHeader(seller);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await seller.PostAsJsonAsync("/api/categories", new { name = "Restricted" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await seller.DeleteAsync($"/api/products/{adminProduct}")).StatusCode);

        var ownProduct = await Create(seller, "/api/products", Product("Paperback", 10m, category));
        Assert.Equal("Bookseller", (await Read(seller, $"/api/products/{ownProduct}/seller")).GetProperty("name").GetString());
        Assert.Single((await Read(seller, "/api/products/mine")).EnumerateArray());

        seller.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(HttpStatusCode.BadRequest, (await seller.DeleteAsync($"/api/products/{ownProduct}")).StatusCode);
        await SetCsrfHeader(seller);
        Assert.Equal(HttpStatusCode.NoContent, (await seller.DeleteAsync($"/api/products/{ownProduct}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await seller.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await seller.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task RegistrationAndMarketplaceActionsUseTheExistingIdentitySession()
    {
        await using var app = CreateApp();
        using var seller = await OpenClient(app);
        using var buyer = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        var product = await Create(seller, "/api/products", Product("Art book", 20m,
            await Create(seller, "/api/categories", new { name = "Books" })));
        await SetCsrfHeader(buyer);
        const string password = "ExampleBuyer123";
        var registration = new { name = "Buyer", email = "buyer@example.test", password, confirmPassword = password };
        using var mismatch = await buyer.PostAsJsonAsync("/api/auth/register", registration with { confirmPassword = "Mismatch" });
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);
        using var registered = await buyer.PostAsJsonAsync("/api/auth/register", registration);
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        await SetCsrfHeader(buyer);
        Assert.Equal("Buyer", (await Read(buyer, "/api/auth/me")).GetProperty("name").GetString());
        using var duplicate = await buyer.PostAsJsonAsync("/api/auth/register", registration);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var update = await buyer.PutAsJsonAsync("/api/auth/me", new { name = "Updated buyer" });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("Updated buyer", (await Read(buyer, "/api/auth/me")).GetProperty("name").GetString());

        using var favorite = await buyer.PutAsync($"/api/marketplace/favorites/{product}", null);
        Assert.Equal(HttpStatusCode.NoContent, favorite.StatusCode);
        Assert.Single((await Read(buyer, "/api/marketplace/favorites")).EnumerateArray());
        using var inquiry = await buyer.PutAsync($"/api/marketplace/purchase-requests/{product}", null);
        Assert.Equal(HttpStatusCode.NoContent, inquiry.StatusCode);
        using var repeated = await buyer.PutAsync($"/api/marketplace/purchase-requests/{product}", null);
        Assert.Equal(HttpStatusCode.NoContent, repeated.StatusCode);
        Assert.Single((await Read(seller, "/api/marketplace/purchase-requests")).EnumerateArray());
        Assert.Empty((await Read(buyer, "/api/marketplace/purchase-requests")).EnumerateArray());
        using var logout = await buyer.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await SetCsrfHeader(buyer);
        using var incorrect = await buyer.PostAsJsonAsync("/api/auth/login", new { registration.email, password = "WrongPassword" });
        Assert.Equal(HttpStatusCode.Unauthorized, incorrect.StatusCode);
        using var login = await buyer.PostAsJsonAsync("/api/auth/login", new { registration.email, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    private static async Task<HttpClient> OpenClient(WebApplicationFactory<Program> app)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        await SetCsrfHeader(client);
        using var session = await client.PostAsJsonAsync("/api/auth/login", new { email = AdminEmail, password = AdminPassword });
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        await SetCsrfHeader(client);
        return client;
    }

    private static async Task SetCsrfHeader(HttpClient client)
    {
        var token = (await Read(client, "/api/auth/csrf")).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
    }

    private static object Product(string name, decimal price, int categoryId, string condition = "Used") =>
        new { name, description = "Description", price, categoryId, condition };

    private static async Task<JsonElement> Read(HttpClient client, string path) =>
        await client.GetFromJsonAsync<JsonElement>(path);

    private static async Task<int> Create(HttpClient client, string path, object input)
    {
        var response = await client.PostAsJsonAsync(path, input);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var item = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = item.GetProperty("id").GetInt32();
        Assert.EndsWith($"{path}/{id}", response.Headers.Location?.ToString());
        return id;
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
