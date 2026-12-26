using Csiusa.Booking.Application.Specialists;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Infra.Contracts;
using Riok.Mapperly.Abstractions;

namespace Csiusa.Booking.Infra.Api;

[Mapper]
internal static partial class SpecialistMapper
{
    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    public static partial AddSpecialist ToCommand(this AddSpecialistRequest request, Guid organizationId, Guid specialistId);

    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    public static partial UpdateSpecialist ToCommand(this UpdateSpecialistRequest request, Guid organizationId, Guid specialistId);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    public static partial SpecialistResponse ToResponse(this Specialist specialist);
}
