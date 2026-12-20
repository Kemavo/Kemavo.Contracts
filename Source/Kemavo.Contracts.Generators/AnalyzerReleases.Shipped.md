; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 11.0.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
KN0001 | Kemavo.Notifications | Error | A group or notification name is not valid
KN0002 | Kemavo.Notifications | Error | Two groups or notifications share a key
KN0003 | Kemavo.Notifications | Error | A notification is not declared directly inside a notification group
KN0004 | Kemavo.Notifications | Error | A group, notification or audience is not declared the way the generator needs
KN0005 | Kemavo.Notifications | Error | A title, template or link is missing
KN0006 | Kemavo.Notifications | Error | A key is longer than 128 characters
KN0007 | Kemavo.Notifications | Error | A channel value has an unknown flag
KN0008 | Kemavo.Notifications | Error | A title, description, template, collapsed template or link is too long
KN0009 | Kemavo.Notifications | Error | A top-level group is declared by more than one class
KN0010 | Kemavo.Notifications | Error | A template or link has an invalid placeholder
KN0011 | Kemavo.Notifications | Error | A link is not a relative path
KN0012 | Kemavo.Notifications | Error | An icon name is not valid
KN0013 | Kemavo.Notifications | Error | A collapsed template uses a placeholder the template does not have
KN0014 | Kemavo.Notifications | Error | A template or link uses a reserved placeholder, {count} or {others}
KN0015 | Kemavo.Notifications | Error | A lifetime is not valid
