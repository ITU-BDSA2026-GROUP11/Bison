

using System.ComponentModel.DataAnnotations;
using Bison.Infastructure;

namespace Bison.Tests;

public class ObservationTests
{
    private readonly TaxonFilterService _service = new();

    [Fact]
    public void GetObservations_returnsData()
    {
        var repo = new dummyRepository();
        
        var service = new ObservationService(repo, _service);

        var Observations = service.GetObservations();

        Assert.Equal(2, Observations.Count);
    }

    [Fact]
    public async Task ObservationIsAdded()
    {
        var repo = new dummyRepository();
        
        var service = new ObservationService(repo, _service);

        await service.addObservation("Hello world", 7, 7, "ImagePath.png");

        var Observations = service.GetObservations();

        Assert.Equal(3, Observations.Count);
        Assert.Contains(Observations, o => o.Text == "Hello world");
        Assert.Contains(Observations, o => o.ImgPath == "ImagePath.png");
    }

}