namespace Kemavo.Contracts.Accounts;

/// <summary>
/// Phase 2 of a closure: the business side of leaving, such as a refund, handing over what others
/// depend on, or cancelling scheduled work. Handlers run when the grace period ends, after the
/// checks passed at the request and before any eraser.
/// </summary>
/// <remarks>
/// <para><see cref="CloseAsync"/> is called on every run of the orchestrator until it answers
/// <see cref="AccountClosureStepStatus.Done"/> or <see cref="AccountClosureStepStatus.NothingToDo"/>;
/// nothing is erased before every handler has.</para>
/// <para>The three notifications have empty default implementations. Each is sent at most once
/// and is not repeated when it throws (the failure is recorded, and what the user did stands).
/// <see cref="CloseAsync"/> therefore must not rely on <see cref="RequestedAsync"/> having run.</para>
/// </remarks>
public interface IAccountClosureHandler : IAccountClosureParticipant
{
	/// <summary>
	/// Settles this participant's side of the account before anything is erased.
	/// </summary>
	/// <param name="context">The closure being carried out.</param>
	/// <param name="cancellationToken">Cancels the step; it is called again later.</param>
	/// <returns>
	/// The outcome. <see cref="AccountClosureStepStatus.Pending"/> asks to be called again later, for
	/// example while a refund settles. <see cref="AccountClosureContext.ClosureId"/> is the same
	/// on every call, so it can serve as the idempotency key of that refund.
	/// </returns>
	ValueTask<AccountClosureStep> CloseAsync(AccountClosureContext context, CancellationToken cancellationToken);

	/// <summary>
	/// The user asked to close the account and the grace period started: freeze what the user could
	/// still do, for example pause renewals or stop top-ups. Default: nothing.
	/// </summary>
	/// <param name="context">The closure that was requested.</param>
	/// <param name="cancellationToken">Cancels the notification.</param>
	ValueTask RequestedAsync(AccountClosureContext context, CancellationToken cancellationToken) => default;

	/// <summary>
	/// The user kept the account during the grace period: undo what <see cref="RequestedAsync"/>
	/// did. Default: nothing.
	/// </summary>
	/// <param name="context">The closure that was cancelled.</param>
	/// <param name="cancellationToken">Cancels the notification.</param>
	ValueTask CancelledAsync(AccountClosureContext context, CancellationToken cancellationToken) => default;

	/// <summary>
	/// A <see cref="AccountClosureKind.Recoverable"/> account came back with its recovery key. The
	/// personal data erased at the closure does not come back; reactivate what the participant
	/// kept. Default: nothing.
	/// </summary>
	/// <param name="context">The closure the account came back from.</param>
	/// <param name="cancellationToken">Cancels the notification.</param>
	ValueTask RestoredAsync(AccountClosureContext context, CancellationToken cancellationToken) => default;
}
