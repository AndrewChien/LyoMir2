namespace GameSvr.Simulation;

internal enum MapShardWorkStealingRecommendation
{
    InsufficientData = 0,
    KeepStableAffinity = 1,
    CandidateForCanary = 2
}

internal readonly record struct MapShardLoadObservation(
    string ShardId,
    int WorkerIndex,
    long WorkItems,
    double BusyMilliseconds);

internal sealed record MapShardWorkStealingEvaluationOptions(
    long MinimumWorkItems,
    double MinimumTotalBusyMilliseconds,
    int MinimumShardsPerWorker,
    double MinimumWorkerImbalanceRatio,
    double MaximumLargestShardBusyShare)
{
    public static MapShardWorkStealingEvaluationOptions Default { get; } = new(
        256,
        1_000d,
        2,
        1.5d,
        0.25d);

    public void Validate()
    {
        if (MinimumWorkItems <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MinimumWorkItems));
        }
        if (!double.IsFinite(MinimumTotalBusyMilliseconds) || MinimumTotalBusyMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MinimumTotalBusyMilliseconds));
        }
        if (MinimumShardsPerWorker <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MinimumShardsPerWorker));
        }
        if (!double.IsFinite(MinimumWorkerImbalanceRatio) || MinimumWorkerImbalanceRatio <= 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(MinimumWorkerImbalanceRatio));
        }
        if (!double.IsFinite(MaximumLargestShardBusyShare)
            || MaximumLargestShardBusyShare <= 0d
            || MaximumLargestShardBusyShare >= 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumLargestShardBusyShare));
        }
    }
}

internal readonly record struct MapShardWorkStealingEvaluation(
    MapShardWorkStealingRecommendation Recommendation,
    int WorkerCount,
    int DistinctShardCount,
    long WorkItems,
    double TotalBusyMilliseconds,
    double AverageWorkerBusyMilliseconds,
    double MaximumWorkerBusyMilliseconds,
    double WorkerImbalanceRatio,
    double LargestShardBusyShare,
    double EstimatedMovableBusyMilliseconds,
    string Reason);

internal static class MapShardWorkStealingPolicy
{
    public static MapShardWorkStealingEvaluation Evaluate(
        int workerCount,
        IReadOnlyList<MapShardLoadObservation> observations,
        MapShardWorkStealingEvaluationOptions options = null)
    {
        if (workerCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workerCount));
        }
        ArgumentNullException.ThrowIfNull(observations);
        options ??= MapShardWorkStealingEvaluationOptions.Default;
        options.Validate();

        var workerBusy = new double[workerCount];
        var shardBusy = new Dictionary<string, double>(StringComparer.Ordinal);
        long workItems = 0;
        double totalBusy = 0d;
        for (int index = 0; index < observations.Count; index++)
        {
            MapShardLoadObservation observation = observations[index];
            if (string.IsNullOrWhiteSpace(observation.ShardId))
            {
                throw new ArgumentException("分片 ID 不能为空。", nameof(observations));
            }
            if ((uint)observation.WorkerIndex >= (uint)workerCount)
            {
                throw new ArgumentOutOfRangeException(nameof(observations), "Worker 索引超出范围。");
            }
            if (observation.WorkItems < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(observations), "工作项数量不能为负数。");
            }
            if (!double.IsFinite(observation.BusyMilliseconds) || observation.BusyMilliseconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(observations), "忙碌时间必须是非负有限值。");
            }

            workItems = checked(workItems + observation.WorkItems);
            totalBusy += observation.BusyMilliseconds;
            workerBusy[observation.WorkerIndex] += observation.BusyMilliseconds;
            shardBusy.TryGetValue(observation.ShardId, out double accumulated);
            shardBusy[observation.ShardId] = accumulated + observation.BusyMilliseconds;
        }

        double averageWorkerBusy = totalBusy / workerCount;
        double maximumWorkerBusy = workerBusy.Length == 0 ? 0d : workerBusy.Max();
        double imbalanceRatio = averageWorkerBusy > 0d ? maximumWorkerBusy / averageWorkerBusy : 1d;
        double largestShardBusy = shardBusy.Count == 0 ? 0d : shardBusy.Values.Max();
        double largestShardShare = totalBusy > 0d ? largestShardBusy / totalBusy : 0d;
        double estimatedMovable = Math.Max(0d, maximumWorkerBusy - averageWorkerBusy);

        MapShardWorkStealingRecommendation recommendation;
        string reason;
        if (workerCount < 2
            || observations.Count == 0
            || workItems < options.MinimumWorkItems
            || totalBusy < options.MinimumTotalBusyMilliseconds
            || shardBusy.Count < checked(workerCount * options.MinimumShardsPerWorker))
        {
            recommendation = MapShardWorkStealingRecommendation.InsufficientData;
            reason = "样本量、总忙碌时间或独立分片数不足，保持稳定亲和性并继续采样。";
        }
        else if (imbalanceRatio < options.MinimumWorkerImbalanceRatio)
        {
            recommendation = MapShardWorkStealingRecommendation.KeepStableAffinity;
            reason = "Worker 负载倾斜未达到实验阈值，工作窃取收益不足以覆盖调度和确定性成本。";
        }
        else if (largestShardShare > options.MaximumLargestShardBusyShare)
        {
            recommendation = MapShardWorkStealingRecommendation.KeepStableAffinity;
            reason = "负载主要集中在不可并发写的单一热点分片，工作窃取不能拆分该分片。";
        }
        else
        {
            recommendation = MapShardWorkStealingRecommendation.CandidateForCanary;
            reason = "存在由多个独立分片造成的持续 Worker 倾斜，可进入默认关闭的灰度实验。";
        }

        return new MapShardWorkStealingEvaluation(
            recommendation,
            workerCount,
            shardBusy.Count,
            workItems,
            totalBusy,
            averageWorkerBusy,
            maximumWorkerBusy,
            imbalanceRatio,
            largestShardShare,
            estimatedMovable,
            reason);
    }
}