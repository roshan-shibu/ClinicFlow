using ClinicFlow.Imports;
using Xunit;

namespace ClinicFlow.Tests;

public class EmrCsvReaderTests
{
    private const string Header = "EncounterReference,ClientReference,ServiceDate,ServiceCode,Quantity";

    [Fact]
    public void Read_ParsesQuotedFieldsAndNormalizesServiceCode()
    {
        using var input = new StringReader(
            $"{Header}\nENC-DEMO-010,\"CLIENT, DEMO-010\",2026-12-06,consult-001,2");

        var rows = EmrCsvReader.Read(input);

        var row = Assert.Single(rows);
        Assert.Equal("ENC-DEMO-010", row.EncounterReference);
        Assert.Equal("CLIENT, DEMO-010", row.ClientReference);
        Assert.Equal(new DateOnly(2026, 12, 6), row.ServiceDate);
        Assert.Equal("CONSULT-001", row.ServiceCode);
        Assert.Equal(2, row.Quantity);
    }

    [Fact]
    public void Read_RejectsDuplicateEncounterReferencesWithoutCaseSensitivity()
    {
        using var input = new StringReader(
            $"{Header}\nENC-DEMO-010,CLIENT-DEMO-010,2026-12-06,CONSULT-001,1\nenc-demo-010,CLIENT-DEMO-011,2026-12-06,LAB-001,1");

        var exception = Assert.Throws<FormatException>(() => EmrCsvReader.Read(input));

        Assert.Contains("duplicate encounter reference", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("not-a-date", "1", "valid date")]
    [InlineData("2026-12-06", "0", "quantity must be")]
    public void Read_RejectsInvalidDateOrQuantity(string date, string quantity, string expectedMessage)
    {
        using var input = new StringReader(
            $"{Header}\nENC-DEMO-010,CLIENT-DEMO-010,{date},CONSULT-001,{quantity}");

        var exception = Assert.Throws<FormatException>(() => EmrCsvReader.Read(input));

        Assert.Contains(expectedMessage, exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Read_RejectsHeaderWithoutEncounterRows()
    {
        using var input = new StringReader(Header);

        var exception = Assert.Throws<FormatException>(() => EmrCsvReader.Read(input));

        Assert.Contains("at least one encounter", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
