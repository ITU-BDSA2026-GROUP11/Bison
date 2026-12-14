using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.ComponentModel.DataAnnotations;
using Bison.Infastructure;
using System.ComponentModel;
using System.Text;
using Xunit.Abstractions;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.Blazor;

namespace Bison.Tests;

public class WebTests : IClassFixture<WebApplicationFactory<Program>>
{

    //private readonly TaxonFilterService _service = new();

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
        Assert.Equal("text/html; charset=utf-8", 
            response.Content.Headers.ContentType.ToString());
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
        var match = Regex.Match(
        html,
        @"name=""__RequestVerificationToken"" type=""hidden"" value=""([^""]+)"""
    );

    Assert.True(match.Success);

    var token = match.Groups[1].Value;
    var form = new MultipartFormDataContent();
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

    //Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    Assert.Contains("TestIMG", body);

        //Assert.True(false);
        
        //_output.WriteLine($"Status: {response.StatusCode}");
        //_output.WriteLine(body);
    }

    [Fact]
    public async Task renamedTxtIsNotAccepted()
    {
    // Arrange
    var client = _authenticatedClient;
    var imagePath = Path.Combine("wwwroot", "uploads", "NotimageTest.png");

    if (File.Exists(imagePath))
    {
    File.Delete(imagePath);
    }
        
    var getResponse = await client.GetAsync("/");
    var html = await getResponse.Content.ReadAsStringAsync();

    // Extract antiforgery token
        var match = Regex.Match(
        html,
        @"name=""__RequestVerificationToken"" type=""hidden"" value=""([^""]+)"""
    );

    Assert.True(match.Success);

    var token = match.Groups[1].Value;
    var form = new MultipartFormDataContent();
        form.Add(new StringContent(token), "__RequestVerificationToken");
        form.Add(new StringContent("TestNotIMG"), "InputObs");
        form.Add(new StringContent("1"), "SelectedTaxonId");
        byte[] notImage = Encoding.UTF8.GetBytes("I am text");
        var testNotIMG = new ByteArrayContent(notImage);
        
        form.Add(testNotIMG, "InputPhoto", "NotimageTest.png");

    // Act
    var response = await client.PostAsync("/", form);
    var body = await response.Content.ReadAsStringAsync();

    //Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    Assert.DoesNotContain("TestNotIMG", body);
    Assert.DoesNotContain("uploads/NotimageTest.png", body);
    }

}