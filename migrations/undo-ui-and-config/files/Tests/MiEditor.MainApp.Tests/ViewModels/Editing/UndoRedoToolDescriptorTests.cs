
using WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;
using Xunit;

namespace WG.MiEditor.MainApp.Tests.ViewModels.Editing;

public class UndoRedoToolDescriptorTests
{
    private readonly UndoToolDescriptor undo = new();
    private readonly RedoToolDescriptor redo = new();

    [Fact]
    public void Both_Sit_On_The_Editing_Toolbar()
    {
        Assert.Equal(ToolbarId.Editing, undo.ToolbarId);
        Assert.Equal(ToolbarId.Editing, redo.ToolbarId);
    }

    [Fact]
    public void Both_Are_One_Shot_Actions_Rather_Than_Sticky_Modes()
    {
        // A mode would stay highlighted and would take part in the single active tool rule,
        // which is wrong for a button that performs something and finishes.
        Assert.Equal(ToolActivation.Action, undo.Activation);
        Assert.Equal(ToolActivation.Action, redo.Activation);
    }

    [Fact]
    public void They_Follow_The_Selection_Buttons_In_Order()
    {
        // Select and Clear Selection are 0 and 1; every later editing tool starts at 4.
        Assert.Equal(2, undo.Order);
        Assert.Equal(3, redo.Order);
    }

    [Fact]
    public void Both_Show_On_Every_Geometry_Type()
    {
        Assert.Equal(GeometryScopes.All, undo.Geometries);
        Assert.Equal(GeometryScopes.All, redo.Geometries);
    }

    [Fact]
    public void Neither_Belongs_To_A_Flyout_Group()
    {
        Assert.Null(undo.Group);
        Assert.Null(redo.Group);
    }

    [Fact]
    public void Each_Carries_Its_Own_Tool()
    {
        Assert.Equal(EditingTool.Undo, undo.Tool);
        Assert.Equal(EditingTool.Redo, redo.Tool);
    }

    [Fact]
    public void Tooltips_Name_The_Action()
    {
        Assert.Equal("Undo", undo.Tooltip);
        Assert.Equal("Redo", redo.Tooltip);
    }

    [Fact]
    public void Each_Names_An_Icon()
    {
        Assert.False(string.IsNullOrWhiteSpace(undo.Icon));
        Assert.False(string.IsNullOrWhiteSpace(redo.Icon));
    }

    [Theory]
    [InlineData(typeof(UndoToolDescriptor))]
    [InlineData(typeof(RedoToolDescriptor))]
    public void Both_Register_Themselves_For_Discovery(Type descriptor)
    {
        // The registry is built from every IToolDescriptor the scanner finds, so a missing
        // attribute means the button simply never appears.
        var attribute = descriptor.GetCustomAttributes(typeof(RegisterServiceAttribute), false)
            .Cast<RegisterServiceAttribute>()
            .SingleOrDefault();

        Assert.NotNull(attribute);
        Assert.Equal(ServiceLifetime.Singleton, attribute!.Lifetime);
        Assert.Contains(typeof(IToolDescriptor), attribute.As!);
    }
}
