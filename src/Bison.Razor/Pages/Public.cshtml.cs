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

    // Valid Creative Commons licenses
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

    public List<TaxonDTO> Taxa { get; set; } = new();

    [BindProperty]
    public int? SelectedTaxonId { get; set; }

    public string? SelectedTaxonName { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "A description is required.")]
    public string InputObs { get; set; } = "";

    [BindProperty]
    public IFormFile? InputPhoto { get; set; }

    [BindProperty]
    public string? SelectedImageLicense { get; set; }

    [BindProperty]
    public string? InputLocation { get; set; }

    public string? LocationError { get; set; }

    public PublicModel(IObservationService service, BisonDBContext db, IWebHostEnvironment env, ILogger<PublicModel> logger)
    {
        _service = service;
        _db = db;
        _env = env;
        _logger = logger;
    }

    public ActionResult OnGet([FromQuery] int? page, [FromQuery] int? taxon)
    {
        // Use page 1 if no valid page is given
        CurrentPage = Math.Max(1, page ?? 1);

        Taxa = _service.GetAllTaxa();
        SelectedTaxonId = taxon;

        if (taxon.HasValue)
        {
            Observations = _service.GetObservationsByTaxon(taxon.Value, CurrentPage);
            SelectedTaxonName = Taxa.FirstOrDefault(t => t.TaxonId == taxon.Value)?.Name;
        }
        else
        {
            Observations = _service.GetObservations(CurrentPage);
        }

        LoadImageLicenses();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var currentlyUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(currentlyUserId, out int authorId))
        {
            return Challenge();
        }

        Taxa = _service.GetAllTaxa();

        // Check if the selected taxon is valid
        if (SelectedTaxonId == null || !Taxa.Any(t => t.TaxonId == SelectedTaxonId.Value))
        {
            ModelState.AddModelError(nameof(SelectedTaxonId), "Please select a valid taxon.");
        }

        // Check the observation length
        if (InputObs?.Length >= 200)
        {
            ModelState.AddModelError(nameof(InputObs), "Write an observation shorter than 200 characters.");
        }

        string? imageExtension = null;

        if (InputPhoto != null)
        {
            // Check the image size
            if (InputPhoto.Length == 0 || InputPhoto.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(InputPhoto), "The picture must be smaller than 5 MB.");
            }
            else
            {
                imageExtension = GetImageExtension(InputPhoto);

                if (imageExtension == null)
                {
                    ModelState.AddModelError(nameof(InputPhoto), "Only PNG and JPG pictures are allowed.");
                }
            }

            // Check if a valid license is selected
            if (string.IsNullOrWhiteSpace(SelectedImageLicense) || !ValidLicenses.Contains(SelectedImageLicense))
            {
                ModelState.AddModelError(nameof(SelectedImageLicense), "Please choose a Creative Commons license for your picture.");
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
            if (InputPhoto != null)
            {
                // Give the image a unique filename
                string fileName = $"{Guid.NewGuid():N}{imageExtension}";

                string uploadFolder = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads");

                Directory.CreateDirectory(uploadFolder);

                photoPath = $"uploads/{fileName}";
                string uploadPath = Path.Combine(uploadFolder, fileName);

                await using var stream = new FileStream(uploadPath, FileMode.CreateNew);
                finalPath = uploadPath;

                await InputPhoto.CopyToAsync(stream);
            }

            // Save the observation and license in the same transaction
            await using var transaction = photoPath != null ? await _db.Database.BeginTransactionAsync() : null;

            // Add the observation and validate the location
            var result = await _service.addObservation(InputObs.Trim(), authorId, SelectedTaxonId!.Value, photoPath, InputLocation);

            if (!result.Succeeded)
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync();
                }

                LocationError = result.ErrorMessage;

                DeleteUploadedImage(finalPath);
                LoadTimelineAfterError();

                return Page();
            }

            // Save the image license on the new observation
            if (photoPath != null)
            {
                var observation = await _db.Observations.SingleAsync(o => o.ImgPath == photoPath);

                observation.ImageLicense = SelectedImageLicense;

                await _db.SaveChangesAsync();
            }

            if (transaction != null)
            {
                await transaction.CommitAsync();
            }

            return RedirectToPage("Public");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save observation.");

            DeleteUploadedImage(finalPath);

            ModelState.AddModelError("", "Your observation could not be saved. Please try again.");

            LoadTimelineAfterError();

            return Page();
        }
    }

    // Load the timeline again after an error
    private void LoadTimelineAfterError()
    {
        Text = InputObs;
        CurrentPage = 1;
        Taxa = _service.GetAllTaxa();
        Observations = _service.GetObservations(CurrentPage);

        LoadImageLicenses();
    }

    // Load the licenses for the observations
    private void LoadImageLicenses()
    {
        var observationIds = Observations.Select(o => o.PostId).ToList();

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
            if (licenses.TryGetValue(observation.PostId, out var license))
            {
                observation.ImageLicense = license;
            }
        }
    }

    // Check if the image is valid
    public bool isValidImgType(IFormFile InputFileImg)
    {
        return GetImageExtension(InputFileImg) != null;
    }

    // Check the actual contents of the image
    private static string? GetImageExtension(IFormFile inputFileImg)
    {
        byte[] checkFileBytes = new byte[8];

        using var stream = inputFileImg.OpenReadStream();

        int bytesRead = 0;

        while (bytesRead < checkFileBytes.Length)
        {
            int read = stream.Read(checkFileBytes, bytesRead, checkFileBytes.Length - bytesRead);

            if (read == 0)
            {
                break;
            }

            bytesRead += read;
        }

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

    // Delete the image if the observation could not be saved
    private void DeleteUploadedImage(string? finalPath)
    {
        if (finalPath == null)
        {
            return;
        }

        try
        {
            System.IO.File.Delete(finalPath);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Could not remove failed upload.");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Could not remove failed upload.");
        }
    }
}
