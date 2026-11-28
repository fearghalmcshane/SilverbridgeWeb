using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;

public static class SampleErrors
{
    public static Error NotFound(Guid sampleId) =>
        Error.NotFound("ModuleTemplateSamples.NotFound", $"The sample with the identifier {sampleId} was not found");
}
