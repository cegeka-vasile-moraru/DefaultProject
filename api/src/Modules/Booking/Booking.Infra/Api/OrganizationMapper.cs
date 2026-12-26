using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Infra.Contracts;
using Riok.Mapperly.Abstractions;

namespace Csiusa.Booking.Infra.Api;

[Mapper]
internal static partial class OrganizationMapper
{
    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    public static partial OrganizationProfile ToProfile(this CreateOrganizationRequest request);

    // These two are not part of the profile: the endpoint passes them on beside it.
    [MapperIgnoreSource(nameof(UpdateOrganizationRequest.IsActive))]
    [MapperIgnoreSource(nameof(UpdateOrganizationRequest.CancelBookings))]
    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    public static partial OrganizationProfile ToProfile(this UpdateOrganizationRequest request);

    [MapNestedProperties(nameof(Organization.Profile))]
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    public static partial OrganizationResponse ToResponse(this Organization organization);
}
