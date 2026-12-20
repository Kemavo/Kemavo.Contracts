namespace Kemavo.Contracts.Notifications;

/// <summary>
/// How pressing a notification is. Set on <see cref="NotificationGroupAttribute.Priority"/> and
/// <see cref="NotificationAttribute.Priority"/> (inherited level by level), or per send on
/// <see cref="Notification.Priority"/>. It states intent; the delays and the batching are the
/// notifications plugin's configuration.
/// </summary>
/// <remarks>
/// <para>The numbers are stored and never change; they are not an order (<see cref="Normal"/> is 0 so it
/// is the default). Compare by name.</para>
/// <para>Priority is not a channel: "bell only" is <c>Channels = NotificationChannels.Inbox</c>, at any priority.</para>
/// <list type="table">
/// <listheader><term>priority</term><description>what the notifications plugin does</description></listheader>
/// <item><term><see cref="Urgent"/></term><description>Every enabled channel at once, no batching or
/// delay; marked urgent in the bell. Push: iOS interruption level <c>time-sensitive</c>, APNs priority 10,
/// FCM <c>high</c>, Web Push <c>Urgency: high</c>.</description></item>
/// <item><term><see cref="Normal"/></term><description>The bell at once; push after a short delay, so
/// collapsed activity goes as one push ("Anna and 5 others"); e-mail only if still unseen after a
/// while. Push: iOS <c>active</c>, APNs 10 (5 when batched), FCM <c>normal</c>, Web Push
/// <c>normal</c>.</description></item>
/// <item><term><see cref="Low"/></term><description>The bell at once; push delivered quietly (iOS
/// <c>passive</c>, APNs 5, FCM <c>normal</c>, Web Push <c>low</c>); e-mail only in a digest.</description></item>
/// </list>
/// </remarks>
public enum NotificationPriority
{
	/// <summary>The default: social activity, likes, comments, observation events.</summary>
	Normal = 0,

	/// <summary>Not time-bound: digests, tips, news.</summary>
	Low = 1,

	/// <summary>Needs attention now: security, "your subscription expires today", a failed payment.</summary>
	Urgent = 2,
}
