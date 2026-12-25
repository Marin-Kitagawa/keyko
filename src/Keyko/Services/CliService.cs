using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Keyko.Services;

/// <summary>
/// Single-instance CLI companion. The running app hosts a named pipe;
/// `Keyko.exe run Google | list | pause | resume | profile Work | version`
/// sends a command and prints the response.
/// </summary>
public static class CliService
{
    public const string PipeName = "Keyko.Cli";

    private static readonly string[] Verbs =
    {
        "run", "list", "pause", "resume", "toggle", "profile", "profiles", "version",
        "status", "stats", "enable", "disable", "add", "remove", "delete", "search",
        "export", "reload", "open", "show", "exit", "quit",
    };

    public const string HelpText =
        "Keyko CLI: list [filter] · run <name> · pause · resume · toggle · status · profile [name] · profiles · "
        + "stats [name] · enable <name> · disable <name> · add <name> | <type> | <target> [| <hotkey>] [| <abbrev>] · "
        + "remove <name> · search <query> · export <path> · reload · open · version · help";

    public static bool IsCliCommand(string[] args) =>
        args.Length > 0 && Verbs.Contains(args[0].ToLowerInvariant());

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int dwProcessId);

    /// <summary>
    /// WinExe apps have no console of their own: borrow the parent terminal so CLI output is visible,
    /// and bind stdout/stderr to the inherited (possibly redirected) handles.
    /// </summary>
    public static void AttachParentConsole()
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            if (!Console.IsOutputRedirected || !Console.IsErrorRedirected)
                AttachConsole(-1);
            try { Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true }); } catch { }
            try { Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true }); } catch { }
        }
        catch { /* no console to attach — redirected output still works */ }
    }

    /// <summary>CLI side: connect to the running instance, send command, print response.</summary>
    public static int RunClient(string[] args)
    {
        AttachParentConsole();
        var command = string.Join(' ', args);
        NamedPipeClientStream? pipe = null;
        try
        {
            pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
            pipe.Connect(3000);

            // keep the pipe open across both directions; the writer only sends the request line
            using (var writer = new StreamWriter(pipe, new System.Text.UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true })
                writer.WriteLine(command);

            // responses can span several lines (list, search, help) — read until the server closes the pipe
            string response;
            using (var reader = new StreamReader(pipe, System.Text.Encoding.UTF8, false, 1024, leaveOpen: true))
                response = reader.ReadToEnd().TrimEnd('\r', '\n');

            if (response.Length == 0)
            {
                Console.Error.WriteLine("Keyko didn't respond — try again.");
                return 1;
            }
            Console.Out.WriteLine(response.Replace("\n", Environment.NewLine));
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Keyko isn't reachable — is it running? (" + ex.Message + ")");
            return 1;
        }
        finally
        {
            try { pipe?.Dispose(); } catch { }
        }
    }

    /// <summary>Server side: hosted by the running app on a background thread.</summary>
    public static void StartServer(Func<string, string> handle)
    {
        var t = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(PipeName, PipeDirection.InOut);
                    server.WaitForConnection();
                    using var reader = new StreamReader(server);
                    using var writer = new StreamWriter(server) { AutoFlush = true };
                    var command = reader.ReadLine() ?? "";
                    var response = handle(command);
                    writer.WriteLine(response);
                }
                catch { /* keep serving */ }
            }
        })
        { IsBackground = true, Name = "Keyko.Cli" };
        t.Start();
    }
}
