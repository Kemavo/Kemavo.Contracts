namespace Kemavo.Contracts.Accounts;

/// <summary>
/// Phase 1 of a closure: says what stops the account from being closed now, such as a wallet
/// balance to withdraw or an organization that would be left without an owner.
/// </summary>
/// <remarks>
/// <para>Checks are called when the account page is shown and again when the user makes the
/// request; any blocker stops the request. They are not called again when the closure is carried
/// out. From the request on the account is frozen and its owner cannot act on a blocker, so what
/// changes in the meantime is the handler's to settle: <see cref="IAccountClosureHandler.RequestedAsync"/>
/// freezes what could create a new obstacle and <see cref="IAccountClosureHandler.CloseAsync"/>
/// answers <see cref="AccountClosureStepStatus.Pending"/> until the rest is settled.</para>
/// <para>A check only reads, so it can run any number of times. A check that throws counts as a
/// blocker: an account is not closed on an answer nobody gave.</para>
/// </remarks>
public interface IAccountClosureCheck : IAccountClosureParticipant
{
	/// <summary>
	/// Returns what stands in the way of closing this account, or an empty list.
	/// </summary>
	/// <param name="userId">The account that would be closed. No closure exists yet.</param>
	/// <param name="kind">How it would be closed.</param>
	/// <param name="cancellationToken">Cancels the check.</param>
	ValueTask<IReadOnlyList<AccountClosureBlocker>> CheckAsync(Guid userId, AccountClosureKind kind, CancellationToken cancellationToken);
}
