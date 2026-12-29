using FluentValidation;

namespace SilverbridgeWeb.Modules.Users.Application.Users.GetCoaches;

internal sealed class GetCoachesQueryValidator : AbstractValidator<GetCoachesQuery>
{
    public GetCoachesQueryValidator()
    {
        // At least two characters, so this finds a person rather than listing every member.
        RuleFor(q => q.Search)
            .Must(search => search!.Trim().Length is >= 2 and <= 200)
            .When(q => !string.IsNullOrEmpty(q.Search))
            .WithMessage("Search for at least two characters.");
    }
}
