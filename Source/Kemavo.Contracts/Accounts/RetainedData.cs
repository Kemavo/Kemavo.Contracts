namespace Kemavo.Contracts.Accounts;

/// <summary>
/// Data a participant keeps after a closure because the law requires it. It is listed in the
/// e-mail that confirms the closure and stored with the closure.
/// </summary>
/// <param name="What">What is kept, described rather than quoted, for example <c>"Invoices"</c>. No personal data.</param>
/// <param name="LegalBasis">The law that requires it, for example <c>"Accounting Act art. 74"</c>.</param>
/// <param name="Until">The day it will be erased, or <see langword="null"/> when that is not known yet.</param>
public sealed record RetainedData(string What, string LegalBasis, DateOnly? Until);
