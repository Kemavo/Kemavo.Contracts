namespace Kemavo.Contracts.Accounts;

/// <summary>
/// An account now exists: its owner finished the registration, or an administrator created it.
/// The place to give a new account what it starts with, for example a wallet.
/// </summary>
/// <remarks>
/// <para>Rules shared by every event in this namespace:</para>
/// <list type="bullet">
/// <item>The account plugin (the one that owns user accounts) publishes it through Zonit.Messaging
/// (<c>IEventProvider.Publish</c>) after the change was saved. A plugin subscribes with
/// <c>IEventHandler&lt;TEvent&gt;</c>.</item>
/// <item>Delivery is in-process and not guaranteed: a handler that throws is logged and not
/// called again, and an event queued when the process stops is lost. An event is a notice. What
/// has to happen (erasing data, a refund) belongs to the closure contracts, which are retried.</item>
/// <item>A handler runs after the fact and cannot stop or undo the change.</item>
/// <item>Times are UTC.</item>
/// </list>
/// </remarks>
/// <param name="UserId">The new account.</param>
/// <param name="Name">The account's display name. Personal data.</param>
/// <param name="Credential">
/// The address the account was created with (today always an e-mail address). Personal data: a
/// plugin that stores it must erase it in its <see cref="IPersonalDataEraser"/>.
/// </param>
/// <param name="Culture">The account's culture, for example <c>"pl-PL"</c>.</param>
/// <param name="CreatedAt">When the account was created.</param>
public sealed record AccountCreatedEvent(Guid UserId, string Name, string Credential, string Culture, DateTime CreatedAt);
