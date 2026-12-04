
using CommunityToolkit.Mvvm.Messaging;
using Esri.ArcGISRuntime.Geometry;
using Moq;
using WG.MiEditor.Core.Services;
using WG.MiEditor.Core.Services.Drawing.Editing;
using WG.MiEditor.Core.Services.Drawing.Editing.History;
using WG.MiEditor.Core.Services.Drawing.Editing.History.Applying;
using WG.MiEditor.Core.Services.Drawing.Editing.Managers;
using WG.MiEditor.Core.Services.Drawing.Editing.MergeFeature.Operation;
using WG.MiEditor.Core.Services.FeatureGuide;
using WG.MiEditor.Core.Services.MapData;
using WG.MiEditor.MainApp.ViewModels.Toolbar;
using WG.MiEditor.MainApp.ViewModels.Toolbar.Activation;
using WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors;
using WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;
using WG.MiEditor.Messages.Toolbar;
using WG.MiEditor.Shared.Messages.Editing;
using WG.MiEditor.Shared.Messages.Settings;
using WG.MiEditor.Shared.Messages.Toolbar;
using WG.MiEditor.Shared.Models.Toolbar;
using WG.MiEditor.Tests.Common.MockData;
using Xunit;

namespace WG.MiEditor.MainApp.Tests.ViewModels.Toolbar;

public class EditingLayerToolbarViewModelTests
{
    private const string PolygonLayer = "PolyLayer";
    private const string CanopyLayer = "CanopyLayer";
    private const string TechnicalAssessmentLayer = "PermanentDeductionLayer";

    private readonly StrongReferenceMessenger messenger = new();
    private readonly ToolActivationCoordinator coordinator = new();

    private readonly Mock<IEditingOperationsManager> editingOps = new();
    private readonly Mock<IMergeFeatureService> merge = new();
    private readonly Mock<IFeatureLayerService> featureLayer = new();

    private readonly Mock<IEditingUtility> editingUtility = new();
    private readonly Mock<IFeatureGuideService> guide = new();
    private readonly Mock<IMapDataService> mapData = new();
    private readonly Mock<IEditHistoryService> editHistory = new();
    private readonly Mock<IEditHistorySwitch> historySwitch = new();

    /// <summary>The history is on unless a test says otherwise.</summary>
    private bool historyEnabled = true;

    private readonly EditingLayerToolbarViewModel sut;

    public EditingLayerToolbarViewModelTests()
    {
        editingOps.Setup(x => x.DeactivateAll(It.IsAny<EditingTool?>())).Returns(Task.CompletedTask);
        editingOps.Setup(x => x.ActivateTool(It.IsAny<EditingTool>(), It.IsAny<string>())).Returns(Task.CompletedTask);
        merge.Setup(x => x.Merge()).Returns(Task.CompletedTask);

        editingUtility.Setup(x => x.GetLayerGeometryTypeAsync(It.IsAny<string>())).ReturnsAsync(GeometryType.Polygon);
        mapData.Setup(x => x.GetMapAsync()).ReturnsAsync((Esri.ArcGISRuntime.Mapping.Map)null!);
        messenger.Register<SelectedEditableLayerRequestMessage>(this, (_, m) => m.Reply(PolygonLayer));

        var settings = AppSettingsMockData.CreateAppSettings();
        settings.Layers.Canopy_Point = CanopyLayer;
        settings.Layers.Permanent_Deduction = TechnicalAssessmentLayer;

        editHistory.Setup(h => h.UndoAsync()).Returns(Task.CompletedTask);
        editHistory.Setup(h => h.RedoAsync()).Returns(Task.CompletedTask);
        historySwitch.Setup(h => h.IsEnabled).Returns(() => historyEnabled);

        var registry = new ToolDescriptorRegistry(AllEditingDescriptors());

        sut = new EditingLayerToolbarViewModel(
            messenger, merge.Object, editingOps.Object, featureLayer.Object, editingUtility.Object,
            guide.Object, mapData.Object, coordinator, registry, editHistory.Object, historySwitch.Object,
            settings);
    }

    /// <summary>Turns the history on or off mid session, as the settings switch does.</summary>
    private void SwitchHistory(bool enabled)
    {
        historyEnabled = enabled;
        historySwitch.Raise(h => h.Changed += null, EventArgs.Empty);
    }

    private static IToolDescriptor[] AllEditingDescriptors() =>
    [
        new SelectToolDescriptor(),
        new DeSelectToolDescriptor(),
        new UndoToolDescriptor(),
        new RedoToolDescriptor(),
        new AddSketchPointToolDescriptor(),
        new AddSketchLineToolDescriptor(), 
        new AddSketchPolygonToolDescriptor(),
        new ModifySketchAttributeToolDescriptor(), 
        new DeleteSketchToolDescriptor(), 
        new ImportFeatureToSketchLayerToolDescriptor(),
        new AddPointToolDescriptor(), 
        new MovePointToolDescriptor(), 
        new AddPolygonToolDescriptor(), 
        new AddLineToolDescriptor(),
        new ModifyAttributeToolDescriptor(), 
        new DeleteFeatureToolDescriptor(), 
        new MergePolygonToolDescriptor(),
        new DrawLineSplitterToolDescriptor(),
        new ImportLineSplitterToolDescriptor(),
        new ImportFeatureToEditableLayerToolDescriptor(), 
        new ImportSketchToEditableLayerToolDescriptor(),
        new DisplayVertexToolDescriptor(), 
        new DeleteVertexToolDescriptor(), 
        new AddVertexToolDescriptor(), 
        new MoveVertexToolDescriptor(),
        new AddTechnicalAssessmentToolDescriptor(), 
        new BufferToolDescriptor()
    ];

    private IconButtonControlViewModel<EditingTool> Button(EditingTool tool) => sut.Tools.First(t => t.Tool == tool);

    private void Click(EditingTool tool) => Button(tool).SelectCommand.Execute(null);

    private void SelectPolygonLayer() => sut.Receive(new EditableLayerSelectedMessage(PolygonLayer));

    [Fact]
    public void BuildsAllEditingToolsInDescriptorOrder()
    {
        Assert.Equal(27, sut.Tools.Count);
        Assert.Equal(EditingTool.Select, sut.Tools[0].Tool);
        Assert.Equal(EditingTool.DeSelect, sut.Tools[1].Tool);
        Assert.Equal(EditingTool.Undo, sut.Tools[2].Tool);
        Assert.Equal(EditingTool.Redo, sut.Tools[3].Tool);
        Assert.Equal(EditingTool.Buffer, sut.Tools[26].Tool);
    }

    [Fact]
    public void ActivatingASecondTool_DeactivatesTheFirst()
    {
        SelectPolygonLayer();

        Click(EditingTool.Select);
        Click(EditingTool.AddSketchPoint);

        Assert.False(Button(EditingTool.Select).IsActive);
        Assert.True(Button(EditingTool.AddSketchPoint).IsActive);
    }

    [Fact]
    public void ReclickingActiveTool_TogglesOff()
    {
        SelectPolygonLayer();

        Click(EditingTool.Select);
        Click(EditingTool.Select);

        Assert.False(Button(EditingTool.Select).IsActive);
    }

    [Fact]
    public void ActivatingATool_BroadcastsEditingSessionInProgress()
    {
        SelectPolygonLayer();
        var inProgress = false;
        messenger.Register<EditingSessionInProgressMessage>(this, (_, _) => inProgress = true);

        Click(EditingTool.Select);

        Assert.True(inProgress);
    }

    [Fact]
    public void SelectingALayer_ShowsTheToolbarAndFiltersToTheGeometry()
    {
        SelectPolygonLayer();

        Assert.True(sut.IsVisible);
        Assert.True(Button(EditingTool.Select).IsVisible);       // All
        Assert.True(Button(EditingTool.MergePolygon).IsVisible);  // Polygon
        Assert.False(Button(EditingTool.AddPoint).IsVisible);     // Point only
        Assert.False(Button(EditingTool.MovePoint).IsVisible);    // Point only
    }

    [Fact]
    public void ActivatingAStandardMode_ActivatesItOnTheEditingBackendForTheCurrentLayer()
    {
        SelectPolygonLayer();

        Click(EditingTool.Select);

        editingOps.Verify(x => x.ActivateTool(EditingTool.Select, PolygonLayer), Times.Once);
        guide.Verify(x => x.StartGuide(EditingTool.Select), Times.Once);
    }

    [Fact]
    public void ActivatingMergePolygon_RunsTheMergeService()
    {
        SelectPolygonLayer();

        Click(EditingTool.MergePolygon);

        merge.Verify(x => x.Merge(), Times.Once);
        editingOps.Verify(x => x.ActivateTool(EditingTool.MergePolygon, It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void MergePolygon_IsANoOpOnTheCanopyLayer_ButStaysClickable()
    {
        SelectPolygonLayer();
        sut.Receive(new SelectedEditableLayerMessage(CanopyLayer));

        Click(EditingTool.MergePolygon);

        merge.Verify(x => x.Merge(), Times.Never);
        Assert.True(Button(EditingTool.MergePolygon).IsEnabled);
    }

    [Fact]
    public void TechnicalAssessment_EnabledOnlyForThePermanentDeductionLayer()
    {
        sut.Receive(new EditableLayerSelectedMessage(TechnicalAssessmentLayer));
        Assert.True(Button(EditingTool.AddTechnicalAssessment).IsEnabled);

        sut.Receive(new EditableLayerSelectedMessage(PolygonLayer));
        Assert.False(Button(EditingTool.AddTechnicalAssessment).IsEnabled);
    }

    [Fact]
    public void ClearSelection_LeavesTheActiveModeUntouched_ButStillBroadcastsTheSession()
    {
        SelectPolygonLayer();
        Click(EditingTool.Select);
        Assert.True(Button(EditingTool.Select).IsActive);

        var broadcast = false;
        messenger.Register<EditingSessionInProgressMessage>(this, (_, _) => broadcast = true);

        Click(EditingTool.DeSelect);

        // The drawing mode is untouched, but the session still broadcasts so the 
        // panel and its highlights reset.
        Assert.True(Button(EditingTool.Select).IsActive);
        Assert.True(broadcast);
    }

    [Fact]
    public void DeleteFeature_IsAnAction_ThatClearsTheActiveMode()
    {
        SelectPolygonLayer();
        Click(EditingTool.Select);
        Assert.True(Button(EditingTool.Select).IsActive);

        Click(EditingTool.DeleteFeature);

        Assert.False(Button(EditingTool.Select).IsActive);
    }

    [Fact]
    public async Task ActivatingAToolInAnotherToolbar_DeactivatesTheActiveEditingTool()
    {
        SelectPolygonLayer();
        Click(EditingTool.Select);

        Assert.True(Button(EditingTool.Select).IsActive);

        // A mode activating in any other toolbar registers with the shared coordinator,
        // which deactivates the editing controller. There is no per toolbar in use message.
        var otherToolbar = new ToolActivationController<StandardTool>(
            coordinator, _ => Task.CompletedTask, () => Task.CompletedTask);
        await coordinator.NotifyActivatedAsync(otherToolbar);

        Assert.False(Button(EditingTool.Select).IsActive);
    }

    // ---------------------------------------------------------------- undo and redo

    [Fact]
    public void UndoAndRedoStartDisabled()
    {
        // Nothing has been recorded yet; EditHistoryChangedMessage enables them.
        Assert.False(Button(EditingTool.Undo).IsEnabled);
        Assert.False(Button(EditingTool.Redo).IsEnabled);
    }

    [Fact]
    public void Undo_AsksTheEditHistoryToUndo()
    {
        Click(EditingTool.Undo);

        editHistory.Verify(h => h.UndoAsync(), Times.Once);
        editHistory.Verify(h => h.RedoAsync(), Times.Never);
    }

    [Fact]
    public void Redo_AsksTheEditHistoryToRedo()
    {
        Click(EditingTool.Redo);

        editHistory.Verify(h => h.RedoAsync(), Times.Once);
        editHistory.Verify(h => h.UndoAsync(), Times.Never);
    }

    [Fact]
    public void EditHistoryChangedMessage_DrivesTheUndoAndRedoButtons()
    {
        sut.Receive(new EditHistoryChangedMessage(CanUndo: true, CanRedo: false));

        Assert.True(Button(EditingTool.Undo).IsEnabled);
        Assert.False(Button(EditingTool.Redo).IsEnabled);

        sut.Receive(new EditHistoryChangedMessage(CanUndo: false, CanRedo: true));

        Assert.False(Button(EditingTool.Undo).IsEnabled);
        Assert.True(Button(EditingTool.Redo).IsEnabled);
    }

    [Fact]
    public void UndoAndRedo_ShowOnTheLayer_WhileTheHistoryIsOn()
    {
        SelectPolygonLayer();

        Assert.True(Button(EditingTool.Undo).IsVisible);
        Assert.True(Button(EditingTool.Redo).IsVisible);
    }

    [Fact]
    public void UndoAndRedo_AreHidden_WhileTheHistoryIsOff()
    {
        SwitchHistory(false);
        SelectPolygonLayer();

        Assert.False(Button(EditingTool.Undo).IsVisible);
        Assert.False(Button(EditingTool.Redo).IsVisible);
        Assert.True(Button(EditingTool.Select).IsVisible);
    }

    [Fact]
    public void UndoAndRedo_AreHiddenAtConstruction_WhenTheHistoryIsOff()
    {
        // RenderToolbar shows the toolbar before it awaits the layer's geometry, so a withdrawn
        // button must already be hidden before any layer is rendered.
        historyEnabled = false;
        var toolbar = new EditingLayerToolbarViewModel(
            messenger, merge.Object, editingOps.Object, featureLayer.Object, editingUtility.Object,
            guide.Object, mapData.Object, coordinator, new ToolDescriptorRegistry(AllEditingDescriptors()),
            editHistory.Object, historySwitch.Object, AppSettingsMockData.CreateAppSettings());

        Assert.False(toolbar.Tools.First(t => t.Tool == EditingTool.Undo).IsVisible);
        Assert.False(toolbar.Tools.First(t => t.Tool == EditingTool.Redo).IsVisible);
    }

    [Fact]
    public void TurningTheHistoryOffAndOnMidSession_HidesAndShowsOnlyUndoAndRedo()
    {
        SelectPolygonLayer();

        SwitchHistory(false);

        Assert.False(Button(EditingTool.Undo).IsVisible);
        Assert.False(Button(EditingTool.Redo).IsVisible);
        Assert.True(Button(EditingTool.MergePolygon).IsVisible);   // Polygon: still in scope
        Assert.False(Button(EditingTool.AddPoint).IsVisible);      // Point only: still out of scope

        SwitchHistory(true);

        Assert.True(Button(EditingTool.Undo).IsVisible);
        Assert.True(Button(EditingTool.Redo).IsVisible);
        Assert.False(Button(EditingTool.AddPoint).IsVisible);
    }

    [Fact]
    public async Task ResetToolbarState_IsAnswered_AndStandsTheActiveToolDown()
    {
        // EditHistoryService awaits this reply before every undo or redo; with no reply the await
        // throws "No response was received for the given request message".
        SelectPolygonLayer();
        Click(EditingTool.Select);
        Assert.True(Button(EditingTool.Select).IsActive);

        var answered = await messenger.Send<ResetToolbarState>();

        Assert.True(answered);
        Assert.False(Button(EditingTool.Select).IsActive);
        editingOps.Verify(x => x.DeactivateAll(null), Times.Once);
    }
}
