namespace Kemavo.Contracts.Accounts;

/// <summary>
/// The outcome of a handler's <see cref="IAccountClosureHandler.CloseAsync"/> or an eraser's
/// <see cref="IPersonalDataEraser.EraseAsync"/>.
/// </summary>
/// <param name="Status">Whether the step is final or must be called again.</param>
/// <param name="Message">
/// Why a step is pending or failed, for operators. It is stored and logged, so it must never
/// contain personal data.
/// </param>
/// <param name="Retained">
/// Data the participant had to keep, and on what legal basis; empty when nothing was kept. It is
/// shown to the user and stored with the closure, so it must not contain personal data either.
/// </param>
public sealed record AccountClosureStep(
	AccountClosureStepStatus Status,
	string? Message,
	IReadOnlyList<RetainedData> Retained)
{
	/// <summary>The participant had nothing about this user.</summary>
	public static AccountClosureStep NothingToDo { get; } = new(AccountClosureStepStatus.NothingToDo, null, []);

	/// <summary>The step finished; lists what had to be kept, if anything.</summary>
	/// <param name="retained">Data kept under a legal obligation; none by default.</param>
	public static AccountClosureStep Done(params IReadOnlyList<RetainedData> retained)
	{
		ArgumentNullException.ThrowIfNull(retained);
		return new(AccountClosureStepStatus.Done, null, retained);
	}

	/// <summary>The step started but must be called again later.</summary>
	/// <param name="message">What it is waiting for, without personal data.</param>
	public static AccountClosureStep Pending(string message)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(message);
		return new(AccountClosureStepStatus.Pending, message, []);
	}

	/// <summary>The step did not succeed this time and is called again later.</summary>
	/// <param name="message">What went wrong, without personal data.</param>
	public static AccountClosureStep Failed(string message)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(message);
		return new(AccountClosureStepStatus.Failed, message, []);
	}
}
