using Wolverine.Attributes;

namespace Csiusa.IntegrationEvents.Operations;

// Published by the Operations module when an admin simulates an event, and handled only there. Fails asks the handler
// to throw, to show the retries and the dead-letter table.
[MessageIdentity("operations.error-simulated")]
public sealed record ErrorSimulated(string Note, bool Fails);
