namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Delivers notifications as push messages to every device of a user: phone, watch, desktop. A
/// push plugin implements it and owns everything about devices (registration, tokens, removing
/// dead ones); the notifications plugin calls it.
/// </summary>
/// <remarks>
/// <para>Registered in DI as one of many: with a web-push plugin and a mobile plugin, both are
/// called. None registered: nothing is pushed.</para>
/// <para>The notifications plugin already applied the type's policy and the user's preferences:
/// deliver without asking again. Render the text like any display: translate
/// <see cref="Notification.Template"/> in the user's culture and fill its placeholders.</para>
/// <para>A delivery that throws may be retried, so make it idempotent by
/// <see cref="Notification.Id"/>. A user with no devices is not an error.</para>
/// </remarks>
public interface INotificationPushChannel
{
	/// <summary>Pushes <paramref name="notification"/> to every device of <paramref name="userId"/>.</summary>
	/// <param name="userId">The user to deliver to (the notification's recipient may be an organization or project).</param>
	/// <param name="notification">The user's copy of the notification.</param>
	/// <param name="cancellationToken">Cancels the delivery.</param>
	ValueTask DeliverAsync(Guid userId, Notification notification, CancellationToken cancellationToken);
}
