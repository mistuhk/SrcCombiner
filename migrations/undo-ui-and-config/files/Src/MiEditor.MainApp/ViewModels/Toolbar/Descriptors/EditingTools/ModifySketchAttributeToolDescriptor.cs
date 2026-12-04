
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class ModifySketchAttributeToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "edit_sketch_attributes.png";
    public string Tooltip => "Modify Sketch Attributes";
    public int Order => 7;
    public GeometryScopes Geometries => GeometryScopes.All;
    public string? Group => "Sketch";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.ModifySketchAttribute;
}
