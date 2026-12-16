using RentalCreditsService.Data;
using Xunit;

namespace SCM4009.Tests;

public class CreditStoreTests
{
    [Fact]
    public void Constructor_ShouldInitializeThreeResources()
    {
        var store = new CreditStore();

        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
        Assert.Equal(4034, store.GetResource("4009-R2")!.AvailableCredits);
        Assert.Equal(4039, store.GetResource("4009-R3")!.AvailableCredits);
    }

    [Fact]
    public void ReserveCredits_ShouldDeductQuantityTimesRentalDays()
    {
        var store = new CreditStore();
        var success = store.ReserveCredits("rental-1", "4009-R1", 2, 3, out var remaining, out _);

        Assert.True(success);
        Assert.Equal(4023, remaining);
        Assert.Equal(4023, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void ReserveCredits_ShouldRejectInvalidQuantity()
    {
        var store = new CreditStore();
        var success = store.ReserveCredits("rental-1", "4009-R1", 0, 2, out _, out _);

        Assert.False(success);
        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void ReserveCredits_ShouldRejectRentalDaysOutsideAllowedRange(int days)
    {
        var store = new CreditStore();
        var success = store.ReserveCredits("rental-1", "4009-R1", 1, days, out _, out _);

        Assert.False(success);
        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void ReserveCredits_ShouldRejectInsufficientCreditsWithoutChangingBalance()
    {
        var store = new CreditStore();
        var success = store.ReserveCredits("rental-1", "4009-R1", 4030, 1, out _, out _);

        Assert.False(success);
        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void ReserveCredits_ShouldNotDeductTwiceForSameRental()
    {
        var store = new CreditStore();
        store.ReserveCredits("rental-1", "4009-R1", 2, 3, out _, out _);

        var secondAttempt = store.ReserveCredits("rental-1", "4009-R1", 2, 3, out _, out _);

        Assert.True(secondAttempt);
        Assert.Equal(4023, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void UpdateReservation_ShouldUpdateCreditsOnSameResource()
    {
        var store = new CreditStore();
        store.ReserveCredits("rental-1", "4009-R1", 2, 2, out _, out _);

        var success = store.UpdateReservation("rental-1", "4009-R1", 3, 2, out var remaining, out _);

        Assert.True(success);
        Assert.Equal(4023, remaining);
        Assert.Equal(4023, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void UpdateReservation_ShouldMoveCreditsBetweenResources()
    {
        var store = new CreditStore();
        store.ReserveCredits("rental-1", "4009-R1", 10, 1, out _, out _);

        var success = store.UpdateReservation("rental-1", "4009-R2", 5, 1, out _, out _);

        Assert.True(success);
        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
        Assert.Equal(4029, store.GetResource("4009-R2")!.AvailableCredits);
    }

    [Fact]
    public void UpdateReservation_ShouldPreserveOldReservationWhenUpdateFails()
    {
        var store = new CreditStore();
        store.ReserveCredits("rental-1", "4009-R1", 10, 1, out _, out _);

        var success = store.UpdateReservation("rental-1", "4009-R2", 5000, 1, out _, out _);

        Assert.False(success);
        Assert.Equal(4019, store.GetResource("4009-R1")!.AvailableCredits);
        Assert.Equal(4034, store.GetResource("4009-R2")!.AvailableCredits);
    }

    [Fact]
    public void ReleaseCredits_ShouldRestoreBalanceOnlyOnce()
    {
        var store = new CreditStore();
        store.ReserveCredits("rental-1", "4009-R1", 2, 3, out _, out _);

        var firstRelease = store.ReleaseCredits("rental-1", out _);
        var secondRelease = store.ReleaseCredits("rental-1", out _);

        Assert.True(firstRelease);
        Assert.True(secondRelease);
        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void ReserveCredits_ShouldRejectUnknownResource()
    {
        var store = new CreditStore();
        var success = store.ReserveCredits("rental-1", "UNKNOWN", 1, 1, out _, out _);

        Assert.False(success);
        Assert.Null(store.GetResource("UNKNOWN"));
        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void ReserveCredits_ShouldRejectReusingRentalIdWithDifferentDetails()
    {
        var store = new CreditStore();
        store.ReserveCredits("rental-1", "4009-R1", 2, 2, out _, out _);

        var secondAttempt = store.ReserveCredits("rental-1", "4009-R1", 3, 2, out _, out _);

        Assert.False(secondAttempt);
        Assert.Equal(4025, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void ReleaseCredits_ShouldRejectUnknownRental()
    {
        var store = new CreditStore();
        var success = store.ReleaseCredits("unknown-rental", out _);

        Assert.False(success);
        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
    }

    [Fact]
    public void UpdateReservation_ShouldRejectReleasedReservationWithoutChangingBalance()
    {
        var store = new CreditStore();
        store.ReserveCredits("rental-1", "4009-R1", 2, 2, out _, out _);
        store.ReleaseCredits("rental-1", out _);

        var success = store.UpdateReservation("rental-1", "4009-R2", 1, 1, out _, out _);

        Assert.False(success);
        Assert.Equal(4029, store.GetResource("4009-R1")!.AvailableCredits);
        Assert.Equal(4034, store.GetResource("4009-R2")!.AvailableCredits);
    }
}
