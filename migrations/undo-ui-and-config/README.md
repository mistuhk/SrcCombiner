# Undo and redo: the configuration fix and the UI

Two things, one package. 38 files: 35 changed, 3 new. +472 −47.

1. **The deployment switch now works.** `ApplicationSettings.EditHistory` is renamed to
   `EditHistoryConfiguration`, to match the appsettings key.
2. **The Undo and Redo UI is ported from the pre-.NET 10 copy:** the toolbar buttons, the settings
   switch, and the toolbar's reply to `ResetToolbarState`.

## 1. The configuration fix

Every appsettings file has `ApplicationSettings:EditHistoryConfiguration` with `"Available": false`.
The property was named `EditHistory`, and the configuration binder matches keys to property names,
so the block was never read and the record's default, `Available = true`, applied in every
environment.

Checked by running the real binder (Microsoft.Extensions.Configuration.Json and Binder 10.0.10,
the repository's versions) over all five appsettings files with a copy of the record:

| Holder property name | Bound `Available` |
| --- | --- |
| `EditHistory` (as it was) | `True` in all five files |
| `EditHistoryConfiguration` (control) | `False` |

Changes:

- `ApplicationSettings.cs`: `EditHistory` renamed to `EditHistoryConfiguration`, with a comment
  saying why the name must match the key.
- `MauiProgram.cs:55`: the DI registration reads the renamed property. It was the only reader.
- `EditHistorySwitch.cs`: the startup log message names `EditHistoryConfiguration.Available`.
- `EditHistoryJournal.cs`: two doc `cref`s still named the old type `EditHistoryInfo`.

**What changes at runtime.** With every file saying `false`, undo and redo are now withdrawn in
every environment: nothing is recorded, the History settings card is hidden, and the buttons stay
hidden. To offer the feature, set `"Available": true` in the environment's appsettings file.

## 2. The UI

Ported from `~/Downloads/mi-editor`. Each file was compared with its old counterpart, and only the
history parts were taken; net10's own later changes in the same files were kept.

| File | Change |
| --- | --- |
| `Shared/Models/Toolbar/EditingTool.cs` | `Undo` and `Redo` tools, also in `All` |
| `MainApp/.../EditingTools/UndoToolDescriptor.cs`, `RedoToolDescriptor.cs` | new, identical to the old copy |
| 23 other editing tool descriptors | `Order` + 2 (the `Order` line only, checked per file) |
| `MainApp/ViewModels/Toolbar/EditingLayerToolbarViewModel.cs` | history wiring (below) |
| `MainApp/AutoScanning.cs` | passes `IEditHistoryService` and `IEditHistorySwitch` to the toolbar |
| `MainApp/ViewModels/Settings/SettingsSidebarControlViewModel.cs` | History section state and command |
| `MainApp/Controls/Settings/SettingsSidebarControl.xaml` | History card, first in the edit-session block |

**Toolbar.** The toolbar now:
- receives `EditHistoryChangedMessage`, which enables or disables the buttons;
- replies to `ResetToolbarState` by standing the active tool down;
- sends Undo and Redo to `IEditHistoryService` (in `OnActivate`, in the same place as the old copy);
- builds the two buttons disabled, and hidden while the history is off;
- re-applies visibility when the switch changes mid-session.

Not taken from the old copy: `mapDataService` and `ClearSelectionsAsync`, which net10 replaced with
`featureLayerService.ClearAllSelections()`, and the old field-style `[ObservableProperty]`.

**Why `ResetToolbarState` matters.** `EditHistoryService.cs:155` awaits a reply before every undo or
redo. Nothing in net10 replied. Checked by running CommunityToolkit.Mvvm 8.4.2 with the same message
type: with no recipient, the await throws `InvalidOperationException: No response was received for
the given request message`. With a recipient, it returns `true`.

**Order.** The registry sorts by `Order` alone (`ToolDescriptorRegistry.cs:19`). As in the old copy,
Undo and Redo are 2 and 3, straight after Select and Clear Selection, and every later tool moves up
by 2. The result is 0 to 26 with no gaps or duplicates, and all 27 descriptors are byte-identical to
the old copy.

**Settings.** `IsHistoryAvailable` comes from `IEditHistorySwitch.IsAvailable`; the card is hidden
when it is false. `IsHistoryEnabled` starts from the stored preference and writes changes back. The
card's text, "Turning this off clears what has been recorded", matches the service:
`EditHistoryService.OnSwitchChanged` clears the history when the switch goes off
(`EditHistoryService.cs:235-241`).

The edit-session block stays bound to net10's `IsSnappingSettingsVisible`. The old copy's rename to
`IsEditingSettingsVisible` was cosmetic and is not included.

### A defect in the old copy, fixed here

The old constructor set `IsHistoryEnabled = preferences.HistoryEnabled` before
`this.Preferences = preferences` (old `SettingsSidebarControlViewModel.cs:76` and `:78`). Setting
`IsHistoryEnabled` runs `OnIsHistoryEnabledChanged`, which writes `Preferences.HistoryEnabled`. When
the stored preference was `true`, the value changed during construction while `Preferences` was
still null, so constructing the view model, a singleton, threw `NullReferenceException`. Here the
two history lines come after `Preferences` is assigned. `IsHistoryEnabled_StartsFromTheStoredPreference(true)`
covers it.

### Tests

| File | Change |
| --- | --- |
| `EditingLayerToolbarViewModelTests.cs` | new constructor arguments; Undo/Redo descriptors; counts and indices; 9 new tests |
| `EditingToolDescriptorTests.cs` | Undo/Redo included: 0 to 26, both actions, no group |
| `SettingsSidebarControlViewModelTests.cs` | new constructor argument; 4 new tests (6 cases) |
| `Editing/UndoRedoToolDescriptorTests.cs` | new, from the old copy, with its order test corrected |

New toolbar tests:
- the buttons start disabled;
- Undo and Redo call the service;
- `EditHistoryChangedMessage` drives the buttons;
- the buttons are visible while the history is on, hidden while it is off, and already hidden at
  construction;
- switching mid-session hides or shows only Undo and Redo;
- `ResetToolbarState` is answered and stands the active tool down.

Three tests in the old copy were stale, and would not have passed or compiled there:
- `UndoRedoToolDescriptorTests.They_Follow_The_View_History_Buttons_In_Order` asserted Orders 6 and
  7, while the old descriptors were 2 and 3. Here it asserts 2 and 3 and is renamed
  `They_Follow_The_Selection_Buttons_In_Order`.
- `EditingToolDescriptorTests` (identical in both copies) asserted Orders 0 to 24 with every tool in
  a group, which the old Undo and Redo broke.
- The old `EditingLayerToolbarViewModelTests` constructed the view model without the
  `IEditHistorySwitch` argument its constructor required.

## Build and test status

On macOS, two copies of the Windows code, without and with this package, built with the
repository's props plus `-p:EnableWindowsTargeting=true -p:AppxGeneratePriEnabled=false`:

- `Shared`, `Core`, `Infrastructure`, `Logging`, `Tests.Common` and `Core.Tests`: 0 errors and
  0 warnings in both.
- `Core.Tests` run, excluding `AddPolygonOperationVertexToolTests` (see below): 379 tests in both,
  the same 259 pass, no regressions. The failures are the existing ones that need the ArcGIS runtime,
  plus one line-ending string comparison, the same in both copies.

**Not compiled: `MiEditor.MainApp` and `MiEditor.MainApp.Tests`.** `MainApp` stops before the C#
compiler in both copies. With the MAUI workload missing it stops with `NETSDK1147`. With
`-p:UseMaui=false`, the WinUI XAML compiler, a Windows program, fails ("XamlCompiler output file ...
was not created"), and it still runs with `EnableDefaultPageItems=false` and
`EnableDefaultApplicationDefinition=false`. Installing the MAUI workload would not change that on
macOS. So everything below was checked by reading only:

- the toolbar and settings view models, `AutoScanning`, the descriptors and the XAML;
- the toolbar, settings and descriptor tests.

What was checked by reading: every API the ported code calls exists in net10 with the same
signature:
- `IconButtonControlViewModel`'s `isEnabled` and `isVisible` parameters;
- `ToolActivationController.DeactivateExternallyAsync`;
- `IEditingOperationsManager.DeactivateAll(EditingTool?)`;
- `IEditHistoryService.UndoAsync` and `RedoAsync`;
- `IEditHistorySwitch.IsAvailable`, `IsEnabled` and `Changed`;
- `IUserPreferenceService.HistoryEnabled { get; set; }`;
- the `ResetToolbarState` and `EditHistoryChangedMessage` namespaces.

Every `StaticResource` the History card uses exists, and is already used elsewhere in the same
XAML file.

**Not verified: scope validation.** `IEditHistoryService` is `Scoped`, and the toolbar view model is
a singleton that receives it, exactly as in the old copy. The old notes say the app creates one scope
and that the arrangement ran. Nothing in net10's `MainApp` sets `ValidateScopes`. Whether net10's
MAUI host validates scopes by default has not been checked. If it does, startup fails resolving
`EditingLayerToolbarViewModel`.

**Icons.** Undo and Redo use `previous_extent.png` and `next_extent.png`, the icons of the
Previous View and Next View buttons (`PreviousViewToolDescriptor.cs:11`,
`NextViewToolDescriptor.cs:11`). The old notes call this a release blocker. Neither copy here has a
`Resources/Images` folder, so the image files could not be checked.

## How to apply

Apply after `undo-add-move-point`. Use the `.bom` set as for the other packages:

    cd migrations && sha256sum -c SHA256SUMS && cd ..
    git apply migrations/undo-ui-and-config/undo-ui-and-config.bom.patch
    git add -A -- Src Tests
    git commit -F migrations/undo-ui-and-config/COMMIT_MSG.txt

Each set was checked on a fresh copy of the 35 Windows files in its own form with
`git apply --whitespace=error` and `patch -p1 -E`. Each reproduced `files/` byte for byte (38
files). The `.bom` set also applies with plain `git apply` on a CRLF checkout, with no mixed line
endings. If a patch fails, copy `files/` over the repository.

## What to check on Windows

1. Build, and run `MiEditor.MainApp.Tests` and `MiEditor.Core.Tests`.
2. Start the app with `"Available": false`, as all files are now. In an edit session, there are no
   Undo or Redo buttons, and no History card in settings. The log contains
   `EditHistoryConfiguration.Available is false`. It is written once, when `EditHistorySwitch` (a
   singleton) is first created by whichever service needs it first, such as the editing toolbar,
   the settings sidebar or the edit recorder.
3. Set `"Available": true` in the environment's appsettings file and restart. The History card
   appears in an edit session. With "Enable Undo and Redo" off, the buttons are hidden.
4. Turn it on. Undo and Redo appear after Clear Selection, both disabled.
5. Add a canopy point: Undo enables. Undo removes the point; Redo enables and puts it back.
6. Move a canopy point, then undo and redo.
7. With a tool active (Select, for example), press Undo. The tool is stood down first.
8. Turn the setting off mid-session. The buttons disappear, and turning it back on offers nothing
   to undo.
9. Restart with the setting on. The app starts: this is the case the old copy crashed on.
