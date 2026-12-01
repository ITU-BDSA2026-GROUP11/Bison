
using Microsoft.AspNetCore.Http;

namespace Bison.Core.Models;

public class Observation : Post
{
    // Foreign key for the taxon
    public int TaxonId { get; set; }

    // Taxon associated with the observation
    public Taxon Taxon { get; set; } = null!;

    public Taxon getTaxon() => Taxon;

    // Comments on this observation
    public List<Comment> Comments { get; set; } = new();

    // Taxon proposals for this observation
    public List<Proposal> Proposals { get; set; } = new();

    // Path to the uploaded picture
    public string? ImgPath { get; set; }

    // Creative Commons license chosen for the picture
    public string? ImageLicense { get; set; }
}
