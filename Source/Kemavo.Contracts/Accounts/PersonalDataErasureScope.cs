namespace Kemavo.Contracts.Accounts;

/// <summary>
/// How much of a user's data an <see cref="IPersonalDataEraser"/> removes.
/// </summary>
public enum PersonalDataErasureScope
{
	/// <summary>
	/// Personal data only: anything that identifies the person (names, contact details, addresses,
	/// IP addresses, uploaded documents). Content the user created stays, linked to the account's
	/// id, so a <see cref="AccountClosureKind.Recoverable"/> account can come back to it.
	/// </summary>
	PersonalData = 0,

	/// <summary>
	/// Everything the participant holds about the user, apart from what the law requires it to keep
	/// (reported as <see cref="AccountClosureStep.Retained"/>). Used for
	/// <see cref="AccountClosureKind.Delete"/> and when a recovery key runs out.
	/// </summary>
	Everything = 1,
}
