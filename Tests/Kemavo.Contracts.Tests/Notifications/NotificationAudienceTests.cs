using System.Runtime.CompilerServices;
using Kemavo.Contracts.Notifications;

namespace Kemavo.Contracts.Tests.Notifications;

/// <summary>The shape of an audience: set-based pages, never a call per user.</summary>
public sealed class NotificationAudienceTests
{
	/// <summary>What the subscriptions plugin would expose to senders.</summary>
	private static class SubscriptionAudiences
	{
		public const string Active = "subscriptions.active";
	}

	/// <summary>A stand-in for the subscriptions plugin's table: 2,500 active subscribers.</summary>
	private sealed class FakeSubscriptions(int count)
	{
		private readonly Guid[] _users = [.. Enumerable.Range(1, count).Select(i => new Guid(i, 0, 0, new byte[8])).Order()];

		public int Queries { get; private set; }

		/// <summary>One query: <c>WHERE Active AND UserId &gt; @after ORDER BY UserId FETCH @take</c>.</summary>
		public Task<IReadOnlyList<Guid>> ActiveUserIdsAsync(Guid? after, int take, CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			Queries++;
			IReadOnlyList<Guid> page = [.. _users.Where(id => after is null || id.CompareTo(after.Value) > 0).Take(take)];
			return Task.FromResult(page);
		}
	}

	/// <summary>The implementation a plugin writes, as in the README.</summary>
	private sealed class ActiveSubscribersAudience(FakeSubscriptions subscriptions) : INotificationAudience
	{
		private const int PageSize = 1000;

		public string Key => SubscriptionAudiences.Active;

		public async IAsyncEnumerable<Guid> UsersAsync([EnumeratorCancellation] CancellationToken cancellationToken)
		{
			Guid? after = null;
			while (true)
			{
				var page = await subscriptions.ActiveUserIdsAsync(after, PageSize, cancellationToken);
				foreach (var userId in page)
					yield return userId;
				if (page.Count < PageSize)
					yield break;
				after = page[^1];
			}
		}
	}

	private sealed class Named(string key) : INotificationAudience
	{
		public string Key => key;

		public async IAsyncEnumerable<Guid> UsersAsync([EnumeratorCancellation] CancellationToken cancellationToken)
		{
			await Task.CompletedTask;
			yield break;
		}
	}

	[Fact]
	public async Task An_audience_streams_2500_users_in_three_queries()
	{
		var subscriptions = new FakeSubscriptions(2500);
		INotificationAudience audience = new ActiveSubscribersAudience(subscriptions);

		var users = new List<Guid>();
		await foreach (var userId in audience.UsersAsync(CancellationToken.None))
			users.Add(userId);

		Assert.Equal(2500, users.Count);
		Assert.Equal(2500, users.Distinct().Count());
		Assert.Equal(3, subscriptions.Queries);
	}

	[Fact]
	public async Task A_cancelled_stream_asks_for_no_further_page()
	{
		var subscriptions = new FakeSubscriptions(2500);
		using var stop = new CancellationTokenSource();
		var seen = 0;

		await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
		{
			await foreach (var _ in new ActiveSubscribersAudience(subscriptions).UsersAsync(stop.Token))
			{
				if (++seen == 10)
					await stop.CancelAsync();
			}
		});

		Assert.Equal(1000, seen);              // the page already read is finished
		Assert.Equal(1, subscriptions.Queries); // and no second query runs
	}

	[Fact]
	public void Audiences_are_found_by_key()
	{
		var active = new ActiveSubscribersAudience(new FakeSubscriptions(0));
		var audiences = new NotificationAudiences([active, new Named("wallets.with-balance")]);

		Assert.Same(active, audiences.Find(SubscriptionAudiences.Active));
		Assert.Null(audiences.Find("subscriptions.trial"));
		Assert.Equal([SubscriptionAudiences.Active, "wallets.with-balance"], audiences.Keys);
	}

	[Fact]
	public void The_same_key_twice_fails_naming_both_implementations()
	{
		var exception = Assert.Throws<InvalidOperationException>(() =>
			new NotificationAudiences([new ActiveSubscribersAudience(new FakeSubscriptions(0)), new Named(SubscriptionAudiences.Active)]));

		Assert.Contains("'subscriptions.active'", exception.Message);
		Assert.Contains(nameof(ActiveSubscribersAudience), exception.Message);
		Assert.Contains(nameof(Named), exception.Message);
	}

	[Theory]
	[InlineData("")]
	[InlineData("Subscriptions.Active")]
	[InlineData("subscriptions..active")]
	[InlineData("subscriptions.active.")]
	[InlineData("subscriptions active")]
	public void Keys_are_lower_case_dotted_names(string key)
		=> Assert.ThrowsAny<ArgumentException>(() => new NotificationAudiences([new Named(key)]));
}
