using System.Diagnostics;

namespace P666;

public sealed class Report
{
    public const int Threads = 4;
    public static readonly ParallelOptions PO = new() { MaxDegreeOfParallelism = Threads };
    public readonly List<Dictionary<string, object>> Checks = new();
    public readonly Dictionary<string, object> Tables = new();
    public readonly Dictionary<string, object> SummaryTables = new();
    public readonly Stopwatch Clock = Stopwatch.StartNew();
    public void Check(string id, bool passed, string detail)
    {
        Checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["passed"] = passed, ["detail"] = detail });
        Console.WriteLine($"[{(passed ? "PASS" : "FAIL")}] {id} ({Clock.Elapsed.TotalSeconds:F1}s): {detail}");
    }
    public void Table(string name, object value, bool summary = false) { Tables[name] = value; if (summary) SummaryTables[name] = value; }
}
