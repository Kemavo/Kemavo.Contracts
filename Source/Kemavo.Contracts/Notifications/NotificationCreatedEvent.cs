namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A user received a notification: their copy is stored. Published once per receiving user, also
/// when the notification went to an organization or project, and also when the user's
/// <see cref="NotificationChannels.Inbox"/> is off for the type.
/// </summary>
/// <remarks>
/// <para>Rules shared by the events in this namespace, the same as for the account events:</para>
/// <list type="bullet">
/// <item>The notifications plugin publishes it through Zonit.Messaging (<c>IEventProvider.Publish</c>)
/// after the change was saved. A plugin subscribes with <c>IEventHandler&lt;TEvent&gt;</c>.</item>
/// <item>Delivery is in-process and not guaranteed: a handler that throws is logged and not called
/// again, and an event queued when the process stops is lost.</item>
/// <item>Times are UTC.</item>
/// <item>Ids only: the arguments, which may name a person, are not in the event. Read the
/// notification from <see cref="INotificationInbox"/> when you need it.</item>
/// </list>
/// <para>To refresh a page or a SignalR client, <see cref="INotificationFeed"/> is the simpler way.</para>
/// </remarks>
/// <param name="NotificationId">The user's copy of the notification (<see cref="Notification.Id"/>).</param>
/// <param name="UserId">The user who received it.</param>
/// <param name="Type">The key of its type, for example <c>observation.important.opened</c>.</param>
/// <param name="OccurredAt">When it happened.</param>
public sealed record NotificationCreatedEvent(Guid NotificationId, Guid UserId, string Type, DateTime OccurredAt);
