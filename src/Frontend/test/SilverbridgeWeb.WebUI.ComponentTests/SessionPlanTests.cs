using FluentAssertions;
using SilverbridgeWeb.WebUI.Services.ApiClients;
using SilverbridgeWeb.WebUI.Services.Coaching;

namespace SilverbridgeWeb.WebUI.ComponentTests;

public sealed class SessionPlanTests
{
    [Fact]
    public void DrillUsedTwice_HasOneSheetAndIsListedOnceInTheEquipment()
    {
        var id = Guid.NewGuid();
        var content = new SessionContent
        {
            Items =
            [
                new SessionItem { DrillId = id, Minutes = 20 },
                new SessionItem { Title = "Water break", Minutes = 3 },
                new SessionItem { DrillId = id, Minutes = 10, Note = "Left foot only" }
            ]
        };
        var drill = new DrillContent { Title = "Third man run", MinPlayers = 6, Equipment = "4 footballs" };

        var plan = new SessionPlan(new SessionDetails(id, content, [new SessionDrill(id, drill, PublicationStatus.Published)], null!));

        plan.TotalMinutes.Should().Be(33);
        plan.Equipment.Should().Equal(("Third man run", "4 footballs"));
        plan.DrillSheets.Should().Equal(
            new SessionDrillSheet(drill, "1, 3", "20 minutes, then 10 minutes", "(3) Left foot only"));
    }
}
