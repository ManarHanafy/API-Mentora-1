using Microsoft.AspNetCore.Authorization;
using api.Extensions;

namespace api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class JournalsController(IJournalService journalService, ApplicationDbContext db) : ControllerBase
{
    // ── POST /api/journals ─────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SubmitJournalRequest request, CancellationToken cancellationToken)
    {
        // Always derive userId from the JWT token; the request body must NOT contain a user ID
        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var userExists = await db.Users.AnyAsync(u => u.Id == userId, cancellationToken);
        if (!userExists)
            return NotFound(new { error = $"User {userId} not found." });

        try
        {
            var result = await journalService.SubmitAsync(userId.Value, request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { journalId = result.Id }, result);
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
        }
    }

    // ── GET /api/journals/{journalId} ────────────────────────────────────────

    [HttpGet("{journalId:int}")]
    public async Task<IActionResult> GetById(int journalId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var result = await journalService.GetByIdAsync(journalId, cancellationToken);
        if (result is null)
            return NotFound(new { error = $"Journal entry {journalId} not found." });

        if (result.UserId != userId.Value)
            return Forbid();

        return Ok(result);
    }

    // ── GET /api/journals ─────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetHistory(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var history = await journalService.GetHistoryAsync(userId.Value, cancellationToken);
        return Ok(history);
    }

    // ── GET /api/journals/trend ───────────────────────────────────────────────

    [HttpGet("trend")]
    public async Task<IActionResult> GetTrend([FromQuery] int limit = 10, CancellationToken cancellationToken = default)
    {
        if (limit < 1 || limit > 50)
            return BadRequest(new { error = "Limit must be between 1 and 50." });

        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var trend = await db.JournalEntries
            .Where(e => e.UserId == userId)
            .Include(e => e.ParameterScores)
            .OrderByDescending(e => e.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var response = trend
            .OrderBy(e => e.CreatedAt)
            .SelectMany(e => e.ParameterScores.Select(ps => new
            {
                Parameter = ps.Parameter.ToLowerInvariant(),
                Timestamp = e.CreatedAt,
                Value     = ps.NewScore
            }))
            .GroupBy(x => x.Parameter)
            .Select(g => new ParameterTrendResponse(
                g.Key,
                g.OrderBy(p => p.Timestamp)
                 .Select(p => new TrendPoint(p.Timestamp, p.Value))
                 .ToList()))
            .OrderBy(r => r.Parameter)
            .ToList();

        return Ok(response);
    }

    // ── GET /api/journals/parameters ─────────────────────────────────────────

    [HttpGet("parameters")]
    public async Task<IActionResult> GetUserParameterSnapshots([FromQuery] int limit = 100, CancellationToken cancellationToken = default)
    {
        if (limit < 1 || limit > 100)
            return BadRequest(new { error = "Limit must be between 1 and 100." });

        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var entries = await db.JournalEntries
            .Where(e => e.UserId == userId)
            .Include(e => e.ParameterScores)
            .OrderByDescending(e => e.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var snapshots = entries
            .OrderBy(e => e.CreatedAt)
            .Select(e => new
            {
                journalEntryId = e.Id,
                date           = e.CreatedAt,
                riskLevel      = e.RiskLevel,
                parameters     = e.ParameterScores
                    .OrderBy(ps => ps.Parameter)
                    .ToDictionary(ps => ps.Parameter.ToLowerInvariant(), ps => ps.NewScore)
            })
            .ToList();

        return Ok(snapshots);
    }

    // ── PUT /api/journals/{journalId} ─────────────────────────────────────────

    [HttpPut("{journalId:int}")]
    public async Task<IActionResult> Update(int journalId, [FromBody] UpdateJournalRequest request, CancellationToken cancellationToken)
    {
        // Ownership: authenticated user must own the journal
        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var journal = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == journalId, cancellationToken);
        if (journal is null)
            return NotFound(new { error = $"Journal entry {journalId} not found." });

        if (journal.UserId != userId.Value)
            return Forbid();

        try
        {
            var result = await journalService.UpdateAsync(journalId, request, cancellationToken);
            return result is null ? NotFound(new { error = $"Journal entry {journalId} not found." }) : Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
        }
    }

    // ── DELETE /api/journals/{journalId} ──────────────────────────────────────

    [HttpDelete("{journalId:int}")]
    public async Task<IActionResult> Delete(int journalId, CancellationToken cancellationToken)
    {
        // Ownership: authenticated user must own the journal
        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized(new { error = "Invalid token claims." });

        var journal = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == journalId, cancellationToken);
        if (journal is null)
            return NotFound(new { error = $"Journal entry {journalId} not found." });

        if (journal.UserId != userId.Value)
            return Forbid();

        var deleted = await journalService.DeleteAsync(journalId, cancellationToken);
        return deleted ? NoContent() : NotFound(new { error = $"Journal entry {journalId} not found." });
    }
}
