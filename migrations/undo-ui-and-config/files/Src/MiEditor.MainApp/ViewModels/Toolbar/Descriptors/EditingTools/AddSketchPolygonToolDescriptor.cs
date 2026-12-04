
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class AddSketchPolygonToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "add_sketch_poly.png";
    public string Tooltip => "Add Sketch Poly";
    public int Order => 6;
    public GeometryScopes Geometries => GeometryScopes.Polygon;
    public string? Group => "Sketch";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.AddSketchPolygon;
}
