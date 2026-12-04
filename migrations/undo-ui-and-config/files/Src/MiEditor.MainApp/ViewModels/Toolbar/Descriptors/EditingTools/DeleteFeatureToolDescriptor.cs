
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class DeleteFeatureToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "delete_feature.png";
    public string Tooltip => "Delete Selected Feature";
    public int Order => 15;
    public GeometryScopes Geometries => GeometryScopes.All;
    public string? Group => "Feature";
    public ToolActivation Activation => ToolActivation.Action;
    public ITool Tool => EditingTool.DeleteFeature;
}
