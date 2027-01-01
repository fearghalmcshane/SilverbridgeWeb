using FluentValidation;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions;

internal sealed class SessionContentValidator : AbstractValidator<SessionContent>
{
    public SessionContentValidator()
    {
        RuleFor(c => c.Title).NotEmpty().MaximumLength(Session.MaxTitleLength);
        RuleFor(c => c.Summary).NotEmpty().MaximumLength(300);
        RuleFor(c => c.Notes).MaximumLength(2000);
        RuleFor(c => c.Audience).NotNull().SetValidator(new AudienceValidator());
        RuleFor(c => c.Items).Must(items => items is { Count: > 0 and <= SessionContent.MaxItems } && items.All(item => item is not null))
            .WithMessage($"Add between 1 and {SessionContent.MaxItems} drills or activities.");
        RuleForEach(c => c.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Section).IsInEnum();
            item.RuleFor(i => i.Minutes).InclusiveBetween(1, 180);
            item.RuleFor(i => i.Note).MaximumLength(500);
            item.RuleFor(i => i.Title).NotEmpty().MaximumLength(Session.MaxTitleLength).When(i => i.DrillId is null)
                .WithMessage("Give each activity a name of up to 120 characters.");
        });
    }
}
