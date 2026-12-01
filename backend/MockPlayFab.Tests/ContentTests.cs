using System.Net;
using System.Net.Http.Json;

namespace MockPlayFab.Tests;

/// <summary>
/// Bundle icons come from the CDN, not the app: the 2.6 client asks GetContentDownloadUrl for a link and downloads
/// the PNG. If anything fails, it keeps showing text, so a missing icon must be a clean 404, never an error page.
/// </summary>
public class ContentTests(PenaltyPalsFactory factory) : IClassFixture<PenaltyPalsFactory>
{
    [Fact]
    public async Task BundleIcon_DownloadUrl_ServesThePng()
    {
        var http = factory.CreateClient();
        var player = await PlayerClient.LoginAsync(http, "2.6");

        var response = await player.PostAsync("/Client/GetContentDownloadUrl", new { Key = "icons/bundle_s8_champion.png", ThruCDN = true });
        var file = await http.GetAsync(response.GetProperty("data").GetProperty("URL").GetString());

        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("image/png", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, (await file.Content.ReadAsByteArrayAsync())[..4]); // PNG signature
    }

    [Fact]
    public async Task MissingIcon_IsA404_SoTheClientKeepsItsText()
    {
        var http = factory.CreateClient();
        var player = await PlayerClient.LoginAsync(http, "2.6");

        var response = await player.PostAsync("/Client/GetContentDownloadUrl", new { Key = "icons/not_uploaded_yet.png" });
        var file = await http.GetAsync(response.GetProperty("data").GetProperty("URL").GetString());

        Assert.Equal(HttpStatusCode.NotFound, file.StatusCode);
    }

    [Theory]
    [InlineData("../title-data/config.json")]
    [InlineData("icons/../../title-data/config.json")]
    [InlineData("C:/Windows/win.ini")]
    [InlineData("")]
    public async Task KeyOutsideTheCdnFolder_IsRejected(string key)
    {
        var player = await PlayerClient.LoginAsync(factory.CreateClient(), "2.6");

        var response = await player.PostAsync("/Client/GetContentDownloadUrl", new { Key = key });

        Assert.Equal(400, response.GetProperty("code").GetInt32());
    }

    [Fact]
    public async Task DownloadUrl_NeedsASession()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/Client/GetContentDownloadUrl", new { Key = "icons/bundle_s8_champion.png" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
