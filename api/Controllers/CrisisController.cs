using Microsoft.AspNetCore.Authorization;
using api.Contracts.Crisis;

namespace api.Controllers;

/// <summary>
/// Crisis resources controller — returns emergency contacts and support guidance
/// when a user's journal analysis returns risk_level = "crisis".
/// </summary>
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class CrisisController : ControllerBase
{
    private static readonly CrisisResourcesResponse Resources = new(
        Message: "You are not alone. Immediate help is available. Please reach out to one of the resources below.",
        Resources:
        [
            new CrisisResource(
                Name:             "International Association for Suicide Prevention",
                Type:             "Hotline Directory",
                Contact:          "https://www.iasp.info/resources/Crisis_Centres/",
                Description:      "Find a crisis centre in your country.",
                Available24Hours: true),

            new CrisisResource(
                Name:             "Crisis Text Line",
                Type:             "Text Support",
                Contact:          "Text HOME to 741741",
                Description:      "Free, 24/7 crisis support via text message (US, UK, Canada, Ireland).",
                Available24Hours: true),

            new CrisisResource(
                Name:             "Befrienders Worldwide",
                Type:             "Emotional Support",
                Contact:          "https://www.befrienders.org",
                Description:      "Emotional support for people in crisis around the world.",
                Available24Hours: true),

            new CrisisResource(
                Name:             "Emergency Services",
                Type:             "Emergency",
                Contact:          "911 / 999 / 112 (local emergency number)",
                Description:      "Contact your local emergency services immediately if you or someone else is in immediate danger.",
                Available24Hours: true)
        ],
        ImmediateAdvice: "If you are in immediate danger, please call your local emergency number now. " +
                         "Talk to someone you trust — a friend, family member, or mental health professional. " +
                         "You do not have to face this alone."
    );

    // ── GET /api/crisis/resources ─────────────────────────────────────────────

    [HttpGet("resources")]
    public IActionResult GetResources()
    {
        return Ok(Resources);
    }

    // ── GET /api/crisis/check/{userId} ────────────────────────────────────────
    // Returns crisis resources for a specific user together with their latest risk level.

    [HttpGet("check/{userId:int}")]
    public async Task<IActionResult> CheckUserCrisisStatus(
        int userId,
        [FromServices] ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var latest = await db.JournalEntries
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new { e.RiskLevel, e.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);

        if (latest is null)
            return NotFound(new { error = $"No journal entries found for user {userId}." });

        return Ok(new
        {
            userId,
            latestRiskLevel = latest.RiskLevel,
            isCrisis        = latest.RiskLevel == "crisis",
            checkedAt       = DateTime.UtcNow,
            resources       = latest.RiskLevel == "crisis" ? Resources : null
        });
    }
}
