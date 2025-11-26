namespace ContentValidator;

public static class Cli
{
    // Usage: content-validator [title-data folder] [--allow-unknown-types]
    public static int Main(string[] args)
    {
        var root = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "backend/title-data";
        var options = new ValidatorOptions(AllowUnknownTypes: args.Contains("--allow-unknown-types"));

        var report = TitleDataValidator.Validate(root, options);

        foreach (var warning in report.Warnings)
            Console.WriteLine($"WARN  {warning}");
        foreach (var error in report.Errors)
            Console.WriteLine($"ERROR {error}");

        Console.WriteLine(report.IsValid
            ? $"OK: {Path.GetFullPath(root)} ({report.Warnings.Count} warning(s))"
            : $"FAILED: {report.Errors.Count} error(s)");
        return report.IsValid ? 0 : 1;
    }
}
