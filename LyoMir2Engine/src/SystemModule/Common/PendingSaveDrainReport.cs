using System;
using System.Collections.Generic;
using System.Linq;

namespace SystemModule.Common
{
    public sealed class PendingSaveDrainReport
    {
        private readonly List<PendingSaveDrainStep> _steps = new List<PendingSaveDrainStep>();

        public PendingSaveDrainReport(string serviceName)
        {
            ServiceName = string.IsNullOrWhiteSpace(serviceName) ? "Service" : serviceName.Trim();
        }

        public string ServiceName { get; }

        public IReadOnlyList<PendingSaveDrainStep> Steps => _steps;

        public bool Success => _steps.Count == 0 || _steps.All(step => step.Success);

        public int FailedCount => _steps.Count(step => !step.Success);

        public void Add(string name, bool success, string detail = "")
        {
            _steps.Add(new PendingSaveDrainStep(name, success, detail));
        }

        public IReadOnlyList<string> FormatLines()
        {
            var lines = new List<string>
            {
                "[DBSave] " + ServiceName + " 停服 drain 汇总: success=" + Success
                    + ", total=" + _steps.Count
                    + ", failed=" + FailedCount
            };

            foreach (var step in _steps.Where(step => !step.Success))
            {
                var detail = string.IsNullOrWhiteSpace(step.Detail) ? string.Empty : ", detail=" + step.Detail;
                lines.Add("[DBSave] " + ServiceName + " 停服 drain 失败: " + step.Name + detail);
            }

            return lines;
        }

        public void Log(Action<string> log)
        {
            log ??= _ => { };
            foreach (var line in FormatLines())
            {
                log(line);
            }
        }
    }

    public sealed class PendingSaveDrainStep
    {
        public PendingSaveDrainStep(string name, bool success, string detail)
        {
            Name = string.IsNullOrWhiteSpace(name) ? "<unnamed>" : name.Trim();
            Success = success;
            Detail = detail ?? string.Empty;
        }

        public string Name { get; }

        public bool Success { get; }

        public string Detail { get; }
    }
}
