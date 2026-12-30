using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Savanna.API.Controllers;
using Savanna.API.GameRunner;
using Savanna.API.Persistence;
using xUnit.Tests.Savanna.TestDoubles;
using xUnit.Tests.Savanna.Web.TestDoubles;

namespace xUnit.Tests.Savanna.Web;

// The controller turns the running game into a save for the signed-in user; the repository itself is mocked
[Trait("Category", "Api")]
public class SavesControllerTests
{
    private const string UserId = "user-1";

    [Fact]
    public async Task Save_WhenGameIsRunning_ShouldSaveItForCurrentUserWithCountsPerSpecies()
    {
        // Arrange
        var manager = new GameSessionManager(TestGameServices.Create().GetRequiredService<IServiceScopeFactory>());
        GameSession session = manager.Start();
        session.TryAddAnimal(TestSpecies.PreyId);
        session.TryAddAnimal(TestSpecies.PreyId);
        session.TryAddAnimal(TestSpecies.PredatorId);

        var expectedCounts = new Dictionary<string, int>
        {
            [TestSpecies.PreyId.Value] = 2,
            [TestSpecies.PredatorId.Value] = 1
        };
        var summary = new GameSaveSummary(session.Id, "Game", 0, DateTime.UtcNow, expectedCounts);

        var repositoryMock = new Mock<IGameSaveRepository>();
        repositoryMock
            .Setup(repository => repository.SaveAsync(UserId, It.IsAny<GameSaveData>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);

        SavesController controller = CreateController(repositoryMock.Object, manager);

        // Act
        ActionResult<GameSaveSummary> result = await controller.Save(new SaveGameRequest(session.Id), CancellationToken.None);

        // Assert
        result.Value.Should().BeSameAs(summary);
        repositoryMock.Verify(repository => repository.SaveAsync(
            UserId,
            It.Is<GameSaveData>(data => data.Id == session.Id && data.AnimalCounts.Count == 2
                && data.AnimalCounts[TestSpecies.PreyId.Value] == 2 && data.AnimalCounts[TestSpecies.PredatorId.Value] == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // Initialize the controller with a signed-in user, as [Authorize] would leave it
    private static SavesController CreateController(IGameSaveRepository repository, GameSessionManager manager)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, UserId)], "Test"));

        return new SavesController(repository, manager)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
    }
}
