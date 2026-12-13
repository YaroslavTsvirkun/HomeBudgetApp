// Перевіряє нижні межі покриття рядків за об'єднаним звітом Cobertura, який створює dotnet test --coverage.
// Запуск: dotnet run scripts/check-coverage.cs -- <TestResults> HomeBudget.Domain=80 HomeBudget.Application=70
using System.Globalization;
using System.Xml.Linq;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: check-coverage <results-directory> <Assembly=percent>...");
    return 2;
}

var report = Directory.EnumerateFiles(Path.Combine(args[0], "merged"), "*.cobertura.xml")
    .OrderByDescending(File.GetLastWriteTimeUtc)
    .FirstOrDefault();
if (report is null)
{
    Console.Error.WriteLine($"No merged Cobertura report under {args[0]}/merged.");
    return 2;
}

var packages = XDocument.Load(report).Descendants("package")
    .ToDictionary(
        p => (string)p.Attribute("name")!,
        p => double.Parse((string)p.Attribute("line-rate")!, CultureInfo.InvariantCulture) * 100);

foreach (var package in packages.OrderBy(p => p.Key, StringComparer.Ordinal))
{
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{package.Key}: {package.Value:F1}% of lines"));
}

var failures = args.Skip(1)
    .Select(rule => rule.Split('='))
    .Where(rule => !packages.TryGetValue(rule[0], out var actual) || actual < double.Parse(rule[1], CultureInfo.InvariantCulture))
    .Select(rule => $"{rule[0]} is below the required {rule[1]}% line coverage.")
    .ToList();

failures.ForEach(Console.Error.WriteLine);
return failures.Count == 0 ? 0 : 1;
