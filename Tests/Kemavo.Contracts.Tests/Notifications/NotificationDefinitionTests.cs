using Kemavo.Contracts.Notifications;
using static Kemavo.Contracts.Notifications.NotificationChannels;

namespace Kemavo.Contracts.Tests.Notifications;

/// <summary>The definitions built by hand: inheritance, names, texts, links, placeholders.</summary>
public sealed class NotificationDefinitionTests
{
	private static readonly NotificationGroup Root = new(null, "observation", "Observations");

	private static NotificationType Type(NotificationGroup group, string name = "opened", string template = "Observation {name} was {state}", string link = "observations/{slug}", string? icon = null)
		=> new(group, name, "Observation opened", template, link, icon: icon);

	// ------------------------------------------------------------ inheritance

	[Fact]
	public void At_the_top_the_inbox_is_on_and_configurable()
		=> Assert.Equal((Inbox, Inbox), (Root.Channels, Root.Configurable));

	[Fact]
	public void Three_levels_inherit_one_after_the_other_with_a_lock_in_the_middle()
	{
		// grandparent: push on and configurable everywhere beneath
		var grandparent = new NotificationGroup(null, "observation", "Observations", channels: Inbox | Push, configurable: Inbox | Push | Credential);
		// parent: locks push, sets nothing else
		var parent = new NotificationGroup(grandparent, "important", "Important events", locked: Push);
		// child: sets nothing
		var child = Type(parent);
		// a sibling child that allows push again by declaring its own Configurable
		var reallowed = new NotificationType(parent, "closed", "Observation closed", "Closed", "observations", configurable: Inbox | Push);
		// a grandchild group below the parent inherits the lock too
		var grandchildGroup = new NotificationGroup(parent, "details", "Details");
		var grandchild = Type(grandchildGroup, "changed");

		Assert.Equal((Inbox | Push, Inbox | Push | Credential), (grandparent.Channels, grandparent.Configurable));
		Assert.Equal((Inbox | Push, Inbox | Credential), (parent.Channels, parent.Configurable));
		Assert.Equal((Inbox | Push, Inbox | Credential), (child.Channels, child.Configurable));
		Assert.Equal((Inbox | Push, Inbox | Push), (reallowed.Channels, reallowed.Configurable));
		Assert.Equal((Inbox | Push, Inbox | Credential), (grandchild.Channels, grandchild.Configurable));
		Assert.Equal("observation.important.details.changed", grandchild.Key);
	}

	[Fact]
	public void Declared_values_replace_the_inherited_ones_and_locks_subtract()
	{
		var group = new NotificationGroup(null, "g", "G", channels: Inbox | Push, configurable: Push);

		var required = new NotificationType(group, "a", "A", "A", "a", channels: Inbox | Credential, locked: Push);
		var never = new NotificationType(group, "b", "B", "B", "b", channels: None, configurable: None);

		Assert.Equal((Inbox | Credential, None), (required.Channels, required.Configurable));
		Assert.Equal((None, None), (never.Channels, never.Configurable));
	}

	[Fact]
	public void Unknown_channel_flags_are_refused()
		=> Assert.Throws<ArgumentOutOfRangeException>(() => new NotificationGroup(null, "g", "G", channels: (NotificationChannels)8));

	// ------------------------------------------------------------ names and texts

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
		Assert.ThrowsAny<ArgumentException>(() => Type(Root, name));
	}

	[Fact]
	public void Texts_have_maximum_lengths()
	{
		Assert.Throws<ArgumentException>(() => new NotificationGroup(null, "g", new string('t', NotificationLimits.Title + 1)));
		Assert.Throws<ArgumentException>(() => new NotificationGroup(null, "g", "G", description: new string('d', NotificationLimits.Description + 1)));
		Assert.Throws<ArgumentException>(() => Type(Root, template: new string('t', NotificationLimits.Template + 1)));
		Assert.Throws<ArgumentException>(() => Type(Root, link: new string('l', NotificationLimits.Link + 1)));
		Assert.Throws<ArgumentException>(() => Type(Root, icon: new string('i', NotificationLimits.Icon + 1)));
		Assert.Equal(NotificationLimits.Title, new NotificationGroup(null, "g", new string('t', NotificationLimits.Title)).Title.Length);
	}

	[Fact]
	public void A_key_longer_than_128_characters_is_refused()
	{
		var parent = new NotificationGroup(null, new string('a', 64), "Title");

		Assert.Equal(128, new NotificationGroup(parent, new string('b', 63), "Title").Key.Length);
		Assert.Throws<ArgumentException>(() => new NotificationGroup(parent, new string('b', 64), "Title"));
	}

	[Fact]
	public void A_template_and_a_link_are_required()
	{
		Assert.ThrowsAny<ArgumentException>(() => Type(Root, template: " "));
		Assert.ThrowsAny<ArgumentException>(() => Type(Root, link: ""));
	}

	// ------------------------------------------------------------ placeholders and links

	[Fact]
	public void Placeholders_come_from_the_template_then_the_link_each_once()
	{
		var type = Type(Root, template: "<b>{author}</b> commented on {observation}: {excerpt} {{not a value}}", link: "observations/{slug}#comment-{commentId}?by={author}");

		Assert.Equal(["author", "observation", "excerpt", "slug", "commentId"], type.Placeholders);
	}

	[Theory]
	[InlineData("Observation {0} was opened")]
	[InlineData("Observation {name was opened")]
	[InlineData("Observation name} was opened")]
	[InlineData("Observation { name } was opened")]
	[InlineData("Observation {na-me} was opened")]
	public void Placeholders_are_named_identifiers(string template)
		=> Assert.Throws<ArgumentException>(() => Type(Root, template: template));

	[Theory]
	[InlineData("observations/{slug}")]
	[InlineData("/observations/{slug}")]
	[InlineData("observations?tab=comments")]
	[InlineData("observations/{slug}#time:12")]
	[InlineData("{section}:{slug}")]
	public void Relative_links_are_accepted(string link)
		=> Assert.Equal(link, Type(Root, link: link).Link);

	[Theory]
	[InlineData("https://example.com/observations")]
	[InlineData("//example.com/observations")]
	[InlineData("javascript:alert(1)")]
	[InlineData("mailto:someone")]
	[InlineData("observations /{slug}")]
	[InlineData("\\\\server\\share")]
	public void Absolute_and_odd_links_are_refused(string link)
		=> Assert.Throws<ArgumentException>(() => Type(Root, link: link));

	// ------------------------------------------------------------ collapsing

	private static NotificationType Liked(string? collapsed, string template = "<b>{name}</b> liked {observation}", string link = "observations/{slug}")
		=> new(Root, "liked", "Liked", template, link, collapsed: collapsed);

	[Fact]
	public void A_collapsed_template_may_use_the_template_placeholders_and_others()
	{
		var liked = Liked("<b>{name}</b> and {others} others liked {observation}");

		Assert.Equal("<b>{name}</b> and {others} others liked {observation}", liked.Collapsed);
		Assert.Equal(["name", "observation", "slug"], liked.Placeholders);
		Assert.Null(Liked(null).Collapsed);
		Assert.Null(Liked(" ").Collapsed);
	}

	[Theory]
	[InlineData("{name} and {others} others liked {slug}")]     // a link-only placeholder
	[InlineData("{name} and {others} others liked {post}")]     // an unknown one
	[InlineData("{name} and {others others")]                   // not a placeholder
	public void A_collapsed_template_with_other_placeholders_is_refused(string collapsed)
		=> Assert.Throws<ArgumentException>(() => Liked(collapsed));

	[Fact]
	public void Others_is_reserved_in_the_template_and_the_link()
	{
		Assert.Throws<ArgumentException>(() => Liked(null, template: "{others} liked it"));
		Assert.Throws<ArgumentException>(() => Liked(null, link: "observations/{others}"));
	}

	[Fact]
	public void A_collapsed_template_has_the_length_limit_of_a_template()
		=> Assert.Throws<ArgumentException>(() => Liked(new string('c', NotificationLimits.Template + 1)));

	[Fact]
	public void The_icon_is_a_short_slug_or_nothing()
	{
		Assert.Equal("comment", Type(Root, icon: "comment").Icon);
		Assert.Null(Type(Root, icon: " ").Icon);
		Assert.Throws<ArgumentException>(() => Type(Root, icon: "Comment"));
	}

	[Fact]
	public void The_declaration_defaults_to_the_key()
	{
		Assert.Equal("observation", Root.Declaration);
		Assert.Equal("X.Y (Plugin)", new NotificationGroup(null, "g", "G", declaration: "X.Y (Plugin)").Declaration);
	}
}
