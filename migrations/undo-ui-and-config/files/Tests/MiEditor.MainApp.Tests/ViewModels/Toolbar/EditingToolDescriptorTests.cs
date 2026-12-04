
using WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;
using WG.MiEditor.Shared.Models.Toolbar;
using Xunit;

namespace WG.MiEditor.MainApp.Tests.ViewModels.Toolbar;

public class EditingToolDescriptorTests
{
    private static readonly IToolDescriptor[] All =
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

    private static readonly string[] collection = ["Selection", "Sketch", "Feature"];

    // Undo and redo are standalone buttons, not part of any flyout group.
    private static readonly EditingTool[] history = [EditingTool.Undo, EditingTool.Redo];

    [Fact]
    public void AllEditingTools_HaveTheExpectedActivation_WithAnEditingTokenAndAGroup()
    {
        // Clear Selection, Delete Feature, Undo and Redo are momentary actions; every other
        // editing tool is a sticky mode.
        EditingTool[] actions = [EditingTool.DeSelect, EditingTool.DeleteFeature, EditingTool.Undo, EditingTool.Redo];

        foreach (var descriptor in All)
        {
            Assert.Equal(ToolbarId.Editing, descriptor.ToolbarId);
            Assert.IsType<EditingTool>(descriptor.Tool);

            if (history.Contains((EditingTool)descriptor.Tool))
            {
                Assert.Null(descriptor.Group);
            }
            else
            {
                Assert.Contains(descriptor.Group, collection);
            }

            var expected = actions.Contains((EditingTool)descriptor.Tool)
                ? ToolActivation.Action
                : ToolActivation.Mode;
            Assert.Equal(expected, descriptor.Activation);
        }
    }

    [Fact]
    public void Orders_AreUnique_AndCoverZeroToTwentySix()
    {
        Assert.Equal(Enumerable.Range(0, 27), All.Select(d => d.Order).OrderBy(o => o));
    }

    [Fact]
    public void GroupsMatchTheVisualClusters()
    {
        EditingTool[] selection = [EditingTool.Select, EditingTool.DeSelect];
        EditingTool[] sketch =
        [
            EditingTool.AddSketchPoint, EditingTool.AddSketchLine, EditingTool.AddSketchPolygon,
            EditingTool.ModifySketchAttribute, EditingTool.DeleteSketch, EditingTool.ImportFeatureToSketchLayer,
        ];

        foreach (var descriptor in All)
        {
            var tool = (EditingTool)descriptor.Tool;
            var expected = history.Contains(tool) ? null
                : selection.Contains(tool) ? "Selection"
                : sketch.Contains(tool) ? "Sketch"
                : "Feature";
            Assert.Equal(expected, descriptor.Group);
        }
    }
}
