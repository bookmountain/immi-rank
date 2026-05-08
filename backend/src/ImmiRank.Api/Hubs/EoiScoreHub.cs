using ImmiRank.Api.Models;
using ImmiRank.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace ImmiRank.Api.Hubs;

public class EoiScoreHub(EoiScoreCalculator calculator) : Hub
{
    /// <summary>
    /// Client calls this whenever any profile field changes.
    /// Hub broadcasts the updated score result back to the caller.
    /// </summary>
    public async Task RecalculateScore(EoiProfile profile)
    {
        var result = calculator.Calculate(profile);
        await Clients.Caller.SendAsync("ScoreUpdated", result);
    }
}
