namespace AdminContracts;

public sealed record AdminServiceControlOverviewDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string BuildRoot { get; init; } = string.Empty;

    public int ServiceCount { get; init; }

    public int RunningCount { get; init; }

    public int DependencyReadyCount { get; init; }

    public int DependencyBlockedCount { get; init; }

    public int PortCheckCount { get; init; }

    public int PortHealthyCount { get; init; }

    public int PortWarningCount { get; init; }

    public IReadOnlyList<AdminServiceControlItemDto> Services { get; init; } = Array.Empty<AdminServiceControlItemDto>();
}

public sealed record AdminServiceControlItemDto
{
    public string ServiceKey { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string RelativeDirectory { get; init; } = string.Empty;

    public string ExecutableName { get; init; } = string.Empty;

    public string ExecutablePath { get; init; } = string.Empty;

    public string WorkingDirectory { get; init; } = string.Empty;

    public string ConfigPath { get; init; } = string.Empty;

    public int StartOrder { get; init; }

    public int StopOrder { get; init; }

    public IReadOnlyList<string> DependsOnServiceKeys { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> DependentServiceKeys { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> MissingDependencyKeys { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> RunningDependentKeys { get; init; } = Array.Empty<string>();

    public bool ExecutableExists { get; init; }

    public bool ConfigExists { get; init; }

    public bool DependenciesSatisfied { get; init; }

    public bool HasRunningDependents { get; init; }

    public bool IsRunning { get; init; }

    public int ProcessCount { get; init; }

    public IReadOnlyList<AdminServiceProcessDto> Processes { get; init; } = Array.Empty<AdminServiceProcessDto>();

    public int PortCount { get; init; }

    public int HealthyPortCount { get; init; }

    public int WarningPortCount { get; init; }

    public bool PortsHealthy { get; init; }

    public string PortStatusText { get; init; } = string.Empty;

    public IReadOnlyList<AdminServicePortHealthDto> Ports { get; init; } = Array.Empty<AdminServicePortHealthDto>();

    public string StatusText { get; init; } = string.Empty;

    public string DependencyStatusText { get; init; } = string.Empty;

    public string ControlHint { get; init; } = string.Empty;

    public string StartHint { get; init; } = string.Empty;
}

public sealed record AdminServicePortHealthDto
{
    public string DisplayName { get; init; } = string.Empty;

    public string ConfigKey { get; init; } = string.Empty;

    public int Port { get; init; }

    public string Source { get; init; } = string.Empty;

    public bool IsListening { get; init; }

    public bool IsOwnedByService { get; init; }

    public bool IsConflict { get; init; }

    public bool IsHealthy { get; init; }

    public string StatusText { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public IReadOnlyList<AdminServicePortListenerDto> Listeners { get; init; } = Array.Empty<AdminServicePortListenerDto>();
}

public sealed record AdminServicePortListenerDto
{
    public string Address { get; init; } = string.Empty;

    public int Port { get; init; }

    public int? ProcessId { get; init; }

    public string ProcessName { get; init; } = string.Empty;
}

public sealed record AdminServiceProcessDto
{
    public int ProcessId { get; init; }

    public string ProcessName { get; init; } = string.Empty;

    public string MainModulePath { get; init; } = string.Empty;

    public DateTimeOffset? StartedAtUtc { get; init; }
}

public sealed record AdminServiceControlRequestDto
{
    public string ServiceKey { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    public bool Force { get; init; }

    public bool IncludeDependencies { get; init; }

    public bool IncludeDependents { get; init; }
}

public sealed record AdminServiceBulkControlRequestDto
{
    public string Reason { get; init; } = string.Empty;

    public bool Force { get; init; }
}

public sealed record AdminServiceControlResultDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string ServiceKey { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Operation { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public IReadOnlyList<int> ProcessIds { get; init; } = Array.Empty<int>();

    public IReadOnlyList<string> VerificationMessages { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminServiceControlResultDto> RelatedResults { get; init; } = Array.Empty<AdminServiceControlResultDto>();

    public AdminServiceControlItemDto? Service { get; init; }
}

public sealed record AdminServiceBulkControlResultDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Operation { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public int RequestedCount { get; init; }

    public int SuccessCount { get; init; }

    public int SkippedCount { get; init; }

    public int FailedCount { get; init; }

    public IReadOnlyList<AdminServiceControlResultDto> Results { get; init; } = Array.Empty<AdminServiceControlResultDto>();
}
