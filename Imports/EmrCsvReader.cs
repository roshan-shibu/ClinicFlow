using System.Globalization;
using Microsoft.VisualBasic.FileIO;

namespace ClinicFlow.Imports;

public sealed record EncounterRow(string EncounterReference, string ClientReference,
    DateOnly ServiceDate, string ServiceCode, int Quantity);

public static class EmrCsvReader
{
    private static readonly string[] Header =
        ["EncounterReference", "ClientReference", "ServiceDate", "ServiceCode", "Quantity"];

    public static IReadOnlyList<EncounterRow> Read(TextReader input)
    {
        using var parser = new TextFieldParser(input);
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = true;

        var encounters = new List<EncounterRow>();
        var references = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (parser.ReadFields() is not { } header || !header.SequenceEqual(Header))
                throw new FormatException($"Expected CSV header: {string.Join(",", Header)}");

            while (!parser.EndOfData)
            {
                var line = parser.LineNumber;
                var fields = parser.ReadFields();
                if (fields is null || fields.Length != Header.Length)
                    throw new FormatException($"Line {line}: expected five columns.");

                foreach (var index in new[] { 0, 1, 3 })
                {
                    if (string.IsNullOrWhiteSpace(fields[index]) || fields[index].Length > 32)
                        throw new FormatException($"Line {line}: {Header[index]} must contain 1 to 32 characters.");
                }

                if (!DateOnly.TryParseExact(fields[2], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var date))
                    throw new FormatException($"Line {line}: use a valid date in yyyy-MM-dd format.");

                if (!int.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture,
                        out var quantity) || quantity is < 1 or > 10000)
                    throw new FormatException($"Line {line}: quantity must be a whole number from 1 to 10000.");

                if (!references.Add(fields[0]))
                    throw new FormatException($"Line {line}: duplicate encounter reference.");

                encounters.Add(new EncounterRow(fields[0], fields[1], date,
                    fields[3].ToUpperInvariant(), quantity));
            }
        }
        catch (MalformedLineException ex)
        {
            throw new FormatException($"Line {ex.LineNumber}: invalid CSV quoting.", ex);
        }

        if (encounters.Count == 0)
            throw new FormatException("The CSV must contain at least one encounter.");

        return encounters;
    }
}
