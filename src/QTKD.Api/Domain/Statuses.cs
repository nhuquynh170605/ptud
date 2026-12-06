namespace QTKD.Api.Domain;

public static class CustomerStatuses
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";

    public static readonly IReadOnlySet<string> Allowed =
        new HashSet<string>(StringComparer.Ordinal) { Active, Inactive };
}

public static class ContractStatuses
{
    public const string Draft = "Draft";
    public const string RevisionRequested = "Revision Requested";
    public const string PendingApproval = "PendingApproval";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static readonly IReadOnlySet<string> Editable =
        new HashSet<string>(StringComparer.Ordinal) { Draft, RevisionRequested };

    public static readonly IReadOnlySet<string> Submittable =
        new HashSet<string>(StringComparer.Ordinal) { Draft, RevisionRequested };
}
