using Mapster;
using Microsoft.EntityFrameworkCore;
using api.Persistence;
using api.Entities;
using api.Contracts.Journals;
using api.Contracts.AI;
using api.Contracts.Exercises;

namespace api.Services;

public class JournalService(ApplicationDbContext db, IAIService ai, ILogger<JournalService> logger) : IJournalService
{
    // ── Submit ────────────────────────────────────────────────────────────────

    public async Task<JournalResponse> SubmitAsync(int userId, SubmitJournalRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Journal submit — user {UserId}", userId);

        var snapshot = await LoadUserSnapshotAsync(userId, cancellationToken);
        var entry    = new JournalEntry
        {
            UserId    = userId,
            Content   = request.Content,
            RiskLevel = "normal",
            Tags      = new List<string>()
        };

        db.JournalEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);

        var currentScores = snapshot.ToParametersDictionary();
        AIAnalysisResult analysis;
        try
        {
            logger.LogInformation("Calling AI API for journal {JournalId} — user {UserId}", entry.Id, userId);
            analysis = await ai.AnalyseAsync(request.Content, currentScores, cancellationToken);
            logger.LogInformation("AI API responded for journal {JournalId}: Risk={Risk}", entry.Id, analysis.RiskLevel);
        }
        catch (Exception ex)
        {
            // AI failure: remove the partially-created journal entry and re-throw so the caller gets a 503
            logger.LogError(ex, "AI API failed for journal {JournalId} (user {UserId}). Rolling back journal entry.", entry.Id, userId);
            db.JournalEntries.Remove(entry);
            await db.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("AI analysis service is currently unavailable. Journal entry has been rolled back and was not saved.", ex);
        }

        await PersistAnalysisResultsAsync(entry, analysis, cancellationToken);
        await UpdateUserSnapshotAsync(snapshot, analysis, entry.Id, cancellationToken);

        logger.LogInformation("Journal {JournalId} saved. Risk={Risk} User={UserId}", entry.Id, entry.RiskLevel, userId);

        return await BuildJournalResponseAsync(entry, cancellationToken);
    }

    // ── History ───────────────────────────────────────────────────────────────

    public async Task<IEnumerable<JournalSummaryResponse>> GetHistoryAsync(int userId, CancellationToken cancellationToken = default)
    {
        var entries = await db.JournalEntries
            .Where(e => e.UserId == userId)
            .Include(e => e.ParameterScores)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

        return entries.Adapt<List<JournalSummaryResponse>>();
    }

    // ── Get by ID ─────────────────────────────────────────────────────────────

    public async Task<JournalResponse?> GetByIdAsync(int journalEntryId, CancellationToken cancellationToken = default)
    {
        var entry = await LoadJournalEntryFullAsync(journalEntryId, cancellationToken);
        if (entry is null) return null;
        return await BuildJournalResponseAsync(entry, cancellationToken);
    }

    // ── Update ────────────────────────────────────────────────────────────────

    public async Task<JournalResponse?> UpdateAsync(int journalEntryId, UpdateJournalRequest request, CancellationToken cancellationToken = default)
    {
        var entry = await LoadJournalEntryFullAsync(journalEntryId, cancellationToken);
        if (entry is null) return null;

        logger.LogInformation("Journal update — entry {JournalId}", journalEntryId);

        var snapshot = await LoadUserSnapshotAsync(entry.UserId, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        entry.Content = request.Content;
        ClearJournalAnalysis(entry);
        await db.SaveChangesAsync(cancellationToken);

        var currentScores = snapshot.ToParametersDictionary();
        AIAnalysisResult analysis;
        try
        {
            logger.LogInformation("Calling AI API for journal update {JournalId}", journalEntryId);
            analysis = await ai.AnalyseAsync(request.Content, currentScores, cancellationToken);
            logger.LogInformation("AI API responded for journal update {JournalId}: Risk={Risk}", journalEntryId, analysis.RiskLevel);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "AI API failed during update of journal {JournalId}. Rolling back content change.", journalEntryId);
            await transaction.RollbackAsync(cancellationToken);
            throw new InvalidOperationException("AI analysis service is currently unavailable. Journal was not updated.", ex);
        }

        await PersistAnalysisResultsAsync(entry, analysis, cancellationToken);
        await UpdateUserSnapshotAsync(snapshot, analysis, entry.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Journal {JournalId} updated. Risk={Risk}", entry.Id, entry.RiskLevel);

        return await BuildJournalResponseAsync(entry, cancellationToken);
    }

    // ── Delete ────────────────────────────────────────────────────────────────

    public async Task<bool> DeleteAsync(int journalEntryId, CancellationToken cancellationToken = default)
    {
        var entry = await db.JournalEntries.FindAsync(new object[] { journalEntryId }, cancellationToken: cancellationToken);
        if (entry is null) return false;

        db.JournalEntries.Remove(entry);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Journal {JournalId} deleted", journalEntryId);
        return true;
    }

    // ── Private Helpers ───────────────────────────────────────────────────────

    private async Task<UserParameterSnapshot> LoadUserSnapshotAsync(int userId, CancellationToken ct)
    {
        var snapshot = await db.UserParameterSnapshots.FirstOrDefaultAsync(s => s.UserId == userId, ct);
        if (snapshot is null)
            throw new InvalidOperationException($"No parameter snapshot found for user {userId}.");
        return snapshot;
    }

    private async Task<JournalEntry?> LoadJournalEntryFullAsync(int id, CancellationToken ct) =>
        await db.JournalEntries
            .Include(e => e.MatchedItems)
            .Include(e => e.ParameterScores)
            .Include(e => e.SuggestedExercises).ThenInclude(se => se.Exercise)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

    private void ClearJournalAnalysis(JournalEntry entry)
    {
        db.MatchedItems.RemoveRange(entry.MatchedItems);
        db.ParameterScores.RemoveRange(entry.ParameterScores);
        db.SuggestedExercises.RemoveRange(entry.SuggestedExercises);
        entry.Tags = new List<string>();
    }

    private async Task PersistAnalysisResultsAsync(JournalEntry entry, AIAnalysisResult analysis, CancellationToken ct)
    {
        entry.RiskLevel = analysis.RiskLevel;
        entry.Tags      = analysis.Tags;

        foreach (var item in analysis.MatchedItems)
        {
            db.MatchedItems.Add(new MatchedItem
            {
                JournalEntryId = entry.Id,
                ItemId         = item.ItemId,
                Parameter      = item.Parameter,
                Intensity      = item.Intensity,
                MatchText      = item.MatchText,
                Reason         = item.Reason
            });
        }

        foreach (var (param, delta) in analysis.Deltas)
        {
            db.ParameterScores.Add(new ParameterScore
            {
                JournalEntryId = entry.Id,
                Parameter      = param,
                Delta          = delta,
                NewScore       = analysis.NewScores.GetValueOrDefault(param)
            });
        }

        foreach (var suggestion in analysis.SuggestedExercises)
        {
            db.SuggestedExercises.Add(new SuggestedExercise
            {
                JournalEntryId = entry.Id,
                ExerciseId     = suggestion.ExerciseId,
                Parameter      = suggestion.Parameter,
                ScoreRange     = suggestion.ScoreRange
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task UpdateUserSnapshotAsync(UserParameterSnapshot snapshot, AIAnalysisResult analysis, int journalEntryId, CancellationToken ct)
    {
        snapshot.UpdateFromDictionary(analysis.NewScores);
        snapshot.LatestJournalEntryId = journalEntryId;
        await db.SaveChangesAsync(ct);
    }

    private async Task<JournalResponse> BuildJournalResponseAsync(JournalEntry entry, CancellationToken ct)
    {
        var fullEntry = await LoadJournalEntryFullAsync(entry.Id, ct) ?? entry;

        var matchedItems = fullEntry.MatchedItems
            .Select(m => new MatchedItemResponse(m.Id, m.ItemId, m.Parameter.ToLowerInvariant(), m.Intensity, m.MatchText, m.Reason, m.JournalEntryId))
            .ToList();

        var deltas    = fullEntry.ParameterScores.ToDictionary(ps => ps.Parameter.ToLowerInvariant(), ps => ps.Delta);
        var newScores = fullEntry.ParameterScores.ToDictionary(ps => ps.Parameter.ToLowerInvariant(), ps => ps.NewScore);

        var exercises = fullEntry.SuggestedExercises
            .Select(se => new SuggestedExerciseResponse(se.ExerciseId, se.Parameter.ToLowerInvariant(), se.ScoreRange))
            .ToList();

        return new JournalResponse(
            fullEntry.Id,
            fullEntry.UserId,
            fullEntry.Content,
            fullEntry.CreatedAt,
            fullEntry.RiskLevel,
            fullEntry.Tags,
            matchedItems,
            deltas,
            newScores,
            exercises
        );
    }
}
