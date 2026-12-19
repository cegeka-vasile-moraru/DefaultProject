using ErrorOr;

namespace Csiusa.DomainModel;

public static class BusinessRule
{
    // Checks every rule, so the caller gets all broken rules at once (one 400 listing every validation
    // error) instead of only the first. Expected failures are values (ADR-0005): nothing here throws.
    public static ErrorOr<Success> Check(params IBusinessRule[] rules)
    {
        var broken = rules.Where(rule => rule.IsBroken()).Select(rule => rule.Error).ToList();
        return broken.Count == 0 ? Result.Success : broken;
    }
}
