
using RentalCreditsService;

namespace RentalService.Soap;

public class RentalSoapService : IRentalSoapService
{
    private readonly RentalCredits.RentalCreditsClient _creditsClient;

    public RentalSoapService(
        RentalCredits.RentalCreditsClient creditsClient)
    {
        _creditsClient = creditsClient;
    }

    public async Task<CheckAvailabilitySoapResponse> CheckAvailabilityAsync(
        CheckAvailabilitySoapRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ResourceId))
        {
            throw new ArgumentException("Resource ID is required.");
        }

        if (request.Quantity <= 0)
        {
            throw new ArgumentException(
                "Quantity must be greater than zero.");
        }

        if (request.RentalDays < 1 || request.RentalDays > 4)
        {
            throw new ArgumentException(
                "Rental days must be between 1 and 4.");
        }

        var result = await _creditsClient.CheckAvailabilityAsync(
            new CheckAvailabilityRequest
            {
                ResourceId = request.ResourceId,
                Quantity = request.Quantity,
                RentalDays = request.RentalDays
            });

        if (!result.IsAvailable)
        {
            throw new ArgumentException(
                "Resource is not available or credits are insufficient.");
        }

        return new CheckAvailabilitySoapResponse
        {
            IsAvailable = result.IsAvailable,
            RequiredCredits = result.RequiredCredits,
            RemainingCredits = result.AvailableCredits,
            Message = "Availability check completed successfully."
        };
    }
}
