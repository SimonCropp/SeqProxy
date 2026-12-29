using Microsoft.AspNetCore.Authentication.Cookies;

// MVC routing ignores a single trailing slash, so the middleware has to as well. Otherwise `/seq/`
// skips the middleware, and its authorization, but still reaches a BaseSeqController behind it.
public class SeqUrlTests
{
    [Theory]
    [InlineData("/seq")]
    [InlineData("/seq/")]
    [InlineData("/SEQ/")]
    [InlineData("/seq/?key=value")]
    [InlineData("/api/events/raw")]
    [InlineData("/api/events/raw/")]
    [InlineData("/API/Events/Raw/")]
    public async Task SeqUrlsAreHandled(string url)
    {
        var anonymous = await Post(url, useAuthorizationService: false, authorize: false);
        Assert.Equal(1, anonymous.SentToSeq);
        Assert.False(anonymous.ReachedNext);

        var authorized = await Post(url, useAuthorizationService: true, authorize: true);
        Assert.Equal(1, authorized.SentToSeq);
        Assert.False(authorized.ReachedNext);

        var denied = await Post(url, useAuthorizationService: true, authorize: false);
        Assert.Equal(0, denied.SentToSeq);
        Assert.False(denied.ReachedNext);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/seq//")]
    [InlineData("/seq/other")]
    [InlineData("/sequel")]
    [InlineData("/api/events")]
    [InlineData("/api/events/raw//")]
    [InlineData("/api/events/raw/other")]
    public async Task OtherUrlsAreNotHandled(string url)
    {
        var anonymous = await Post(url, useAuthorizationService: false, authorize: false);
        Assert.Equal(0, anonymous.SentToSeq);
        Assert.True(anonymous.ReachedNext);

        var denied = await Post(url, useAuthorizationService: true, authorize: false);
        Assert.Equal(0, denied.SentToSeq);
        Assert.True(denied.ReachedNext);
    }

    static async Task<(int SentToSeq, bool ReachedNext)> Post(string url, bool useAuthorizationService, bool authorize)
    {
        var httpClient = new MockHttpClient();
        var reachedNext = false;

        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        var services = builder.Services;
        services.AddSingleton(
            new SeqWriter(
                () => httpClient,
                "http://theSeqUrl",
                "theAppName",
                new(1, 2),
                "theApiKey",
                _ => _,
                "theServer",
                "theUser"));
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie();
        services.AddAuthorization(
            options => options.AddPolicy(
                "SeqLog",
                policy => policy.RequireAssertion(_ => authorize)));

        await using var app = builder.Build();
        app.UseSeq(useAuthorizationService);
        app.Run(
            _ =>
            {
                reachedNext = true;
                return Task.CompletedTask;
            });
        await app.StartAsync();

        using var client = app.GetTestClient();
        using var content = new StringContent("{'@mt':'Message'}");
        using var response = await client.PostAsync(url, content);

        return (httpClient.Requests.Count, reachedNext);
    }
}
