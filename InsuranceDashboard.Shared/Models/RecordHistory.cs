namespace InsuranceDashboard.Shared.Models;

public sealed record RecordHistoryEntry(long Revision, string Action, string ChangedFields, DateTimeOffset OccurredAt);
public sealed record RecordHistory(bool IsSessionOnly, IReadOnlyList<RecordHistoryEntry> Entries);
