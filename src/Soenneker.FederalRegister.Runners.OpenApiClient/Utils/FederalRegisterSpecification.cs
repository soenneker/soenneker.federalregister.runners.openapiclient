using System;
using System.Linq;
using System.Text.Json.Nodes;

namespace Soenneker.FederalRegister.Runners.OpenApiClient.Utils;

internal static class FederalRegisterSpecification
{
    public static JsonObject Parse(string source)
    {
        JsonObject document = JsonNode.Parse(source)!.AsObject();
        document["servers"] = new JsonArray(new JsonObject { ["url"] = "https://www.federalregister.gov/api/v1" });
        JsonObject models = document["components"]!["schemas"]!.AsObject();
        foreach (var entry in JsonNode.Parse(Schemas)!.AsObject())
            models.TryAdd(entry.Key, entry.Value!.DeepClone());

        JsonObject paths = document["paths"]!.AsObject();
        foreach (var pair in paths.ToArray())
        {
            string path = pair.Key;
            JsonObject item = pair.Value!.AsObject();
            JsonArray parameters = item["get"]!["parameters"]?.AsArray() ?? new JsonArray();
            // The provider uses the agency filter array as a single slug in this route.
            foreach (JsonNode? p in parameters)
            {
                if (p!["name"]!.GetValue<string>() == "slug")
                    p["schema"] = new JsonObject { ["type"] = "string" };
            }

            if (!path.EndsWith(".{format}", StringComparison.Ordinal))
            {
                AddResponse(item, path, false);
                continue;
            }

            // JSON responses have typed models while CSV downloads remain streams.
            paths.Remove(path);
            JsonNode format = parameters.Single(p => p!["name"]!.GetValue<string>() == "format")!;
            parameters.Remove(format);
            if (path.Contains("{document_numbers}", StringComparison.Ordinal))
            {
                JsonNode numbers = parameters.Single(p => p!["name"]!.GetValue<string>() == "document_numbers")!;
                numbers["schema"] = new JsonObject { ["type"] = "string" };
                numbers["description"] = "Comma-separated document numbers.";
            }

            foreach (string extension in path.StartsWith("/issues/", StringComparison.Ordinal) ? new[] { "json" } : new[] { "json", "csv" })
            {
                JsonObject copy = item.DeepClone().AsObject();
                copy["get"]!.AsObject().Remove("operationId");
                AddResponse(copy, path, extension == "csv");
                paths.Add(path.Replace("{format}", extension, StringComparison.Ordinal), copy);
            }
        }
        return document;
    }

    private static void AddResponse(JsonObject item, string path, bool csv)
    {
        JsonNode response = item["get"]!["responses"]!["200"]!;
        if (response["content"] != null)
            return;
        if (csv)
        {
            response["content"] = JsonNode.Parse("""{"text/csv":{"schema":{"type":"string","format":"binary"}}}""");
            return;
        }

        string? model = path switch
        {
            "/documents/{document_number}.{format}" => "Document",
            "/documents.{format}" or "/documents/{document_numbers}.{format}" => "DocumentPage",
            "/public-inspection-documents/{document_number}.{format}" => "InspectionDocument",
            _ when path.StartsWith("/public-inspection-documents", StringComparison.Ordinal) => "InspectionPage",
            "/agencies" or "/agencies/{slug}" => "AgencyRecord",
            _ => null
        };
        if (model == null)
            return;

        var schema = new JsonObject { ["$ref"] = "#/components/schemas/" + model };
        if (path == "/agencies")
            schema = new JsonObject { ["type"] = "array", ["items"] = schema };

        response["content"] = new JsonObject { ["application/json"] = new JsonObject { ["schema"] = schema } };
    }

    // The provider describes success responses without schemas. Preserve additional fields on generated models.
    private const string Schemas = """
        {
          "AgencyRecord": {
            "type": "object",
            "properties": {
              "name": {
                "type": "string"
              },
              "raw_name": {
                "type": "string"
              },
              "short_name": {
                "type": "string"
              },
              "slug": {
                "type": "string"
              },
              "url": {
                "type": "string"
              },
              "json_url": {
                "type": "string"
              },
              "description": {
                "type": "string"
              },
              "agency_url": {
                "type": "string"
              },
              "id": {
                "type": "integer",
                "format": "int64"
              },
              "parent_id": {
                "type": "integer",
                "format": "int64"
              },
              "child_ids": {
                "type": "array",
                "items": {
                  "type": "integer",
                  "format": "int64"
                }
              },
              "child_slugs": {
                "type": "array",
                "items": {
                  "type": "string"
                }
              }
            }
          },
          "Document": {
            "type": "object",
            "properties": {
              "document_number": {
                "type": "string"
              },
              "title": {
                "type": "string"
              },
              "type": {
                "type": "string"
              },
              "abstract": {
                "type": "string"
              },
              "html_url": {
                "type": "string"
              },
              "pdf_url": {
                "type": "string"
              },
              "json_url": {
                "type": "string"
              },
              "raw_text_url": {
                "type": "string"
              },
              "publication_date": {
                "type": "string"
              },
              "public_inspection_pdf_url": {
                "type": "string"
              },
              "action": {
                "type": "string"
              },
              "dates": {
                "type": "string"
              },
              "effective_on": {
                "type": "string"
              },
              "citation": {
                "type": "string"
              },
              "excerpts": {
                "type": "string"
              },
              "agencies": {
                "type": "array",
                "items": {
                  "$ref": "#/components/schemas/AgencyRecord"
                }
              },
              "docket_ids": {
                "type": "array",
                "items": {
                  "type": "string"
                }
              }
            }
          },
          "InspectionDocument": {
            "type": "object",
            "properties": {
              "document_number": {
                "type": "string"
              },
              "title": {
                "type": "string"
              },
              "type": {
                "type": "string"
              },
              "filing_type": {
                "type": "string"
              },
              "filed_at": {
                "type": "string"
              },
              "html_url": {
                "type": "string"
              },
              "json_url": {
                "type": "string"
              },
              "raw_text_url": {
                "type": "string"
              },
              "pdf_url": {
                "type": "string"
              },
              "publication_date": {
                "type": "string"
              },
              "subject_1": {
                "type": "string"
              },
              "subject_2": {
                "type": "string"
              },
              "subject_3": {
                "type": "string"
              },
              "agencies": {
                "type": "array",
                "items": {
                  "$ref": "#/components/schemas/AgencyRecord"
                }
              },
              "docket_numbers": {
                "type": "array",
                "items": {
                  "type": "string"
                }
              },
              "num_pages": {
                "type": "integer",
                "format": "int64"
              }
            }
          },
          "DocumentPage": {
            "type": "object",
            "properties": {
              "description": {
                "type": "string"
              },
              "next_page_url": {
                "type": "string"
              },
              "previous_page_url": {
                "type": "string"
              },
              "special_filings_updated_at": {
                "type": "string"
              },
              "regular_filings_updated_at": {
                "type": "string"
              },
              "count": {
                "type": "integer",
                "format": "int64"
              },
              "total_pages": {
                "type": "integer",
                "format": "int64"
              },
              "results": {
                "type": "array",
                "items": {
                  "$ref": "#/components/schemas/Document"
                }
              }
            }
          },
          "InspectionPage": {
            "type": "object",
            "properties": {
              "description": {
                "type": "string"
              },
              "next_page_url": {
                "type": "string"
              },
              "previous_page_url": {
                "type": "string"
              },
              "special_filings_updated_at": {
                "type": "string"
              },
              "regular_filings_updated_at": {
                "type": "string"
              },
              "count": {
                "type": "integer",
                "format": "int64"
              },
              "total_pages": {
                "type": "integer",
                "format": "int64"
              },
              "results": {
                "type": "array",
                "items": {
                  "$ref": "#/components/schemas/InspectionDocument"
                }
              }
            }
          }
        }
        """;
}
