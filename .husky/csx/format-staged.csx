// Runs dotnet format on the staged scripts using the solution Unity generated.
// Unity names the .sln after the project folder, so it is found at run time
// instead of being written in task-runner.json.

// Husky's script runner does not reference System.Linq, so this script uses plain loops.
using System.Diagnostics;

// On Windows, "*.sln" also matches ".slnx", so the extension is checked exactly.
List<string> solutions = new List<string>();
foreach (string path in Directory.GetFiles(".", "*.sln"))
{
    if (Path.GetExtension(path) == ".sln")
    {
        solutions.Add(path);
    }
}

if (solutions.Count != 1)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Expected one .sln file in the project root, found {solutions.Count}.");
    Console.ResetColor();
    Console.WriteLine("Open the project in Unity once to generate it (Preferences > External Tools > Regenerate project files).");
    return 1;
}

if (Args.Count == 0)
{
    return 0;
}

ProcessStartInfo startInfo = new ProcessStartInfo("dotnet") { UseShellExecute = false };
foreach (string arg in new[] { "format", solutions[0], "--verify-no-changes", "--severity", "warn", "--include" })
{
    startInfo.ArgumentList.Add(arg);
}

foreach (string file in Args)
{
    startInfo.ArgumentList.Add(file);
}

// A top-level "using" declaration does not compile in Husky scripts.
Process process = Process.Start(startInfo);
process.WaitForExit();
return process.ExitCode;
