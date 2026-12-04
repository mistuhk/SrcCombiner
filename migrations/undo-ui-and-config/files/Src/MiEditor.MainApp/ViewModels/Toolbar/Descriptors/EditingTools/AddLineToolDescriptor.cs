
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class AddLineToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "draw_line.png";
    public string Tooltip => "Add Line";
    public int Order => 13;
    public GeometryScopes Geometries => GeometryScopes.Polyline;
    public string? Group => "Feature";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.AddLine;
}
