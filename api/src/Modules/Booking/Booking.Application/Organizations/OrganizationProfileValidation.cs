using Csiusa.Booking.Domain.Organizations;
using FluentValidation;

namespace Csiusa.Booking.Application.Organizations;

// The shape of a profile, the same whether it is created or changed.
internal static class OrganizationProfileValidation
{
    private const string HexColor = "^#[0-9a-fA-F]{6}$";

    public static void AddProfileRules<TCommand>(this AbstractValidator<TCommand> validator, Func<TCommand, OrganizationProfile> profileOf)
    {
        validator.RuleFor(command => profileOf(command).Name).NotEmpty().MaximumLength(200).OverridePropertyName("Name");
        validator.RuleFor(command => profileOf(command).LogoLink).WebAddress().OverridePropertyName("LogoLink");
        validator.RuleFor(command => profileOf(command).PrimaryColor).Matches(HexColor).OverridePropertyName("PrimaryColor");
        validator.RuleFor(command => profileOf(command).AccentColor).Matches(HexColor).OverridePropertyName("AccentColor");
        validator.RuleFor(command => profileOf(command).Address).MaximumLength(500).OverridePropertyName("Address");
        validator.RuleFor(command => profileOf(command).Phone).MaximumLength(50).OverridePropertyName("Phone");
        validator.RuleFor(command => profileOf(command).Email).EmailAddress().MaximumLength(254).OverridePropertyName("Email");
        validator.RuleFor(command => profileOf(command).Website).WebAddress().OverridePropertyName("Website");
    }

    // The booking page links to it, so a "javascript:" address would run as code there.
    private static IRuleBuilderOptions<TCommand, string?> WebAddress<TCommand>(this IRuleBuilder<TCommand, string?> rule) =>
        rule.MaximumLength(2000)
            .Must(address => address is null
                || Uri.TryCreate(address, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
            .WithMessage("'{PropertyName}' must be a web address that starts with https:// or http://.");
}
