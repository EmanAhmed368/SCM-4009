
namespace RentalService.Models;

public class Rental
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string ResourceId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public int RentalDays { get; set; }

    public long RequiredCredits { get; set; }

    public string Status { get; set; } = "Active";
}
