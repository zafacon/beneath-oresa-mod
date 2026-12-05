using BeneathOresa.Modules;
using MelonLoader;

namespace BeneathOresa.Mod;

// Local command transport, executed on the Unity main thread.
internal sealed class CommandInbox
{
    private readonly string request, response;
    private readonly CanonicalCommandExecutor executor;
    internal CommandInbox(string directory, CanonicalCommandExecutor executor)
    {
        Directory.CreateDirectory(directory);
        request = Path.Combine(directory, "command.txt");
        response = Path.Combine(directory, "response.txt");
        this.executor = executor;
    }
    internal void Poll()
    {
        if (!File.Exists(request)) return;
        try
        {
            string command = File.ReadAllText(request);
            File.Delete(request);
            string result = executor.Execute(command);
            File.WriteAllText(response + ".tmp", result + Environment.NewLine);
            File.Move(response + ".tmp", response, true);
            MelonLogger.Msg($"[Oresa command] {result}");
        }
        catch (Exception ex) { MelonLogger.Warning($"Command inbox: {ex.Message}"); }
    }
}
