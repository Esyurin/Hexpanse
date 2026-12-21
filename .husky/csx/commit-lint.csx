// Checks commit messages against Conventional Commits 1.0.0
// (https://www.conventionalcommits.org/ko/v1.0.0/) with extra Unity types.

// Husky's script runner does not reference System.Linq, so this script uses plain loops.
using System.Text.RegularExpressions;

private static readonly string[] s_standardTypes =
{
    "feat", "fix", "docs", "style", "refactor", "perf", "test", "build", "ci", "chore", "revert",
};

private static readonly string[] s_unityTypes =
{
    // 00_Scenes
    "scene",
    // 02_Prefabs
    "prefab",
    // 03_Art: textures, models, materials, shaders
    "art",
    // 04_Animations
    "anim",
    // 05_VFX
    "vfx",
    // 06_Audio
    "audio",
    // 07_UI
    "ui",
    // 08_Data: ScriptableObjects, tables
    "data",
    // 09_Settings, ProjectSettings
    "settings",
};

// Messages created by git itself are allowed as is.
private static readonly Regex s_gitGeneratedPattern = new Regex(@"^(Merge |Revert ""|fixup! |squash! |amend! )");

// Scissors line written by "git commit -v"; everything below it is ignored.
private const string ScissorsLine = "# ------------------------ >8 ------------------------";

private static void PrintError(string error, string header)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("Invalid commit message.");
    Console.ResetColor();
    Console.WriteLine($"  > {header}");
    Console.WriteLine($"  {error}");
    Console.WriteLine();
    Console.WriteLine("Format: <type>[(scope)][!]: <description>");
    Console.WriteLine($"Standard types: {string.Join(", ", s_standardTypes)}");
    Console.WriteLine($"Unity types:    {string.Join(", ", s_unityTypes)}");
    Console.WriteLine("Example: feat(player): add dash ability");
}

List<string> lines = new List<string>();
foreach (string line in File.ReadAllLines(Args[0]))
{
    if (line == ScissorsLine)
    {
        break;
    }

    if (!line.StartsWith("#"))
    {
        lines.Add(line.TrimEnd());
    }
}

while (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
{
    lines.RemoveAt(lines.Count - 1);
}

if (lines.Count == 0)
{
    PrintError("The message is empty.", string.Empty);
    return 1;
}

string header = lines[0];
if (s_gitGeneratedPattern.IsMatch(header))
{
    return 0;
}

// Types are not case-sensitive (spec rule 15).
string types = $"{string.Join("|", s_standardTypes)}|{string.Join("|", s_unityTypes)}";
Regex headerPattern = new Regex(
    $@"^(?:{types})(?:\([^()\s][^()]*\))?!?: \S.*$",
    RegexOptions.IgnoreCase);

if (!headerPattern.IsMatch(header))
{
    PrintError("The header does not match the format below.", header);
    return 1;
}

// The body must start after one blank line (spec rule 6).
if (lines.Count > 1 && lines[1].Length != 0)
{
    PrintError("Leave a blank line between the header and the body.", header);
    return 1;
}

// BREAKING CHANGE footers must be uppercase (spec rules 12 and 16).
Regex breakingFooterPattern = new Regex(@"^breaking[ -]change: ", RegexOptions.IgnoreCase);
for (int i = 1; i < lines.Count; i++)
{
    string line = lines[i];
    if (breakingFooterPattern.IsMatch(line) && !line.StartsWith("BREAKING CHANGE: ") && !line.StartsWith("BREAKING-CHANGE: "))
    {
        PrintError("Write the footer token as \"BREAKING CHANGE\" in uppercase.", header);
        return 1;
    }
}

return 0;
