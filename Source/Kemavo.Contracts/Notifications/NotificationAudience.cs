namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A send to a set of users chosen by data a plugin owns, for example "every user whose subscription
/// ends within a week". The plugin that owns the data derives from it; the generated
/// <c>services.AddNotifications()</c> registers every non-abstract subclass in the assembly (scoped,
/// without reflection), and a sender starts it by its type:
/// <code>
/// public sealed class EndingSubscriptions(ISubscriptionRepository subscriptions) : NotificationAudience
/// {
///     public override async Task RunAsync(INotificationSender send, CancellationToken cancellationToken)
///     {
///         await foreach (var subscription in subscriptions.EndingSoonAsync(cancellationToken))   // one query per page
///             await send.SendAsync(Owner.User(subscription.UserId), new SubscriptionNotifications.Ending(days: subscription.DaysLeft.ToString(CultureInfo.InvariantCulture)), cancellationToken);
///     }
/// }
///
/// await notifications.BroadcastAsync&lt;EndingSubscriptions&gt;();
/// </code>
/// </summary>
/// <remarks>
/// <para><b>Set-based.</b> Read the users a page at a time, one query per page, never a query per
/// user. Each user may get a different notification (here: their own number of days).</para>
/// <para><b>Running.</b> <see cref="INotifications.BroadcastAsync{TAudience}"/> returns at once; the
/// notifications plugin runs the audience in the background, in a DI scope of its own, with an
/// <see cref="INotificationSender"/> that buffers and writes in batches, and filters each user by
/// their settings. Stop when the token is cancelled (the application is stopping). An exception
/// ends the run; what was sent stays sent.</para>
/// </remarks>
public abstract class NotificationAudience
{
	/// <summary>Finds the users and sends each of them their notification through <paramref name="send"/>.</summary>
	/// <param name="send">The notifications plugin's buffering sender.</param>
	/// <param name="cancellationToken">Stops the run.</param>
	public abstract Task RunAsync(INotificationSender send, CancellationToken cancellationToken);
}
