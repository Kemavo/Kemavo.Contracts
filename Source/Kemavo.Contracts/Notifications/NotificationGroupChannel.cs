namespace Kemavo.Contracts.Notifications;

/// <summary>A group's switch for one channel: the "ready-made bundle".</summary>
/// <param name="Channel">The channel (one flag).</param>
/// <param name="Choice">The user's explicit choice on this group; null when they made none (the parent's choice or each notification's default applies).</param>
/// <param name="Configurable">
/// Whether a choice here changes anything: the channel is configurable for some notification
/// beneath the group (nested groups included). When false, hide the switch.
/// </param>
public sealed record NotificationGroupChannel(NotificationChannels Channel, bool? Choice, bool Configurable);
