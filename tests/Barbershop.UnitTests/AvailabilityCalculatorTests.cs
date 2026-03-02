using Barbershop.Application.Services;

namespace Barbershop.UnitTests;

public sealed class AvailabilityCalculatorTests
{
    [Fact]
    public void Calculate_ShouldExcludeOverlappingBusyWindows_AndRespectDuration()
    {
        var calculator = new AvailabilityCalculator();
        var input = new AvailabilityComputationInput(
            new DateOnly(2026, 3, 2),
            Guid.NewGuid(),
            "Rafa",
            new TimeOnly(9, 0),
            new TimeOnly(11, 0),
            15,
            30,
            new List<BusyRange>
            {
                new(new DateTime(2026, 3, 2, 9, 30, 0), new DateTime(2026, 3, 2, 10, 0, 0))
            });

        var slots = calculator.Calculate(input).ToList();

        Assert.Contains(slots, slot => slot.StartsAtLocal == new DateTime(2026, 3, 2, 9, 0, 0));
        Assert.DoesNotContain(slots, slot => slot.StartsAtLocal == new DateTime(2026, 3, 2, 9, 15, 0));
        Assert.DoesNotContain(slots, slot => slot.StartsAtLocal == new DateTime(2026, 3, 2, 9, 30, 0));
        Assert.Contains(slots, slot => slot.StartsAtLocal == new DateTime(2026, 3, 2, 10, 0, 0));
        Assert.DoesNotContain(slots, slot => slot.StartsAtLocal == new DateTime(2026, 3, 2, 10, 45, 0));
    }
}
