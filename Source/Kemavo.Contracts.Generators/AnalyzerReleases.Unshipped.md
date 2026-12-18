; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
KN0001 | Kemavo.Notifications | Error | A group or notification name is not valid
KN0002 | Kemavo.Notifications | Error | Two groups or notifications share a key
KN0003 | Kemavo.Notifications | Error | A notification is declared outside a notification group
KN0004 | Kemavo.Notifications | Error | A group or notification is not declared the way the generator needs
KN0005 | Kemavo.Notifications | Error | A title or template is empty
KN0006 | Kemavo.Notifications | Error | A key is longer than 128 characters
KN0007 | Kemavo.Notifications | Error | A channel value has an unknown flag
