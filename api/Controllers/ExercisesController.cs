using Microsoft.AspNetCore.Authorization;

namespace api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ExercisesController(IExerciseService exerciseService) : ControllerBase
{
    private static readonly string[] _validParameters = ["anx", "dep", "str", "slp", "soc", "cdt", "safe", "eng"];

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? parameter, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(parameter) && !_validParameters.Contains(parameter.Trim().ToLowerInvariant()))
            return BadRequest(new { error = $"Invalid parameter '{parameter}'. Valid codes: {string.Join(", ", _validParameters)}" });

        var exercises = await exerciseService.GetAllAsync(parameter, cancellationToken);
        return Ok(exercises);
    }

    [HttpGet("{exerciseId:int}")]
    public async Task<IActionResult> GetById(int exerciseId, CancellationToken cancellationToken)
    {
        var exercise = await exerciseService.GetByIdAsync(exerciseId, cancellationToken);
        return exercise is null ? NotFound(new { error = $"Exercise {exerciseId} not found." }) : Ok(exercise);
    }
}
