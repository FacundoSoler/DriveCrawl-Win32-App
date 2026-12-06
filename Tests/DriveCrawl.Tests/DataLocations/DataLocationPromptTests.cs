using System.Windows;
using DriveCrawl_Win32_App.Models;
using DriveCrawl_Win32_App.Services;
using DriveCrawl_Win32_App.Views;
using NSubstitute;

namespace DriveCrawl.Tests.DataLocations;

public sealed class DataLocationPromptTests : IDisposable
{
    private readonly DataLocationTestContext _context = new();
    private readonly IUserDialogs _dialogs = Substitute.For<IUserDialogs>();

    public void Dispose() => _context.Dispose();

    [Fact]
    public void Constructor_NullDependencies_Throw()
    {
        Should.Throw<ArgumentNullException>(() => new DataLocationPrompt(null!, _dialogs));
        Should.Throw<ArgumentNullException>(() => new DataLocationPrompt(_context.CreateService(), null!));
    }

    [Fact]
    public void ExplainUnwritableLocation_WhenTheKnownLocationIsUnwritable_WarnsWithItsPath()
    {
        var service = _context.CreateServiceWithUnwritableSavedLocation(DataLocation.AppFolder);

        new DataLocationPrompt(service, _dialogs).ExplainUnwritableLocation();

        _dialogs.Received(1).Notify(
            Arg.Is<string>(m => m.Contains(_context.Paths.GetDatabasePath(DataLocation.AppFolder))),
            Arg.Any<string>(), MessageBoxImage.Warning);
    }

    [Fact]
    public void ExplainUnwritableLocation_PlainFirstRun_ShowsNothing()
    {
        var service = _context.CreateService();
        service.TryResolveWithoutAsking();

        new DataLocationPrompt(service, _dialogs).ExplainUnwritableLocation();

        _dialogs.DidNotReceiveWithAnyArgs().Notify(default!, default!, default);
    }

    [Fact]
    public void ApplyInitialChoice_TargetAlreadyHasALibrary_TellsTheUserItWillBeUsed()
    {
        _context.CreateLibraryAt(DataLocation.AppFolder);
        _context.CreateLibraryAt(DataLocation.UserProfile);
        var service = _context.CreateServiceWithUnwritableSavedLocation(DataLocation.AppFolder);

        new DataLocationPrompt(service, _dialogs).ApplyInitialChoice(DataLocation.UserProfile, copyUnwritableLibrary: true);

        _dialogs.Received(1).Notify(Arg.Is<string>(m => m.Contains("already exists")), Arg.Any<string>(), MessageBoxImage.Information);
    }

    [Fact]
    public void ApplyInitialChoice_CopyFails_SavesTheChoiceAndWarns()
    {
        _context.CreateLibraryAt(DataLocation.UserProfile);
        var service = _context.CreateServiceWithUnwritableSavedLocation(DataLocation.UserProfile);
        // A file where the target folder should be makes creating that folder fail.
        File.WriteAllText(Path.GetDirectoryName(_context.Paths.GetDatabasePath(DataLocation.AppFolder))!, "blocker");

        new DataLocationPrompt(service, _dialogs).ApplyInitialChoice(DataLocation.AppFolder, copyUnwritableLibrary: true);

        _context.SettingsStore.Load().ShouldBe(new AppSettings(DataLocation.AppFolder));
        _dialogs.Received(1).Notify(Arg.Is<string>(m => m.Contains("could not be copied")), Arg.Any<string>(), MessageBoxImage.Warning);
    }
}
