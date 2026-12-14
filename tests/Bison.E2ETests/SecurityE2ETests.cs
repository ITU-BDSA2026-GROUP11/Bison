
using Bison.Infastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace Bison.E2ETests;

[TestFixture]
[NonParallelizable]
public class SecurityE2ETests : PageTest
{
    private static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("BISON_E2E_BASE_URL")
        ?? "http://127.0.0.1:5005";

    private static string DatabasePath
    {
        get
        {
            var configuredPath = Environment.GetEnvironmentVariable("BISON_E2E_DB");

            if (!string.IsNullOrWhiteSpace(configuredPath))
            {
                return Path.GetFullPath(configuredPath);
            }

            return Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "bison-e2e.db")
            );
        }
    }

    private const int TestTaxonId = 26;

    [OneTimeSetUp]
    public void CheckTestConfiguration()
    {
        var host = new Uri(BaseUrl).Host;

        if (host != "localhost" && host != "127.0.0.1")
        {
            throw new InvalidOperationException("Security tests must run against a local server.");
        }

        if (!Path.GetFileName(DatabasePath).Contains("e2e", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Use a separate E2E database.");
        }
    }

    private BisonDBContext OpenDatabase()
    {
        var options = new DbContextOptionsBuilder<BisonDBContext>()
            .UseSqlite($"Data Source={DatabasePath}")
            .Options;

        return new BisonDBContext(options);
    }

    // Register a new user for each test.
    private async Task<string> RegisterUser(string? displayName = null)
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];

        displayName ??= $"E2ETester{uniqueId}";

        await Page.GotoAsync($"{BaseUrl}/Identity/Account/Register");

        await Page.Locator("#Input_DisplayName").FillAsync(displayName);
        await Page.Locator("#Input_Email").FillAsync($"e2e-security-{uniqueId}@example.test");
        await Page.Locator("#Input_Password").FillAsync("TestPassword!123");
        await Page.Locator("#Input_ConfirmPassword").FillAsync("TestPassword!123");

        await Page.Locator("#registerForm button[type='submit']").ClickAsync();

        await Expect(
            Page.GetByRole(AriaRole.Button, new() { Name = "Logout", Exact = false })
        ).ToBeVisibleAsync();

        return displayName;
    }

    // Create an observation using the real form.
    private async Task SubmitObservation(string text)
    {
        await Page.GotoAsync($"{BaseUrl}/obs");

        await Page.GetByTestId("observation-text").FillAsync(text);
        await Page.GetByTestId("observation-taxon").SelectOptionAsync(TestTaxonId.ToString());
        await Page.GetByTestId("observation-submit").ClickAsync();

        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
    }

    // TEST 1: HTML in an observation must not execute JavaScript.
    [Test]
    public async Task ObservationText_CannotExecuteJavaScript()
    {
        await RegisterUser();

        var text = $"E2EXSS{Guid.NewGuid():N}<img src=x onerror=window.__bisonXss=true>";

        await SubmitObservation(text);

        // HTML should appear as text, not as an image element.
        await Expect(Page.Locator("#messagelist img[onerror]")).ToHaveCountAsync(0);

        var scriptExecuted = await Page.EvaluateAsync<bool>("typeof window.__bisonXss !== 'undefined'");
        Assert.That(scriptExecuted, Is.False);

        await using var db = OpenDatabase();

        var observationId = await db.Observations
            .Where(o => o.Text == text)
            .Select(o => o.PostId)
            .SingleAsync();

        // Check the observation details page too.
        await Page.GotoAsync($"{BaseUrl}/ob/{observationId}");

        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
        await Expect(Page.Locator("#messagelist img[onerror]")).ToHaveCountAsync(0);

        scriptExecuted = await Page.EvaluateAsync<bool>("typeof window.__bisonXss !== 'undefined'");
        Assert.That(scriptExecuted, Is.False);
    }

    // TEST 2: HTML in a comment must not execute JavaScript.
    [Test]
    public async Task CommentText_CannotExecuteJavaScript()
    {
        await RegisterUser();

        var text = $"E2EXSS{Guid.NewGuid():N}<img src=x onerror=window.__bisonXss=true>";

        // Observation 1 is created by DbInitializer.
        await Page.GotoAsync($"{BaseUrl}/ob/1");

        await Page.Locator("input[name='CommentText']").FillAsync(text);
        await Page.Locator("input[type='submit'][value='Comment']").ClickAsync();

        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
        await Expect(Page.Locator("#commentlist img[onerror]")).ToHaveCountAsync(0);

        var scriptExecuted = await Page.EvaluateAsync<bool>("typeof window.__bisonXss !== 'undefined'");
        Assert.That(scriptExecuted, Is.False);

        // Check that the comment is still safe after reloading.
        await Page.ReloadAsync();

        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
        await Expect(Page.Locator("#commentlist img[onerror]")).ToHaveCountAsync(0);
    }

    // TEST 3: HTML in a display name must not execute JavaScript.
    [Test]
    public async Task DisplayName_CannotExecuteJavaScript()
    {
        // Keep the HTML short enough for the display name field.
        var displayName = $"XSS{Guid.NewGuid().ToString("N")[..6]}<img src=x onerror=window.x=1>";

        await RegisterUser(displayName);

        await Page.GotoAsync($"{BaseUrl}/obs");

        // The name should be displayed as plain text.
        await Expect(Page.Locator(".observationbox h3")).ToContainTextAsync(displayName);
        await Expect(Page.Locator(".observationbox img[onerror]")).ToHaveCountAsync(0);

        var scriptExecuted = await Page.EvaluateAsync<bool>("window.x === 1");
        Assert.That(scriptExecuted, Is.False);

        // Check the Name field on the About me page.
        await Page.GotoAsync($"{BaseUrl}/about-me");

        await Expect(Page.Locator("p").Filter(new() { HasText = $"Name: {displayName}" })).ToBeVisibleAsync();
        await Expect(Page.Locator("img[onerror]")).ToHaveCountAsync(0);

        scriptExecuted = await Page.EvaluateAsync<bool>("window.x === 1");
        Assert.That(scriptExecuted, Is.False);
    }

    // TEST 4: SQL injection must not change the author search.
    [Test]
    public async Task SqlInjection_CannotBypassAuthorFilter()
    {
        var displayName = await RegisterUser();

        var observationText = $"E2E SQL test {Guid.NewGuid():N} ' OR 1=1 --";

        await SubmitObservation(observationText);

        // Check that the text was saved exactly as entered.
        await using var db = OpenDatabase();

        var savedObservation = await db.Observations
            .SingleOrDefaultAsync(o => o.Text == observationText);

        Assert.That(savedObservation, Is.Not.Null);
        Assert.That(savedObservation!.Text, Is.EqualTo(observationText));

        // The correct author should be able to see their observation.
        await Page.GotoAsync($"{BaseUrl}/obs/{Uri.EscapeDataString(displayName)}");

        await Expect(Page.GetByText(observationText)).ToBeVisibleAsync();

        // Try using SQL syntax instead of a real author name.
        var maliciousAuthor = "' OR 1=1 --";

        var response = await Page.GotoAsync(
            $"{BaseUrl}/obs/{Uri.EscapeDataString(maliciousAuthor)}");

        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Status, Is.LessThan(500));

        // The query must not return another author's observations.
        await Expect(Page.GetByText(observationText)).ToHaveCountAsync(0);

        // The saved observation must still exist.
        Assert.That(await db.Observations.AnyAsync(o => o.Text == observationText), Is.True);
    }
}