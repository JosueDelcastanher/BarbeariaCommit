using Barbershop.Application.DTOs.Schedule;

namespace Barbershop.Application.Services;

public interface IAvailabilityCalculator
{
    IReadOnlyCollection<AvailabilitySlotDto> Calculate(AvailabilityComputationInput input);
}

public sealed record BusyRange(DateTime StartLocal, DateTime EndLocal);

public sealed record AvailabilityComputationInput(
    DateOnly Date,
    Guid BarberId,
    string BarberName,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotIntervalMinutes,
    int DurationMinutes,
    IReadOnlyCollection<BusyRange> BusyRanges);

public sealed class AvailabilityCalculator : IAvailabilityCalculator
{
    public IReadOnlyCollection<AvailabilitySlotDto> Calculate(AvailabilityComputationInput input)
    {
        if (input.DurationMinutes <= 0 || input.SlotIntervalMinutes <= 0 || input.EndTime <= input.StartTime)
        {
            return Array.Empty<AvailabilitySlotDto>();
        }

        var dayStart = input.Date.ToDateTime(input.StartTime);
        var dayEnd = input.Date.ToDateTime(input.EndTime);
        var duration = TimeSpan.FromMinutes(input.DurationMinutes);
        var slotInterval = TimeSpan.FromMinutes(input.SlotIntervalMinutes);
        var latestPossibleStart = dayEnd - duration;

        if (latestPossibleStart < dayStart)
        {
            return Array.Empty<AvailabilitySlotDto>();
        }

        var slots = new List<AvailabilitySlotDto>();

        for (var cursor = dayStart; cursor <= latestPossibleStart; cursor = cursor.Add(slotInterval))
        {
            var candidateEnd = cursor.Add(duration);
            var overlaps = input.BusyRanges.Any(range =>
                cursor < range.EndLocal &&
                candidateEnd > range.StartLocal);

            if (!overlaps)
            {
                slots.Add(new AvailabilitySlotDto(input.BarberId, input.BarberName, cursor, candidateEnd));
            }
        }

        return slots;
    }
}
