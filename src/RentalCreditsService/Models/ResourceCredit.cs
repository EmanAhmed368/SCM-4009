
namespace RentalCreditsService.Models;

public class ResourceCredit
{
    public string ResourceId { get; set; } = string.Empty;

    public long TotalCredits { get; set; }

    public long ReservedCredits { get; set; }

    public long AvailableCredits => TotalCredits - ReservedCredits;
}
