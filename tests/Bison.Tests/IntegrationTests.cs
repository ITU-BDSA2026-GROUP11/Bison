using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.ComponentModel.DataAnnotations;
using Bison.Infastructure;
using System.ComponentModel;

namespace Bison.Tests;

public class WebTests : IClassFixture<IClassFixture<WebApplicationFactory<Program>>>
{

    private readonly TaxonFilterService _service = new();

    private readonly WebApplicationFactory<Program> _factory;

    public WebTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }
    
    

    [Fact]
    public async Task Unknown_endpoint_returns_404()
    {   
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/does-not-exist");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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

     [Fact]
    public async Task Post_not_possible_if_not_logged_in()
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


    [Fact]
    public async Task Post_cannot_be_made_by_user_not_logged_in()
    {
        // Arrange

        var repo = new dummyRepository();
        
        var service = new ObservationService(repo, _service);

        var beforeCount = service.GetObservations().Count;

        var dataTest = new FormUrlEncodedContent(new[]
        {
        new KeyValuePair<string, string>("InputObs", "Anon post"),
        new KeyValuePair<string, string>("SelectedTaxonId", "1")
        });

        var client = _factory.CreateClient();

        // Act
        await client.PostAsync("/", dataTest);
        var afterCount = service.GetObservations().Count;

        //Assert
        Assert.Equal(beforeCount, afterCount);
    }

    

}