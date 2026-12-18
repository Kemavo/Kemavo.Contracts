using Kemavo.Contracts.Notifications;
using static Kemavo.Contracts.Notifications.NotificationChannels;

namespace Kemavo.Contracts.Tests.Notifications;

public sealed class NotificationRulesTests
{
	// observation (every channel configurable) > important > opened
	private static readonly NotificationGroup Observation = new(null, "observation", "Observations", configurable: Inbox | Push | Credential);
	private static readonly NotificationGroup Important = new(Observation, "important", "Important events");

	private static NotificationType Opened(NotificationChannels? channels = null, NotificationChannels? configurable = null, NotificationChannels locked = None)
		=> new(Important, "opened", "Observation opened", "Observation {0} was {1}", channels: channels, configurable: configurable, locked: locked);

	private static NotificationChoice C(string key, NotificationChannels channel, bool enabled) => new(key, channel, enabled);

	// ------------------------------------------------------------ Inherit

	[Fact]
	public void Nothing_declared_inherits_both()
		=> Assert.Equal((Inbox | Push, Push), NotificationRules.Inherit(Inbox | Push, Push, null, null, None));

	[Fact]
	public void Declared_channels_and_configurable_replace_the_inherited_ones()
	{
		Assert.Equal((Credential, Push), NotificationRules.Inherit(Inbox | Push, Push, Credential, null, None));
		Assert.Equal((Inbox | Push, Credential), NotificationRules.Inherit(Inbox | Push, Push, null, Credential, None));
		Assert.Equal((None, None), NotificationRules.Inherit(Inbox | Push, Push, None, None, None));
	}

	[Fact]
	public void Locked_subtracts_from_the_inherited_or_the_declared_configurable()
	{
		Assert.Equal((Inbox, Inbox), NotificationRules.Inherit(Inbox, Inbox | Push, null, null, Push));
		Assert.Equal((Inbox, Credential), NotificationRules.Inherit(Inbox, Inbox, null, Push | Credential, Push));
	}

	[Fact]
	public void Unknown_flags_are_refused()
		=> Assert.Throws<ArgumentOutOfRangeException>(() => NotificationRules.Inherit(Inbox, Inbox, (NotificationChannels)8, null, None));

	[Fact]
	public void Top_level_defaults_are_the_inbox_on_and_configurable()
	{
		var group = new NotificationGroup(null, "plain", "Plain");

		Assert.Equal(Inbox, group.Channels);
		Assert.Equal(Inbox, group.Configurable);
		Assert.Equal(NotificationRules.DefaultChannels, group.Channels);
		Assert.Equal(NotificationRules.DefaultConfigurable, group.Configurable);
	}

	[Fact]
	public void Definitions_inherit_level_by_level()
	{
		var closed = new NotificationType(Important, "closed", "Closed", "Closed", locked: Push);

		Assert.Equal((Inbox, Inbox | Push | Credential), (Important.Channels, Important.Configurable));
		Assert.Equal((Inbox, Inbox | Credential), (closed.Channels, closed.Configurable));
		Assert.Equal("observation.important.closed", closed.Key);
	}

	// ------------------------------------------------------------ IsEnabled

	[Theory]
	[InlineData(true, false, true)]   // required
	[InlineData(true, true, true)]    // on until turned off
	[InlineData(false, true, false)]  // off until turned on
	[InlineData(false, false, false)] // never
	public void Without_choices_the_default_decides(bool inChannels, bool inConfigurable, bool expected)
	{
		var type = Opened(inChannels ? Inbox | Push : Inbox, inConfigurable ? Push : None);

		Assert.Equal(expected, NotificationRules.IsEnabled(type, Push, []));
	}

	[Fact]
	public void A_required_channel_ignores_every_choice()
	{
		var type = Opened(Inbox | Credential, Inbox);
		NotificationChoice[] off = [C("observation.important.opened", Credential, false), C("observation.important", Credential, false), C("observation", Credential, false)];

		Assert.True(NotificationRules.IsEnabled(type, Credential, off));
	}

	[Fact]
	public void A_channel_that_is_neither_on_nor_configurable_ignores_every_choice()
	{
		var type = Opened(Inbox, Inbox);
		NotificationChoice[] on = [C("observation.important.opened", Push, true), C("observation", Push, true)];

		Assert.False(NotificationRules.IsEnabled(type, Push, on));
	}

	[Fact]
	public void A_choice_on_the_notification_overrides_the_default()
	{
		Assert.False(NotificationRules.IsEnabled(Opened(Inbox | Push), Push, [C("observation.important.opened", Push, false)]));
		Assert.True(NotificationRules.IsEnabled(Opened(Inbox), Push, [C("observation.important.opened", Push, true)]));
	}

	[Fact]
	public void A_choice_on_the_group_or_a_parent_group_applies()
	{
		Assert.True(NotificationRules.IsEnabled(Opened(), Push, [C("observation.important", Push, true)]));
		Assert.True(NotificationRules.IsEnabled(Opened(), Push, [C("observation", Push, true)]));
	}

	[Fact]
	public void The_most_specific_choice_wins_whatever_the_order()
	{
		NotificationChoice[] choices = [C("observation", Push, true), C("observation.important", Push, false), C("observation.important.opened", Push, true)];

		Assert.True(NotificationRules.IsEnabled(Opened(), Push, choices));
		Assert.True(NotificationRules.IsEnabled(Opened(), Push, choices.Reverse()));
		Assert.False(NotificationRules.IsEnabled(Opened(), Push, choices.Take(2)));
	}

	[Fact]
	public void A_locked_channel_stays_at_its_default_whatever_the_group_says()
	{
		var locked = Opened(Inbox | Push, locked: Push);

		Assert.True(NotificationRules.IsEnabled(locked, Push, [C("observation", Push, false), C("observation.important.opened", Push, false)]));
	}

	[Fact]
	public void Choices_on_another_channel_or_outside_the_path_have_no_effect()
	{
		NotificationChoice[] choices = [C("observation.important.opened", Credential, true), C("observation.other", Push, true), C("observation.important.closed", Push, true), C("wallet", Push, true)];

		Assert.False(NotificationRules.IsEnabled(Opened(), Push, choices));
	}

	[Fact]
	public void Keys_compare_ordinally_and_the_first_duplicate_counts()
	{
		Assert.False(NotificationRules.IsEnabled(Opened(), Push, [C("OBSERVATION", Push, true)]));
		Assert.False(NotificationRules.IsEnabled(Opened(), Push, [C("observation", Push, false), C("observation", Push, true)]));
	}

	[Theory]
	[InlineData(None)]
	[InlineData(Inbox | Push)]
	[InlineData((NotificationChannels)8)]
	public void IsEnabled_takes_exactly_one_known_channel(NotificationChannels channel)
		=> Assert.Throws<ArgumentException>(() => NotificationRules.IsEnabled(Opened(), channel, []));

	[Fact]
	public void Choice_finds_the_explicit_choice_or_null()
	{
		NotificationChoice[] choices = [C("observation", Push, false)];

		Assert.False(NotificationRules.Choice("observation", Push, choices));
		Assert.Null(NotificationRules.Choice("observation", Credential, choices));
		Assert.Null(NotificationRules.Choice("observation.important", Push, choices));
	}

	[Fact]
	public void Known_channels_are_one_flag_each_in_order()
		=> Assert.Equal([Inbox, Push, Credential], NotificationRules.KnownChannels);

	// ------------------------------------------------------------ definitions built by hand

	[Theory]
	[InlineData("")]
	[InlineData("Observation")]
	[InlineData("observation.important")]
	[InlineData("1st")]
	[InlineData("opened-")]
	[InlineData("otwarta-ł")]
	public void Invalid_names_are_refused(string name)
	{
		Assert.ThrowsAny<ArgumentException>(() => new NotificationGroup(null, name, "Title"));
		Assert.ThrowsAny<ArgumentException>(() => new NotificationType(Observation, name, "Title", "Template"));
	}

	[Fact]
	public void A_key_longer_than_128_characters_is_refused()
	{
		var parent = new NotificationGroup(null, new string('a', 64), "Title");

		Assert.Equal(128, new NotificationGroup(parent, new string('b', 63), "Title").Key.Length);
		Assert.Throws<ArgumentException>(() => new NotificationGroup(parent, new string('b', 64), "Title"));
	}
}
