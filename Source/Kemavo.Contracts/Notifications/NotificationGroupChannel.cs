namespace Kemavo.Contracts.Notifications;

/// <summary>A group's switch for one channel: the "ready-made bundle".</summary>
/// <param name="Channel">The channel.</param>
/// <param name="Choice">The user's explicit choice on this group; null when they made none (the parent's choice or each type's default applies).</param>
/// <param name="IsOptional">
/// Whether a choice here changes anything: some type beneath the group (nested groups included) has
/// an optional policy for the channel. When false, hide or disable the switch.
/// </param>
public sealed record NotificationGroupChannel(NotificationChannel Channel, bool? Choice, bool IsOptional);
