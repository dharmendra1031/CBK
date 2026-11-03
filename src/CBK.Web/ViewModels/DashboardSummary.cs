namespace CBK.Web.ViewModels;

public sealed class DashboardSummary
{
    public required IReadOnlyList<DashboardCard> Cards { get; init; }
    public bool CanUseMainLocation { get; init; }
    public bool CanRequestTransfer { get; init; }
}

public sealed record DashboardCard(string Label, int Value, string? Hint = null);
