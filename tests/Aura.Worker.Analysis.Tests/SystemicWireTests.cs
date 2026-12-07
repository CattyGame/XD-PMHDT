using System.Text.Json;
using Aura.Worker.Analysis.Services;
using Xunit;

namespace Aura.Worker.Analysis.Tests;

public sealed class SystemicWireTests
{
    [Fact]
    public void Research_extension_survives_worker_deserialization_and_persistence_serialization()
    {
        const string json = """{"research":{"systemic":{"status":"AVAILABLE","findings":[{"label":"stroke_history","score":null,"threshold":null,"status":"INSUFFICIENT_EVIDENCE"}]}}}""";
        var response = JsonSerializer.Deserialize<AiAnalyzeResponse>(json)!;
        Assert.NotNull(response.Research!.Systemic);
        var stored = JsonSerializer.SerializeToElement(new { research = response.Research });
        var finding = stored.GetProperty("research").GetProperty("systemic").GetProperty("findings")[0];
        Assert.Equal(JsonValueKind.Null, finding.GetProperty("score").ValueKind);
        Assert.Equal("INSUFFICIENT_EVIDENCE", finding.GetProperty("status").GetString());
    }
}
