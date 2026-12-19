namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A named set of users a notification can be broadcast to, for example "every user with an active
/// subscription". Implemented by the plugin that owns the data (here the subscriptions plugin) and
/// registered in DI as one of many; the notifications plugin uses it for
/// <see cref="INotifications.BroadcastAsync(NotificationMessage, string, CancellationToken)"/>.
/// </summary>
/// <remarks>
/// <para><b>Set-based, never per user.</b> There is deliberately no "does this user belong?" member:
/// asking it for every user would be one database call per user. <see cref="UsersAsync"/> streams the
/// members a page at a time, one query per page (as <see cref="Consents.IConsents.HoldersAsync"/>
/// does), so 10,000 members are about ten queries:</para>
/// <code>
/// public sealed class ActiveSubscribersAudience(ISubscriptionRepository subscriptions) : INotificationAudience
/// {
///     public string Key => SubscriptionAudiences.Active;      // public const string Active = "subscriptions.active";
///
///     public async IAsyncEnumerable&lt;Guid&gt; UsersAsync([EnumeratorCancellation] CancellationToken cancellationToken)
///     {
///         Guid? after = null;
///         while (true)
///         {
///             var page = await subscriptions.ActiveUserIdsAsync(after, take: 1000, cancellationToken);   // ORDER BY UserId, WHERE UserId &gt; @after
///             foreach (var userId in page)
///                 yield return userId;
///             if (page.Count &lt; 1000)
///                 yield break;
///             after = page[^1];
///         }
///     }
/// }
///
/// services.TryAddEnumerable(ServiceDescriptor.Scoped&lt;INotificationAudience, ActiveSubscribersAudience&gt;());
/// </code>
/// <para><b>Rules.</b> Yield each user once; order by id and page with "after the last id" so a
/// page is one indexed query. Members who join or leave while the stream runs may or may not be
/// included. The implementation may cache. It is called in the background, in a DI scope of the
/// notifications plugin, and must stop when the token is cancelled.</para>
/// <para>Filtering the members by their notification settings, in batches, is the notifications
/// plugin's job, and so is combining the audience with its own preferences.</para>
/// </remarks>
public interface INotificationAudience
{
	/// <summary>
	/// The audience's key: lower-case like a notification key, starting with the owning plugin's
	/// name, for example <c>subscriptions.active</c>. The owning plugin exposes it as a constant
	/// for senders. It never changes once released.
	/// </summary>
	string Key { get; }

	/// <summary>The members, streamed a page at a time (one query per page), each once.</summary>
	/// <param name="cancellationToken">Stops the stream.</param>
	IAsyncEnumerable<Guid> UsersAsync(CancellationToken cancellationToken);
}
