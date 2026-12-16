
using RentalService.Models;

namespace RentalService.Data;

public class RentalStore
{
    private readonly Dictionary<string, Rental> _rentals = new();
    private readonly object _lock = new();

    public Rental Add(Rental rental)
    {
        lock (_lock)
        {
            _rentals[rental.Id] = rental;
            return rental;
        }
    }

    public Rental? GetById(string id)
    {
        lock (_lock)
        {
            return _rentals.TryGetValue(id, out var rental)
                ? rental
                : null;
        }
    }

    public List<Rental> GetAll()
    {
        lock (_lock)
        {
            return _rentals.Values.ToList();
        }
    }

    public bool Remove(string id)
    {
        lock (_lock)
        {
            return _rentals.Remove(id);
        }
    }
}
