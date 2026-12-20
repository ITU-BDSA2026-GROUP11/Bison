using Bison.Infastructure.DTO;
using Bison.Infastructure.Repositories;
using Bison.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Bison.Tests;

// Handles database access for observations, comments, and proposals
public class dummyRepository : IPostRepository
{
    private readonly List<PostDTO> _observationsTest = new()
    {
        new PostDTO{PostId = 1, Author = "The Grinch", Text = "Max", TimeStamp = "1"},
        new PostDTO{PostId = 2, Author = "Horton", Text = "Kangaroo", TimeStamp = "2"}
    };
    
    public List<PostDTO> GetObservations(int page, int pageSize)
    {
        return _observationsTest;
    }


    private static string GetDisplayName(Author? author)
    {
        var name = author?.Name;

        if (string.IsNullOrWhiteSpace(name) || name.Contains('@'))
        {
            return "Unknown user";
        }

        return name;
    }

    public List<PostDTO> GetObservationsFromAuthor(string author, int page, int pageSize)
    {
        return _observationsTest;
    }

    public PostDTO? GetObservation(int id)
    {
        return null;
    }

    public List<PostDTO> GetComments(int observationId)
    {
        return null;
    }
    
    public List<proposalDTO> GetProposals(int observationId)
    {
        return null;
    }

    public List<Observation> GetAllObservationsWithTaxa()
    {
        return null;
    }

    public Taxon? GetTaxon(int taxonId)
    {
        return null;
    }

    public List<TaxonDTO> GetAllTaxa()
    {
        return null;
    }

    public async Task addObservation(string text, int authorID, int taxonId, string imgPath, string? imageLicense)
    {
        var TestObservation = new Observation
        {
            PostId = 3,
            Text = text,
            AuthorId = authorID,
            TimeStamp = DateTime.MinValue,
            TaxonId = taxonId,
            ImgPath = imgPath
        };

        _observationsTest.Add(new PostDTO
        {
            PostId = TestObservation.PostId,
            Text = TestObservation.Text,
            Author = "Seuss",
            TimeStamp = TestObservation.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
            ImgPath = TestObservation.ImgPath
        });

    }

    public int CreateComment(int observationId, int authorId, string text)
    {
        return 0;
    }

    public int CreateProposal(int observationId, int authorId, int taxonId, string text)
    {
        return 0;
    }


}   