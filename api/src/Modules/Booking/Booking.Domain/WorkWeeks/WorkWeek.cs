using Csiusa.Booking.Domain.WorkWeeks.Rules;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.WorkWeeks;

public sealed class WorkWeek : AggregateRoot
{
    private WorkWeek() { }

    public Guid OrganizationId { get; private set; }
    public DateOnly Monday { get; private set; }
    public bool IsConfirmed { get; private set; }

    // Until the week is confirmed: the hours entered for it, and for whom. Everyone else's are still a proposal, which
    // HoursAfter adds. Once confirmed: everyone's.
    public IReadOnlyList<AvailableHours> Hours { get; private set; } = [];
    public IReadOnlyList<Guid> EnteredFor { get; private set; } = [];

    // Everyone's hours at the moment of confirming, which is what a later week proposes: a sick day entered afterwards
    // does not repeat itself.
    public IReadOnlyList<AvailableHours> HoursWhenConfirmed { get; private set; } = [];

    public IsoWeek Week => IsoWeek.Of(Monday);

    public static WorkWeek Start(Guid id, Guid organizationId, IsoWeek week) =>
        new() { Id = id, OrganizationId = organizationId, Monday = week.Monday };

    // Everyone's hours this week, given the last confirmed week before it, if there is one.
    public IReadOnlyList<AvailableHours> HoursAfter(WorkWeek? lastConfirmed)
    {
        if (IsConfirmed || lastConfirmed is null)
        {
            return Hours;
        }

        var days = Monday.DayNumber - lastConfirmed.Monday.DayNumber;
        var proposed = lastConfirmed.HoursWhenConfirmed
            .Where(hours => !EnteredFor.Contains(hours.SpecialistId))
            .Select(hours => hours with { Date = hours.Date.AddDays(days) });
        return [.. Hours, .. proposed];
    }

    public ErrorOr<Success> CheckHours(IReadOnlyList<AvailableHours> hours, DateOnly today) => BusinessRule.Check(
        new WorkWeekCannotBeOverRule(Week, today),
        new WorkWeekHoursMustBeInTheWeekRule(Week, hours),
        new WorkWeekHoursMustEndAfterTheyStartRule(hours),
        new WorkWeekHoursCannotOverlapRule(hours));

    // Replaces one Specialist's hours for the whole week.
    public ErrorOr<Success> SetHours(Guid specialistId, IReadOnlyList<AvailableHours> hours, DateOnly today)
    {
        var rules = CheckHours(hours, today);
        if (rules.IsError)
        {
            return rules.Errors;
        }

        Hours = [.. Hours.Where(other => other.SpecialistId != specialistId), .. hours];
        EnteredFor = [.. EnteredFor.Where(other => other != specialistId), specialistId];
        return Result.Success;
    }

    public ErrorOr<Success> Confirm(WorkWeek? lastConfirmed, DateOnly today)
    {
        var rules = BusinessRule.Check(
            new WorkWeekCannotBeOverRule(Week, today),
            new WorkWeekCannotBeConfirmedTwiceRule(IsConfirmed));

        if (rules.IsError)
        {
            return rules.Errors;
        }

        Hours = HoursAfter(lastConfirmed);
        HoursWhenConfirmed = Hours;
        IsConfirmed = true;
        return Result.Success;
    }
}
