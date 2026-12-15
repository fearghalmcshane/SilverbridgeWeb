using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using SilverbridgeWeb.WebUI.Services.ApiClients;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class NewsApiClientTests
{
    [Theory]
    [InlineData("Under-12s lifting the cup", true)]
    [InlineData(null, false)]
    [InlineData(" ", false)]
    public async Task UploadArticleMediaAsync_SendsAltTextOnlyWhenProvided(string? altText, bool isSent)
    {
        // Arrange
        var mediaId = Guid.NewGuid();
        using CapturingHandler handler = new(mediaId);
        using HttpClient httpClient = new(handler) { BaseAddress = new Uri("https://api.test") };
        NewsApiClient client = new(httpClient);
        using MemoryStream file = new([1, 2, 3]);

        // Act
        Guid? result = await client.UploadArticleMediaAsync(
            Guid.NewGuid(),
            file,
            "cup.png",
            "image/png",
            altText,
            displayOrder: 2,
            TestContext.Current.CancellationToken);

        // Assert
        result.Should().Be(mediaId);
        handler.Body.Should().Contain("name=file");
        handler.Body.Should().Contain("name=displayOrder");
        handler.Body.Contains("name=altText", StringComparison.Ordinal).Should().Be(isSent);

        if (isSent)
        {
            handler.Body.Should().Contain(altText);
        }
    }

    private sealed class CapturingHandler(Guid mediaId) : HttpMessageHandler
    {
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(mediaId) };
        }
    }
}
