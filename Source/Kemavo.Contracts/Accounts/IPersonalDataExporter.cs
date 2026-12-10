namespace Kemavo.Contracts.Accounts;

/// <summary>
/// Adds this participant's part to a user's data export (the rights of access and to data
/// portability).
/// </summary>
/// <remarks>
/// Exporting only reads. An exporter that throws fails the whole export, which the user then
/// starts again: an archive with a part missing would pass for the complete answer.
/// </remarks>
public interface IPersonalDataExporter : IAccountClosureParticipant
{
	/// <summary>
	/// Writes this participant's data about the user. The writer is the participant's own: files
	/// land under <c>"{Name}/"</c> in the archive.
	/// </summary>
	/// <param name="userId">The user whose data is exported.</param>
	/// <param name="writer">Receives the files.</param>
	/// <param name="cancellationToken">Cancels the export.</param>
	ValueTask ExportAsync(Guid userId, IPersonalDataExportWriter writer, CancellationToken cancellationToken);
}
