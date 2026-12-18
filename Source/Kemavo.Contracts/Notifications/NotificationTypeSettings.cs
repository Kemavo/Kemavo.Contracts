namespace Kemavo.Contracts.Notifications;

/// <summary>A notification in the settings tree: its switches.</summary>
/// <param name="Key">The notification's key.</param>
/// <param name="Title">The notification's name, a translation key.</param>
/// <param name="Description">A sentence under the name, a translation key; null when there is none.</param>
/// <param name="Channels">One switch per channel of <see cref="NotificationRules.KnownChannels"/>, in that order.</param>
public sealed record NotificationTypeSettings(string Key, string Title, string? Description, IReadOnlyList<NotificationTypeChannel> Channels);
