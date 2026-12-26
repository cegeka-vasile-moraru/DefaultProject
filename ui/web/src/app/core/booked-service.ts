import { Organization, Service } from './booking-models';

// The Service a booking page is about. Until one is chosen it is a Default Service, so the page opens with times: that
// one can be booked in every week. Where Services are not shown it always is.
export function bookedService(
  organization: Organization | undefined,
  services: readonly Service[],
  chosenId: string | null | undefined,
): Service | undefined {
  return chosenId && organization?.showsServices !== false
    ? services.find((service) => service.id === chosenId)
    : (services.find((service) => service.isDefault) ?? services.at(0));
}
