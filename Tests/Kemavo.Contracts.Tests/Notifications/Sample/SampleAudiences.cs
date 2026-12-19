using Kemavo.Contracts.Notifications;
using Owner = Zonit.Extensions.Owner;

namespace Kemavo.Contracts.Tests.Notifications.Sample;

/// <summary>A stand-in for a subscriptions plugin's table, read a page at a time.</summary>
public sealed class FakeSubscriptions(int count)
{
	private readonly (Guid UserId, int DaysLeft)[] _rows = [.. Enumerable.Range(1, count).Select(i => (new Guid(i, 0, 0, new byte[8]), i % 7 + 1)).OrderBy(r => r.Item1)];

	public int Queries { get; private set; }

	/// <summary>One query: <c>WHERE EndsAt &lt; @week AND UserId &gt; @after ORDER BY UserId FETCH @take</c>.</summary>
	public Task<IReadOnlyList<(Guid UserId, int DaysLeft)>> EndingSoonAsync(Guid? after, int take, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		Queries++;
		IReadOnlyList<(Guid, int)> page = [.. _rows.Where(r => after is null || r.UserId.CompareTo(after.Value) > 0).Take(take)];
		return Task.FromResult(page);
	}
}

[NotificationGroup("subscription", "Subscription")]
public static partial class SubscriptionNotifications
{
	[Notification("ending", "Subscription ending", Lifetime = "7d", Template = "Your subscription ends in {days} days", Link = "account/subscription")]
	public sealed partial class Ending;
}

/// <summary>An audience as a plugin writes it: set-based pages, one notification per user.</summary>
public sealed class EndingSubscriptions(FakeSubscriptions subscriptions) : NotificationAudience
{
	private const int PageSize = 1000;

	public override async Task RunAsync(INotificationSender send, CancellationToken cancellationToken)
	{
		Guid? after = null;
		while (true)
		{
			var page = await subscriptions.EndingSoonAsync(after, PageSize, cancellationToken);
			foreach (var (userId, daysLeft) in page)
				await send.SendAsync(Owner.User(userId), new SubscriptionNotifications.Ending(days: daysLeft.ToString(System.Globalization.CultureInfo.InvariantCulture)), cancellationToken);
			if (page.Count < PageSize)
				return;
			after = page[^1].UserId;
		}
	}
}

/// <summary>An abstract audience is a base for others: not registered.</summary>
public abstract class AudienceBase : NotificationAudience;
