using Kemavo.Contracts.Notifications;

namespace Kemavo.Contracts.Tests.Notifications;

public sealed class NotificationRulesTests
{
	private static readonly NotificationGroup Observations = new("observations", "Observations");
	private static readonly NotificationGroup Important = new("observations.important", "Important events", Observations);

	private static NotificationType Type(ChannelPolicy email, NotificationGroup? group = null)
		=> new("observations.opened", group ?? Important, "Observation {0} was {1}") { Email = email };

	private static NotificationChoice[] Choices(params NotificationChoice[] choices) => choices;

	[Theory]
	[InlineData(ChannelPolicy.OptionalOn, true)]
	[InlineData(ChannelPolicy.OptionalOff, false)]
	[InlineData(ChannelPolicy.Off, false)]
	[InlineData(ChannelPolicy.Required, true)]
	public void Without_choices_the_policy_decides(ChannelPolicy policy, bool expected)
		=> Assert.Equal(expected, NotificationRules.IsEnabled(Type(policy), NotificationChannel.Email, []));

	[Fact]
	public void Required_ignores_a_choice_on_the_type_and_on_every_group()
	{
		var choices = Choices(
			new NotificationChoice("observations.opened", NotificationChannel.Email, false),
			new NotificationChoice("observations.important", NotificationChannel.Email, false),
			new NotificationChoice("observations", NotificationChannel.Email, false));

		Assert.True(NotificationRules.IsEnabled(Type(ChannelPolicy.Required), NotificationChannel.Email, choices));
	}

	[Fact]
	public void Off_ignores_a_choice_on_the_type_and_on_every_group()
	{
		var choices = Choices(
			new NotificationChoice("observations.opened", NotificationChannel.Email, true),
			new NotificationChoice("observations", NotificationChannel.Email, true));

		Assert.False(NotificationRules.IsEnabled(Type(ChannelPolicy.Off), NotificationChannel.Email, choices));
	}

	[Theory]
	[InlineData(ChannelPolicy.OptionalOn)]
	[InlineData(ChannelPolicy.OptionalOff)]
	public void A_choice_on_the_type_overrides_the_default(ChannelPolicy policy)
	{
		Assert.True(NotificationRules.IsEnabled(Type(policy), NotificationChannel.Email, Choices(new NotificationChoice("observations.opened", NotificationChannel.Email, true))));
		Assert.False(NotificationRules.IsEnabled(Type(policy), NotificationChannel.Email, Choices(new NotificationChoice("observations.opened", NotificationChannel.Email, false))));
	}

	[Fact]
	public void A_choice_on_the_group_overrides_the_default()
	{
		Assert.False(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOn), NotificationChannel.Email, Choices(new NotificationChoice("observations.important", NotificationChannel.Email, false))));
		Assert.True(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOff), NotificationChannel.Email, Choices(new NotificationChoice("observations.important", NotificationChannel.Email, true))));
	}

	[Fact]
	public void A_choice_on_a_parent_group_applies_to_types_in_nested_groups()
		=> Assert.False(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOn), NotificationChannel.Email, Choices(new NotificationChoice("observations", NotificationChannel.Email, false))));

	[Fact]
	public void The_type_beats_its_group_whatever_the_order_of_the_choices()
	{
		var groupFirst = Choices(
			new NotificationChoice("observations.important", NotificationChannel.Email, false),
			new NotificationChoice("observations.opened", NotificationChannel.Email, true));

		Assert.True(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOff), NotificationChannel.Email, groupFirst));
		Assert.True(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOff), NotificationChannel.Email, groupFirst.Reverse()));
	}

	[Fact]
	public void A_nested_group_beats_its_parent()
	{
		var choices = Choices(
			new NotificationChoice("observations", NotificationChannel.Email, true),
			new NotificationChoice("observations.important", NotificationChannel.Email, false));

		Assert.False(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOn), NotificationChannel.Email, choices));
	}

	[Fact]
	public void Choices_on_another_channel_or_outside_the_path_have_no_effect()
	{
		var choices = Choices(
			new NotificationChoice("observations.opened", NotificationChannel.Push, false),
			new NotificationChoice("observations.important", NotificationChannel.Inbox, false),
			new NotificationChoice("observations.other", NotificationChannel.Email, false),
			new NotificationChoice("observations.closed", NotificationChannel.Email, false),
			new NotificationChoice("wallets", NotificationChannel.Email, false));

		Assert.True(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOn), NotificationChannel.Email, choices));
	}

	[Fact]
	public void Keys_compare_ordinally()
		=> Assert.True(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOn), NotificationChannel.Email, Choices(new NotificationChoice("OBSERVATIONS.OPENED", NotificationChannel.Email, false))));

	[Fact]
	public void The_first_of_two_choices_for_the_same_key_and_channel_counts()
	{
		var choices = Choices(
			new NotificationChoice("observations.opened", NotificationChannel.Email, false),
			new NotificationChoice("observations.opened", NotificationChannel.Email, true));

		Assert.False(NotificationRules.IsEnabled(Type(ChannelPolicy.OptionalOn), NotificationChannel.Email, choices));
	}

	[Fact]
	public void Each_channel_uses_its_own_policy()
	{
		var type = new NotificationType("observations.opened", Important, "Observation {0} was {1}")
		{
			Inbox = ChannelPolicy.Required,
			Push = ChannelPolicy.OptionalOff,
			Email = ChannelPolicy.Off,
		};
		var allOff = Choices(
			new NotificationChoice("observations", NotificationChannel.Inbox, false),
			new NotificationChoice("observations", NotificationChannel.Push, false),
			new NotificationChoice("observations", NotificationChannel.Email, true));

		Assert.True(NotificationRules.IsEnabled(type, NotificationChannel.Inbox, allOff));
		Assert.False(NotificationRules.IsEnabled(type, NotificationChannel.Push, allOff));
		Assert.False(NotificationRules.IsEnabled(type, NotificationChannel.Email, allOff));
		Assert.True(NotificationRules.IsEnabled(type, NotificationChannel.Push, Choices(new NotificationChoice("observations.opened", NotificationChannel.Push, true))));
	}

	[Fact]
	public void A_channel_the_type_does_not_know_is_off()
	{
		var type = Type(ChannelPolicy.Required) with { Inbox = ChannelPolicy.Required, Push = ChannelPolicy.Required };

		Assert.False(NotificationRules.IsEnabled(type, (NotificationChannel)99, [new NotificationChoice("observations.opened", (NotificationChannel)99, true)]));
	}

	[Theory]
	[InlineData(ChannelPolicy.Off, false)]
	[InlineData(ChannelPolicy.OptionalOn, true)]
	[InlineData(ChannelPolicy.OptionalOff, true)]
	[InlineData(ChannelPolicy.Required, false)]
	public void Only_optional_policies_can_be_chosen(ChannelPolicy policy, bool expected)
		=> Assert.Equal(expected, NotificationRules.IsOptional(policy));

	[Fact]
	public void Choice_finds_the_explicit_choice_or_null()
	{
		var choices = Choices(new NotificationChoice("observations", NotificationChannel.Push, false));

		Assert.False(NotificationRules.Choice("observations", NotificationChannel.Push, choices));
		Assert.Null(NotificationRules.Choice("observations", NotificationChannel.Email, choices));
		Assert.Null(NotificationRules.Choice("observations.important", NotificationChannel.Push, choices));
	}
}
