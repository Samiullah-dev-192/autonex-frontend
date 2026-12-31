using AutoNex.Api.Models;
using AutoNex.Api.Services;
using Xunit;

namespace AutoNex.Tests;

public class DictionaryRepairServiceTests
{
    [Fact]
    public void BuildPendingSchedule_SortsPriorityJobsThenNormalJobsBySubmissionTime()
    {
        var firstNormal = new RepairJob
        {
            Id = Guid.NewGuid(),
            CreatedAt = new DateTime(2026, 1, 1),
            IsPriority = false
        };
        var secondNormal = new RepairJob
        {
            Id = Guid.NewGuid(),
            CreatedAt = new DateTime(2026, 1, 2),
            IsPriority = false
        };
        var laterPriority = new RepairJob
        {
            Id = Guid.NewGuid(),
            CreatedAt = new DateTime(2026, 1, 3),
            ServiceDate = new DateTime(2026, 2, 2),
            IsPriority = true
        };
        var earlierPriority = new RepairJob
        {
            Id = Guid.NewGuid(),
            CreatedAt = new DateTime(2026, 1, 4),
            ServiceDate = new DateTime(2026, 2, 1),
            IsPriority = true
        };

        var schedule = DictionaryRepairService.BuildPendingSchedule(
            [firstNormal, laterPriority, secondNormal, earlierPriority]);

        Assert.Equal(
            [earlierPriority.Id, laterPriority.Id, firstNormal.Id, secondNormal.Id],
            schedule.Select(job => job.Id));
    }

    [Fact]
    public void BuildPendingSchedule_PriorityJobsComeFirstAndEarlierPrioritySlotIsServedFirst()
    {
        var normal = CreateJob(isPriority: false, serviceDate: new DateTime(2026, 1, 1));
        var laterPriority = CreateJob(isPriority: true, serviceDate: new DateTime(2026, 1, 3));
        var earlierPriority = CreateJob(isPriority: true, serviceDate: new DateTime(2026, 1, 2));

        var schedule = DictionaryRepairService.BuildPendingSchedule([normal, laterPriority, earlierPriority]);

        Assert.Equal(
            [earlierPriority.Id, laterPriority.Id, normal.Id],
            schedule.Select(job => job.Id));
    }

    [Fact]
    public void BuildPendingSchedule_UsesSubmissionTimeToBreakEqualPrioritySlotTies()
    {
        var laterBooking = CreateJob(
            isPriority: true,
            serviceDate: new DateTime(2026, 1, 2),
            createdAt: new DateTime(2026, 1, 2));
        var earlierBooking = CreateJob(
            isPriority: true,
            serviceDate: new DateTime(2026, 1, 2),
            createdAt: new DateTime(2026, 1, 1));

        var schedule = DictionaryRepairService.BuildPendingSchedule([laterBooking, earlierBooking]);

        Assert.Equal([earlierBooking.Id, laterBooking.Id], schedule.Select(job => job.Id));
    }

    private static RepairJob CreateJob(bool isPriority, DateTime serviceDate, DateTime? createdAt = null)
    {
        return new RepairJob
        {
            Id = Guid.NewGuid(),
            IsPriority = isPriority,
            ServiceDate = serviceDate,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
    }
}
