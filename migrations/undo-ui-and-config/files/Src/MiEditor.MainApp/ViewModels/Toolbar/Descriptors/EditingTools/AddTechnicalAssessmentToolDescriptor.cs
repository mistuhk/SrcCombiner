
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Models.Toolbar;

namespace WG.MiEditor.MainApp.ViewModels.Toolbar.Descriptors.EditingTools;

[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IToolDescriptor) })]
public sealed class AddTechnicalAssessmentToolDescriptor : IToolDescriptor
{
    public ToolbarId ToolbarId => ToolbarId.Editing;
    public string Icon => "technical_assessment_feature.png";
    public string Tooltip => "Create TA point";
    public int Order => 25;
    public GeometryScopes Geometries => GeometryScopes.Polygon;
    public string? Group => "Feature";
    public ToolActivation Activation => ToolActivation.Mode;
    public ITool Tool => EditingTool.AddTechnicalAssessment;
}
