namespace Kemavo.Contracts.Accounts;

/// <summary>
/// What closing an account does to the user's data.
/// </summary>
public enum AccountClosureKind
{
	/// <summary>
	/// The account is deleted for good. Every eraser is called with
	/// <see cref="PersonalDataErasureScope.Everything"/>; nothing can be restored.
	/// </summary>
	Delete = 0,

	/// <summary>
	/// Personal data is erased (<see cref="PersonalDataErasureScope.PersonalData"/>), the user's
	/// content stays linked to the account's id, and the account can come back with its recovery
	/// key. When the key runs out the erasers are called again with
	/// <see cref="PersonalDataErasureScope.Everything"/>.
	/// </summary>
	Recoverable = 1,
}
