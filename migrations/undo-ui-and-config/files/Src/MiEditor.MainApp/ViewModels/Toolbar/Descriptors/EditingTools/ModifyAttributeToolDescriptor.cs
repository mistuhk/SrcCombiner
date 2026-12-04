
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class ModifyAttributeToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "edit_attributes.png";
    public string Tooltip => "Modify Attributes";
    public int Order => 14;
    public GeometryScopes Geometries => GeometryScopes.All;
    public string? Group => "Feature";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.ModifyAttribute;
}
