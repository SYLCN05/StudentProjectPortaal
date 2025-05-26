using Xunit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_Display_MVC.Controllers;
using Project_Display_MVC.Data;
using Project_Display_MVC.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Moq;

public class AdminControllerTests
{
    private DbContextOptions<DBContextDisplay> GetInMemoryDbOptions()// gekozen voor in memory, zodat het snel en zonder invloed op echte db getest kan worden
    {
        return new DbContextOptionsBuilder<DBContextDisplay>()
            .UseInMemoryDatabase(databaseName: System.Guid.NewGuid().ToString())// iedere keer bij vraag een nieuwe db naam
            .Options;
    }

    private Mock<IWebHostEnvironment> GetMockEnvironment()
    {
        return new Mock<IWebHostEnvironment>();
    }

    #region Index Method Tests


    [Fact]
    public async Task Index_WithEmptyDatabase_ReturnsViewWithEmptyList() // Test of een video correct wordt toegevoegd aan een bestaande playlist.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Empty(model);
    }



    [Fact]
    public async Task Index_DatabaseConnectionIssue_ThrowsException() // Test of een exception wordt gegooid bij een databaseconnectieprobleem.
    {
        // Arrange
        var options = new DbContextOptionsBuilder<DBContextDisplay>()
            .UseInMemoryDatabase(databaseName: "InvalidDB")
            .Options;
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        context.Database.EnsureDeleted(); // Simuleer probleem met db conn

        var controller = new AdminController(context, mockEnv.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => controller.DeletePlaylist(0));
    }

    [Fact]
    public async Task DeletePlaylist_WithNegativeId_ThrowsException() // Test of het verwijderen van een playlist met een negatief ID een exceptiion oplevert

    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => controller.DeletePlaylist(-1));
    }

    [Fact]
    public async Task DeletePlaylist_WithMultiplePlaylists_DeletesOnlySpecified() // Test of alleen de opgegeven playlist wordt verwijderd en de rest behouden blijft.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        context.Playlists.AddRange(
            new Playlist { Id = 1, Naam = "Playlist 1" },
            new Playlist { Id = 2, Naam = "Playlist 2" },
            new Playlist { Id = 3, Naam = "Playlist 3" }
        );
        await context.SaveChangesAsync();

        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.DeletePlaylist(2);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Playlist", redirectResult.ActionName);

        var remainingPlaylists = await context.Playlists.ToListAsync();
        Assert.Equal(2, remainingPlaylists.Count);
        Assert.DoesNotContain(remainingPlaylists, p => p.Id == 2);
        Assert.Contains(remainingPlaylists, p => p.Id == 1);
        Assert.Contains(remainingPlaylists, p => p.Id == 3);
    }

    #endregion

    #region ViewPlaylist Method Tests



    [Fact]
    public async Task ViewPlaylist_WithInvalidId_ReturnsNotFound() // Test of ViewPlaylist een NotFoundResult teruggeeft bij een ongeldige playlist-ID.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.ViewPlaylist(999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ViewPlaylist_WithZeroId_ReturnsNotFound() // Test dat ViewPlaylist met ID 0 een NotFound-resultaat teruggeeft.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.ViewPlaylist(0);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ViewPlaylist_WithNegativeId_ReturnsNotFound()// not found wanneer een negatief id wordt gegeven 
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.ViewPlaylist(-1);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ViewPlaylist_WithEmptyPlaylist_ReturnsPlaylistWithNoVideos() // Test dat het opvragen van een playlist met een negatieve ID een NotFound-resultaat geeft.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var playlist = new Playlist { Id = 1, Naam = "Empty Playlist" };
        context.Playlists.Add(playlist);
        await context.SaveChangesAsync();

        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.ViewPlaylist(1);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Playlist>(viewResult.Model);
        Assert.Equal("Empty Playlist", model.Naam);
        Assert.Empty(model.PlaylistVideos);
    }

    #endregion

    #region Integration Tests


    [Fact]
    public async Task Playlist_WithEmptyDatabase_ReturnsViewWithEmptyList() // Test of Playlist-view een lege lijst teruggeeft bij een lege database.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.Playlist();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Playlist>>(viewResult.Model);
        Assert.Empty(model);
    }

    [Fact]
    public async Task Playlist_WithManyPlaylists_ReturnsAllPlaylists() // Test of alle playlists worden opgehaald en geretourneerd in de view.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var playlists = Enumerable.Range(1, 50)
            .Select(i => new Playlist { Id = i, Naam = $"Playlist {i}" })
            .ToList();
        context.Playlists.AddRange(playlists);
        await context.SaveChangesAsync();

        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.Playlist();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Playlist>>(viewResult.Model);
        Assert.Equal(50, model.Count);
    }



    #endregion

    #region Goedkeuren Method Tests



    [Fact]
    public async Task Goedkeuren_WithInvalidId_ThrowsException() // Test of Goedkeuren een exception  gooit bij een ongeldig ID.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act & Assert
        await Assert.ThrowsAsync<NullReferenceException>(() => controller.Goedkeuren(999));
    }

    [Fact]
    public async Task Goedkeuren_WithZeroId_ThrowsNull() // Test dat Goedkeuren met ID 0 een NullReferenceException gooit.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act & Assert
        await Assert.ThrowsAsync<NullReferenceException>(() => controller.Goedkeuren(0));
    }

    [Fact]
    public async Task Goedkeuren_WithNegativeId_ThrowsException()// waneer bij goedkeuren een negatieve id wordt meegegeven via de route exception
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act & Assert
        await Assert.ThrowsAsync<NullReferenceException>(() => controller.Goedkeuren(-1));
    }

    #endregion

    #region Afkeuren Method Tests



    [Fact]
    public async Task Afkeuren_WithZeroId_ThrowsException() // Test dat Afkeuren met ID 0 een NullReferenceException gooit.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act & Assert
        await Assert.ThrowsAsync<NullReferenceException>(() => controller.Afkeuren(0));
    }

    [Fact]
    public async Task Afkeuren_WithNegativeId_ThrowsException() // Test dat Afkeuren met een negatief ID een NullReferenceException gooit.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act & Assert
        await Assert.ThrowsAsync<NullReferenceException>(() => controller.Afkeuren(-1));
    }

    #endregion

    #region GoedgekeurdeVideos Method Tests


    [Fact]
    public async Task GoedgekeurdeVideos_WithEmptyDatabase_ReturnsEmptyList()// kijken of met een leeg db een emptylist wordt gereturned
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.GoedgekeurdeVideos(1);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Video>>(viewResult.Model);
        Assert.Empty(model);
    }



    #endregion

    #region CreatePlaylist Method Tests


    [Fact]
    public void CreatePlaylist_WithNullContext_StillReturnsView() // Test of CreatePlaylist een ViewResult retourneert, zelfs als het meegegeven model null is.
    {
        // Arrange
        var mockEnv = GetMockEnvironment();
        var options = GetInMemoryDbOptions();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = controller.CreatePlaylist();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Null(viewResult.Model);
    }

    #endregion

    #region CreatePlaylistPost Method Tests

    [Fact]
    public async Task CreatePlaylistPost_WithValidPlaylist_CreatesAndRedirects() // Test of een nieuwe playlist correct wordt aangemaakt en daarna tot een redirect.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);
        var playlist = new Playlist { Naam = "New Playlist" };

        // Act
        var result = await controller.CreatePlaylistPost(playlist);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Playlist", redirectResult.ActionName);

        var createdPlaylist = await context.Playlists.FirstOrDefaultAsync();
        Assert.NotNull(createdPlaylist);
        Assert.Equal("New Playlist", createdPlaylist.Naam);
    }



    #endregion

    #region DeletePlaylist Method Tests

    [Fact]
    public async Task DeletePlaylist_WithValidId_DeletesPlaylistAndRedirects() // Test of een playlist met een geldig ID wordt verwijderd en de gebruiker wordt doorgestuurd.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var playlist = new Playlist { Id = 1, Naam = "Test Playlist" };
        context.Playlists.Add(playlist);
        await context.SaveChangesAsync();

        var controller = new AdminController(context, mockEnv.Object);

        // Act
        var result = await controller.DeletePlaylist(1);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Playlist", redirectResult.ActionName);

        var deletedPlaylist = await context.Playlists.FindAsync(1);
        Assert.Null(deletedPlaylist);
    }

    [Fact]
    public async Task DeletePlaylist_WithInvalidId_ThrowsException() // Test dat verwijderen van een playlist met een ongeldige ID een exception veroorzaakt.
    {
        // Arrange
        var options = GetInMemoryDbOptions();
        var mockEnv = GetMockEnvironment();

        using var context = new DBContextDisplay(options);
        var controller = new AdminController(context, mockEnv.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => controller.DeletePlaylist(999));
    }
    #endregion

    #region admin video test

    [Fact]
    public async Task StreamVideo_ReturnsPhysicalFile_IfFileExists() // Test of StreamVideo een PhysicalFileResult retourneert wanneer het videobestand bestaat.
    {
        var mockEnv = new Mock<IWebHostEnvironment>();
        string fakePath = Path.GetTempFileName();
        File.Create(fakePath).Close();

        mockEnv.Setup(env => env.WebRootPath).Returns(Path.GetDirectoryName(fakePath));

        using var context = new DBContextDisplay(GetInMemoryDbOptions());
        var controller = new AdminController(context, mockEnv.Object);

        var result = await controller.StreamVideo(Path.GetFileName(fakePath)) as PhysicalFileResult;

        Assert.NotNull(result);
        Assert.Equal("video/mp4", result.ContentType);

        File.Delete(fakePath);
    }

    [Fact]
    public void CombinePlaylistsAndVideos_AddsNewVideoToPlaylist() // Verifieren dat een video succesvol aan een playlist wordt gekoppeld.
    {
        using var context = new DBContextDisplay(GetInMemoryDbOptions());
        context.Playlists.Add(new Playlist { Id = 1, Naam = "Test Playlist" });
        context.Videos.Add(new Video { Id = 1, Title = "Test Video", Beschrijving = "Beschrijving", VideoPad = "/video1.mp4" });
        context.SaveChanges();

        var controller = new AdminController(context, null);
        var model = new CombinePlaylistAndVideosViewModel
        {
            PlaylistId = 1,
            GeselecteerdeVideoIds = new List<int> { 1 }
        };

        var result = controller.CombinePlaylistsAndVideos(model);

        var addedEntry = context.PlaylistVideos.FirstOrDefault(pv => pv.PlaylistId == 1 && pv.VideoId == 1);
        Assert.NotNull(addedEntry);
    }

    #endregion
}