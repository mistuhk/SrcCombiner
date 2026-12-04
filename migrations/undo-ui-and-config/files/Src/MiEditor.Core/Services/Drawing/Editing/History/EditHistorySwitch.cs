
using System.ComponentModel;
using WG.MiEditor.Core.Services.UserPreferences;
using WG.MiEditor.Logging.Abstractions;
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Configuration.AppSettings;

namespace WG.MiEditor.Core.Services.Drawing.Editing.History;

/// <summary>
/// Whether edit history is enabled across recording, edit application, and the
/// editing toolbar.
/// </summary>
public interface IEditHistorySwitch
{
    /// <summary>
    /// Whether undo and redo are on, for this deployment and this user.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Whether this deployment supports edit history at all.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Raised when edit history becomes enabled or disabled for the user.
    /// </summary>
    event EventHandler? Changed;
}

/// <summary>
/// Combines deployment availability and user preference to determine whether edit
/// history is enabled.
/// </summary>
[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IEditHistorySwitch) })]
public sealed class EditHistorySwitch : IEditHistorySwitch
{
    private readonly EditHistoryConfiguration configuration;
    private readonly IUserPreferenceService preferences;

    // What was last reported, so a preference change that cannot alter the answer stays silent.
    private bool reported;

    public EditHistorySwitch(
        EditHistoryConfiguration configuration,
        IUserPreferenceService preferences,
        ILoggerService loggerService)
    {
        this.configuration = configuration;
        this.preferences = preferences;

        if (!configuration.Available)
        {
            // Logged once at startup to explain why undo is unavailable.
            loggerService.Info(
                "Edit history: EditHistoryConfiguration.Available is false, so undo and redo are withdrawn in this deployment. "
                + "Nothing is recorded and the setting is not offered.");
        }

        reported = IsEnabled;

        // Both services are singletons with the same lifetime, so no unsubscription is
        // required and no leak can result.
        preferences.PropertyChanged += OnPreferenceChanged;
    }

    /// <summary>
    /// Available in this deployment, and wanted by this user.
    /// </summary>
    public bool IsEnabled => IsAvailable && preferences.HistoryEnabled;

    public bool IsAvailable => configuration.Available;

    public event EventHandler? Changed;

    private void OnPreferenceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IUserPreferenceService.HistoryEnabled))
        {
            return;
        }

        var current = IsEnabled;

        if (current == reported)
        {
            return;
        }

        reported = current;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
