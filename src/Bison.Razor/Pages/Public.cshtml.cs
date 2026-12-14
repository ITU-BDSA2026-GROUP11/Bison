
using Bison.Core.Models;
using Bison.Infastructure;
using Bison.Infastructure.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace Bison.Razor.Pages;

public class PublicModel : PageModel
{
    private readonly IObservationService _service;
    private readonly BisonDBContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<PublicModel> _logger;

    // Only these six Creative Commons licenses are allowed
    private static readonly HashSet<string> ValidLicenses = new()
    {
        "by",
        "by-sa",
        "by-nd",
        "by-nc",
        "by-nc-sa",
        "by-nc-nd"
    };

    public List<PostDTO> Observations { get; set; } = new();

    public int CurrentPage { get; set; }

    public string Text { get; set; } = "";

    // All taxa for the taxon selector
    public List<TaxonDTO> Taxa { get; set; } = new();

    // The taxon currently filtered by, or null when showing all observations
    [BindProperty]
    public int? SelectedTaxonId { get; set; }

    // Display name of the selected taxon, or null when showing all observations
    public string? SelectedTaxonName { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "A description is required.")]
    public string InputObs { get; set; } = "";

    [BindProperty]
    public IFormFile? InputPhoto { get; set; }

    // License selected in the upload form
    [BindProperty]
    public string? SelectedImageLicense { get; set; }


    // Optional location typed into the observation form
    [BindProperty] public string? InputLocation { get; set; }

    // Shown under the observation form when the location is invalid
    public string? LocationError { get; set; }

    public PublicModel(
        IObservationService service,
        BisonDBContext db,
        IWebHostEnvironment env,
        ILogger<PublicModel> logger)
    {
        _service = service;
        _db = db;
        _env = env;
        _logger = logger;
    }

    // Gets the page number and optional taxon from the URL, for example ?page=2&taxon=5
    public ActionResult OnGet(
        [FromQuery] int? page,
        [FromQuery] int? taxon)
    {
        // If no page is given, use page 1
        CurrentPage = page ?? 1;

        // Prevent page 0 or negative page numbers
        if (CurrentPage < 1)
        {
            CurrentPage = 1;
        }

        Taxa = _service.GetAllTaxa();
        SelectedTaxonId = taxon;

        if (taxon.HasValue)
        {
            // Filter by the taxon and its subtaxa, using the verified filter
            Observations = _service.GetObservationsByTaxon(
                taxon.Value, CurrentPage);

            SelectedTaxonName = Taxa
                .FirstOrDefault(t => t.TaxonId == taxon.Value)?.Name;
        }
        else
        {
            // Gets only the observations for the requested page
            Observations = _service.GetObservations(CurrentPage);
        }

        LoadImageLicenses();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var currentlyUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(currentlyUserId, out int authorId))
        {
            return Challenge();
        }

        Taxa = _service.GetAllTaxa();

        if (SelectedTaxonId == null ||
            !Taxa.Any(t => t.TaxonId == SelectedTaxonId.Value))
        {
            ModelState.AddModelError(
                nameof(SelectedTaxonId),
                "Please select a valid taxon.");
        }

        if (InputObs?.Length >= 200)
        {
            ModelState.AddModelError(
                nameof(InputObs),
                "Write an observation shorter than 200 characters.");
        }

        bool hasImage = InputPhoto != null;
        string? imageExtension = null;

        if (hasImage)
        {
            if (InputPhoto!.Length == 0 ||
                InputPhoto.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(
                    nameof(InputPhoto),
                    "The picture must be smaller than 5 MB.");
            }
            else
            {
                imageExtension = GetImageExtension(InputPhoto);

                if (imageExtension == null)
                {
                    ModelState.AddModelError(
                        nameof(InputPhoto),
                        "Only PNG and JPG pictures are allowed.");
                }
            }

            // A picture cannot be uploaded without a valid license
            if (string.IsNullOrWhiteSpace(SelectedImageLicense) ||
                !ValidLicenses.Contains(SelectedImageLicense))
            {
                ModelState.AddModelError(
                    nameof(SelectedImageLicense),
                    "Please choose a Creative Commons license for your picture.");
            }
        }

        if (!ModelState.IsValid)
        {
            LoadTimelineAfterError();
            return Page();
        }

        string? photoPath = null;
        string? finalPath = null;

        try
        {
            if (hasImage)
            {
                // Use a unique filename so pictures do not overwrite each other
                string fileName =
                    $"{Guid.NewGuid():N}{imageExtension}";

                // Old approach:
                //photoPath = Path.Combine("uploads", InputPhoto.FileName);

                string uploadFolder = Path.Combine(
                    _env.WebRootPath ??
                    Path.Combine(_env.ContentRootPath, "wwwroot"),
                    "uploads");

                Directory.CreateDirectory(uploadFolder);

                photoPath = $"uploads/{fileName}";
                finalPath = Path.Combine(uploadFolder, fileName);

                await using var stream = new FileStream(
                    finalPath, FileMode.CreateNew);

                await InputPhoto!.CopyToAsync(stream);
            }

            // Save the picture and its license together
            var newObservation = new Observation
            {
                Text = InputObs.Trim(),
                AuthorId = authorId,
                TimeStamp = DateTime.Now,
                TaxonId = SelectedTaxonId!.Value,
                ImgPath = photoPath,
                ImageLicense = hasImage
                    ? SelectedImageLicense
                    : null
            };

            _db.Observations.Add(newObservation);
            await _db.SaveChangesAsync();

            return RedirectToPage("Public");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save observation.");

            // Remove the uploaded picture if saving the observation fails
            if (finalPath != null)
            {
                try
                {
                    System.IO.File.Delete(finalPath);
                }
                catch (IOException cleanupError)
                {
                    _logger.LogWarning(
                        cleanupError,
                        "Could not remove failed upload.");
                }
                catch (UnauthorizedAccessException cleanupError)
                {
                    _logger.LogWarning(
                        cleanupError,
                        "Could not remove failed upload.");
                }
            }

            ModelState.AddModelError(
                "",
                "Your observation could not be saved. Please try again.");

            LoadTimelineAfterError();

            return Page();
        }
    }

    private void LoadTimelineAfterError()
    {
        CurrentPage = 1;
        Observations = _service.GetObservations(1);
        LoadImageLicenses();
    }

    // Loads licenses even when observations come from the taxon filter
    private void LoadImageLicenses()
    {
        var observationIds = Observations
            .Select(o => o.PostId)
            .ToList();

        if (observationIds.Count == 0)
        {
            return;
        }

        var licenses = _db.Observations
            .AsNoTracking()
            .Where(o => observationIds.Contains(o.PostId))
            .Select(o => new { o.PostId, o.ImageLicense })
            .ToDictionary(o => o.PostId, o => o.ImageLicense);

        foreach (var observation in Observations)
        {
            if (licenses.TryGetValue(
                observation.PostId, out var license))
            {
                observation.ImageLicense = license;
            }
        }
    }

    // Check the file contents, not just its filename
    private static string? GetImageExtension(IFormFile inputFileImg)
        int obsLength = InputObs.Length;
        if (isImgValid && !string.IsNullOrEmpty(InputObs) && obsLength < 200)
        {
            var result = await _service.addObservation(InputObs, int.Parse(currentlyUserId), SelectedTaxonId.Value, photoPath, InputLocation);

            if (!result.Succeeded)
            {
                // Show the timeline again with the error, and keep what the user typed
                LocationError = result.ErrorMessage;
                Text = InputObs;
                CurrentPage = 1;
                Taxa = _service.GetAllTaxa();
                Observations = _service.GetObservations(CurrentPage);
                return Page();
            }
        }
        return RedirectToPage("Public");
    }

    public bool isValidImgType(IFormFile InputFileImg)
    {
        byte[] checkFileBytes = new byte[8];

        using var stream = inputFileImg.OpenReadStream();

        int bytesRead = stream.Read(
            checkFileBytes, 0, checkFileBytes.Length);

        bool isPng =
            bytesRead >= 8 &&
            checkFileBytes[0] == 0x89 &&
            checkFileBytes[1] == 0x50 &&
            checkFileBytes[2] == 0x4E &&
            checkFileBytes[3] == 0x47 &&
            checkFileBytes[4] == 0x0D &&
            checkFileBytes[5] == 0x0A &&
            checkFileBytes[6] == 0x1A &&
            checkFileBytes[7] == 0x0A;

        bool isJpg =
            bytesRead >= 3 &&
            checkFileBytes[0] == 0xFF &&
            checkFileBytes[1] == 0xD8 &&
            checkFileBytes[2] == 0xFF;

        if (isPng)
        {
            return ".png";
        }

        if (isJpg)
        {
            return ".jpg";
        }

        return null;
    }
}