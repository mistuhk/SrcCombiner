
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class ImportFeatureToSketchLayerToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "import_feature_as_sketch.png";
    public string Tooltip => "Import Feature to Sketch Layer";
    public int Order => 9;
    public GeometryScopes Geometries => GeometryScopes.All;
    public string? Group => "Sketch";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.ImportFeatureToSketchLayer;
}
