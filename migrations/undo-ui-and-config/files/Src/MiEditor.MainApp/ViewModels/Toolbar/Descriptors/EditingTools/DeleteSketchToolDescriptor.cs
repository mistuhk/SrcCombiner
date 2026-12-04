
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class DeleteSketchToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "delete_sketch.png";
    public string Tooltip => "Delete Sketches";
    public int Order => 8;
    public GeometryScopes Geometries => GeometryScopes.All;
    public string? Group => "Sketch";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.DeleteSketch;
}
