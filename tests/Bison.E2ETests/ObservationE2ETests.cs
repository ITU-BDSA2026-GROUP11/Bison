
using Bison.Infastructure;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace Bison.E2ETests;

[TestFixture]
[NonParallelizable]
public class ObservationE2ETests : PageTest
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

    // Change this if your observation form is on another page.
    private const string ObservationFormPath = "/obs";

    // Taxon 26 is one of Bison's seeded taxa.
    private const int TestTaxonId = 26;

    // Keeps track of the observation that uploaded a test image.
    private string? _uploadedImageObservationText;

    [OneTimeSetUp]
    public void CheckTestConfiguration()
    {
        var host = new Uri(BaseUrl).Host;

        if (host != "localhost" && host != "127.0.0.1")
        {
            throw new InvalidOperationException(
                "E2E tests must run against a local server.");
        }

        if (!Path.GetFileName(DatabasePath).Contains("e2e", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Use a separate database file containing 'e2e' in its name.");
        }
    }

    private BisonDBContext OpenDatabase()
    {
        var options = new DbContextOptionsBuilder<BisonDBContext>()
            .UseSqlite($"Data Source={DatabasePath}")
            .Options;

        return new BisonDBContext(options);
    }

    // Register a different user for each test.
    private async Task<(string Email, string DisplayName)> RegisterUser()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];

        var email = $"e2e-{uniqueId}@example.test";
        var displayName = $"E2ETester{uniqueId}";

        await Page.GotoAsync($"{BaseUrl}/Identity/Account/Register");

        await Page.Locator("#Input_DisplayName").FillAsync(displayName);
        await Page.Locator("#Input_Email").FillAsync(email);
        await Page.Locator("#Input_Password").FillAsync("TestPassword!123");
        await Page.Locator("#Input_ConfirmPassword").FillAsync("TestPassword!123");

        await Page.Locator("#registerForm button[type='submit']").ClickAsync();

        // Registration should leave the new user signed in.
        await Expect(
            Page.GetByRole(AriaRole.Button, new() { Name = "Logout", Exact = false })
        ).ToBeVisibleAsync();

        return (email, displayName);
    }

    // Creates a small PNG image for the license tests.
    private static FilePayload CreateTestImage()
    {
        return new FilePayload
        {
            Name = "test-image.png",
            MimeType = "image/png",
            Buffer = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScL/nwAAAABJRU5ErkJggg==")
        };
    }

    // Delete the uploaded image and observation after the test.
    [TearDown]
    public async Task DeleteTestImage()
    {
        var observationText = _uploadedImageObservationText;
        _uploadedImageObservationText = null;

        if (observationText == null)
            return;

        await using var db = OpenDatabase();

        var observation = await db.Observations.SingleOrDefaultAsync(o => o.Text == observationText);

        if (observation == null)
            return;

        var imagePath = observation.ImgPath;

        // Delete the test observation from the database.
        db.Observations.Remove(observation);
        await db.SaveChangesAsync();

        if (string.IsNullOrWhiteSpace(imagePath) || !imagePath.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
            return;

        // Do not delete a picture that another observation uses.
        if (await db.Observations.AnyAsync(o => o.ImgPath == imagePath))
            return;

        // Find the picture inside Bison's uploads folder.
        var projectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var imageFile = Path.Combine(projectRoot, "src", "Bison.Razor", "wwwroot", "uploads", Path.GetFileName(imagePath));

        if (File.Exists(imageFile))
            File.Delete(imageFile);
    }

    // TEST 1: Observation is saved for the correct author.
    [Test]
    public async Task NewObservation_IsStoredForCorrectAuthor()
    {
        var (email, displayName) = await RegisterUser();

        var observationText = $"E2E bird observation {Guid.NewGuid():N}";

        // Interact with the real observation form.
        await Page.GotoAsync($"{BaseUrl}{ObservationFormPath}");

        await Page.GetByTestId("observation-text").FillAsync(observationText);
        await Page.GetByTestId("observation-taxon").SelectOptionAsync(TestTaxonId.ToString());
        await Page.GetByTestId("observation-submit").ClickAsync();

        // Verify the observation through Entity Framework.
        await using var db = OpenDatabase();

        var savedObservation = await db.Observations
            .Include(o => o.Author)
            .SingleOrDefaultAsync(o => o.Text == observationText);

        Assert.That(savedObservation, Is.Not.Null,
            "Observation was not found in the database.");

        Assert.Multiple(() =>
        {
            Assert.That(savedObservation!.Author.Email, Is.EqualTo(email).IgnoreCase);
            Assert.That(savedObservation.Author.Name, Is.EqualTo(displayName));
            Assert.That(savedObservation.AuthorId, Is.EqualTo(savedObservation.Author.Id));
            Assert.That(savedObservation.TaxonId, Is.EqualTo(TestTaxonId));
        });

        // Verify it is also visible on the public timeline.
        await Page.GotoAsync($"{BaseUrl}/obs");

        await Expect(Page.GetByText(observationText)).ToBeVisibleAsync();
    }

    // TEST 2: Comment is stored for the correct author.
    [Test]
    public async Task NewComment_IsStoredForCorrectAuthor()
    {
        var (email, _) = await RegisterUser();

        var commentText = $"E2E comment {Guid.NewGuid():N}";

        // Observation 1 is created by DbInitializer.
        await Page.GotoAsync($"{BaseUrl}/ob/1");

        await Page.Locator("input[name='CommentText']").FillAsync(commentText);
        await Page.Locator("input[type='submit'][value='Comment']").ClickAsync();

        await Expect(Page.GetByText(commentText)).ToBeVisibleAsync();

        await using var db = OpenDatabase();

        var savedComment = await db.Comments
            .Include(c => c.Author)
            .SingleOrDefaultAsync(c => c.Text == commentText);

        Assert.That(savedComment, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(savedComment!.ObservationId, Is.EqualTo(1));
            Assert.That(savedComment.Author.Email, Is.EqualTo(email).IgnoreCase);
            Assert.That(savedComment.AuthorId, Is.EqualTo(savedComment.Author.Id));
        });
    }

    // TEST 3: Visitors cannot submit comments.
    [Test]
    public async Task LoggedOutUser_CannotPostComment()
    {
        await Page.GotoAsync($"{BaseUrl}/ob/1");

        // The comment form should be hidden when logged out.
        var commentInput = Page.Locator("input[name='CommentText']");

        Assert.That(await commentInput.CountAsync(), Is.EqualTo(0));

        await Expect(
            Page.GetByRole(AriaRole.Link, new() { Name = "Log in", Exact = true }).Last
        ).ToBeVisibleAsync();
    }

    // TEST 4: Axe accessibility checks.
    [TestCase("/obs")]
    [TestCase("/ob/1")]
    [TestCase("/Identity/Account/Register")]
    public async Task Page_HasNoAxeViolations(string path)
    {
        await Page.GotoAsync($"{BaseUrl}{path}");

        AxeResult result = await Page.RunAxe();

        var errors = string.Join(
            Environment.NewLine,
            result.Violations.Select(v => $"{v.Id}: {v.Help}"));

        Assert.That(
            result.Violations,
            Is.Null.Or.Empty,
            errors);
    }

    // TEST 5: UI Testing
    [Test]
    public async Task ObservationBox_OnlyVisibleWhenLoggedIn()
    {
        // Visit the public timeline without logging in
        await Page.GotoAsync($"{BaseUrl}/obs");

        // Observation box should NOT exist
        await Expect(Page.GetByTestId("observation-text")).ToHaveCountAsync(0);

        // Register a new user (automatically signs them in)
        await RegisterUser();

        // Return to the public timeline
        await Page.GotoAsync($"{BaseUrl}/obs");

        // Observation box should now be visible
        await Expect(Page.GetByTestId("observation-text")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("observation-taxon")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("observation-submit")).ToBeVisibleAsync();
    }

    // TEST 6: An image and its license are saved and displayed.
    [Test]
    public async Task ImageWithLicense_IsStoredAndDisplayed()
    {
        var (email, _) = await RegisterUser();

        var observationText = $"E2E licensed image {Guid.NewGuid():N}";

        // Remember this observation so it can be deleted after the test.
        _uploadedImageObservationText = observationText;

        await Page.GotoAsync($"{BaseUrl}/obs");

        await Page.GetByTestId("observation-text").FillAsync(observationText);
        await Page.GetByTestId("observation-taxon").SelectOptionAsync(TestTaxonId.ToString());

        // Upload a test picture and choose a license.
        await Page.Locator("#imageFile").SetInputFilesAsync(CreateTestImage());
        await Page.GetByTestId("image-license").SelectOptionAsync("by-sa");
        await Page.GetByTestId("observation-submit").ClickAsync();

        await Expect(Page.GetByText(observationText)).ToBeVisibleAsync();

        // Check the saved picture and license in the database.
        await using var db = OpenDatabase();

        var savedObservation = await db.Observations
            .Include(o => o.Author)
            .SingleOrDefaultAsync(o => o.Text == observationText);

        Assert.That(savedObservation, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(savedObservation!.ImageLicense, Is.EqualTo("by-sa"));
            Assert.That(savedObservation.ImgPath, Does.StartWith("uploads/"));
            Assert.That(savedObservation.Author.Email, Is.EqualTo(email).IgnoreCase);
        });

        // Check that the license appears on the public timeline.
        await Expect(
            Page.GetByRole(AriaRole.Link, new() { Name = "CC BY-SA 4.0" }).First
        ).ToBeVisibleAsync();

        // Check the license on the observation details page.
        await Page.GotoAsync($"{BaseUrl}/ob/{savedObservation!.PostId}");

        var licenseLink = Page.GetByRole(
            AriaRole.Link,
            new() { Name = "CC BY-SA 4.0" });

        await Expect(licenseLink).ToBeVisibleAsync();

        await Expect(licenseLink).ToHaveAttributeAsync(
            "href",
            "https://creativecommons.org/licenses/by-sa/4.0/");
    }

    // TEST 7: A picture cannot be posted without a license.
    [Test]
    public async Task ImageWithoutLicense_CannotBePosted()
    {
        await RegisterUser();

        var observationText = $"E2E missing license {Guid.NewGuid():N}";

        await Page.GotoAsync($"{BaseUrl}/obs");

        await Page.GetByTestId("observation-text").FillAsync(observationText);
        await Page.GetByTestId("observation-taxon").SelectOptionAsync(TestTaxonId.ToString());

        await Page.Locator("#imageFile").SetInputFilesAsync(CreateTestImage());

        // Selecting a picture should make the license required.
        var licenseRequired = await Page.GetByTestId("image-license")
            .EvaluateAsync<bool>("el => el.required");

        Assert.That(licenseRequired, Is.True);

        await Page.GetByTestId("observation-submit").ClickAsync();

        // The browser should reject the missing license.
        var licenseMissing = await Page.GetByTestId("image-license")
            .EvaluateAsync<bool>("el => el.validity.valueMissing");

        Assert.That(licenseMissing, Is.True);

        // Verify that nothing was saved in the database.
        await using var db = OpenDatabase();

        var observationExists = await db.Observations
            .AnyAsync(o => o.Text == observationText);

        Assert.That(observationExists, Is.False);
    }

    // TEST 8: Text-only observations do not need an image license.
    [Test]
    public async Task ObservationWithoutImage_DoesNotNeedLicense()
    {
        await RegisterUser();

        var observationText = $"E2E text only {Guid.NewGuid():N}";

        await Page.GotoAsync($"{BaseUrl}/obs");

        await Page.GetByTestId("observation-text").FillAsync(observationText);
        await Page.GetByTestId("observation-taxon").SelectOptionAsync(TestTaxonId.ToString());

        // Do not upload a picture or choose a license.
        var licenseRequired = await Page.GetByTestId("image-license")
            .EvaluateAsync<bool>("el => el.required");

        Assert.That(licenseRequired, Is.False);

        await Page.GetByTestId("observation-submit").ClickAsync();

        await Expect(Page.GetByText(observationText)).ToBeVisibleAsync();

        // The observation should be saved without a license.
        await using var db = OpenDatabase();

        var savedObservation = await db.Observations
            .SingleOrDefaultAsync(o => o.Text == observationText);

        Assert.That(savedObservation, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(savedObservation!.ImgPath, Is.Null.Or.Empty);
            Assert.That(savedObservation.ImageLicense, Is.Null.Or.Empty);
        });
    }

    // TEST 9: An invalid license is rejected by the server.
    [Test]
    public async Task InvalidImageLicense_IsRejected()
    {
        await RegisterUser();

        var observationText = $"E2E invalid license {Guid.NewGuid():N}";

        await Page.GotoAsync($"{BaseUrl}/obs");

        await Page.GetByTestId("observation-text").FillAsync(observationText);
        await Page.GetByTestId("observation-taxon").SelectOptionAsync(TestTaxonId.ToString());

        await Page.Locator("#imageFile").SetInputFilesAsync(CreateTestImage());

        // Simulate someone changing the license options in the browser.
        await Page.GetByTestId("image-license")
            .EvaluateAsync("el => el.add(new Option('Fake license', 'fake'))");

        await Page.GetByTestId("image-license").SelectOptionAsync("fake");
        await Page.GetByTestId("observation-submit").ClickAsync();

        // The server should display an error.
        await Expect(
            Page.GetByText("Please choose a Creative Commons license for your picture.")
        ).ToBeVisibleAsync();

        // The invalid observation must not be stored.
        await using var db = OpenDatabase();

        var observationExists = await db.Observations
            .AnyAsync(o => o.Text == observationText);

        Assert.That(observationExists, Is.False);
    }
}
