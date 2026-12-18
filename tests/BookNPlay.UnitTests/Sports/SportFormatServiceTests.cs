using BookNPlay.Application.Common.Results;
using BookNPlay.Application.Features.SportFormats.DTOs;
using BookNPlay.Application.Features.SportFormats.Interfaces;
using BookNPlay.Application.Features.SportFormats.Services;
using BookNPlay.Application.Features.Sports.Interfaces;
using BookNPlay.Domain.Entities.Sports;
using Moq;

namespace BookNPlay.UnitTests.Sports;

public class SportFormatServiceTests
{
    private readonly Mock<ISportFormatRepository> _formats = new();
    private readonly Mock<ISportRepository> _sports = new();

    private SportFormatService CreateSut() => new(_formats.Object, _sports.Object);

    private static CreateSportFormatRequest ValidRequest(long sportId = 1)
        => new(sportId, "5-a-side", 5, 4, 3, 60);

    private void SportExists(bool active = true)
        => _sports.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new Sport { Id = 1, Name = "Football", IsActive = active });

    [Fact]
    public async Task Create_UnknownSport_ReturnsNotFound()
    {
        _sports.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync((Sport?)null);

        var result = await CreateSut().CreateAsync(ValidRequest(5), null);

        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Create_InactiveSport_ReturnsBusinessRule()
    {
        SportExists(active: false);

        var result = await CreateSut().CreateAsync(ValidRequest(), null);

        Assert.Equal(ServiceErrorType.BusinessRule, result.ErrorType);
    }

    [Fact]
    public async Task Create_DuplicateNameForSport_ReturnsConflict()
    {
        SportExists();
        _formats.Setup(r => r.NameExistsAsync(1, "5-a-side", 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await CreateSut().CreateAsync(ValidRequest(), null);

        Assert.Equal(ServiceErrorType.Conflict, result.ErrorType);
        _formats.Verify(r => r.CreateAsync(It.IsAny<SportFormat>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_Valid_ReturnsCreatedFormat_WithCreator()
    {
        var actor = Guid.NewGuid();
        SportExists();
        _formats.Setup(r => r.NameExistsAsync(1, "5-a-side", 0, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _formats.Setup(r => r.CreateAsync(It.IsAny<SportFormat>(), It.IsAny<CancellationToken>())).ReturnsAsync(11L);
        _formats.Setup(r => r.GetByIdAsync(11, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SportFormat { Id = 11, SportId = 1, Name = "5-a-side", PlayersPerSide = 5, MinimumStarters = 4, MaximumSubstitutes = 3, DurationMinutes = 60 });

        var result = await CreateSut().CreateAsync(ValidRequest(), actor);

        Assert.True(result.IsSuccess);
        Assert.Equal(11, result.Value!.Id);
        _formats.Verify(r => r.CreateAsync(
            It.Is<SportFormat>(f => f.CreatedBy == actor && f.IsActive && f.SportId == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_Missing_ReturnsNotFound()
    {
        _formats.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync((SportFormat?)null);

        var result = await CreateSut().UpdateAsync(3, new UpdateSportFormatRequest("X1", 5, 4, 2, 60, true), null);

        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Update_ReactivateFormatOfInactiveSport_ReturnsBusinessRule()
    {
        SportExists(active: false);
        _formats.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SportFormat { Id = 3, SportId = 1, Name = "5-a-side", IsActive = false });
        _formats.Setup(r => r.NameExistsAsync(1, "5-a-side", 3, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateSut().UpdateAsync(3, new UpdateSportFormatRequest("5-a-side", 5, 4, 2, 60, true), null);

        Assert.Equal(ServiceErrorType.BusinessRule, result.ErrorType);
        _formats.Verify(r => r.UpdateAsync(It.IsAny<SportFormat>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Delete_Missing_ReturnsNotFound()
    {
        _formats.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync((SportFormat?)null);

        var result = await CreateSut().DeleteAsync(3, null);

        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Delete_Existing_SoftDeletes()
    {
        _formats.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SportFormat { Id = 3, SportId = 1, Name = "5-a-side" });

        var result = await CreateSut().DeleteAsync(3, null);

        Assert.True(result.IsSuccess);
        _formats.Verify(r => r.DeactivateAsync(3, null, It.IsAny<CancellationToken>()), Times.Once);
    }
}