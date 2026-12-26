using Csiusa.Booking.Application.Services;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Infra.Contracts;
using Riok.Mapperly.Abstractions;

namespace Csiusa.Booking.Infra.Api;

[Mapper]
internal static partial class ServiceMapper
{
    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    public static partial AddService ToCommand(this AddServiceRequest request, Guid organizationId, Guid serviceId);

    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    public static partial UpdateService ToCommand(this UpdateServiceRequest request, Guid organizationId, Guid serviceId);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    public static partial ServiceResponse ToResponse(this Service service, string currency);
}
