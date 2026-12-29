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
}
