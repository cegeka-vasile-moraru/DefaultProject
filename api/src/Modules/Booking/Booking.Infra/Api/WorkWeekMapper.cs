using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Booking.Infra.Contracts;
using Riok.Mapperly.Abstractions;

namespace Csiusa.Booking.Infra.Api;

[Mapper]
internal static partial class WorkWeekMapper
{
    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    public static partial SetSpecialistHours ToCommand(this SetSpecialistHoursRequest request, Guid organizationId,
        IsoWeek week, Guid specialistId);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    public static partial WorkWeekResponse ToResponse(this WorkWeekOverview overview);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    public static partial FreeTimesResponse ToResponse(this FreeTimes freeTimes);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    public static partial FreeDayResponse ToResponse(this FreeDay freeDay);

    // Without the SpecialistId: the ranges are already grouped by Specialist.
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial HoursRange ToRange(AvailableHours hours);
}
