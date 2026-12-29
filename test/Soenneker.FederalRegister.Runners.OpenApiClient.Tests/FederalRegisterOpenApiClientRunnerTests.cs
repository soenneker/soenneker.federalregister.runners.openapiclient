using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Soenneker.FederalRegister.Runners.OpenApiClient.Utils;

namespace Soenneker.FederalRegister.Runners.OpenApiClient.Tests;

public sealed class FederalRegisterOpenApiClientRunnerTests
{
    [Test]
    public async Task ProvidesTypedJsonAndDownloadableCsv()
    {
        JsonObject document = FederalRegisterSpecification.Parse("""
            {"components":{"schemas":{}},"paths":{"/documents.{format}":{
              "get":{"parameters":[{"in":"path","name":"format"}],"responses":{"200":{"description":"OK"}}}
            }}}
            """);
        JsonNode paths = document["paths"]!;
        JsonNode json = paths["/documents.json"]!["get"]!["responses"]!["200"]!["content"]!;
        JsonNode csv = paths["/documents.csv"]!["get"]!["responses"]!["200"]!["content"]!;
        await Assert.That(json["application/json"]!["schema"]!["$ref"]!.GetValue<string>()).IsEqualTo("#/components/schemas/DocumentPage");
        await Assert.That(csv["text/csv"]!["schema"]!["format"]!.GetValue<string>()).IsEqualTo("binary");
    }
}
