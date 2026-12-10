namespace Kemavo.Contracts.Accounts;

/// <summary>
/// A closure was carried out: every handler and every eraser finished, and the account holds no
/// personal data. See <see cref="AccountCreatedEvent"/> for the rules shared by all account events.
/// </summary>
/// <remarks>
/// For notices and counters. Erasing is never done from this event: a plugin that holds data
/// about users implements <see cref="IPersonalDataEraser"/>, which is called before the event and
/// retried until it succeeds.
/// </remarks>
/// <param name="ClosureId">The closure that was carried out.</param>
/// <param name="UserId">The account that was closed.</param>
/// <param name="Kind">Whether it was deleted or can still come back with its recovery key.</param>
/// <param name="ClosedAt">When the closure finished.</param>
public sealed record AccountClosedEvent(Guid ClosureId, Guid UserId, AccountClosureKind Kind, DateTime ClosedAt);
