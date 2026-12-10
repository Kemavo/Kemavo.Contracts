namespace Kemavo.Contracts.Accounts;

/// <summary>
/// Common base of the contracts a plugin implements to take part in closing an account and in
/// exporting a user's data: <see cref="IAccountClosureCheck"/>, <see cref="IAccountClosureHandler"/>,
/// <see cref="IPersonalDataEraser"/> and <see cref="IPersonalDataExporter"/>. A plugin registers
/// its implementations in DI; the orchestrator (the account plugin, which owns user accounts and
/// runs their closure) resolves each contract as <c>IEnumerable&lt;T&gt;</c> in a fresh DI scope
/// every time it runs a phase, so an instance must not carry state from one call to the next.
/// </summary>
/// <remarks>
/// Rules for every participant:
/// <list type="bullet">
/// <item>Every method is idempotent. A step that answered <see cref="AccountClosureStepStatus.Pending"/>
/// or <see cref="AccountClosureStepStatus.Failed"/> is called again on the orchestrator's schedule.</item>
/// <item>Nothing a participant reports contains personal data: <see cref="AccountClosureStep.Message"/>,
/// <see cref="AccountClosureBlocker.Message"/> and <see cref="RetainedData"/> are stored with the
/// closure and logged. Describe data ("Invoices"), never quote it.</item>
/// <item>An exception is recorded as a failed step under the exception's type name only (its message
/// could name a person), and the step is called again later.</item>
/// </list>
/// </remarks>
public interface IAccountClosureParticipant
{
	/// <summary>
	/// Stable lowercase name of the plugin that takes part, for example <c>"wallets"</c>. 1 to 64
	/// characters.
	/// </summary>
	/// <remarks>
	/// <para>One plugin, one name: every contract a plugin implements returns the same value. Two
	/// implementations of the same contract must not share a name. The orchestrator keeps progress
	/// per name and could not tell them apart, so it calls neither and fails the step until one
	/// of them is renamed.</para>
	/// <para>The name is also the participant's folder in the data export (<c>"{Name}/"</c>) and
	/// stays in the record of every closure, so it must not change once released.</para>
	/// </remarks>
	string Name { get; }
}
