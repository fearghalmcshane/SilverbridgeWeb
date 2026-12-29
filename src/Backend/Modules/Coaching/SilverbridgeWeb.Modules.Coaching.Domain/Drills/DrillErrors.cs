using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

public static class DrillErrors
{
    public static Error NotFound(Guid drillId) =>
        Error.NotFound("Drills.NotFound", $"The drill with the identifier {drillId} was not found");
}
