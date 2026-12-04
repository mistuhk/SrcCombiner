# Undo and redo for Add Point and Move Point

Ports the two recording hooks from the pre-.NET 10 copy (`~/Downloads/mi-editor`) to this one.
The `History/` folder came across in the .NET 10 source, but nothing outside it called
`IEditOperationRecorder`, so no edit was ever recorded and undo had nothing to undo.

Four files, +176 −12. No `.csproj` change, nothing deleted, no new files.

**Rebased 2026-12-04 onto the Windows code.** The first version was made against an older copy of
the .NET 10 source. The patches are now made against the Windows version supplied on 2026-12-04,
which changed `AttributionModelService.cs` (date conversion moved to `Utils.ConvertToDate`, a new
`using WG.MiEditor.Helpers;`, and `IsModified` no longer counts the Import modes). None of those
changes touch `SaveModelAsync`. The old patch failed two hunks there only because those lines were
in its context. The added and removed lines are the same as in the first version. The other three
files were unchanged on Windows.

| File | Change |
| --- | --- |
| `Src/MiEditor.Core/Services/Drawing/Editing/Attributes/AttributionModelService.cs` | Add Point: records inserts made through the attribute form |
| `Src/MiEditor.Core/Services/Drawing/Editing/MoveFeatures/Operations/MovePointOperation.cs` | Move Point: captures the before state, commits after the save |
| `Src/MiEditor.Core/Services/Drawing/Editing/MoveFeatures/Persistence/CanopyPointPersistenceStrategy.cs` | ApplyEdits errors are raised instead of logged and ignored |
| `Tests/MiEditor.Core.Tests/Services/Drawing/Editing/History/Recording/EditOperationRecorderTests.cs` | Four tests on the recorder's update path |

The code is the same as in the old copy. The design reasoning is in
`~/Downloads/mi-editor/migrations/undo-redo/move-point/README.md` and the old `CHECKPOINT.md`.

## What was checked against .NET 10 before porting

The .NET 10 `History/` folder is not the same as the old one. Every file differs, and `FeatureTables`
became `FeatureTable`. Each difference in the parts these hooks depend on was read:

- `EditOperationRecorder`, `IEditOperationScope`: comments and blank lines only. `Begin`,
  `MarkInsert`, `ResolveInsertedObjectIds`, `CaptureUpdateBeforeAsync` and `CommitAsync` have the same
  signatures and behaviour. With the History setting off, `Begin` still returns a scope that does
  nothing.
- `FeatureSnapshotFactory.CreateAsync`: still awaits only `LoadAsync`, and only for a feature that is
  not loaded. The Move Point capture relies on this (see below).
- `AppliedEdit.From`, `FeatureChange`, `FeatureSnapshot.GeometryJson`, `journal.UndoDepth`: present.
- `IMoveFeatureOperation` still does not expose `CommitAsync`, so its only caller is the tap handler.
- `AttributionModelService`, `MovePointOperation` and `EditOperationRecorder` are all `Scoped`, so
  the new constructor parameter does not put a scoped service inside a singleton.
- No test constructs `AttributionModelService`, `MovePointOperation` or
  `CanopyPointPersistenceStrategy` directly, so no other test needed changing.

## Add Point

`SaveModelAsync` opens a scope, marks the feature as an insert before `AddFeatureAsync`, swaps the
temporary object id for the one ApplyEdits assigned, and commits only after the save has gone
through:

```csharp
using var editScope = editRecorder.Begin(OperationNameFor(mode, targetLayer));
...
case AttributionMode.ImportSketch:
    editScope.MarkInsert(targetLayer, feature);
    await featureServiceTable.AddFeatureAsync(feature);
    break;
...
    editScope.ResolveInsertedObjectIds(targetLayer, AppliedEdit.From(applyEditsResult));
}

await editScope.CommitAsync();
```

Any exception reaches the existing catch, which undoes the local edits. The `using` disposes the
scope without committing, so nothing is recorded. Modify modes open a scope but mark nothing, so
they record nothing, as before.

## Move Point

The point's geometry is changed in the tap handler before the save code sees the feature, so the
before state is captured in the tap handler, immediately before that assignment:

```csharp
editScope = editRecorder.Begin($"Move {layerName}");
await editScope.CaptureUpdateBeforeAsync(layerName!, activeFeature);

activeFeature.Geometry = e.Location;

await CommitAsync();
```

The scope is a field because the capture and the commit are in different methods. `CommitAsync`'s
`finally` disposes it on every exit, so a validation failure, a cancelled case request or an
exception records nothing.

The commit runs last in the success branch, in its own `try`. Otherwise a failure to write the history
would reach the outer catch and report a move that succeeded as a failure:

```csharp
try
{
    await editScope!.CommitAsync();
}
catch (Exception historyEx)
{
    loggerService.Error(historyEx, "Move point feature was saved but could not be recorded in the edit history.");

    notificationManager.Show(
        MovePoint,
        "The canopy point was moved, but this move cannot be undone.",
        NotificationType.Warning);
}
```

The outer catch now also tells the officer, because a refused save (below) lands there:

```csharp
notificationManager.Show(
    MovePoint,
    "The canopy point could not be moved. Please try again.",
    NotificationType.Error);
```

The constructor keeps this copy's `drawingSymbolColourParser.MarkerSymbol(...)` calls from
`symbol-config-safety`; only the recorder parameter was added.

**A fragile guarantee, carried over unchanged.** The capture is the only `await` between the
second-tap branch test and `StopGeometryEditor` inside `CommitAsync`. A second tap cannot re-enter
that branch only because the capture completes synchronously: the first tap loads the feature
(`MovePointOperation.cs`, `if (tappedFeature.LoadStatus != LoadStatus.Loaded)`), and
`FeatureSnapshotFactory.CreateAsync` skips `LoadAsync` for a loaded feature. If either of those
changes, a second tap could overwrite `editScope` during a save.

## CanopyPointPersistenceStrategy

It logged every ApplyEdits result and returned `true` regardless, so a move the service refused
looked like a success, and would now be recorded as an undoable move. It now follows
`DeleteFeatureService.ApplyEditsOrThrow` and throws the first error.

## Tests

The four update-path tests from the old copy: an update records the captured before state and the
stored after state; the before state is fixed when it is captured, not when it is committed; an
update whose row cannot be read back is not recorded; an update reads back the row it captured.

The two "history off" tests that sit next to them in the old copy came from the `history-setting`
work, not Move Point, and are not part of this package.

## Build and test status

Built on macOS against the Windows code, with the repository's own `directory.build.props` and
`directory.packages.props`. Two properties were added on the command line for macOS only:
`EnableWindowsTargeting=true`, and `AppxGeneratePriEnabled=false`, because the MSIX resource step
runs `makepri.exe`, which cannot run on macOS. Two scratch copies were built, the Windows code as
supplied and the same code with this package:

- `MiEditor.Core.Tests` and everything it references: 0 errors, 0 warnings, in both.
- The whole `MiEditor.Core.Tests` suite, run on macOS: 259 pass in both, and no test that passed
  without the package fails with it. 116 fail without it and 120 with it. 115 of the 116, and all
  four new tests, fail because the native ArcGIS runtime does not start on macOS ("MacOS is not
  supported"). The remaining one compares strings with `\r\n` line endings and fails in both copies.
- **None of the four new tests has run.** They need the ArcGIS runtime, so they can only run on
  Windows.
- `MovePointOperation` and `CanopyPointPersistenceStrategy` take a live `MapView` and have no tests.
  Their changes are verified by reading and compiling only.

Other Windows changes the history code depends on were read. `FeatureDataService` gained logging
only: `GetQueryFeatureAsync`, `GetQueryFeaturesAsync` and `GetFeatureId` return the same values and
handle errors the same way. `GetFeatureLayerAsync` and `ClearAllSelections` in `FeatureLayerService`
are unchanged. `History/` itself is unchanged.

## How to apply

Do not apply this to `/Users/mistuhkay/Downloads/mi-editor-net10`; it is already applied there.
Apply after the six packages in `CHECKPOINT.md`. It touches none of their files, so the order does
not matter.

Use the same patch set as the other packages (`.bom` for the repository):

    cd migrations && sha256sum -c SHA256SUMS && cd ..
    git apply migrations/undo-add-move-point/undo-add-move-point.bom.patch
    git add -- Src Tests
    git commit -F migrations/undo-add-move-point/COMMIT_MSG.txt

Each set was checked on a fresh copy of the four Windows files, in its own form, with
`git apply --whitespace=error` and `patch -p1 -E`. Each applied and reproduced the expected files
byte for byte. The `.bom` set also
applies with plain `git apply` on a CRLF checkout (`core.autocrlf=true`), with no mixed line endings.
If a patch fails, copy `files/` over the repository instead.

## What to check on Windows

1. Build, and run `EditOperationRecorderTests`. All 21 should pass.
2. Turn History on. Add a canopy point through the attribute form. Undo removes it; Redo puts it back.
3. Move a canopy point. Undo returns it to where it started, with its attributes. Redo moves it back.
4. Move a point twice, then undo twice. Both moves come back, in order.
5. With History off, add and move a point. Nothing is recorded and the Undo button stays hidden.
6. If you can make the service refuse a move, the officer should see "The canopy point could not be
   moved", not a success message, and nothing should be recorded.
