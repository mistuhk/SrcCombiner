
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class DeleteVertexToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "delete_vertex.png";
    public string Tooltip => "Delete Vertex";
    public int Order => 22;
    public GeometryScopes Geometries => GeometryScopes.Polygon;
    public string? Group => "Feature";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.DeleteVertex;
}
