# Kemavo.Contracts

Shared contracts of the Kemavo CMS core: the interfaces, records and enums through which plugins
cooperate without referencing each other. A plugin depends on this package, never on another plugin.

[![NuGet](https://img.shields.io/nuget/vpre/Kemavo.Contracts.svg)](https://www.nuget.org/packages/Kemavo.Contracts)

```shell
dotnet add package Kemavo.Contracts --prerelease
```

## Principles

- **Contracts only.** Interfaces, records and enums. Implementations belong to the plugins.
- **One dependency.** [Zonit.Extensions](https://www.nuget.org/packages/Zonit.Extensions) for its
  value objects (for example `Url`). No EF Core, ASP.NET Core or messaging reference: events are
  plain records, published and handled with whatever in-process bus the host uses.
- **Namespaces by domain.** `Kemavo.Contracts.Accounts` and `Kemavo.Contracts.Consents`. A new
  domain gets its own folder and namespace in this package.
- **Stable once released.** Public members are not renamed or removed within a major version.
- **Native AOT and trimming safe.** No reflection; JSON goes through source-generated `JsonTypeInfo<T>`.
- **Versioning.** The major version follows .NET, as in the Zonit packages: 10.x targets `net10.0`.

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

## License

[MIT](LICENSE)
