using System.Diagnostics;

namespace HandMouse.Core.Service;

/// <summary>
/// Starts the real service process with <c>--port N --exit-on-stdin-eof</c> and keeps its stdin
/// open: when this app ends for any reason, the pipe closes and the service exits (ADR 0020).
/// The service's stderr is kept in memory (last lines) and appended to a log file; it never
/// contains camera frames.
/// </summary>
public sealed class ProcessServiceLauncher(ServiceCommand command, string? logFile = null) : IServiceLauncher
{
    public IServiceProcess Start(int port)
    {
        var info = new ProcessStartInfo(command.FileName)
        {
            WorkingDirectory = command.WorkingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in command.Arguments)
            info.ArgumentList.Add(arg);
        info.ArgumentList.Add("--port");
        info.ArgumentList.Add(port.ToString(System.Globalization.CultureInfo.InvariantCulture));
        info.ArgumentList.Add("--exit-on-stdin-eof");

        var process = Process.Start(info)
            ?? throw new InvalidOperationException($"cannot start {command.FileName}");
        return new RunningProcess(process, logFile);
    }

    private sealed class RunningProcess : IServiceProcess
    {
        private const int KeepLines = 50;
        private readonly Process _process;
        private readonly Queue<string> _recent = new();
        private readonly StreamWriter? _log;
        private readonly TaskCompletionSource _exited = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public RunningProcess(Process process, string? logFile)
        {
            _process = process;
            if (logFile is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(logFile)!);
                _log = new StreamWriter(logFile, append: true) { AutoFlush = true };
                _log.WriteLine($"--- {DateTime.Now:yyyy-MM-dd HH:mm:ss} service started, pid {process.Id}");
            }

            process.EnableRaisingEvents = true;
            process.Exited += (_, _) => _exited.TrySetResult();
            if (process.HasExited)
                _exited.TrySetResult();
            process.ErrorDataReceived += (_, e) => OnLine(e.Data);
            process.OutputDataReceived += (_, e) => OnLine(e.Data);
            process.BeginErrorReadLine();
            process.BeginOutputReadLine();
        }

        public Task Exited => _exited.Task;

        public IReadOnlyList<string> RecentOutput
        {
            get
            {
                lock (_recent)
                    return _recent.ToList();
            }
        }

        private void OnLine(string? line)
        {
            if (line is null)
                return;
            lock (_recent)
            {
                _recent.Enqueue(line);
                while (_recent.Count > KeepLines)
                    _recent.Dequeue();
                _log?.WriteLine(line);
            }
        }

        public void Dispose()
        {
            try
            {
                _process.StandardInput.Close(); // the service exits by itself (ADR 0020)
                if (!_process.WaitForExit(3000))
                    _process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // already exited
            }

            lock (_recent)
                _log?.Dispose();
            _process.Dispose();
        }
    }
}
