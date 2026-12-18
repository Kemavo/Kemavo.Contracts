namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Delivers notifications by e-mail. The plugin that sends mail implements it, finds the user's
/// address and culture, and renders the message; the notifications plugin calls it.
/// </summary>
/// <remarks>
/// <para>Registered in DI as one of many; usually there is one. None registered: nothing is
/// e-mailed.</para>
/// <para>The notifications plugin already applied the type's policy and the user's preferences:
/// deliver without asking again. Render the text like any display: translate
/// <see cref="Notification.Template"/> in the user's culture and fill its placeholders. To link to the
/// settings or offer an unsubscribe, look the type up by <see cref="Notification.Type"/> in the
/// registered <see cref="INotificationCatalog"/>s: only an optional policy can be turned off.</para>
/// <para>A delivery that throws may be retried, so make it idempotent by
/// <see cref="Notification.Id"/>.</para>
/// </remarks>
public interface INotificationEmailChannel
{
	/// <summary>E-mails <paramref name="notification"/> to <paramref name="userId"/>.</summary>
	/// <param name="userId">The user to deliver to (the notification's recipient may be an organization or project).</param>
	/// <param name="notification">The user's copy of the notification.</param>
	/// <param name="cancellationToken">Cancels the delivery.</param>
	ValueTask DeliverAsync(Guid userId, Notification notification, CancellationToken cancellationToken);
}
