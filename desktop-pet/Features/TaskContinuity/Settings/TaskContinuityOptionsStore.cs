using System;
using System.IO;
using System.Text.Json;

namespace DesktopPet.TaskContinuity;

internal sealed class TaskContinuityOptionsStore
{
    private readonly string _path;
    private sealed record Options(bool Enabled = false, bool ScreenTasksEnabled = false);

    internal TaskContinuityOptionsStore(string? path = null)
    {
        _path = Path.GetFullPath(path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AIPet", "task-continuity-settings.json"));
    }

    internal bool Load() => Read().Enabled;
    internal bool LoadScreenTasks() => Read().ScreenTasksEnabled;

    private Options Read()
    {
        try
        {
            using var stream = File.OpenRead(_path);
            if (stream.Length is < 2 or > 1024) return new();
            return JsonSerializer.Deserialize<Options>(stream) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        { return new(); }
    }

    internal void Save(bool enabled) => Write(Read() with { Enabled = enabled });
    internal void SaveScreenTasks(bool enabled) => Write(Read() with { ScreenTasksEnabled = enabled });

    private void Write(Options options)
    {
        string directory = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, ".continuity-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, options);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, _path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
