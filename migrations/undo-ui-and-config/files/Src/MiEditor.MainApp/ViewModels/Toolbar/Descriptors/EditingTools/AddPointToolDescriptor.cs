
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class AddPointToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "add_point.png";
    public string Tooltip => "Add Point";
    public int Order => 10;
    public GeometryScopes Geometries => GeometryScopes.Point;
    public string? Group => "Feature";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.AddPoint;
}
