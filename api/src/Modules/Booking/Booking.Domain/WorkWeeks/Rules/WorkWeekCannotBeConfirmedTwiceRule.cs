using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.WorkWeeks.Rules;

internal sealed record WorkWeekCannotBeConfirmedTwiceRule(bool IsConfirmed) : IBusinessRule
{
    public Error Error => WorkWeekErrors.AlreadyConfirmed;

    public bool IsBroken() => IsConfirmed;
}
