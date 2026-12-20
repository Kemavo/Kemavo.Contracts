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

A plugin says that something happened ("Anna liked your observation"). The *notifications plugin*
(the one that implements these contracts) does everything else: it expands organizations and
projects into members, applies each user's settings (and owns the settings panel and its API),
collapses, sends the push and the message to the user's contact credential in their language,
keeps rate limits and costs in check, deduplicates if it wants to, and stores the inbox with its
lifetime, seen and read state. A plugin that sends references only this package.

| contract | who implements | who uses |
|---|---|---|
| `[NotificationGroup]`, `[Notification]` and the bundled source generator | every plugin that sends | |
| `Notification` (the generated classes derive from it), `NotificationMessage` | generated | senders, the notifications plugin |
| `INotificationCatalog` (generated), `NotificationCatalog` | generated | the notifications plugin |
| `INotifications` (`SendAsync`, `BroadcastAsync`, `WithdrawAsync`) | the notifications plugin | every plugin that sends |
| `NotificationAudience`, `INotificationSender` | the plugin that owns the data (subscriptions) | the notifications plugin |
| `INotificationInbox` (`InboxItem`) | the notifications plugin | the bell, dashboards, other plugins |
| `INotificationFeed`, `NotificationCreatedEvent`, `NotificationsSeenEvent`, `NotificationsReadEvent` | the notifications plugin | Razor pages, SignalR, other plugins |

### Register

```csharp
// In each plugin: generated, internal, one per assembly. Registers the assembly's catalog and its audiences.
services.AddNotifications();

// In the notifications plugin: all catalogs together. Fails at startup when two plugins declare the same key.
services.AddSingleton(sp => new NotificationCatalog(sp.GetServices<INotificationCatalog>()));
```

### Declare groups and notifications

Groups first; groups hold notifications and other groups. Each level gives only its own name and
the generator joins them into the key. A notification is a `sealed partial class`, built with
`new` like an event.

```csharp
[NotificationGroup("observation", "Observations", Description = "Market observations you follow", Lifetime = "30d",
    Channels = NotificationChannels.Inbox | NotificationChannels.Push,
    Configurable = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential)]
public static partial class ObservationNotifications
{
    [Notification("liked", "Observation liked", Icon = "like", Lifetime = "7d",
        Template  = "<b>{name}</b> liked {observation}",
        Collapsed = "<b>{name}</b> and {others} others liked {observation}",
        Link      = "observations/{slug}")]
    public sealed partial class Liked;      // observation.liked
}
```

The generator ships in this package. To every group class it adds `Key` and `Group`. Every
notification class derives from `Notification` and gets `Key`, the static `Definition` (its
`NotificationType`) and a public constructor with one `string` parameter per distinct placeholder
of the template and the link, in order of first appearance: `new Liked("Anna", "Gas", "gas-1")` or
`new Liked(name: "Anna", observation: "Gas", slug: "gas-1")`. A missing, extra or misnamed value
does not compile. It also writes the assembly's `INotificationCatalog` and an internal
`AddNotifications()`.

| what | rule | at most |
|---|---|---|
| name (each level) | `a-z`, `0-9`, `-`, `_`; starts with a letter, ends with a letter or digit | 64 |
| key | the names joined with dots; unique across all plugins | 128 |
| title, description | English (translation keys) | 100, 300 |
| template | English (translation key), may contain HTML, named placeholders `{name}`; `{{` `}}` are literal braces | 500 |
| collapsed template | optional; the template's placeholders plus the reserved `{count}` and `{others}` | 500 |
| link | required; a relative path with named placeholders, no scheme or host | 200 |
| icon | the badge on the image, e.g. `like`; same characters as a name | 32 |
| priority | `NotificationPriority`: `Normal` (default), `Low` or `Urgent`; inherited from groups, a notification or a send may override it | |
| lifetime | a string (C# attributes cannot hold a `TimeSpan`: only constants, strings, enums, `Type` and arrays): a whole number and `m`, `h` or `d`, e.g. `"90m"`, `"12h"`, `"30d"`; 1 minute to 365 days, a bad value is a compile error (KN0015). Null means never (the default). Left out: inherited from the group; `Lifetime = null` written out: never, even when the group has one | |
| a value in a send | plain text; a longer one throws in the constructor | 256 |
| the extra line of a send | plain text | 64 |

The generator reports these as compile errors: a bad name (KN0001), a duplicate key (KN0002), a
top-level group declared by two classes (KN0009), a notification outside a group (KN0003), a
declaration it cannot complete, such as a notification that is not a `sealed partial class` or an
audience it cannot register (KN0004), a missing title, template or link (KN0005), a key over 128
characters (KN0006), an unknown channel flag (KN0007), a text over its limit (KN0008), a bad
placeholder (KN0010), a link that is not relative (KN0011), a bad icon (KN0012), a collapsed
template with a placeholder the template lacks (KN0013), `{count}` or `{others}` in a template or
link (KN0014), a bad lifetime (KN0015) and an unknown priority (KN0016). `Order` orders the settings;
the bell lists by time.

### Channels

| `NotificationChannels` | what |
|---|---|
| `Inbox` | the bell, in the app |
| `Push` | every device of the user (phone, watch, desktop); no setting per device or session |
| `Credential` | the user's contact credential: their e-mail address today, perhaps a phone later |

Each level sets two flags: `Channels` (on by default) and `Configurable` (the channels the user may
change; any other stays at its default). In `Channels` and not configurable is required; in
neither is never sent. A level that does not set a flag inherits it, level by level; one that sets
it replaces it; `Locked` takes channels out of `Configurable` here and below. At the top, both are
`Inbox`. These are system notifications (security, payments, the plugins' own events); marketing
belongs to another plugin.

```csharp
[NotificationGroup("important", "Important events", Locked = NotificationChannels.Push)]   // push stays at its default here and below
public static partial class Important
{
    [Notification("deleted", "Observation deleted", Order = 1,
        Channels = NotificationChannels.Inbox | NotificationChannels.Credential,   // the e-mail is required...
        Configurable = NotificationChannels.Inbox | NotificationChannels.Push,     // ...and push may be changed again here
        Template = "Observation <b>{name}</b> was deleted", Link = "observations")]
    public sealed partial class Deleted;
}
```

### Priority

`Priority` on a group or a notification (inherited level by level, like `Lifetime`) states how
pressing it is; a send may override it with its own `Priority`. The contract states intent: the
delays and the batching are the notifications plugin's configuration.

| priority | for | what the notifications plugin does |
|---|---|---|
| `Urgent` | security, "your subscription expires today", a failed payment | every enabled channel at once, no batching or delay; marked urgent in the bell; push as iOS `time-sensitive`, APNs priority 10, FCM `high`, Web Push `Urgency: high` |
| `Normal` (default) | social activity, likes, comments, observation events | the bell at once; push after a short delay, so collapsed activity goes as one push ("Anna and 5 others"); e-mail only if still unseen after a while; iOS `active`, APNs 10 (5 when batched), FCM `normal`, Web Push `normal` |
| `Low` | digests, tips, news that is not time-bound | the bell at once; push delivered quietly (iOS `passive`, APNs 5, FCM `normal`, Web Push `low`); e-mail only in a digest |

"Bell only" is a channel choice (`Channels = NotificationChannels.Inbox`), not a priority: the two do
not overlap.

```csharp
[NotificationGroup("security", "Security", Priority = NotificationPriority.Urgent)]
public static partial class SecurityNotifications
{
    [Notification("sign-in", "New sign-in", Template = "New sign-in from {device}", Link = "account/sessions")]
    public sealed partial class SignIn;     // Urgent, from the group
}
```

### Send

The methods take only whom to and what. Everything optional is an init property of the
notification.

```csharp
// The minimal send.
var liked = new ObservationNotifications.Liked("Anna", "Gas", "gas-1");
await notifications.SendAsync(author, liked);

// Every option.
await notifications.SendAsync(author, new ObservationNotifications.Liked(name: "Anna", observation: "Gas", slug: "gas-1")
{
    Image = anna.AvatarUrl,             // the avatar or a photo; the type's icon is the badge on it
    Extra = "1 reaction",               // an optional short line
    ActivityId = like.Id,               // once per recipient; WithdrawAsync(like.Id) removes it
    Priority = NotificationPriority.Urgent,   // null: the definition's priority
    Expires = TimeSpan.FromDays(3),     // or a date: Expires = sale.EndsAt; null: the definition's lifetime
    OccurredAt = like.CreatedAt,        // defaults to now; earlier backdates it, later schedules it
});

await notifications.SendAsync([author, coAuthor, Owner.Project(id)], liked);           // several; a user reached twice gets it once
await notifications.BroadcastAsync(new SystemNotifications.Maintenance(at: "02:00"));   // every user, by their settings
```

The whole surface:

```csharp
interface INotificationSender
{
    ValueTask SendAsync(Owner recipient, Notification notification, CancellationToken cancellationToken = default);
    ValueTask SendAsync(IReadOnlyList<Owner> recipients, Notification notification, CancellationToken cancellationToken = default);
}

interface INotifications : INotificationSender
{
    ValueTask BroadcastAsync(Notification notification, CancellationToken cancellationToken = default);
    ValueTask BroadcastAsync<TAudience>(CancellationToken cancellationToken = default) where TAudience : NotificationAudience;
    ValueTask WithdrawAsync(Guid activityId, CancellationToken cancellationToken = default);
}
```

"Everyone" is only `BroadcastAsync`: an `Owner` is a struct whose default is `Owner.Empty`, so an
empty recipient is an error, never a mass send. A broadcast returns at once, and its copies have
`Recipient = Owner.Empty`.

**Values are plain text.** The template is trusted HTML (it comes from code and translations). The
code that displays a notification translates the template, HTML-encodes every value and fills the
placeholders (the rule of Zonit's `TM()`); the link URL-encodes them (`NotificationType.RenderLink`).
Values often carry user content (a name, a comment), so pass them raw: the encoding is what prevents
XSS. Do not translate them either: a name as it is, a word as its translation key, a number formatted
invariantly. `ToMessage()` gives the serializable form (type key and name-value pairs).

### Audiences

An audience picks users by data its plugin owns and sends each one their notification. It reads a
page at a time, one query per page, never a query per user.

```csharp
public sealed class EndingSubscriptions(ISubscriptionRepository subscriptions) : NotificationAudience
{
    public override async Task RunAsync(INotificationSender send, CancellationToken cancellationToken)
    {
        await foreach (var s in subscriptions.EndingSoonAsync(cancellationToken))     // paged, set-based
            await send.SendAsync(Owner.User(s.UserId), new SubscriptionNotifications.Ending(days: s.DaysLeft.ToString(CultureInfo.InvariantCulture)), cancellationToken);
    }
}

await notifications.BroadcastAsync<EndingSubscriptions>();   // returns at once; runs in the background
```

`AddNotifications()` registers every non-abstract audience of the assembly (scoped). The
notifications plugin runs it in a scope of its own with an `INotificationSender` that buffers and
writes in batches (settings looked up for many users at once, one insert for many copies), so a
call per user costs no database round trip.

### Collapse, lifetime, withdraw

**Collapse.** A type with `Collapsed` may be shown as one item: "Anna and 99 others liked Gas". Two
notifications may be collapsed only when they have the same type, the same receiving user and the
same rendered link; `{count}` is how many the item stands for and `{others}` is one fewer. Whether,
within which window and how it is stored is the notifications plugin's choice. The recommended way
is on write: upsert the open unread item for (type, user, link) within a time window, add one to
`Count`, keep the latest values and time, and make it unseen again, so the inbox stays small and the
list query stays a plain page.

**Expiry.** Nothing expires unless someone says so. A definition's `Lifetime` is null (never) by
default; left out it is inherited from the group, written out as `Lifetime = null` it turns an
inherited one off. A send's `Expires` overrides it, as a duration or a date; the notifications plugin
makes it an absolute UTC date, counting a duration from `OccurredAt`, and hides or deletes the item at
`ExpiresAt`. A duration is at most 365 days, and so is a date after `OccurredAt`; a date in the past
means already expired, and the notifications plugin drops the notification.

**Retention.** No lifetime means the notification does not expire on its own; the notifications
plugin still deletes old ones, as large services do (GitHub deletes inbox notifications after about
five months unless saved). Recommended default, configurable: read items after 90 days, every item
after 365 days.

```csharp
[NotificationGroup("sale", "Sales", Lifetime = "30d")]
public static partial class SaleNotifications
{
    [Notification("started", "Sale started", Template = "{name} started", Link = "sales/{slug}")]
    public sealed partial class Started;           // inherits 30 days

    [Notification("reminder", "Sale reminder", Lifetime = "12h", Template = "{name} ends soon", Link = "sales/{slug}")]
    public sealed partial class Reminder;          // overrides: 12 hours

    [Notification("receipt", "Receipt", Lifetime = null, Template = "Receipt for {name}", Link = "orders/{slug}")]
    public sealed partial class Receipt;           // explicit null: never
}

new SaleNotifications.Started("Winter sale", "winter") { Expires = TimeSpan.FromDays(3) };   // three days after it is received
new SaleNotifications.Started("Winter sale", "winter") { Expires = sale.EndsAt };            // at the end of the sale
```

**Withdraw.** Fire and forget, by the activity id the notifications were sent with: every
notification sent with it goes, from every recipient.

```csharp
await notifications.WithdrawAsync(like.Id);     // Anna unliked
```

A notification sent without an `ActivityId` cannot be withdrawn. The same id also makes a send
happen once per recipient: a user who already has it does not get it again, so a retried event
handler is harmless. Use the id the cause already has (a like's, a comment's); random GUIDs have
122 random bits, so two causes never share one. A collapsed item counts one fewer, or goes when it
stood for one. Withdraw what no longer makes sense (a deleted comment, an unlike); never security
or billing notifications, which record what happened. For an expired or withdrawn notification the notifications plugin also clears the user's
devices: a silent push or the app's next sync makes the app delete the delivered notification (iOS
`removeDeliveredNotifications`, Android `NotificationManager.cancel`), and a push not yet delivered
is stopped by the push service's expiry (APNs expiration, FCM TTL).

### Inbox

```csharp
var page  = await inbox.ListAsync(userId, before: null, take: 20);           // newest first, expired and withdrawn left out
var next  = await inbox.ListAsync(userId, before: page[^1].Id, take: 20);    // the next page
var badge = await inbox.UnseenCountAsync(userId);                            // the number on the bell
await inbox.MarkSeenAsync(userId);                                           // the bell was opened: the badge clears
await inbox.MarkReadAsync(userId, [page[0].Id]);                             // an item was clicked
await inbox.MarkAllReadAsync(userId);
```

```csharp
public sealed record InboxItem(
    Guid Id, string Type, string Group, string? Icon, NotificationPriority Priority,
    string Template, string? Collapsed, int Count,              // text: Collapsed when Count > 1
    IReadOnlyDictionary<string, string> Values,                 // plain text, HTML-encode on display
    Url Link, Url Image, string? Extra, Owner Recipient,
    DateTime FirstAt, DateTime OccurredAt, DateTime? ExpiresAt, DateTime? SeenAt, DateTime? ReadAt);
```

Paging: `before` names an item, and the plugin pages by (`OccurredAt` descending, `Id`) from that
item's position, because a collapsed item moves to the top when another notification joins it.

### Live changes

`INotificationFeed.SubscribeAsync(userId, cancellationToken)` is an `IAsyncEnumerable` of changes
(created, seen, read, removed), each with the current unseen count. It is not a C# `event` on
purpose: a closed Blazor circuit unsubscribes by cancelling its token, and no forgotten handler
keeps it alive.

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

```csharp
// ObservationLikedHandler.cs: a Zonit.Messaging event handler.
internal sealed class ObservationLikedHandler(INotifications notifications) : IEventHandler<ObservationLikedEvent>
{
    public async Task HandleAsync(ObservationLikedEvent data, CancellationToken cancellationToken)
        => await notifications.SendAsync(
            Owner.User(data.AuthorId),
            new ObservationNotifications.Liked(name: data.UserName, observation: data.Name, slug: data.Slug)
            {
                Image = data.UserAvatar,
                ActivityId = data.LikeId,       // a retried handler sends nothing twice; the unlike handler withdraws it
                OccurredAt = data.LikedAt,
            },
            cancellationToken);
}

// ServiceCollectionExtensions.cs
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddObservationNotifications(this IServiceCollection services)
        => services
            .AddNotifications()     // generated: this assembly's catalog and audiences
            .AddEventHandlers();    // generated by Zonit.Messaging: the handler above
}
```

## License

[MIT](LICENSE)
