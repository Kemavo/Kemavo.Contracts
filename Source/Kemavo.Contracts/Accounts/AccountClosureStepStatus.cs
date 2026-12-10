namespace Kemavo.Contracts.Accounts;

/// <summary>
/// Outcome of one participant's step in a closure.
/// </summary>
public enum AccountClosureStepStatus
{
	/// <summary>The step finished; it is not called again for this closure.</summary>
	Done = 0,

	/// <summary>The participant had nothing about this user; final, like <see cref="Done"/>.</summary>
	NothingToDo = 1,

	/// <summary>Started but not finished, for example a refund that settles later; called again later.</summary>
	Pending = 2,

	/// <summary>Did not succeed this time; called again on the orchestrator's schedule.</summary>
	Failed = 3,
}
