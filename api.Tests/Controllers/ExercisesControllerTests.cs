using api.Contracts.Exercises;
using api.Controllers;
using api.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace api.Tests.Controllers;

public class ExercisesControllerTests
{
    private readonly Mock<IExerciseService> _exerciseServiceMock = new();
    private readonly ExercisesController    _sut;

    private static readonly List<ExerciseResponse> SampleExercises =
    [
        new(1, "Box Breathing",       "Calm anxiety",    "anx", "beginner"),
        new(2, "CBT Thought Record",  "Challenge thoughts","dep", "intermediate"),
        new(3, "Sleep Hygiene",       "Better sleep",    "slp", "beginner"),
    ];

    public ExercisesControllerTests()
    {
        _sut = new ExercisesController(_exerciseServiceMock.Object);
    }

    // ── GET /api/exercises ────────────────────────────────────────────────────

    [Fact]
    public async Task GetAll_NoFilter_Returns200WithAllExercises()
    {
        _exerciseServiceMock
            .Setup(s => s.GetAllAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleExercises);

        var result = await _sut.GetAll(null, CancellationToken.None) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);
        result.Value.Should().BeEquivalentTo(SampleExercises);
    }

    [Fact]
    public async Task GetAll_ValidParameterFilter_Returns200WithFilteredExercises()
    {
        var filtered = SampleExercises.Take(1).ToList();
        _exerciseServiceMock
            .Setup(s => s.GetAllAsync("anx", It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        var result = await _sut.GetAll("anx", CancellationToken.None) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task GetAll_InvalidParameter_Returns400()
    {
        var result = await _sut.GetAll("invalid", CancellationToken.None) as BadRequestObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(400);
        _exerciseServiceMock.Verify(s => s.GetAllAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAll_ParameterCaseInsensitive_Returns200()
    {
        _exerciseServiceMock
            .Setup(s => s.GetAllAsync("anx", It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleExercises.Take(1).ToList());

        var result = await _sut.GetAll("ANX", CancellationToken.None) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task GetAll_EmptyList_Returns200WithEmptyArray()
    {
        _exerciseServiceMock
            .Setup(s => s.GetAllAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExerciseResponse>());

        var result = await _sut.GetAll(null, CancellationToken.None) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);
        (result.Value as IEnumerable<ExerciseResponse>).Should().BeEmpty();
    }

    // ── GET /api/exercises/{exerciseId} ───────────────────────────────────────

    [Fact]
    public async Task GetById_ExistingExercise_Returns200()
    {
        var exercise = SampleExercises[0];
        _exerciseServiceMock
            .Setup(s => s.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exercise);

        var result = await _sut.GetById(1, CancellationToken.None) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);
        result.Value.Should().BeEquivalentTo(exercise);
    }

    [Fact]
    public async Task GetById_NonExistentExercise_Returns404()
    {
        _exerciseServiceMock
            .Setup(s => s.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExerciseResponse?)null);

        var result = await _sut.GetById(999, CancellationToken.None) as NotFoundObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(404);
    }

    [Theory]
    [InlineData("anx")]
    [InlineData("dep")]
    [InlineData("str")]
    [InlineData("slp")]
    [InlineData("soc")]
    [InlineData("cdt")]
    [InlineData("safe")]
    [InlineData("eng")]
    public async Task GetAll_AllValidParameters_Return200(string param)
    {
        _exerciseServiceMock
            .Setup(s => s.GetAllAsync(param, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExerciseResponse>());

        var result = await _sut.GetAll(param, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }
}
