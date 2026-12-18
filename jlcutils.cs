using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using TakeCommand.Plugin;
using CSScriptLibrary;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;

public class jlcUtils : ITCCPlugin
{

    private static readonly string[] _tmpSlots = new string[10];

    private static readonly TCCPluginInfo _info = new TCCPluginInfo
    {
        Name = "jlcUtils",
        Author = "Joe Caverly",
        Email = "jlcaverly@pm.me",
        WWW = "https://github.com/JoeC4281",
        Description = "Demonstrates calling TCC commands from .NET",
        Functions = "CSTEST,COMPWITH,CSX,DIRCOUNT,ES2PICK,ESDBF,TMPSTORE,UNSAFE,UNSAFE2,WINDOWLIST,@CSTEST,@TCCEVAL,@TMPREAD,",
        Major = 2026,
        Minor = 12,
        Build = 17
    };

    public TCCPluginInfo GetPluginInfo() => _info;
    public bool Initialize() => true;
    public bool Shutdown(bool end) => true;

    // Usage: TMPSTORE 0 command-to-run
    // Captures the command's output into slot 0.
    public int TMPSTORE(StringBuilder args)
    {
        string input = args.ToString().Trim();

        int separator = input.IndexOf(' ');
        if (separator < 1)
        {
            Console.Error.WriteLine("Usage: TMPSTORE 0 command-to-run");
            return 1;
        }

        string slotText = input.Substring(0, separator);
        string command = input.Substring(separator + 1).Trim();

        if (!int.TryParse(slotText, out int slot) ||
            slot < 0 || slot >= _tmpSlots.Length)
        {
            Console.Error.WriteLine("TMPSTORE: slot must be 0 through 9");
            return 1;
        }

        if (command.Length == 0)
        {
            Console.Error.WriteLine("TMPSTORE: missing command");
            return 1;
        }

        try
        {
            _tmpSlots[slot] = TakeCommand.PluginHost.InvokeCommand(command);
            return 0;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine("TMPSTORE: " + ex.Message);
            return 1;
        }
    }

    // Usage: %@TMPREAD[0]
    public int f_TMPREAD(StringBuilder args)
    {
        string slotText = args.ToString().Trim();

        if (!int.TryParse(slotText, out int slot) ||
            slot < 0 || slot >= _tmpSlots.Length)
        {
            args.Clear();
            return 1;
        }

        args.Clear();
        args.Append(_tmpSlots[slot] ?? "");
        return 0;
    }

    public int COMPWITH(StringBuilder args)
    {
#if NET48
        NativeStdout.WriteLine("Compiled for .NET Framework 4.8");
#elif NET11_0
    		NativeStdout.WriteLine("Compiled for .NET 11");
#else
        	NativeStdout.WriteLine("Compiled for an unknown target framework");
#endif
        string runtime = RuntimeInformation.FrameworkDescription;
        NativeStdout.WriteLine(runtime);
        return 0;
    }

    // ES2PICK: Invokes the Everything search engine to find files matching a pattern.
    public int ES2PICK(StringBuilder args)
    {
        string mask = args.ToString().Trim();

        if (string.IsNullOrEmpty(mask))
        {
            Console.Error.WriteLine("Usage: ES2PICK file-mask");
            return 1;
        }

        try
        {
            string escapedMask = mask.Replace("\"", "\"\"");
            string output = TakeCommand.PluginHost.InvokeCommand(
                "everything /f \"" + escapedMask + "\"");

            string[] paths = output.Split(
                new[] { "\r\n", "\n", "\r" },
                StringSplitOptions.RemoveEmptyEntries);

            foreach (string path in paths)
            {
                try
                {
                    string date = File.GetLastWriteTime(path).ToString("yyyy-MM-dd");

                    NativeStdout.WriteLine(date + " " + path);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(
                        "ES2PICK: Cannot get date for \"" + path + "\": " + ex.Message);
                }
            }

            return 0;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine("ES2PICK: " + ex.Message);
            return 1;
        }
    }

    // Lists titled top-level windows as CSV.
    // Add "all" to include windows with empty titles.
    public int WINDOWLIST(StringBuilder args)
    {
        string option = args.ToString().Trim();

        if (option.Length > 0 &&
            !string.Equals(option, "all", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Usage: WINDOWLIST [all]");
            return 1;
        }

        bool includeUntitled =
            string.Equals(option, "all", StringComparison.OrdinalIgnoreCase);

        var rows = new List<string[]>();

        try
        {
            bool completed = EnumWindows(
                delegate (IntPtr hWnd, IntPtr lParam)
                {
                    var title = new StringBuilder(1024);
                    GetWindowText(hWnd, title, title.Capacity);
                    string windowTitle = title.ToString();

                    if (!includeUntitled && string.IsNullOrEmpty(windowTitle))
                        return true;

                    uint processId;
                    uint threadId =
                        GetWindowThreadProcessId(hWnd, out processId);

                    rows.Add(new[]
                    {
                        hWnd.ToInt64().ToString(),
                        processId.ToString(),
                        threadId.ToString(),
                        GetProcessName(processId),
                        windowTitle
                    });

                    return true;
                },
                IntPtr.Zero);

            if (!completed)
                return 1;

            foreach (string[] fields in rows)
            {
                NativeStdout.WriteLine(string.Format(
                    "{0},{1},{2},{3},{4}",
                    fields[0],
                    fields[1],
                    fields[2],
                    Csv(fields[3]),
                    Csv(fields[4])));
            }

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("WINDOWLIST: " + ex.Message);
            return 1;
        }
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(
        EnumWindowsProc callback,
        IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowText(
        IntPtr hWnd,
        StringBuilder text,
        int maxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(
        IntPtr hWnd,
        out uint processId);

    private static string GetProcessName(uint processId)
    {
        try
        {
            using (Process process = Process.GetProcessById((int)processId))
                return process.ProcessName;
        }
        catch
        {
            // The process may exit or be inaccessible during enumeration.
            return "";
        }
    }

    private static string Csv(string value)
    {
        if (value == null)
            value = "";

        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            return "\"" + value.Replace("\"", "\"\"") + "\"";

        return value;
    }


    // Test of es.exe
    // 2026/12/06
    public int ESDBF(StringBuilder args)
    {
        string path = args.ToString().Trim();

        if (string.IsNullOrEmpty(path))
            path = ".";

        try
        {
            string output =
                TakeCommand.PluginHost.InvokeCommand("everything /f *.dbf");

            NativeStdout.WriteLine((string)output);

            return 0;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine("ESDBF: " + ex.Message);
            return 1;
        }
    }

    // Counts entries returned by TCC's "dir /b" command.
    public int DIRCOUNT(StringBuilder args)
    {
        string path = args.ToString().Trim();

        if (string.IsNullOrEmpty(path))
            path = ".";

        try
        {
            string output =
                TakeCommand.PluginHost.InvokeCommand("dir /b \"" + path + "\"");

            int count = output.Split(
                new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries).Length;

            Console.WriteLine(count + " file(s) in " + path);
            return 0;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine("DIRCOUNT: " + ex.Message);
            return 1;
        }
    }

    public int CSTEST(StringBuilder args)
    {
        try
        {
            CSScript.EvaluatorConfig.Engine = EvaluatorEngine.CodeDom;

            dynamic script = CSScript.Evaluator.LoadCode(
                "using System;\n" +
                "public class Script {\n" +
                " public string Hello() { return \"Hello from script\"; }\n" +
                "}");

            NativeStdout.WriteLine((string)script.Hello());
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("CSTEST error: " + ex.Message);
            Console.Error.WriteLine("Stack trace:\n" + ex.StackTrace);

            if (ex.InnerException != null)
            {
                Console.Error.WriteLine("Inner: " + ex.InnerException.Message);
                Console.Error.WriteLine(
                    "Inner stack trace:\n" + ex.InnerException.StackTrace);
            }

            return 1;
        }
    }

    public int f_CSTEST(StringBuilder args)
    {
        try
        {
            CSScript.EvaluatorConfig.Engine = EvaluatorEngine.CodeDom;

            dynamic script = CSScript.Evaluator.LoadCode(
                "public class Script {\n" +
                " public string Hello() { return \"Hello from script\"; }\n" +
                "}");

            args.Clear();
            args.Append((string)script.Hello());
            return 0;
        }
        catch (Exception ex)
        {
            args.Clear();
            args.Append("CSTEST error: " + ex.Message);
            return 1;
        }
    }

    // Runs a .csx file in-process through Roslyn.
    // Usage: CSX script.csx [arguments...]
    public int CSX(StringBuilder args)
    {
        try
        {
            string commandLine = args.ToString().Trim();

            if (string.IsNullOrWhiteSpace(commandLine))
            {
                Console.Error.WriteLine("Usage: CSX script.csx [arguments...]");
                return 1;
            }

            // Simple parsing: quoted paths and arguments containing spaces
            // are not supported by this split.
            string[] tokens = commandLine.Split(
                new[] { ' ' },
                StringSplitOptions.RemoveEmptyEntries);

            string scriptFile = tokens[0];
            string[] scriptArgs = tokens.Length > 1
                ? tokens.Skip(1).ToArray()
                : new string[0];

            if (!File.Exists(scriptFile))
            {
                Console.Error.WriteLine("CSX: File not found: " + scriptFile);
                return 1;
            }

            string code = File.ReadAllText(scriptFile);
            // Added 2026-12-05
            // This allows .csx files created for use with DotNet-Script.exe
            //   to be executed by CSX un-changed.
            code = code.Replace("Args.Count", "Args.Length");

            string argsDeclaration =
                "string[] Args = new string[] { " +
                string.Join(", ", scriptArgs.Select(CSharpStringLiteral)) +
                " };" + Environment.NewLine;

            string scriptCode = InsertAfterLeadingUsings(code, argsDeclaration);

            string systemCorePath = typeof(Enumerable).Assembly.Location;
            if (string.IsNullOrEmpty(systemCorePath) ||
                !File.Exists(systemCorePath))
            {
                Console.Error.WriteLine(
                    "CSX: Cannot locate the .NET Framework assembly containing System.Linq.");
                return 1;
            }

            var options = ScriptOptions.Default
                .WithReferences(
                    MetadataReference.CreateFromFile(systemCorePath))
                .WithImports(
                    "System",
                    "System.IO",
                    "System.Linq",
                    "System.Collections.Generic");

            ScriptState<object> state = CSharpScript.RunAsync(
                    scriptCode,
                    options)
                .GetAwaiter()
                .GetResult();

            if (state.ReturnValue != null)
            {
                NativeStdout.WriteLine(state.ReturnValue.ToString());
            }

            return 0;
        }
        catch (CompilationErrorException ex)
        {
            Console.Error.WriteLine("CSX compilation error:");

            foreach (var diagnostic in ex.Diagnostics)
                Console.Error.WriteLine(diagnostic.ToString());

            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("CSX error: " + ex.Message);
            Console.Error.WriteLine("Stack trace:\n" + ex.StackTrace);

            if (ex.InnerException != null)
            {
                Console.Error.WriteLine("Inner: " + ex.InnerException.Message);
                Console.Error.WriteLine(
                    "Inner stack trace:\n" + ex.InnerException.StackTrace);
            }

            return 1;
        }
    }

    // Inserts the generated Args declaration after consecutive leading
    // using-directive lines, keeping those directives at the beginning.
    private static string InsertAfterLeadingUsings(
        string code,
        string declaration)
    {
        using (var reader = new StringReader(code))
        {
            var leadingLines = new StringBuilder();
            string line;
            bool foundUsing = false;

            while ((line = reader.ReadLine()) != null)
            {
                string trimmed = line.Trim();

                if (trimmed.StartsWith("using ", StringComparison.Ordinal) &&
                    trimmed.EndsWith(";", StringComparison.Ordinal))
                {
                    leadingLines.AppendLine(line);
                    foundUsing = true;
                    continue;
                }

                if (foundUsing && string.IsNullOrWhiteSpace(trimmed))
                {
                    leadingLines.AppendLine(line);
                    continue;
                }

                var remainder = new StringBuilder();
                remainder.AppendLine(line);

                while ((line = reader.ReadLine()) != null)
                    remainder.AppendLine(line);

                return leadingLines.ToString() +
                       declaration +
                       remainder.ToString();
            }

            return leadingLines.ToString() + declaration;
        }
    }

    private static string CSharpStringLiteral(string value)
    {
        if (value == null)
            return "null";

        return "\"" + value
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n")
            .Replace("\t", "\\t") + "\"";
    }


    // Variable function: %@TCCEVAL[command]
    // Returns the captured output of a TCC command.
    public int f_TCCEVAL(StringBuilder args)
    {
        string command = args.ToString().Trim();

        if (string.IsNullOrEmpty(command))
            return 1;

        try
        {
            string result = TakeCommand.PluginHost.InvokeCommand(command);
            args.Clear();
            args.Append(result.TrimEnd('\r', '\n'));
            return 0;
        }
        catch (InvalidOperationException)
        {
            args.Clear();
            return 1;
        }
    }

    public unsafe int UNSAFE(StringBuilder args)
    {
        int number = 42;
        int* ptr = &number;

        NativeStdout.WriteLine("Value: " + number);
        NativeStdout.WriteLine("Address: " + (long)ptr);
        NativeStdout.WriteLine("Value via pointer: " + *ptr);

        *ptr = 100;
        NativeStdout.WriteLine("New value: " + number);

        return 1;
    }

#if NETSTANDARD2_0
    public unsafe int UNSAFE2(StringBuilder args)
    {
        int number = 42;
        int* ptr = &number;

        Console.WriteLine("Value: " + number);
        Console.WriteLine("Address: " + (nint)ptr);

        unsafe
        {
            Console.WriteLine("Value via pointer: " + *ptr);

            *ptr = 100;
        }

        Console.WriteLine("New value: " + number);
        return 1;
    }
#endif

    internal static class NativeStdout
    {
        private const int STD_OUTPUT_HANDLE = -11;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool WriteFile(
            IntPtr hFile,
            byte[] buffer,
            uint bytesToWrite,
            out uint bytesWritten,
            IntPtr overlapped);

        public static void WriteLine(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text + "\r\n");
            IntPtr stdout = GetStdHandle(STD_OUTPUT_HANDLE);

            if (stdout == IntPtr.Zero || stdout == new IntPtr(-1))
            {
                throw new InvalidOperationException(
                    "Standard output handle is unavailable.");
            }

            uint written;

            if (!WriteFile(
                    stdout,
                    bytes,
                    (uint)bytes.Length,
                    out written,
                    IntPtr.Zero) ||
                written != bytes.Length)
            {
                throw new System.ComponentModel.Win32Exception(
                    Marshal.GetLastWin32Error());
            }
        }
    }
}
