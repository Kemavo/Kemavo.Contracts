using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A notification one user received: an item of their inbox (<see cref="INotificationInbox"/>), and
/// what <see cref="INotificationPushChannel"/> and <see cref="INotificationEmailChannel"/> deliver.
/// There is no rendered text: translate <see cref="Template"/> in the reader's culture and fill its
/// placeholders with <see cref="Arguments"/>, translating those you treat as translation keys.
/// </summary>
/// <remarks>
/// The keys are stored as they were when the notification was sent, so a notification stays
/// readable after its type is renamed or its plugin removed: display it from these values, and
/// look the type up in the catalogs only for extras.
/// </remarks>
/// <param name="Id">This user's copy of the notification; each recipient has their own.</param>
/// <param name="Type">The key of its <see cref="NotificationType"/>, for example <c>observations.opened</c>.</param>
/// <param name="Group">The key of the type's group (<see cref="NotificationType.Group"/>) when it was sent.</param>
/// <param name="Template">The text as a translation key with <c>{0}</c> placeholders, for example <c>"Observation {0} was {1}"</c>.</param>
/// <param name="Arguments">The values of the placeholders, as the sender passed them: invariant, untranslated.</param>
/// <param name="Link">Where clicking it leads (relative to where the site is mounted), or <see cref="Url.Empty"/>.</param>
/// <param name="Subject">What it is about, for example <c>"observation:42"</c>, or null.</param>
/// <param name="Recipient">Whom it was sent to: this user, or an organization or project they belong to.</param>
/// <param name="OccurredAt">When it happened, UTC.</param>
/// <param name="ReadAt">When this user marked it read, UTC; null while unread.</param>
public sealed record Notification(
	Guid Id,
	string Type,
	string Group,
	string Template,
	IReadOnlyList<string> Arguments,
	Url Link,
	string? Subject,
	Owner Recipient,
	DateTime OccurredAt,
	DateTime? ReadAt);
