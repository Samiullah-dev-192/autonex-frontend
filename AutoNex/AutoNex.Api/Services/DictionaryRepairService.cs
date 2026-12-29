using AutoNex.Api.DataStructures;
using AutoNex.Api.Models;

namespace AutoNex.Api.Services;

public static class DictionaryRepairService
{
    public static List<RepairJob> BuildPendingSchedule(IReadOnlyCollection<RepairJob> pendingJobs)
    {
        ArgumentNullException.ThrowIfNull(pendingJobs);

        var jobsById = new CustomHashTable<Guid, RepairJob>();
        foreach (var job in pendingJobs)
        {
            jobsById.Add(job.Id, job);
        }

        var normalQueue = new CustomQueue<Guid>();
        var expressQueue = new CustomPriorityQueue<Guid>(Comparer<Guid>.Create((leftId, rightId) =>
        {
            var left = jobsById[leftId];
            var right = jobsById[rightId];
            var serviceDateOrder = left.ServiceDate.CompareTo(right.ServiceDate);
            if (serviceDateOrder != 0)
            {
                return serviceDateOrder;
            }

            var createdOrder = left.CreatedAt.CompareTo(right.CreatedAt);
            return createdOrder != 0 ? createdOrder : left.Id.CompareTo(right.Id);
        }));

        foreach (var job in pendingJobs.OrderBy(job => job.CreatedAt).ThenBy(job => job.Id))
        {
            if (job.IsPriority)
            {
                expressQueue.Enqueue(job.Id);
            }
            else
            {
                normalQueue.Enqueue(job.Id);
            }
        }

        var orderedJobs = new List<RepairJob>(pendingJobs.Count);
        while (!expressQueue.IsEmpty)
        {
            orderedJobs.Add(jobsById[expressQueue.Dequeue()]);
        }

        while (!normalQueue.IsEmpty)
        {
            orderedJobs.Add(jobsById[normalQueue.Dequeue()]);
        }

        return orderedJobs;
    }
}
