
using RentalCreditsService.Models;

namespace RentalCreditsService.Data;

public class CreditStore
{
    private readonly Dictionary<string, ResourceCredit> _resources = new();
    private readonly Dictionary<string, ReservationRecord> _reservations = new();
    private readonly object _lock = new();

    public CreditStore()
    {
        _resources["4009-R1"] = new ResourceCredit
        {
            ResourceId = "4009-R1",
            TotalCredits = 4029
        };

        _resources["4009-R2"] = new ResourceCredit
        {
            ResourceId = "4009-R2",
            TotalCredits = 4034
        };

        _resources["4009-R3"] = new ResourceCredit
        {
            ResourceId = "4009-R3",
            TotalCredits = 4039
        };

        // Temporary diagnostic message
        Console.WriteLine(
            $"Initialized resources: {string.Join(", ", _resources.Keys)}");
    }

    public ResourceCredit? GetResource(string resourceId)
    {
        lock (_lock)
        {
            // Temporary diagnostic messages
            Console.WriteLine($"Requested resource ID: '{resourceId}'");
            Console.WriteLine(
                $"Available resource IDs: {string.Join(", ", _resources.Keys)}");

            if (!_resources.TryGetValue(resourceId, out var resource))
                return null;

            return new ResourceCredit
            {
                ResourceId = resource.ResourceId,
                TotalCredits = resource.TotalCredits,
                ReservedCredits = resource.ReservedCredits
            };
        }
    }

    public bool CheckAvailability(
        string resourceId,
        int quantity,
        int rentalDays,
        out long requiredCredits,
        out long availableCredits,
        out string message)
    {
        lock (_lock)
        {
            requiredCredits = 0;
            availableCredits = 0;

            if (!IsValidRental(quantity, rentalDays, out message))
                return false;

            if (!_resources.TryGetValue(resourceId, out var resource))
            {
                message = "Resource not found.";
                return false;
            }

            requiredCredits = (long)quantity * rentalDays;
            availableCredits = resource.AvailableCredits;

            if (requiredCredits > availableCredits)
            {
                message = "Insufficient credits.";
                return false;
            }

            message = "Sufficient credits available.";
            return true;
        }
    }

    public bool ReserveCredits(
        string rentalId,
        string resourceId,
        int quantity,
        int rentalDays,
        out long remainingCredits,
        out string message)
    {
        lock (_lock)
        {
            remainingCredits = 0;

            if (string.IsNullOrWhiteSpace(rentalId))
            {
                message = "Rental ID is required.";
                return false;
            }

            if (!IsValidRental(quantity, rentalDays, out message))
                return false;

            long requiredCredits = (long)quantity * rentalDays;

            if (_reservations.TryGetValue(rentalId, out var existing))
            {
                if (existing.ResourceId == resourceId &&
                    existing.RequiredCredits == requiredCredits &&
                    !existing.IsReleased)
                {
                    remainingCredits = _resources[resourceId].AvailableCredits;
                    message = "This rental has already been reserved.";
                    return true;
                }

                message = "This rental ID has already been used.";
                return false;
            }

            if (!_resources.TryGetValue(resourceId, out var resource))
            {
                message = "Resource not found.";
                return false;
            }

            if (requiredCredits > resource.AvailableCredits)
            {
                remainingCredits = resource.AvailableCredits;
                message = "Insufficient credits.";
                return false;
            }

            resource.ReservedCredits += requiredCredits;
            remainingCredits = resource.AvailableCredits;

            _reservations[rentalId] = new ReservationRecord
            {
                ResourceId = resourceId,
                RequiredCredits = requiredCredits
            };

            message = "Credits reserved successfully.";
            return true;
        }
    }
    public bool UpdateReservation(
        string rentalId,
        string resourceId,
        int quantity,
        int rentalDays,
        out long remainingCredits,
        out string message)
    {
        lock (_lock)
        {
            remainingCredits = 0;

            if (string.IsNullOrWhiteSpace(rentalId))
            {
                message = "Rental ID is required.";
                return false;
            }

            if (!IsValidRental(quantity, rentalDays, out message))
                return false;

            if (!_reservations.TryGetValue(rentalId, out var reservation))
            {
                message = "Reservation not found.";
                return false;
            }

            if (reservation.IsReleased)
            {
                message = "Released reservations cannot be updated.";
                return false;
            }

            if (!_resources.TryGetValue(resourceId, out var newResource))
            {
                message = "Resource not found.";
                return false;
            }

            long newRequiredCredits = (long)quantity * rentalDays;

            if (reservation.ResourceId == resourceId)
            {
                long availableAfterReturningOldCredits =
                    newResource.AvailableCredits + reservation.RequiredCredits;

                if (newRequiredCredits > availableAfterReturningOldCredits)
                {
                    remainingCredits = newResource.AvailableCredits;
                    message = "Insufficient credits.";
                    return false;
                }

                newResource.ReservedCredits =
                    newResource.ReservedCredits
                    - reservation.RequiredCredits
                    + newRequiredCredits;
            }
            else
            {
                if (newRequiredCredits > newResource.AvailableCredits)
                {
                    remainingCredits = newResource.AvailableCredits;
                    message = "Insufficient credits.";
                    return false;
                }

                var oldResource = _resources[reservation.ResourceId];

                oldResource.ReservedCredits -= reservation.RequiredCredits;
                newResource.ReservedCredits += newRequiredCredits;
            }

            reservation.ResourceId = resourceId;
            reservation.RequiredCredits = newRequiredCredits;

            remainingCredits = newResource.AvailableCredits;
            message = "Reservation updated successfully.";

            return true;
        }
    }

    public bool ReleaseCredits(string rentalId, out string message)
    {
        lock (_lock)
        {
            if (!_reservations.TryGetValue(rentalId, out var reservation))
            {
                message = "Reservation not found.";
                return false;
            }

            if (reservation.IsReleased)
            {
                message = "Reservation has already been released.";
                return true;
            }

            var resource = _resources[reservation.ResourceId];

            resource.ReservedCredits -= reservation.RequiredCredits;
            reservation.IsReleased = true;

            message = "Credits released successfully.";
            return true;
        }
    }

    private static bool IsValidRental(
        int quantity,
        int rentalDays,
        out string message)
    {
        if (quantity <= 0)
        {
            message = "Quantity must be greater than zero.";
            return false;
        }

        if (rentalDays < 1 || rentalDays > 4)
        {
            message = "Rental days must be between 1 and 4.";
            return false;
        }

        message = string.Empty;
        return true;
    }

    private class ReservationRecord
    {
        public string ResourceId { get; set; } = string.Empty;
        public long RequiredCredits { get; set; }
        public bool IsReleased { get; set; }
    }
}
