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
projects into members, applies each user's settings, sends the push and the message to the
user's contact credential in their language, keeps rate limits and costs in check, and stores the
inbox and the read state. A plugin that sends references only this package.

| contract | who implements | who uses |
|---|---|---|
| `[NotificationGroup]`, `[Notification]` (with the bundled source generator) | every plugin that sends | |
| `INotificationCatalog` (generated, registered by `services.AddNotifications()`) | generated | the notifications plugin |
| `INotifications.SendAsync` | the notifications plugin | every plugin that sends |
| `INotificationInbox` | the notifications plugin | the bell, other plugins |
| `INotificationPreferences`, `NotificationRules` | the notifications plugin | the settings panel |
| `INotificationFeed`, `NotificationCreatedEvent`, `NotificationsReadEvent` | the notifications plugin | Razor pages, SignalR, other plugins |

### Declare groups and notifications

Groups first; groups contain notifications and other groups. Each level gives only its own
name and the generator joins them into the key: `observation` > `important` > `opened` is
`observation.important.opened`. Every level has a name (`a-z`, `0-9`, `-`, `_`, up to 64
characters), a title and an optional description, in English (translation keys); a notification
also has a template with numbered placeholders. Keys are unique across all plugins (start the
top-level group with the plugin's name) and never change once released.

```csharp
[NotificationGroup("observation", "Observations", Description = "Market observations you follow",
    Channels = NotificationChannels.Inbox | NotificationChannels.Push,
    Configurable = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential)]
public static partial class ObservationNotifications
{
    [NotificationGroup("important", "Important events")]
    public static partial class Important
    {
        [Notification("opened", "Observation opened", "Observation {0} was {1}")]
        public static partial NotificationType Opened { get; }       // observation.important.opened
    }
}

// In the plugin's registration: this assembly's catalog, one of many. No scanning, AOT-safe.
services.AddNotifications();
```

The generator ships in this package. It implements the properties, adds a `Group` property to
every group class, writes the assembly's `INotificationCatalog` and an internal
`AddNotifications()` extension. It reports, as compile errors: a bad name (KN0001), a duplicate
key (KN0002), a notification outside a group (KN0003), a declaration it cannot complete, such as a
class that is not `static partial` (KN0004), an empty title or template (KN0005), a key over 128
characters (KN0006) and an unknown channel flag (KN0007).

### Channels

| `NotificationChannels` | what |
|---|---|
| `Inbox` | the bell, in the app |
| `Push` | every device of the user (phone, watch, desktop); no setting per device or session |
| `Credential` | the user's contact credential: their e-mail address today, perhaps a phone later |

Each level sets two flags:

- `Channels`: on by default;
- `Configurable`: the channels the user may change. Any other channel stays at its default.

| in `Channels` | in `Configurable` | the channel is |
|---|---|---|
| yes | no | required: always sent |
| yes | yes | on until the user turns it off |
| no | yes | off until the user turns it on |
| no | no | never sent |

A level that does not set a flag inherits it from its group; one that sets it replaces it.
`Locked` takes channels out of the inherited (or given) `Configurable`, so one notification can
keep a channel the group lets users change:

```csharp
[NotificationGroup("observation", "Observations",
    Configurable = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential)]
public static partial class ObservationNotifications
{
    // Push may be changed everywhere in Observations, but not here.
    [Notification("closed", "Observation closed", "Observation {0} was closed", Locked = NotificationChannels.Push)]
    public static partial NotificationType Closed { get; }

    // Required e-mail: on and locked.
    [Notification("deleted", "Observation deleted", "Observation {0} was deleted",
        Channels = NotificationChannels.Inbox | NotificationChannels.Credential, Locked = NotificationChannels.Credential)]
    public static partial NotificationType Deleted { get; }
}
```

At the top, without a group that says otherwise, `Channels` and `Configurable` are both `Inbox`.
`NotificationRules.Inherit` is the rule.

The user switches a channel for a group (the whole section) or for one notification.
`NotificationRules.IsEnabled` is the one rule the notifications plugin and the settings panel
share: a channel outside the notification's `Configurable` stays at its default; otherwise the
most specific explicit choice wins (the notification, then its group, then that group's parent,
up to the top); with no choice, the default applies.

These are system notifications (security, payments, the plugins' own events). Marketing and
unsubscribe links belong to another plugin.

### Send in one line

```csharp
await notifications.SendAsync(ObservationNotifications.Important.Opened, Owner.User(userId), "Gas", "opened");

// Several recipients: users, organizations, projects. A user reached twice gets it once.
await notifications.SendAsync(ObservationNotifications.Important.Opened, [me, colleague, Owner.Project(projectId)], "Gas", "opened");

// With a link (relative to where the site is mounted), an image for the bell, a subject and a time:
await notifications.SendAsync(new NotificationRequest(ObservationNotifications.Important.Opened, [me, colleague], ["Gas", "opened"])
{
    Link = $"observations/{observationId}",
    Image = observation.IconUrl,
    Subject = $"observation:{observationId}",
    OccurredAt = openedAt,
});
```

**Arguments are plain strings; the contract does not translate or format.** The code that
displays a notification translates the template in the reader's culture, decides which arguments
to translate too, and fills the placeholders. Pass values that read the same in every culture: a
name as it is (`"Gas"`), a word as its translation key (`"opened"`), a number or a date formatted
invariantly (`count.ToString(CultureInfo.InvariantCulture)`). Arguments are shown to the
recipients and may name a person: they are stored, never put in the events, and erased with the
account.

### Read and mark read

```csharp
var page = await inbox.ListAsync(userId, before: null, take: 20);          // newest first
var next = await inbox.ListAsync(userId, before: page[^1].Id, take: 20);   // the next page
var unread = await inbox.UnreadCountAsync(userId);
await inbox.MarkReadAsync(userId, [page[0].Id]);
await inbox.MarkAllReadAsync(userId);
```

A `Notification` carries keys and data (`Type`, `Group`, `Template`, `Arguments`, `Link`, `Image`,
`Subject`, `Recipient`, `OccurredAt`, `ReadAt`), never rendered text.

### Settings

`INotificationPreferences.GetAsync(userId)` returns the tree of groups and notifications. Every
group and notification has one switch per channel of `NotificationRules.KnownChannels`. A
notification's switch has `Default`, `Configurable`, the user's `Choice` and the effective
`Enabled`; a group's switch has its `Choice` and whether any notification beneath it is
`Configurable`. `SetAsync(userId, key, channel, enabled)` sets a choice; `null` resets it.

```csharp
foreach (var group in await preferences.GetAsync(userId))
    foreach (var type in group.Types)
        foreach (var channel in type.Channels)
        {
            // !Configurable && !Default: hide. !Configurable && Default: on and locked. Else: a switch on Enabled.
        }

await preferences.SetAsync(userId, "observation", NotificationChannels.Push, false);  // the whole group
await preferences.SetAsync(userId, "observation.important.opened", NotificationChannels.Push, null);  // back to the group or default
```

### Live changes

`INotificationFeed.SubscribeAsync(userId, cancellationToken)` is an `IAsyncEnumerable` of changes,
each with the current unread count. It is not a C# `event` on purpose: a closed Blazor circuit
unsubscribes by cancelling its token, and no forgotten handler keeps it alive.

```razor
@implements IDisposable
@inject INotificationInbox Inbox
@inject INotificationFeed Feed

<span class="bell">@unread</span>

@code {
    [Parameter] public Guid UserId { get; set; }
    private readonly CancellationTokenSource stop = new();
    private int unread;

    protected override async Task OnInitializedAsync()
    {
        unread = await Inbox.UnreadCountAsync(UserId);
        _ = ListenAsync();
    }

    private async Task ListenAsync()
    {
        await foreach (var change in Feed.SubscribeAsync(UserId, stop.Token))
        {
            unread = change.UnreadCount;
            await InvokeAsync(StateHasChanged);
        }
    }

    public void Dispose() => stop.Cancel();
}
```

Other plugins can subscribe to `NotificationCreatedEvent` and `NotificationsReadEvent` (ids only,
the same rules as the account events).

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
        => await notifications.SendAsync(new NotificationRequest(ObservationNotifications.Important.Opened, [Owner.Project(data.ProjectId)], [data.Name, "opened"])
        {
            Link = $"observations/{data.ObservationId}",
            Subject = $"observation:{data.ObservationId}",
            OccurredAt = data.OpenedAt,
        }, cancellationToken);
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
