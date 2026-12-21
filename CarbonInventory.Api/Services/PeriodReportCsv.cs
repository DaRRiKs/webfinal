using System.Text;
using CarbonInventory.Api.Dtos;

namespace CarbonInventory.Api.Services;

public static class PeriodReportCsv
{
    public static byte[] Encode(PeriodReport report)
    {
        var csv = new StringBuilder("\uFEFFperiod,status,group,label,tonnes_co2e,share_percent,record_count\r\n");
        var prefix = FormattableString.Invariant($"{report.PeriodCode},{report.Status},");

        csv.Append(prefix).Append(FormattableString.Invariant($"total,,{report.TotalTonnes},,{report.RecordCount}\r\n"));

        foreach (var row in report.ByScope)
        {
            csv.Append(prefix).Append(FormattableString.Invariant($"scope,{row.Scope},{row.Tonnes},{row.SharePercent},\r\n"));
        }

        foreach (var row in report.ByFacility)
        {
            csv.Append(prefix).Append(FormattableString.Invariant($"facility,{EscapeLabel(row.Facility)},{row.Tonnes},{row.SharePercent},\r\n"));
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private static string EscapeLabel(string label)
    {
        var first = label.TrimStart().FirstOrDefault();
        if (first is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠' ||
            label.FirstOrDefault() is '\t' or '\r' or '\n')
        {
            label = "'" + label;
        }

        return $"\"{label.Replace("\"", "\"\"")}\"";
    }
}
