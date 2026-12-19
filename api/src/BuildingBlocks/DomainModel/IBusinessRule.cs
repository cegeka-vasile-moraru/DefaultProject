using ErrorOr;

namespace Csiusa.DomainModel;

// One invariant of an aggregate, named for what must hold (BookingMustEndAfterItStartsRule). Error is a
// field of the aggregate's <Aggregate>Errors class, so every error code stays in one catalog.
public interface IBusinessRule
{
    Error Error { get; }

    bool IsBroken();
}
