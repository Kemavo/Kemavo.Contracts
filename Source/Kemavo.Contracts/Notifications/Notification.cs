using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A notification one user received: an item of their inbox (<see cref="INotificationInbox"/>).
/// Draw it as: <see cref="Image"/> with the <see cref="Icon"/> badge, the text, the time
/// (<see cref="OccurredAt"/>) and the <see cref="Extra"/> line; clicking it opens <see cref="Link"/>.
/// </summary>
/// <remarks>
/// <para><b>The text is not rendered here.</b> Translate <see cref="Template"/> in the reader's
/// culture (it may contain HTML: it is trusted), HTML-encode every value of <see cref="Values"/>,
/// fill the placeholders, and show the result as markup, the rule of Zonit's <c>TM()</c>. Never
/// put a value in unencoded: values carry user content.</para>
/// <para>The keys and the template are stored as they were when it was sent, so a notification stays
/// readable after its definition changes or its plugin is removed.</para>
/// </remarks>
/// <param name="Id">This user's copy; each user has their own.</param>
/// <param name="Type">The key of its type, for example <c>observation.important.opened</c>.</param>
/// <param name="Group">The key of the type's group, for example <c>observation.important</c>.</param>
/// <param name="Icon">The badge on the image, for example <c>comment</c>; null for none.</param>
/// <param name="Template">The text as a translation key with named placeholders; trusted HTML.</param>
/// <param name="Values">The value of each placeholder, by name: plain text, to be HTML-encoded.</param>
/// <param name="Link">Where clicking it leads: the type's link with the values URL-encoded in, relative to where the site is mounted.</param>
/// <param name="Image">The picture next to the text (an avatar, a photo), or <see cref="Url.Empty"/>.</param>
/// <param name="Extra">The short line under the text, plain text, or null.</param>
/// <param name="Recipient">The recipient of the send that reached this user: the user, an organization or project they belong to, or <see cref="Owner.Empty"/> for a broadcast.</param>
/// <param name="OccurredAt">When it happened, UTC.</param>
/// <param name="SeenAt">When this user opened the list it was in (the badge cleared), UTC; null while unseen.</param>
/// <param name="ReadAt">When this user clicked it, UTC; null while unread.</param>
public sealed record Notification(
	Guid Id,
	string Type,
	string Group,
	string? Icon,
	string Template,
	IReadOnlyDictionary<string, string> Values,
	Url Link,
	Url Image,
	string? Extra,
	Owner Recipient,
	DateTime OccurredAt,
	DateTime? SeenAt,
	DateTime? ReadAt);
