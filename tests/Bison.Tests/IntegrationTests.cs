using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Bison.Infastructure;
using Xunit;
using Xunit.Abstractions;

namespace Bison.Tests;

[Collection("Bison integration tests")]
public class WebTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _output;

    public WebTests(WebApplicationFactory<Program> factory, ITestOutputHelper output)
    {
        _factory = factory;
        _output = output;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/obs")]
    [InlineData("/Identity/Account/Register")]
    [InlineData("/Identity/Account/Login")]
    public async Task Get_EndpointsReturnSuccess(string url)
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(url);

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal("text/html; charset=utf-8", response.Content.Headers.ContentType!.ToString());
    }

    [Fact]
    public async Task Post_Form_not_visible_if_not_logged_in()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.DoesNotContain("data-testid=\"observation-submit\"", html);
    }
}

[Collection("Bison integration tests")]
public class AuthenticatedTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _authenticatedClient;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _output;

    public AuthenticatedTests(CustomWebApplicationFactory authFactory, ITestOutputHelper output)
    {
        _authenticatedClient = authFactory.CreateClient();
        _output = output;
        _factory = authFactory;
    }

    [Fact]
    public async Task validImgIsAccepted()
    {
        // Arrange
        var client = _authenticatedClient;
        var imagePath = Path.Combine("wwwroot", "uploads", "imageTest.png");

        if (File.Exists(imagePath))
        {
            File.Delete(imagePath);
        }

        var getResponse = await client.GetAsync("/");
        var html = await getResponse.Content.ReadAsStringAsync();

        // Extract antiforgery token
        var match = Regex.Match(html, @"name=""__RequestVerificationToken"" type=""hidden"" value=""([^""]+)""");

        Assert.True(match.Success);

        var token = match.Groups[1].Value;
        using var form = new MultipartFormDataContent();

        form.Add(new StringContent(token), "__RequestVerificationToken");
        form.Add(new StringContent("TestIMG"), "InputObs");
        form.Add(new StringContent("1"), "SelectedTaxonId");
        byte[] pngBytes =
        {
            0x89, 0x50, 0x4E, 0x47,
            0x0D, 0x0A, 0x1A, 0x0A
        };
        var testIMG = new ByteArrayContent(pngBytes);
        form.Add(testIMG, "InputPhoto", "imageTest.png");

        // Act
        var response = await client.PostAsync("/", form);
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("TestIMG", body);
    }

    [Fact]
    public async Task renamedTxtIsNotAccepted()
    {
        // Arrange
        var client = _authenticatedClient;
        var testText = $"TestNotIMG-{Guid.NewGuid():N}";
        var fileName = $"NotimageTest-{Guid.NewGuid():N}.png";

        var webRoot = _factory.Services.GetRequiredService<IWebHostEnvironment>().WebRootPath;
        var imagePath = Path.Combine(webRoot, "uploads", fileName);

        var getResponse = await client.GetAsync("/");
        var html = await getResponse.Content.ReadAsStringAsync();

        // Extract antiforgery token
        var match = Regex.Match(html, @"name=""__RequestVerificationToken"" type=""hidden"" value=""([^""]+)""");

        Assert.True(match.Success);

        var token = match.Groups[1].Value;
        using var form = new MultipartFormDataContent();

        form.Add(new StringContent(token), "__RequestVerificationToken");
        form.Add(new StringContent(testText), "InputObs");
        form.Add(new StringContent("1"), "SelectedTaxonId");
        byte[] notImage = Encoding.UTF8.GetBytes("I am text");
        var testNotIMG = new ByteArrayContent(notImage);

        form.Add(testNotIMG, "InputPhoto", fileName);

        // Act
        var response = await client.PostAsync("/", form);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Check that the observation was not saved
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BisonDBContext>();

        Assert.False(await context.Observations.AnyAsync(o => o.Text == testText));

        // Check that the invalid image was not saved
        Assert.False(File.Exists(imagePath));
    }
}
