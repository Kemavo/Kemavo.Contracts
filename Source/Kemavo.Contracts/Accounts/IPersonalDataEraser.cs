namespace Kemavo.Contracts.Accounts;

/// <summary>
/// Phase 3 of a closure: erases the user's data this participant holds. Erasers run after every
/// handler finished.
/// </summary>
/// <remarks>
/// Erasing is idempotent: erasing what is already gone answers <see cref="AccountClosureStepStatus.NothingToDo"/>
/// or <see cref="AccountClosureStepStatus.Done"/>, never a failure. An eraser is called again until
/// it answers one of the two, and once more with <see cref="PersonalDataErasureScope.Everything"/>
/// when the recovery key of a <see cref="AccountClosureKind.Recoverable"/> closure runs out.
/// </remarks>
public interface IPersonalDataEraser : IAccountClosureParticipant
{
	/// <summary>
	/// Erases the user's data this participant holds within <paramref name="scope"/>.
	/// </summary>
	/// <param name="userId">The user whose data is erased.</param>
	/// <param name="scope">Personal data only, or everything.</param>
	/// <param name="cancellationToken">Cancels the step; it is called again later.</param>
	/// <returns>The outcome, listing in <see cref="AccountClosureStep.Retained"/> what had to be kept and why.</returns>
	ValueTask<AccountClosureStep> EraseAsync(Guid userId, PersonalDataErasureScope scope, CancellationToken cancellationToken);
}
