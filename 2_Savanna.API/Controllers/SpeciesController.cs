using Microsoft.AspNetCore.Mvc;
using Savanna.Core.Services;

namespace Savanna.API.Controllers;

[ApiController]
[Route("api/species")]
public sealed class SpeciesController(SpeciesRegistry species) : ControllerBase
{
    [HttpGet]
    public IEnumerable<SpeciesResponse> List() =>
        species.All.Select(static descriptor => new SpeciesResponse(
            descriptor.Id.Value,
            descriptor.DisplayName,
            descriptor.Symbol,
            descriptor.Key.ToString()));
}

public sealed record SpeciesResponse(string Id, string DisplayName, string Symbol, string Key);
