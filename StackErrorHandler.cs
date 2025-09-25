using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace StackError;

public class StackErrorHandler
{
    private readonly string _path;
    private readonly string _fileName;
    private readonly int _exitCode;
    private readonly string _formatFile;
    public StackErrorHandler(string path, string fileName,string formatFile = "txt", int exitCode = 1)
    {
        _path = path;
        _fileName = fileName;
        _exitCode = exitCode;
        _formatFile = formatFile.TrimStart('.');
    }

    public void CreateFileError(Exception ex)
    {
        var localTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.Local);

        var data = new Dictionary<string, object>
        {
            ["Timestamp"] = localTime.ToString("dd.MM.yyyy HH:mm:ss"),
            ["Exception"] = ExtractException(ex),
            ["Environment"] = new Dictionary<string, object>
            {
                ["MachineName"] = Environment.MachineName,
                ["OSVersion"] = Environment.OSVersion.ToString(),
                ["ProcessId"] = Environment.ProcessId,
                ["User"] = Environment.UserName
            }
        };


        var option = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        var json = JsonSerializer.Serialize(data, option);
        var path = Path.Combine(_path, $"{_fileName}_Error_{DateTime.Now:yyyyMMdd_HHmmss}.{_formatFile}");

        File.WriteAllText(path, json);
        Environment.Exit(_exitCode);
    }

    private List<Dictionary<string, object>> ExtractFrames(Exception exception)
    {
        var stackTrace = new StackTrace(exception, true);
        var frames = new List<Dictionary<string, object>>();

        foreach (var frame in stackTrace.GetFrames() ?? [])
        {
            var method = frame.GetMethod();
            frames.Add(new Dictionary<string, object>
            {
                ["Method"] = method?.DeclaringType != null
                    ? $"{method.DeclaringType.FullName}.{method.Name}"
                    : method?.Name ?? "UnknownMethod",
                ["File"] = frame.GetFileName() ?? "UnknownFile",
                ["Line"] = frame.GetFileLineNumber(),
                ["Column"] = frame.GetFileColumnNumber()
            });
        }

        return frames;
    }

    private Dictionary<string, object> ExtractException(Exception exception)
        => new Dictionary<string, object>
        {
            ["Type"] = exception.GetType().FullName,
            ["Message"] = exception.Message,
            ["StackFrames"] = ExtractFrames(exception),
            ["StackTraceRaw"] = exception.StackTrace,
            ["InnerException"] = exception.InnerException != null
                                ? ExtractException(exception.InnerException)
                                : null
        };

}
