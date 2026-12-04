
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class AddSketchPointToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "add_sketch_point.png";
    public string Tooltip => "Add Sketch Point";
    public int Order => 4;
    public GeometryScopes Geometries => GeometryScopes.All;
    public string? Group => "Sketch";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.AddSketchPoint;
}
