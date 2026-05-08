using ImmiRank.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImmiRank.Api.Controllers;

[ApiController]
[Route("api/occupations")]
public class OccupationsController(OccupationSearchService search) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
            return Ok(Array.Empty<object>());

        var results = await search.SearchAsync(q);
        return Ok(results);
    }
}
