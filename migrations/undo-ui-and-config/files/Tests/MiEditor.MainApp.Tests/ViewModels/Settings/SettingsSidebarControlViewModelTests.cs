
using CommunityToolkit.Mvvm.Messaging;
using Moq;
using WG.MiEditor.Core.Services;
using WG.MiEditor.Core.Services.Drawing.Editing;
using WG.MiEditor.Core.Services.Drawing.Editing.History;
using WG.MiEditor.Core.Services.Drawing.Editing.SplitFeature;
using WG.MiEditor.Core.Services.MapData;
using WG.MiEditor.Core.Services.Themes;
using WG.MiEditor.Core.Services.UserPreferences;
using WG.MiEditor.MainApp.ViewModels.Settings;
using WG.MiEditor.Tests.Common;
using Xunit;

namespace WG.MiEditor.MainApp.Tests.ViewModels.Settings;

public class SettingsSidebarControlViewModelTests
{
    private readonly Mock<IThemeService> themeService = new();
    private readonly SettingsSidebarControlViewModel sut;

    public SettingsSidebarControlViewModelTests()
    {
        sut = Create(Mock.Of<IUserPreferenceService>(), Mock.Of<IEditHistorySwitch>());
    }

    private SettingsSidebarControlViewModel Create(IUserPreferenceService preferences, IEditHistorySwitch historySwitch) =>
        new(
            new StrongReferenceMessenger(),
            preferences,
            Mock.Of<IEditingUtility>(),
            Mock.Of<IMapDataService>(),
            Mock.Of<IBufferSettingsService>(),
            Mock.Of<ISplitOverlapSettingsService>(),
            Mock.Of<ILpisSettingsService>(),
            themeService.Object,
            historySwitch,
            LpisLayerData.CreateLayers());

    private static Mock<IUserPreferenceService> PreferencesWithHistory(bool enabled)
    {
        var preferences = new Mock<IUserPreferenceService>();
        preferences.SetupProperty(p => p.HistoryEnabled, enabled);
        return preferences;
    }

    private static IEditHistorySwitch Switch(bool available) =>
        Mock.Of<IEditHistorySwitch>(s => s.IsAvailable == available);

    [Theory]
    [InlineData(AppThemeChoice.Light)]
    [InlineData(AppThemeChoice.Dark)]
    [InlineData(AppThemeChoice.Auto)]
    public void SelectThemeCommand_SetsChoiceOnService(AppThemeChoice choice)
    {
        switch (choice)
        {
            case AppThemeChoice.Light:
                sut.SelectLightThemeCommand.Execute(null);
                break;
            case AppThemeChoice.Dark:
                sut.SelectDarkThemeCommand.Execute(null);
                break;
            default:
                sut.SelectAutoThemeCommand.Execute(null);
                break;
        }

        themeService.Verify(t => t.SetTheme(choice), Times.Once);
    }

    [Theory]
    [InlineData(AppThemeChoice.Light, true, false, false)]
    [InlineData(AppThemeChoice.Dark, false, true, false)]
    [InlineData(AppThemeChoice.Auto, false, false, true)]
    public void SelectedFlags_ReflectCurrentChoice(AppThemeChoice choice, bool light, bool dark, bool auto)
    {
        themeService.Setup(t => t.CurrentChoice).Returns(choice);

        Assert.Equal(light, sut.IsLightSelected);
        Assert.Equal(dark, sut.IsDarkSelected);
        Assert.Equal(auto, sut.IsAutoSelected);
    }

    [Theory]
    [InlineData(AppThemeChoice.Light, "Following system: Light")]
    [InlineData(AppThemeChoice.Dark, "Following system: Dark")]
    public void FollowingSystemText_ReflectsResolvedTheme(AppThemeChoice resolved, string expected)
    {
        themeService.Setup(t => t.ResolvedTheme).Returns(resolved);

        Assert.Equal(expected, sut.FollowingSystemText);
    }

    [Fact]
    public void ThemeChanged_RaisesSelectionNotifications()
    {
        var raised = new List<string?>();
        sut.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        themeService.Raise(t => t.ThemeChanged += null, EventArgs.Empty);

        Assert.Contains(nameof(sut.IsLightSelected), raised);
        Assert.Contains(nameof(sut.IsDarkSelected), raised);
        Assert.Contains(nameof(sut.IsAutoSelected), raised);
        Assert.Contains(nameof(sut.FollowingSystemText), raised);
    }

    [Fact]
    public void ToggleTheme_TogglesExpandedState()
    {
        var initial = sut.IsThemeExpanded;

        sut.ToggleThemeCommand.Execute(null);

        Assert.NotEqual(initial, sut.IsThemeExpanded);
    }

    // ---------------------------------------------------------------- history

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IsHistoryAvailable_FollowsTheDeployment(bool available)
    {
        var settings = Create(PreferencesWithHistory(false).Object, Switch(available));

        Assert.Equal(available, settings.IsHistoryAvailable);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IsHistoryEnabled_StartsFromTheStoredPreference(bool stored)
    {
        // Stored true is the case that once threw: setting IsHistoryEnabled writes through
        // Preferences, which must already be assigned when the constructor sets it.
        var settings = Create(PreferencesWithHistory(stored).Object, Switch(available: true));

        Assert.Equal(stored, settings.IsHistoryEnabled);
    }

    [Fact]
    public void ChangingIsHistoryEnabled_WritesThePreference()
    {
        var preferences = PreferencesWithHistory(false);
        var settings = Create(preferences.Object, Switch(available: true));

        settings.IsHistoryEnabled = true;
        Assert.True(preferences.Object.HistoryEnabled);

        settings.IsHistoryEnabled = false;
        Assert.False(preferences.Object.HistoryEnabled);
    }

    [Fact]
    public void ToggleHistory_TogglesExpandedState()
    {
        var initial = sut.IsHistoryExpanded;

        sut.ToggleHistoryCommand.Execute(null);

        Assert.NotEqual(initial, sut.IsHistoryExpanded);
    }
}
