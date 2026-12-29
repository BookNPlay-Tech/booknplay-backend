using BookNPlay.Application.Common.Results;
using BookNPlay.Application.Features.Sports.DTOs;
using BookNPlay.Application.Features.Sports.Interfaces;
using BookNPlay.Application.Features.Sports.Services;
using BookNPlay.Domain.Entities.Sports;
using Moq;
using System.Timers;

namespace BookNPlay.UnitTests.Sports;

public class SportServiceTests
{
    private readonly Mock<ISportRepository> _repo = new();

    private SportService CreateSut() => new(_repo.Object);

    [Fact]
    public async Task GetAll_PassesIncludeInactiveFlag_AndMapsResults()
    {
        IReadOnlyList<Sport> sports = new List<Sport> { new() { Id = 1, Name = "Football", IsActive = true } };
        _repo.Setup(r => r.GetAllAsync(true, It.IsAny<CancellationToken>())).ReturnsAsync(sports);

        var result = await CreateSut().GetAllAsync(true);

        Assert.Single(result);
        Assert.Equal("Football", result[0].Name);
    }

    [Fact]
    public async Task GetById_Missing_ReturnsNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Sport?)null);

        var result = await CreateSut().GetByIdAsync(99);

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Create_DuplicateName_ReturnsConflict_AndDoesNotInsert()
    {
        _repo.Setup(r => r.NameExistsAsync("Football", 0, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await CreateSut().CreateAsync(new CreateSportRequest("Football", null, 1), null);

        Assert.Equal(ServiceErrorType.Conflict, result.ErrorType);
        _repo.Verify(r => r.CreateAsync(It.IsAny<Sport>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_Valid_TrimsNameAndSetsCreator()
    {
        var actor = Guid.NewGuid();
        _repo.Setup(r => r.NameExistsAsync("Padel", 0, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _repo.Setup(r => r.CreateAsync(It.IsAny<Sport>(), It.IsAny<CancellationToken>())).ReturnsAsync(7L);
        _repo.Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
             .ReturnsAsync(new Sport { Id = 7, Name = "Padel", IsActive = true });

        var result = await CreateSut().CreateAsync(new CreateSportRequest("  Padel ", null, 7), actor);

        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value!.Id);
        _repo.Verify(r => r.CreateAsync(
            It.Is<Sport>(s => s.Name == "Padel" && s.CreatedBy == actor && s.IsActive),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_Missing_ReturnsNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync((Sport?)null);

        var result = await CreateSut().UpdateAsync(5, new UpdateSportRequest("X1", null, 1, true), null);

        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Update_DuplicateNameOfAnotherSport_ReturnsConflict()
    {
        _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new Sport { Id = 1, Name = "Football", IsActive = true });
        _repo.Setup(r => r.NameExistsAsync("Cricket", 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await CreateSut().UpdateAsync(1, new UpdateSportRequest("Cricket", null, 1, true), null);

        Assert.Equal(ServiceErrorType.Conflict, result.ErrorType);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Sport>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Update_DeactivateWithActiveFormats_ReturnsBusinessRule()
    {
        _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new Sport { Id = 1, Name = "Football", IsActive = true });
        _repo.Setup(r => r.NameExistsAsync("Football", 1, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _repo.Setup(r => r.CountActiveFormatsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(3);

        var result = await CreateSut().UpdateAsync(1, new UpdateSportRequest("Football", null, 1, false), null);

        Assert.Equal(ServiceErrorType.BusinessRule, result.ErrorType);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Sport>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Delete_Missing_ReturnsNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((Sport?)null);

        var result = await CreateSut().DeleteAsync(1, null);

        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Delete_WithActiveFormats_ReturnsBusinessRule_AndDoesNotDeactivate()
    {
        _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new Sport { Id = 1, Name = "Football" });
        _repo.Setup(r => r.CountActiveFormatsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var result = await CreateSut().DeleteAsync(1, null);

        Assert.Equal(ServiceErrorType.BusinessRule, result.ErrorType);
        _repo.Verify(r => r.DeactivateAsync(It.IsAny<long>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Delete_NoActiveFormats_SoftDeletes()
    {
        var actor = Guid.NewGuid();
        _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new Sport { Id = 1, Name = "Football" });
        _repo.Setup(r => r.CountActiveFormatsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var result = await CreateSut().DeleteAsync(1, actor);

        Assert.True(result.IsSuccess);
        _repo.Verify(r => r.DeactivateAsync(1, actor, It.IsAny<CancellationToken>()), Times.Once);
    }
}