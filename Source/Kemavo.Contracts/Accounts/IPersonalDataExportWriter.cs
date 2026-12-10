using System.Text.Json.Serialization.Metadata;

namespace Kemavo.Contracts.Accounts;

/// <summary>
/// Receives the files of one participant's export. The orchestrator gives each exporter a writer
/// of its own, tied to its <see cref="IAccountClosureParticipant.Name"/>: a file named
/// <c>"orders.json"</c> lands at <c>"{Name}/orders.json"</c>, and no file name can leave that folder.
/// </summary>
public interface IPersonalDataExportWriter
{
	/// <summary>
	/// Adds <paramref name="value"/> as a JSON file, serialized with <paramref name="typeInfo"/> from
	/// a source-generated <c>JsonSerializerContext</c>, so the export stays free of reflection.
	/// </summary>
	/// <typeparam name="T">The type of the value.</typeparam>
	/// <param name="fileName">File name within the participant's folder, for example <c>"orders.json"</c>.</param>
	/// <param name="value">The data to write.</param>
	/// <param name="typeInfo">The JSON contract for <typeparamref name="T"/>.</param>
	/// <param name="cancellationToken">Cancels the write.</param>
	ValueTask AddJsonAsync<T>(string fileName, T value, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken);

	/// <summary>
	/// Adds a file copied from <paramref name="content"/>, for example an avatar or an invoice PDF.
	/// The writer reads the stream to its end and does not dispose it.
	/// </summary>
	/// <param name="fileName">File name within the participant's folder, for example <c>"invoices/2026-001.pdf"</c>.</param>
	/// <param name="content">The file's content.</param>
	/// <param name="contentType">Its media type, for example <c>"application/pdf"</c>.</param>
	/// <param name="cancellationToken">Cancels the write.</param>
	ValueTask AddFileAsync(string fileName, Stream content, string contentType, CancellationToken cancellationToken);
}
