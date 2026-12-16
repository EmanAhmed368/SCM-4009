
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using RentalCreditsService;
using RentalService.Data;
using RentalService.Models;
using RentalService.Services;

namespace RentalService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RentalsController : ControllerBase
{
    private readonly RentalStore _rentalStore;
    private readonly RentalCredits.RentalCreditsClient _creditsClient;
    private readonly RentalWebSocketManager _webSocketManager;

    public RentalsController(
        RentalStore rentalStore,
        RentalCredits.RentalCreditsClient creditsClient,
        RentalWebSocketManager webSocketManager)
    {
        _rentalStore = rentalStore;
        _creditsClient = creditsClient;
        _webSocketManager = webSocketManager;
    }

    // CREATE RENTAL
    [HttpPost]
    public async Task<IActionResult> CreateRental(
        [FromBody] Rental rental)
    {
        if (rental.Quantity <= 0)
            return BadRequest("Quantity must be greater than zero.");

        if (rental.RentalDays < 1 || rental.RentalDays > 4)
            return BadRequest("Rental days must be between 1 and 4.");

        var availability = await _creditsClient.CheckAvailabilityAsync(
            new CheckAvailabilityRequest
            {
                ResourceId = rental.ResourceId,
                Quantity = rental.Quantity,
                RentalDays = rental.RentalDays
            });

        if (!availability.IsAvailable)
            return BadRequest(
                "Resource is not available or credits are insufficient.");

        rental.RequiredCredits = availability.RequiredCredits;

        var reservation = await _creditsClient.ReserveCreditsAsync(
            new ReserveCreditsRequest
            {
                RentalId = rental.Id,
                ResourceId = rental.ResourceId,
                Quantity = rental.Quantity,
                RentalDays = rental.RentalDays
            });

        if (!reservation.Success)
            return BadRequest(reservation.Message);

        _rentalStore.Add(rental);

        var credits = await _creditsClient.GetCreditsAsync(
            new GetCreditsRequest
            {
                ResourceId = rental.ResourceId
            });

        await _webSocketManager.NotifyResourceAsync(
            rental.ResourceId,
            rental.Id,
            "created",
            credits.AvailableCredits);

        return CreatedAtAction(
            nameof(GetRentalById),
            new { id = rental.Id },
            rental);
    }

    // UPDATE RENTAL
    [Authorize(Roles = "Admin")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateRental(
        string id,
        [FromBody] Rental updatedRental)
    {
        var existingRental = _rentalStore.GetById(id);

        if (existingRental == null)
            return NotFound("Rental not found.");

        if (updatedRental.Quantity <= 0)
            return BadRequest("Quantity must be greater than zero.");

        if (updatedRental.RentalDays < 1 ||
            updatedRental.RentalDays > 4)
        {
            return BadRequest("Rental days must be between 1 and 4.");
        }

        string oldResourceId = existingRental.ResourceId;
        string newResourceId = updatedRental.ResourceId;

        var updateResult = await _creditsClient.UpdateReservationAsync(
            new UpdateReservationRequest
            {
                RentalId = existingRental.Id,
                ResourceId = newResourceId,
                Quantity = updatedRental.Quantity,
                RentalDays = updatedRental.RentalDays
            });

        if (!updateResult.Success)
            return BadRequest(updateResult.Message);

        existingRental.ResourceId = newResourceId;
        existingRental.Quantity = updatedRental.Quantity;
        existingRental.RentalDays = updatedRental.RentalDays;
        existingRental.RequiredCredits =
            (long)updatedRental.Quantity * updatedRental.RentalDays;

        // Notify subscribers of the old resource if the resource changed.
        if (oldResourceId != newResourceId)
        {
            var oldResourceCredits = await _creditsClient.GetCreditsAsync(
                new GetCreditsRequest
                {
                    ResourceId = oldResourceId
                });

            await _webSocketManager.NotifyResourceAsync(
                oldResourceId,
                existingRental.Id,
                "updated",
                oldResourceCredits.AvailableCredits);
        }

        // Notify subscribers of the new resource.
        var newResourceCredits = await _creditsClient.GetCreditsAsync(
            new GetCreditsRequest
            {
                ResourceId = newResourceId
            });

        await _webSocketManager.NotifyResourceAsync(
            newResourceId,
            existingRental.Id,
            "updated",
            newResourceCredits.AvailableCredits);

        return Ok(existingRental);
    }

    // DELETE RENTAL
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRental(string id)
    {
        var rental = _rentalStore.GetById(id);

        if (rental == null)
            return NotFound("Rental not found.");

        var release = await _creditsClient.ReleaseCreditsAsync(
            new ReleaseCreditsRequest
            {
                RentalId = rental.Id
            });

        if (!release.Success)
            return BadRequest(release.Message);

        _rentalStore.Remove(id);

        var credits = await _creditsClient.GetCreditsAsync(
            new GetCreditsRequest
            {
                ResourceId = rental.ResourceId
            });

        await _webSocketManager.NotifyResourceAsync(
            rental.ResourceId,
            rental.Id,
            "cancelled",
            credits.AvailableCredits);

        return NoContent();
    }

    // GET RENTAL BY ID
    [HttpGet("{id}")]
    public IActionResult GetRentalById(string id)
    {
        var rental = _rentalStore.GetById(id);

        if (rental == null)
            return NotFound("Rental not found.");

        return Ok(rental);
    }

    // GET ALL RENTALS
    [HttpGet]
    public IActionResult GetAllRentals()
    {
        return Ok(_rentalStore.GetAll());
    }
}
