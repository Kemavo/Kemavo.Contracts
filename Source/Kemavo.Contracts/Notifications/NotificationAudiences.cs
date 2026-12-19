namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The registered <see cref="INotificationAudience"/>s by key. Building it checks every key and that
/// no key is registered twice, and throws naming both implementations; the notifications plugin
/// builds it at startup, so a mistake stops the application before anything is sent.
/// </summary>
/// <remarks>
/// <code>
/// var audiences = new NotificationAudiences(scope.ServiceProvider.GetServices&lt;INotificationAudience&gt;());
/// var audience = audiences.Find(key) ?? throw new InvalidOperationException($"No notification audience '{key}'.");
/// </code>
/// Audiences are usually scoped services: build it in the scope you stream from.
/// </remarks>
public sealed class NotificationAudiences
{
	private readonly Dictionary<string, INotificationAudience> _byKey = new(StringComparer.Ordinal);

	/// <summary>Indexes <paramref name="audiences"/> by key.</summary>
	/// <exception cref="ArgumentException">A key is not a valid lower-case key, for example <c>subscriptions.active</c>.</exception>
	/// <exception cref="InvalidOperationException">Two audiences have the same key; the message names both types.</exception>
	public NotificationAudiences(IEnumerable<INotificationAudience> audiences)
	{
		ArgumentNullException.ThrowIfNull(audiences);

		foreach (var audience in audiences)
		{
			var key = NotificationKey.ValidateKey(audience.Key, nameof(audiences));
			if (_byKey.TryGetValue(key, out var first))
			{
				if (ReferenceEquals(first, audience))
					continue;

				throw new InvalidOperationException(
					$"The notification audience '{key}' is registered twice: by {first.GetType().FullName} and by {audience.GetType().FullName}. " +
					"Audience keys are unique across all plugins: start each with its plugin's name.");
			}

			_byKey.Add(key, audience);
		}
	}

	/// <summary>The audience keys, in registration order.</summary>
	public IReadOnlyCollection<string> Keys => _byKey.Keys;

	/// <summary>The audience with <paramref name="key"/>; null when none is registered.</summary>
	public INotificationAudience? Find(string key) => _byKey.GetValueOrDefault(key);
}
