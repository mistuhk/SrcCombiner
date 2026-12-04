
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class UndoToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "previous_extent.png";
    public string Tooltip => "Undo";
    public int Order => 2;
    public GeometryScopes Geometries => GeometryScopes.All;
    public string? Group => null;
    public ToolActivation Activation => ToolActivation.Action;
    public ITool Tool => EditingTool.Undo;
}
