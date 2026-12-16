
using Grpc.Core;
using RentalCreditsService.Data;

namespace RentalCreditsService.Services;

public class RentalCreditsGrpcService : RentalCredits.RentalCreditsBase
{
    private readonly CreditStore _creditStore;

    public RentalCreditsGrpcService(CreditStore creditStore)
    {
        _creditStore = creditStore;
    }
public override Task<UpdateReservationResponse> UpdateReservation(
    UpdateReservationRequest request,
    ServerCallContext context)
{
    bool success = _creditStore.UpdateReservation(
        request.RentalId,
        request.ResourceId,
        request.Quantity,
        request.RentalDays,
        out long remainingCredits,
        out string message);

    return Task.FromResult(new UpdateReservationResponse
    {
        Success = success,
        Message = message,
        RemainingCredits = remainingCredits
    });
}
    public override Task<CheckAvailabilityResponse> CheckAvailability(
        CheckAvailabilityRequest request,
        ServerCallContext context)
    {
        bool isAvailable = _creditStore.CheckAvailability(
            request.ResourceId,
            request.Quantity,
            request.RentalDays,
            out long requiredCredits,
            out long availableCredits,
            out string message);

        return Task.FromResult(new CheckAvailabilityResponse
        {
            IsAvailable = isAvailable,
            RequiredCredits = requiredCredits,
            AvailableCredits = availableCredits
        });
    }

    public override Task<ReserveCreditsResponse> ReserveCredits(
        ReserveCreditsRequest request,
        ServerCallContext context)
    {
        bool success = _creditStore.ReserveCredits(
            request.RentalId,
            request.ResourceId,
            request.Quantity,
            request.RentalDays,
            out long remainingCredits,
            out string message);

        return Task.FromResult(new ReserveCreditsResponse
        {
            Success = success,
            Message = message,
            RemainingCredits = remainingCredits
        });
    }

    public override Task<ReleaseCreditsResponse> ReleaseCredits(
        ReleaseCreditsRequest request,
        ServerCallContext context)
    {
        bool success = _creditStore.ReleaseCredits(
            request.RentalId,
            out string message);

        return Task.FromResult(new ReleaseCreditsResponse
        {
            Success = success,
            Message = message
        });
    }

    public override Task<GetCreditsResponse> GetCredits(
        GetCreditsRequest request,
        ServerCallContext context)
    {
        var resource = _creditStore.GetResource(request.ResourceId);

        if (resource == null)
        {
            throw new RpcException(
                new Status(
                    StatusCode.NotFound,
                    "Resource not found."));
        }

        return Task.FromResult(new GetCreditsResponse
        {
            ResourceId = resource.ResourceId,
            TotalCredits = resource.TotalCredits,
            ReservedCredits = resource.ReservedCredits,
            AvailableCredits = resource.AvailableCredits
        });
    }
}
