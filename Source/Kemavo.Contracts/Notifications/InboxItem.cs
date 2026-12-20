using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A notification one user received: an item of their inbox (<see cref="INotificationInbox"/>).
/// Draw it as: <see cref="Image"/> with the <see cref="Icon"/> badge, the text, the time
/// (<see cref="OccurredAt"/>) and the <see cref="Extra"/> line; clicking it opens <see cref="Link"/>.
/// </summary>
/// <remarks>
/// <para><b>The text is not rendered here.</b> Take <see cref="Collapsed"/> when <see cref="Count"/> is
/// above one, otherwise <see cref="Template"/>. Translate it in the reader's culture (it may contain
/// HTML: it is trusted), HTML-encode every value of <see cref="Values"/>, fill the placeholders
/// (<c>{count}</c> with <see cref="Count"/> and <c>{others}</c> with <see cref="Count"/> − 1, formatted in
/// the reader's culture) and show the result as markup: the rule of Zonit's <c>TM()</c>. Never put a
/// value in unencoded: values carry user content. Shortening long values for a small view (a "…" in
/// the bell, all of it on the full page) is the display's choice.</para>
/// <para>The keys and the templates are stored as they were when it was sent, so an item stays
/// readable after its definition changes or its plugin is removed.</para>
/// </remarks>
/// <param name="Id">This user's copy; each user has their own.</param>
/// <param name="Type">The key of its type, for example <c>observation.liked</c>.</param>
/// <param name="Group">The key of the type's group, for example <c>observation</c>.</param>
/// <param name="Icon">The badge on the image, for example <c>like</c>; null for none.</param>
/// <param name="Priority">How pressing it is; show <see cref="NotificationPriority.Urgent"/> as urgent.</param>
/// <param name="Template">The text as a translation key with named placeholders; trusted HTML.</param>
/// <param name="Collapsed">The text when several notifications are shown as one, with <c>{count}</c> and <c>{others}</c>; null when the type is never collapsed.</param>
/// <param name="Count">How many notifications this item stands for: 1, or more when collapsed.</param>
/// <param name="Values">The value of each placeholder, by name: plain text, to be HTML-encoded. For a collapsed item, the latest notification's.</param>
/// <param name="Link">Where clicking it leads: the rendered link (<see cref="NotificationType.RenderLink"/>), relative to where the site is mounted.</param>
/// <param name="Image">The picture next to the text (an avatar, a photo), or <see cref="Url.Empty"/>. For a collapsed item, the latest one.</param>
/// <param name="Extra">The short line under the text, plain text, or null.</param>
/// <param name="Recipient">
/// Whom the send was addressed to: this user, or an organization or project they belong to;
/// <see cref="Owner.Empty"/> for a broadcast to everyone.
/// </param>
/// <param name="FirstAt">When the first notification of this item happened, UTC; equal to <see cref="OccurredAt"/> unless collapsed.</param>
/// <param name="OccurredAt">When the latest notification of this item happened, UTC. The bell lists by it, newest first.</param>
/// <param name="ExpiresAt">When it runs out, UTC (the send's <see cref="Notification.Expires"/>, else the type's <see cref="NotificationType.Lifetime"/>); null for never. Expired items are not listed.</param>
/// <param name="SeenAt">When this user opened the list it was in (the badge cleared), UTC; null while unseen.</param>
/// <param name="ReadAt">When this user clicked it, UTC; null while unread.</param>
public sealed record InboxItem(
	Guid Id,
	string Type,
	string Group,
	string? Icon,
	NotificationPriority Priority,
	string Template,
	string? Collapsed,
	int Count,
	IReadOnlyDictionary<string, string> Values,
	Url Link,
	Url Image,
	string? Extra,
	Owner Recipient,
	DateTime FirstAt,
	DateTime OccurredAt,
	DateTime? ExpiresAt,
	DateTime? SeenAt,
	DateTime? ReadAt);
