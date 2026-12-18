namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Live changes of one user's inbox, for a Razor page that refreshes the bell or a SignalR hub
/// that pushes to the browser. The notifications plugin implements it.
/// </summary>
/// <remarks>
/// <para>Usage in a Blazor component:</para>
/// <code>
/// await foreach (var change in feed.SubscribeAsync(userId, cancellationToken))
/// {
///     unread = change.UnreadCount;
///     await InvokeAsync(StateHasChanged);
/// }
/// </code>
/// <para><b>Why not a C# <c>event</c>.</b> A subscriber that forgets <c>-=</c> stays referenced by a
/// singleton for ever: a closed Blazor circuit would leak with its whole component tree. Here the
/// subscription is the enumeration: cancelling the token (the circuit's or the component's on
/// dispose) or leaving the loop ends it, and nothing is left behind.</para>
/// <para><b>Guarantees.</b> Changes arrive in order. A slow subscriber may miss some, which is
/// harmless: every change carries the unread count at that moment, so the latest one is enough. The
/// first item is the first change after subscribing, not the current state: read
/// <see cref="INotificationInbox.UnreadCountAsync"/> first. With more than one server, a feed sees
/// changes made on other servers only if the notifications plugin relays them.</para>
/// </remarks>
public interface INotificationFeed
{
	/// <summary>
	/// The changes of <paramref name="userId"/>'s inbox, as they happen, until
	/// <paramref name="cancellationToken"/> is cancelled. Then the enumeration ends quietly, without
	/// throwing.
	/// </summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="cancellationToken">Ends the subscription.</param>
	IAsyncEnumerable<NotificationChange> SubscribeAsync(Guid userId, CancellationToken cancellationToken);
}
