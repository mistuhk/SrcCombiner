
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class RedoToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "next_extent.png";
    public string Tooltip => "Redo";
    public int Order => 3;
    public GeometryScopes Geometries => GeometryScopes.All;
    public string? Group => null;
    public ToolActivation Activation => ToolActivation.Action;
    public ITool Tool => EditingTool.Redo;
}
