
using System.ServiceModel;

namespace RentalService.Soap;

[ServiceContract(
    Namespace = "http://scm-4009.com/rental/soap")]
public interface IRentalSoapService
{
    [OperationContract]
    Task<CheckAvailabilitySoapResponse> CheckAvailabilityAsync(
        CheckAvailabilitySoapRequest request);
}

public class CheckAvailabilitySoapRequest
{
    public string ResourceId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public int RentalDays { get; set; }
}

public class CheckAvailabilitySoapResponse
{
    public bool IsAvailable { get; set; }

    public long RequiredCredits { get; set; }

    public long RemainingCredits { get; set; }

    public string Message { get; set; } = string.Empty;
}
