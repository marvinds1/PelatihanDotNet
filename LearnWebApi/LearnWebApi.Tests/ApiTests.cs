using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace LearnWebApi.Tests;

public class ApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    private record Tokens(string AccessToken, string RefreshToken);

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@test.local";

    private async Task<HttpResponseMessage> Register(HttpClient client, string email) =>
        await client.PostAsJsonAsync("/api/v1/Auth/Register", new { name = "Tester", email, password = "Passw0rd!" });

    private async Task<Tokens> Login(HttpClient client, string email, string password = "Passw0rd!")
    {
        var res = await client.PostAsJsonAsync("/api/v1/Auth/Login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var content = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("content");
        return new Tokens(content.GetProperty("accessToken").GetString()!, content.GetProperty("refreshToken").GetString()!);
    }

    private async Task<Tokens> NewUser(HttpClient client)
    {
        var email = NewEmail();
        Assert.Equal(HttpStatusCode.OK, (await Register(client, email)).StatusCode);
        return await Login(client, email);
    }

    private static HttpRequestMessage Authed(HttpMethod method, string url, string token, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    private static object Tables(params (int number, string pic)[] tables) => new
    {
        listTable = tables.Select(t => new { tableNumber = t.number, chairNumber = 4, tablePic = t.pic, type = "Dining" }).ToArray()
    };

    [Fact]
    public async Task Create_then_get_by_id_and_unknown_id_returns_404()
    {
        var client = _factory.CreateClient();
        var user = await NewUser(client);

        var created = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Table/Specification", user.AccessToken, Tables((1, "a.jpg"), (2, "b.jpg"))));
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var items = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, items.GetArrayLength());
        var id = items[0].GetProperty("tableId").GetString();

        var get = await client.SendAsync(Authed(HttpMethod.Get, $"/api/v1/Table/Specification/{id}", user.AccessToken));
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var missing = await client.SendAsync(Authed(HttpMethod.Get, $"/api/v1/Table/Specification/{Guid.NewGuid()}", user.AccessToken));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var missingRedis = await client.SendAsync(Authed(HttpMethod.Get, $"/api/v1/Table/Specification/Redis/{Guid.NewGuid()}", user.AccessToken));
        Assert.Equal(HttpStatusCode.NotFound, missingRedis.StatusCode);
    }

    [Fact]
    public async Task Invalid_table_payloads_are_rejected()
    {
        var client = _factory.CreateClient();
        var user = await NewUser(client);

        var tooLong = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Table/Specification", user.AccessToken, Tables((1, new string('x', 76)))));
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);

        var empty = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Table/Specification", user.AccessToken, new { listTable = Array.Empty<object>() }));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        var anonymous = await client.PostAsJsonAsync("/api/v1/Table/Specification", Tables((1, "a.jpg")));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task Cache_is_invalidated_after_both_create_endpoints()
    {
        var client = _factory.CreateClient();
        var user = await NewUser(client);

        async Task<int> CachedCount()
        {
            var res = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/Table/Specification/Redis", user.AccessToken));
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength();
        }

        var before = await CachedCount();
        Assert.Equal(before, await CachedCount());

        await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Table/Specification", user.AccessToken, Tables((10, "c.jpg"))));
        Assert.Equal(before + 1, await CachedCount());

        await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Table/Specification/Redis", user.AccessToken, Tables((11, "d.jpg"), (12, "e.jpg"))));
        Assert.Equal(before + 3, await CachedCount());
    }

    [Fact]
    public async Task Pagination_returns_page_and_total_header()
    {
        var client = _factory.CreateClient();
        var user = await NewUser(client);
        await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Table/Specification", user.AccessToken, Tables((20, "p1.jpg"), (21, "p2.jpg"), (22, "p3.jpg"))));

        var res = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/Table/Specification?page=1&pageSize=2", user.AccessToken));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(2, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
        Assert.True(int.Parse(res.Headers.GetValues("X-Total-Count").Single()) >= 3);

        var bad = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/Table/Specification?page=1&pageSize=1000", user.AccessToken));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task Only_admin_can_manage_roles()
    {
        var client = _factory.CreateClient();
        var user = await NewUser(client);

        var forbidden = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Auth/CreateRole", user.AccessToken, new { roleName = "Hacker" }));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var selfPromote = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Auth/AddRoleToUser", user.AccessToken, new { userId = "x", role = "Admin" }));
        Assert.Equal(HttpStatusCode.Forbidden, selfPromote.StatusCode);

        var admin = await Login(client, ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var created = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Auth/CreateRole", admin.AccessToken, new { roleName = $"Role{Guid.NewGuid():N}" }));
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_and_reuse_revokes_the_session()
    {
        var client = _factory.CreateClient();
        var first = await NewUser(client);

        var rotated = await client.PostAsJsonAsync("/api/v1/Auth/RefreshToken", new { accessToken = first.AccessToken, refreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var content = (await rotated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("content");
        var second = new Tokens(content.GetProperty("accessToken").GetString()!, content.GetProperty("refreshToken").GetString()!);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        var reuse = await client.PostAsJsonAsync("/api/v1/Auth/RefreshToken", new { accessToken = first.AccessToken, refreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        var afterReuse = await client.PostAsJsonAsync("/api/v1/Auth/RefreshToken", new { accessToken = second.AccessToken, refreshToken = second.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);

        var access = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/Table/Specification", second.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, access.StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_access_and_refresh_tokens()
    {
        var client = _factory.CreateClient();
        var tokens = await NewUser(client);

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/Table/Specification", tokens.AccessToken))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/Auth/Logout", tokens.AccessToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/Table/Specification", tokens.AccessToken))).StatusCode);

        var refresh = await client.PostAsJsonAsync("/api/v1/Auth/RefreshToken", new { accessToken = tokens.AccessToken, refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Tampered_or_wrong_password_logins_fail()
    {
        var client = _factory.CreateClient();
        var email = NewEmail();
        await Register(client, email);

        var wrong = await client.PostAsJsonAsync("/api/v1/Auth/Login", new { email, password = "nope-nope" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);

        var tokens = await Login(client, email);
        var tampered = tokens.AccessToken[..^4] + (tokens.AccessToken.EndsWith("AAAA") ? "BBBB" : "AAAA");
        var res = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/Table/Specification", tampered));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Concurrent_register_with_same_email_has_exactly_one_winner()
    {
        var client = _factory.CreateClient();
        var email = NewEmail();

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Register(client, email)));

        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.All(results.Where(r => r.StatusCode != HttpStatusCode.OK), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }
}
