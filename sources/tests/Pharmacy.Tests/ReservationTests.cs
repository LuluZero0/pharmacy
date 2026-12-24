namespace Pharmacy.Tests;

using NUnit.Framework;
using Pharmacy.Domain;

[TestFixture]
public sealed class ReservationTests
{
    [Test]
    public void Complete_PendingReservation_Throws()
    {
        var reservation = new Reservation(1, 2, 12500, "Тест", "+79990000000", DateTimeOffset.UnixEpoch);

        Assert.That(() => reservation.Complete(), Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public void Complete_ConfirmedReservation_PreservesPrice()
    {
        var reservation = new Reservation(1, 2, 12500, "Тест", "+79990000000", DateTimeOffset.UnixEpoch);
        reservation.Confirm();
        reservation.Complete();

        Assert.That(reservation.Status, Is.EqualTo(ReservationStatus.Completed));
        Assert.That(reservation.TotalKopecks, Is.EqualTo(25000));
        Assert.That(() => reservation.Complete(), Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public void Cancel_ConfirmedReservation_ChangesStatus()
    {
        var reservation = new Reservation(1, 1, 100, "Тест", "+79990000000", DateTimeOffset.UnixEpoch);
        reservation.Confirm();
        reservation.Cancel();

        Assert.That(reservation.Status, Is.EqualTo(ReservationStatus.Cancelled));
    }
}
