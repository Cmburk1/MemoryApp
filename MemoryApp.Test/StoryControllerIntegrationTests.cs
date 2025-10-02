using System.Net.Http;
using System.Threading.Tasks;
using MemoryApp.Web;
using MemoryApp.Web.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MemoryApp.Test;

[Collection("Sequential")]
public class StoryControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public StoryControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        //_client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        _client = factory.CreateClient();
    }

    private async Task<string> GetAntiforgeryTokenAsync(string url)
    {
        var getResponse = await _client.GetAsync(url);
        getResponse.EnsureSuccessStatusCode();
        var getContent = await getResponse.Content.ReadAsStringAsync();
        var tokenMatch = System.Text.RegularExpressions.Regex.Match(
            getContent,
            "<input name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\""
        );
        Assert.True(tokenMatch.Success, "Anti-forgery token not found in form.");
        return tokenMatch.Groups[1].Value;
    }

    // Test the Index action
    [Fact]
    public async Task StoryController_IndexAction_ReturnsHtmlWithExpectedElement()
    {
        // Act
        var response = await _client.GetAsync("/Story");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();

        // verify page contains the following string
        Assert.Contains("Stories", content);
    }

    // Test the Details action for a specific story
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task StoryController_DetailsAction_ReturnsExpectedStory(int storyId)
    {
        // Act
        var response = await _client.GetAsync($"/Story/Details/{storyId}");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();

        // Check that the page contains the story id (or title, if available)
        Assert.Contains($"Story", content);
        Assert.Contains(storyId.ToString(), content);
    }

    // Test the Create action (GET)
    [Fact]
    public async Task StoryController_CreateAction_RedirectsToIndexOnSuccess()
    {
        // Arrange
        var antiForgeryToken = await GetAntiforgeryTokenAsync("/Story/Create?subjectId=1");
        var formData = new MultipartFormDataContent
        {
            { new StringContent(antiForgeryToken), "__RequestVerificationToken" },
            { new StringContent("Test Story"), "Title" },
            { new StringContent("This is a test story body."), "Body" },
            { new StringContent("1"), "SubjectId" }, // Assuming subjectId 1 exists
            { new StringContent("2"), "CreatorId" }, // Assuming creatorId 2 exists
        };

        // Act
        var response = await _client.PostAsync("/Story/Create", formData);

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("Stories", content); // verify we are on the Index view

        // Uncomment the following lines if you want to check for redirection - disable in CreateClient
        // Assert.True(response.StatusCode == System.Net.HttpStatusCode.Redirect || response.StatusCode == System.Net.HttpStatusCode.Found);
        // Assert.NotNull(response.Headers.Location);
        // Assert.EndsWith("/Story", response.Headers.Location.ToString());
    }

    // Test the Details action with an invalid story id
    [Fact]
    public async Task StoryController_DetailsAction_ReturnsNotFoundForInvalidId()
    {
        // Act
        var response = await _client.GetAsync("/Story/Details/999999");

        // Assert
        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }
}
