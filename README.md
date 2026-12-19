# Kemavo.Contracts

Shared contracts of the Kemavo CMS core: the interfaces, records and enums through which plugins
cooperate without referencing each other. A plugin depends on this package, never on another plugin.

[![NuGet](https://img.shields.io/nuget/vpre/Kemavo.Contracts.svg)](https://www.nuget.org/packages/Kemavo.Contracts)

```shell
dotnet add package Kemavo.Contracts --prerelease
```

## Principles

- **Contracts only.** Interfaces, records and enums, plus the attributes and the bundled source
  generator that turn notification declarations into definitions. Implementations belong to the plugins.
- **One dependency.** [Zonit.Extensions](https://www.nuget.org/packages/Zonit.Extensions) for its
  value objects (for example `Url`, `Owner`). No EF Core, ASP.NET Core or messaging reference: events are
  plain records, published and handled with whatever in-process bus the host uses.
- **Namespaces by domain.** `Kemavo.Contracts.Accounts`, `Kemavo.Contracts.Consents` and
  `Kemavo.Contracts.Notifications`. A new domain gets its own folder and namespace in this package.
- **Stable once released.** Public members are not renamed or removed within a major version.
- **Native AOT and trimming safe.** No reflection; JSON goes through source-generated `JsonTypeInfo<T>`.
- **Versioning.** The major version follows .NET, as in the Zonit packages: 11.x targets `net11.0`.

## Kemavo.Contracts.Accounts

Everything other plugins need to know about user accounts, without knowing which plugin owns them.
In this README that plugin is called the *account plugin*: it owns user accounts, publishes the
events and runs account closure.

### Account events

Plain records the account plugin publishes after a change is saved. Subscribe to the ones you need,
for example to give a new account a wallet when it is created.

| event | when |
|---|---|
| `AccountCreatedEvent` | an account now exists (registration finished, or an administrator created it) |
| `AccountSignedInEvent` | a new session was created |
| `AccountProfileChangedEvent` | the profile changed |
| `AccountRolesChangedEvent` | the account's roles changed |
| `AccountWarnedEvent` | a warning was issued (and whether it reached the blocking threshold) |
| `AccountBlockedEvent` / `AccountUnblockedEvent` | an administrator blocked or unblocked the account |
| `AccountClosureRequestedEvent` | the owner asked to close the account; the grace period started |
| `AccountClosureCancelledEvent` | the owner changed their mind during the grace period |
| `AccountClosedEvent` | the closure was carried out |
| `AccountRestoredEvent` | a closed recoverable account was restored with its recovery key |

Rules shared by every event:

- Delivery is in-process and not guaranteed. A handler that throws is logged and not called
  again; an event queued when the process stops is lost. An event is a notice: anything that *has*
  to happen (erasing data, a refund) belongs to the closure contracts below, which are retried.
- A handler runs after the fact and cannot stop or undo the change.
- Times are UTC.
- Events carry ids, not personal data, so personal data does not spread to every subscriber.
  The one free-text member, `AccountBlockedEvent.Reason`, may name a person and must not be stored.

### Account closure and personal data (GDPR art. 15, 17, 20)

Contracts that let a user close their account and download their data, while the account plugin
that runs the process knows nothing about the other plugins.

| contract | phase | what the plugin does |
|---|---|---|
| `IAccountClosureCheck` | 1. blockers | reports what prevents closing (`AccountClosureBlocker`): a balance to withdraw, an organization with no other owner |
| `IAccountClosureHandler` | 2. closure | `CloseAsync`: refunds, hands over what others depend on; plus the notifications `RequestedAsync`, `CancelledAsync`, `RestoredAsync` |
| `IPersonalDataEraser` | 3. erasure | `EraseAsync`: erases the user's data within the `PersonalDataErasureScope` |
| `IPersonalDataExporter` | export | `ExportAsync`: writes the user's data through `IPersonalDataExportWriter` |

All four derive from `IAccountClosureParticipant`, which has one member: `Name`.

#### Rules every implementation follows

1. **`Name` is the plugin's name**: a stable lowercase key, 1 to 64 characters, for example
   `wallets`.
   - One plugin, one name: the check, handler, eraser and exporter of one plugin return the same value.
   - Two implementations of the same contract must not share a name. Progress is kept per name, so
     the process could not tell them apart: it calls neither and fails the step until one is renamed.
   - The name is also the participant's folder in the export (`wallets/...`) and stays in the
     record of every closure, so it never changes once released.
2. **Every method is idempotent.** A step that answered `Pending` or `Failed` is called again on
   the next run. Erasing something that is already gone is `NothingToDo` or `Done`, never an error.
3. **No personal data in what you report.** `AccountClosureStep.Message`,
   `AccountClosureBlocker.Message` and `RetainedData` are stored with the closure and logged.
   Describe data ("Invoices"), never quote it. An exception is recorded as a failed step under
   the exception's type name only.
4. **Blockers gate the request, not the execution.** Checks run when the account page opens and
   again when the user submits the request. From then on the account is frozen and its owner can
   no longer settle anything, so whatever changes during the grace period is the handler's job:
   `RequestedAsync` freezes what could create a new blocker, and `CloseAsync` answers `Pending`
   until the rest is settled. A check that throws counts as a blocker.
5. **`AccountClosureBlocker.ResolveUrl` is relative to where the site is mounted.**
   `wallets/withdraw` opens `/panel/wallets/withdraw` on a site mounted at `/panel`; a leading
   slash changes nothing, so a plugin never needs to know the mount. An absolute `http` or `https`
   address is used as it is (for example a payment provider's customer portal). No page is
   `Url.Empty`. Anything else is shown without a link.
6. **`AccountClosureContext` carries `ClosureId`.** An account can be closed more than once
   (a cancelled request, a restore with the key), and each closure has its own id, the same on
   every call. It is a good idempotency key, for example for a refund. Checks and erasers get no
   context: a check runs before the closure exists, and an eraser works on the user.
7. **Notifications are sent at most once.** `RequestedAsync`, `CancelledAsync` and
   `RestoredAsync` have empty default implementations. A notification that throws is recorded as
   failed and not repeated, and the user's decision stands, so `CloseAsync` must not assume that
   `RequestedAsync` ran.
8. **Order of execution:** all handlers (`CloseAsync`) first; only when every one answers `Done`
   or `NothingToDo`, the erasers. An eraser is called once more with scope `Everything` when the
   recovery key expires.
9. **Export:** every exporter gets its own writer, so `orders.json` lands in `wallets/orders.json`
   and no file name can leave that folder. JSON goes through a source-generated `JsonTypeInfo<T>`.
   An exception in one exporter fails the whole export.

#### Kinds and scopes

| `AccountClosureKind` | erasers get | afterwards |
|---|---|---|
| `Delete` | `PersonalDataErasureScope.Everything` | nothing to come back to |
| `Recoverable` | `PersonalData`: personal data goes, content stays attached to the account id | restore with the recovery key while it is valid; after that, `Everything` |

`Everything` erases all but what the law requires to keep. The plugin reports that as `Retained`
(what, legal basis, until when) and restricts its processing itself.

#### Step results

```csharp
AccountClosureStep.NothingToDo                      // the plugin has nothing about this user
AccountClosureStep.Done()                           // finished, nothing kept
AccountClosureStep.Done(new RetainedData("Invoices", "Accounting Act art. 74", new DateOnly(2032, 12, 31)))
AccountClosureStep.Pending("Refund settling")       // call again later
AccountClosureStep.Failed("Payment provider unavailable")
```

`Pending` and `Failed` require a message.

#### A plugin as a participant

One class can implement several contracts. Register it once and forward each contract to the same
instance; `TryAddEnumerable` keeps a second registration from adding it twice.

```csharp
public sealed class WalletsAccountClosure(IWalletRepository wallets)
    : IAccountClosureCheck, IAccountClosureHandler, IPersonalDataEraser
{
    public string Name => "wallets";

    public async ValueTask<IReadOnlyList<AccountClosureBlocker>> CheckAsync(
        Guid userId, AccountClosureKind kind, CancellationToken cancellationToken)
        => await wallets.HasBalanceAsync(userId, cancellationToken)
            ? [new("positive-balance", "Withdraw your balance before closing the account.", "wallets/withdraw")]
            : [];

    public async ValueTask<AccountClosureStep> CloseAsync(
        AccountClosureContext context, CancellationToken cancellationToken)
        => await wallets.RefundAsync(context.UserId, idempotencyKey: context.ClosureId, cancellationToken)
            ? AccountClosureStep.Done()
            : AccountClosureStep.Pending("Refund settling");

    public async ValueTask<AccountClosureStep> EraseAsync(
        Guid userId, PersonalDataErasureScope scope, CancellationToken cancellationToken)
    {
        await wallets.EraseNotesAsync(userId, cancellationToken);
        return AccountClosureStep.Done(new RetainedData("Wallet ledger", "Accounting Act art. 74", null));
    }
}

// In the plugin's registration:
services.AddScoped<WalletsAccountClosure>();
services.TryAddEnumerable(ServiceDescriptor.Scoped<IAccountClosureCheck, WalletsAccountClosure>(sp => sp.GetRequiredService<WalletsAccountClosure>()));
services.TryAddEnumerable(ServiceDescriptor.Scoped<IAccountClosureHandler, WalletsAccountClosure>(sp => sp.GetRequiredService<WalletsAccountClosure>()));
services.TryAddEnumerable(ServiceDescriptor.Scoped<IPersonalDataEraser, WalletsAccountClosure>(sp => sp.GetRequiredService<WalletsAccountClosure>()));
```

The account plugin resolves participants in a fresh DI scope on every run of a phase, so an
instance never carries state from one call to the next.

## Kemavo.Contracts.Consents

Consents a user gives or refuses (a newsletter, marketing) and the terms they accept, kept by the
account plugin with every version of the text and every decision. Other plugins only ask.

| member | what |
|---|---|
| `IConsents.HasAsync(userId, key)` | does the user hold the consent now |
| `IConsents.HoldersAsync(key, after, take)` | who holds it now, a page at a time |
| `ConsentGivenEvent` | a consent was given or the terms accepted |
| `ConsentWithdrawnEvent` | a consent was withdrawn, also when the account was closed |

A consent is named by its key, a lower-case slug such as `newsletter`. A user holds it when their
newest decision gives it, no version that asks everyone again has taken effect since, and the
consent is still in use. Never asked is not consent. Ask right before acting (before every
mailing), rather than keeping a list: a user can withdraw at any time, and the events are notices,
not guarantees.

## Kemavo.Contracts.Notifications

A plugin says that something happened ("observation Gas was opened"). The *notifications plugin*
(the one that implements these contracts) does everything else: it expands organizations and
projects into members, applies each user's settings (and owns the settings panel and its API),
sends the push and the message to the user's contact credential in their language, keeps rate
limits and costs in check, and stores the inbox with its seen and read state. A plugin that sends
references only this package.

| contract | who implements | who uses |
|---|---|---|
| `[NotificationGroup]`, `[Notification]` and the bundled source generator | every plugin that sends | |
| `INotificationCatalog` (generated, registered by `services.AddNotifications()`), `NotificationCatalog` | generated | the notifications plugin |
| `INotifications` (`SendAsync`, `BroadcastAsync`) | the notifications plugin | every plugin that sends |
| `INotificationAudience`, `NotificationAudiences` | the plugin that owns the data (subscriptions, wallets) | the notifications plugin |
| `INotificationInbox` | the notifications plugin | the bell, dashboards, other plugins |
| `INotificationFeed`, `NotificationCreatedEvent`, `NotificationsSeenEvent`, `NotificationsReadEvent` | the notifications plugin | Razor pages, SignalR, other plugins |

### Declare groups and notifications

Groups first; groups hold notifications and other groups. Each level gives only its own name and
the generator joins them into the key: `observation` > `important` > `opened` is
`observation.important.opened`. A notification is a `static partial class` with a template and a
link, both with named placeholders.

```csharp
[NotificationGroup("observation", "Observations", Description = "Market observations you follow",
    Channels = NotificationChannels.Inbox | NotificationChannels.Push,
    Configurable = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential)]
public static partial class ObservationNotifications
{
    [NotificationGroup("important", "Important events", Locked = NotificationChannels.Push)]
    public static partial class Important
    {
        [Notification("opened", "Observation opened", Icon = "eye", Order = 1,
            Template = "Observation <b>{name}</b> was {state}", Link = "observations/{slug}")]
        public static partial class Opened;      // observation.important.opened
    }
}

// In the plugin's registration: this assembly's catalog, one of many. No scanning, AOT-safe.
services.AddNotifications();
```

The generator ships in this package. To every group class it adds `Key` and `Group`; to every
notification class `Key`, `Type` and `Create(...)`, with one required `string` parameter per
distinct placeholder of the template and the link. It also writes the assembly's
`INotificationCatalog` and an internal `AddNotifications()`.

| what | rule | at most |
|---|---|---|
| name (each level) | `a-z`, `0-9`, `-`, `_`; starts with a letter, ends with a letter or digit | 64 |
| key | the names joined with dots; unique across all plugins | 128 |
| title, description | English (translation keys) | 100, 300 |
| template | English (translation key), may contain HTML, named placeholders `{name}`; `{{` `}}` are literal braces | 500 |
| collapsed template | optional; as a template, with the template's placeholders and the reserved `{others}` | 500 |
| link | required; a relative path with named placeholders, no scheme or host | 200 |
| icon | the badge on the image, e.g. `comment`; same characters as a name | 32 |
| a value in a send | plain text; a longer one throws when the message is created | 256 |
| the extra line of a send | plain text | 64 |

The generator reports these as compile errors: a bad name (KN0001), a duplicate key (KN0002), a
top-level group declared by two classes (KN0009), a notification outside a group (KN0003), a
declaration it cannot complete (KN0004), a missing title, template or link (KN0005), a key over
128 characters (KN0006), an unknown channel flag (KN0007), a text over its limit (KN0008), a bad
placeholder (KN0010), a link that is not relative (KN0011), a bad icon (KN0012), a collapsed
template with a placeholder the template lacks (KN0013) and `{others}` in a template or link
(KN0014). The constants are in `NotificationLimits`. Across plugins, `NotificationCatalog` fails at
startup when a key is declared twice, naming both declarations.

`Order` orders the settings (groups among their siblings, notifications within their group); the
bell always lists notifications by time, newest first.

### Channels

| `NotificationChannels` | what |
|---|---|
| `Inbox` | the bell, in the app |
| `Push` | every device of the user (phone, watch, desktop); no setting per device or session |
| `Credential` | the user's contact credential: their e-mail address today, perhaps a phone later |

Each level sets two flags: `Channels` (on by default) and `Configurable` (the channels the user
may change; any other stays at its default).

| in `Channels` | in `Configurable` | the channel is |
|---|---|---|
| yes | no | required: always sent |
| yes | yes | on until the user turns it off |
| no | yes | off until the user turns it on |
| no | no | never sent |

A level that does not set a flag inherits it from the level above, one by one: grandparent,
parent, child. One that sets it replaces it. `Locked` takes channels out of `Configurable` here and
below; a lower level allows them again only by setting its own `Configurable`. At the top, both
are `Inbox`. These are system notifications (security, payments, the plugins' own events);
marketing and unsubscribe links belong to another plugin.

```csharp
[NotificationGroup("important", "Important events", Locked = NotificationChannels.Push)]   // push stays at its default here and below
public static partial class Important
{
    [Notification("closed", "Observation closed", Icon = "lock", Order = 2,
        Template = "Observation <b>{name}</b> was closed", Link = "observations/{slug}")]
    public static partial class Closed;                       // inherits the lock

    [Notification("deleted", "Observation deleted", Order = 3,
        Channels = NotificationChannels.Inbox | NotificationChannels.Credential,   // the e-mail is required...
        Configurable = NotificationChannels.Inbox | NotificationChannels.Push,     // ...and push may be changed again here
        Template = "Observation <b>{name}</b> was deleted", Link = "observations")]
    public static partial class Deleted;
}
```

### Send

```csharp
var opened = ObservationNotifications.Important.Opened.Create(name: "Gas", state: "opened", slug: "gas-1");

await notifications.SendAsync(opened, Owner.User(userId));                    // one recipient
await notifications.SendAsync(opened, [me, colleague, Owner.Project(id)]);    // several; a user reached twice gets it once
await notifications.BroadcastAsync(maintenance);                              // every user, by their settings
await notifications.BroadcastAsync(offer, SubscriptionAudiences.Active);      // an audience: "subscriptions.active"

// The display: an image (avatar or photo) with the type's icon as a badge, the text, the time and an extra line.
await notifications.SendAsync(opened with { Image = anna.AvatarUrl, Extra = "1 reaction" }, me);
```

A missing, extra or misnamed value does not compile. "Everyone" is only `BroadcastAsync`: an
`Owner` is a struct whose default is `Owner.Empty`, so an empty recipient is an error, never a
mass send. A broadcast (to everyone or to an audience) returns at once; the notifications plugin
streams the users in the background, filters them by their settings in batches, and stores
`Recipient = Owner.Empty` on their copies.

A value over 256 characters throws when the message is created: shorten user content before
sending. Shortening for a small view (a "…" in the bell, all of it on the full page) is the
display's choice.

**Values are plain text.** The template is trusted HTML (it comes from code and translations). The
code that displays a notification translates the template, HTML-encodes every value and fills the
placeholders (the rule of Zonit's `TM()`), and URL-encodes the values into the link. Values often
carry user content (a name, a comment), so pass them raw: the encoding is what prevents XSS. Do not
translate them either: a name as it is, a word as its translation key, a number formatted
invariantly. A `NotificationMessage` holds the type key and name-value pairs, so it serializes
as it is.

### Inbox

```csharp
var page   = await inbox.ListAsync(userId, before: null, take: 20);           // newest first
var next   = await inbox.ListAsync(userId, before: page[^1].Id, take: 20);    // the next page
var badge  = await inbox.UnseenCountAsync(userId);                            // the number on the bell
await inbox.MarkSeenAsync(userId);                                            // the bell was opened: the badge clears
await inbox.MarkReadAsync(userId, [page[0].Id]);                              // a notification was clicked
await inbox.MarkAllReadAsync(userId);
```

A `Notification` has `Type`, `Group`, `Icon`, `Template`, `Collapsed`, `Others`, `Values`,
`Link` (rendered), `Image`, `Extra`, `Recipient`, `OccurredAt`, `SeenAt` and `ReadAt`. The text is
not rendered: display it by the rule above, with `Collapsed` and `{others}` = `Others` when
`Others` is above zero.

### Collapsing

"Anna and 99 others liked your post": a type with a `Collapsed` template may be shown as one item.

```csharp
[Notification("liked", "Post liked", Icon = "like",
    Template = "<b>{name}</b> liked your post",
    Collapsed = "<b>{name}</b> and {others} others liked your post",
    Link = "posts/{slug}")]
public static partial class Liked;      // Create(name, slug): {others} is filled by the notifications plugin
```

A type without `Collapsed` is never collapsed. Two notifications may be collapsed only when they
have the same type, the same receiving user and the same rendered link. Whether, within which time
window, and when (on write or on read) is the notifications plugin's choice. The recommended way:
collapse on write. Upsert the open unread item for (type, user, link) within a time window,
increment `Others`, keep the latest values and time, and make it unseen again. The inbox stays
small and the list query stays a plain page.

### Audiences

An audience is a named set of users, such as "every user with an active subscription", owned by the
plugin that has the data. It streams user ids a page at a time, one query per page; asking "is this
user a member?" user by user (a database call per user) is deliberately impossible.

```csharp
public static class SubscriptionAudiences
{
    public const string Active = "subscriptions.active";     // lower-case, starting with the plugin's name
}

public sealed class ActiveSubscribersAudience(ISubscriptionRepository subscriptions) : INotificationAudience
{
    public string Key => SubscriptionAudiences.Active;

    public async IAsyncEnumerable<Guid> UsersAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Guid? after = null;
        while (true)
        {
            var page = await subscriptions.ActiveUserIdsAsync(after, take: 1000, cancellationToken);   // WHERE UserId > @after ORDER BY UserId
            foreach (var userId in page)
                yield return userId;
            if (page.Count < 1000)
                yield break;
            after = page[^1];
        }
    }
}

services.TryAddEnumerable(ServiceDescriptor.Scoped<INotificationAudience, ActiveSubscribersAudience>());
```

`BroadcastAsync(message, SubscriptionAudiences.Active)` returns once it is accepted; an unknown key
fails at once. The notifications plugin finds the audience with `NotificationAudiences` (which fails
at startup on a duplicate key), streams it in the background, and filters each batch by the users'
settings; combining an audience with its own preferences is its job too. The audience may cache.

### Live changes

`INotificationFeed.SubscribeAsync(userId, cancellationToken)` is an `IAsyncEnumerable` of changes
(created, seen, read), each with the current unseen count. It is not a C# `event` on purpose: a
closed Blazor circuit unsubscribes by cancelling its token, and no forgotten handler keeps it alive.

```razor
@implements IDisposable
@inject INotificationInbox Inbox
@inject INotificationFeed Feed

<button class="bell" @onclick="OpenAsync">@(unseen > 0 ? unseen : null)</button>

@code {
    [Parameter] public Guid UserId { get; set; }
    private readonly CancellationTokenSource stop = new();
    private int unseen;

    protected override async Task OnInitializedAsync()
    {
        unseen = await Inbox.UnseenCountAsync(UserId);
        _ = ListenAsync();
    }

    private async Task ListenAsync()
    {
        await foreach (var change in Feed.SubscribeAsync(UserId, stop.Token))
        {
            unseen = change.UnseenCount;
            await InvokeAsync(StateHasChanged);
        }
    }

    private Task OpenAsync() => Inbox.MarkSeenAsync(UserId).AsTask();

    public void Dispose() => stop.Cancel();
}
```

Other plugins can subscribe to `NotificationCreatedEvent`, `NotificationsSeenEvent` and
`NotificationsReadEvent` (ids only, the same rules as the account events).

### Example: Torodeo.Plugins.Observations.Notifications

A small project of the observations plugin that turns its own events into notifications. It
references `Kemavo.Contracts` and the observations plugin's events, nothing else.

```text
Torodeo.Plugins.Observations.Notifications/
  ObservationNotifications.cs      the groups and notifications (above)
  ObservationOpenedHandler.cs      ObservationOpenedEvent -> SendAsync
  ServiceCollectionExtensions.cs   registration
```

```csharp
// ObservationOpenedHandler.cs: a Zonit.Messaging event handler.
internal sealed class ObservationOpenedHandler(INotifications notifications) : IEventHandler<ObservationOpenedEvent>
{
    public async Task HandleAsync(ObservationOpenedEvent data, CancellationToken cancellationToken)
        => await notifications.SendAsync(
            ObservationNotifications.Important.Opened.Create(name: data.Name, state: "opened", slug: data.Slug) with { OccurredAt = data.OpenedAt },
            Owner.Project(data.ProjectId),
            cancellationToken);
}

// ServiceCollectionExtensions.cs
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddObservationNotifications(this IServiceCollection services)
        => services
            .AddNotifications()     // generated: this assembly's catalog
            .AddEventHandlers();    // generated by Zonit.Messaging: the handler above
}
```

## License

[MIT](LICENSE)
