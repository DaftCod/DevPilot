using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevPilot.Application.DTOs;
using DevPilot.Application.Interfaces;
using DevPilot.Domain.Enums;
using DevPilot.Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DevPilot.Infrastructure.Services;

public sealed class AnthropicReviewService(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<AnthropicReviewService> logger) : IAnthropicReviewService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private const string SystemPrompt =
        "You are a senior software engineer performing a thorough code review. " +
        "Evaluate each change across four rubric dimensions: maintainability, security, performance, and conventions. " +
        "Only report findings that are clearly evidenced in the diff. If the code is clean, return an empty findings array. " +
        "Do not fabricate line numbers — only reference lines present in the provided patch.";

    private static readonly object ToolDefinition = new
    {
        name = "submit_review",
        description = "Submit a structured code review with findings across rubric dimensions.",
        input_schema = new
        {
            type = "object",
            required = new[] { "summary", "overall_score", "findings" },
            properties = new
            {
                summary = new { type = "string" },
                overall_score = new { type = "integer", minimum = 0, maximum = 100 },
                findings = new
                {
                    type = "array",
                    items = new
                    {
                        type = "object",
                        required = new[] { "file", "category", "severity", "message" },
                        properties = new
                        {
                            file = new { type = "string" },
                            line = new { type = "integer" },
                            category = new { type = "string", @enum = new[] { "maintainability", "security", "performance", "conventions" } },
                            severity = new { type = "string", @enum = new[] { "info", "low", "medium", "high", "critical" } },
                            message = new { type = "string" },
                            suggestion = new { type = "string" }
                        }
                    }
                }
            }
        }
    };

    public async Task<ReviewResult> ReviewAsync(string diffChunk, RepoContext context, CancellationToken ct = default)
    {
        var model = configuration["Anthropic:Model"] ?? "claude-sonnet-4-6";
        var maxTokens = configuration.GetValue("Anthropic:MaxTokensPerRequest", 4096);

        var userMessage = BuildUserMessage(diffChunk, context);

        var requestBody = new
        {
            model,
            max_tokens = maxTokens,
            system = SystemPrompt,
            tools = new[] { ToolDefinition },
            tool_choice = new { type = "tool", name = "submit_review" },
            messages = new[]
            {
                new { role = "user", content = userMessage }
            }
        };

        var json = JsonSerializer.Serialize(requestBody, JsonOptions);
        var client = httpClientFactory.CreateClient("anthropic");

        logger.LogDebug("Calling Anthropic API for {Repo} PR#{Pr}", context.RepoFullName, context.PrNumber);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/v1/messages")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        using var response = await client.SendAsync(httpRequest, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Anthropic API error {Status}: {Body}", response.StatusCode, responseBody);
            throw new HttpRequestException($"Anthropic API returned {response.StatusCode}");
        }

        return ParseResponse(responseBody);
    }

    private static string BuildUserMessage(string diffChunk, RepoContext context)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Review the following pull request diff from {context.RepoFullName}.");
        sb.AppendLine();
        sb.AppendLine(diffChunk);

        if (!string.IsNullOrWhiteSpace(context.McpContext))
        {
            sb.AppendLine();
            sb.AppendLine("Additional context:");
            sb.AppendLine(context.McpContext);
        }

        return sb.ToString();
    }

    private static ReviewResult ParseResponse(string responseBody)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            var contentArray = root.GetProperty("content");
            foreach (var block in contentArray.EnumerateArray())
            {
                if (block.TryGetProperty("type", out var typeEl) && typeEl.GetString() == "tool_use" &&
                    block.TryGetProperty("name", out var nameEl) && nameEl.GetString() == "submit_review")
                {
                    var input = block.GetProperty("input").GetRawText();
                    return MapToolInput(input);
                }
            }

            throw new ReviewParseException("No submit_review tool_use block found in Anthropic response.");
        }
        catch (ReviewParseException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ReviewParseException("Failed to parse Anthropic response.", ex);
        }
    }

    private static ReviewResult MapToolInput(string inputJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(inputJson);
            var root = doc.RootElement;

            var summary = root.GetProperty("summary").GetString() ?? string.Empty;
            var overallScore = root.GetProperty("overall_score").GetInt32();

            var findings = new List<FindingDto>();
            if (root.TryGetProperty("findings", out var findingsEl))
            {
                foreach (var f in findingsEl.EnumerateArray())
                {
                    var file = f.GetProperty("file").GetString() ?? string.Empty;
                    int? line = f.TryGetProperty("line", out var lineEl) ? lineEl.GetInt32() : null;
                    var category = ParseCategory(f.GetProperty("category").GetString() ?? string.Empty);
                    var severity = ParseSeverity(f.GetProperty("severity").GetString() ?? string.Empty);
                    var message = f.GetProperty("message").GetString() ?? string.Empty;
                    var suggestion = f.TryGetProperty("suggestion", out var sugEl) ? sugEl.GetString() : null;

                    findings.Add(new FindingDto(file, line, category, severity, message, suggestion));
                }
            }

            return new ReviewResult(summary, overallScore, findings);
        }
        catch (Exception ex)
        {
            throw new ReviewParseException("Malformed tool input JSON from Anthropic.", ex);
        }
    }

    private static FindingCategory ParseCategory(string value) => value.ToLowerInvariant() switch
    {
        "maintainability" => FindingCategory.Maintainability,
        "security" => FindingCategory.Security,
        "performance" => FindingCategory.Performance,
        "conventions" => FindingCategory.Conventions,
        _ => FindingCategory.Maintainability
    };

    private static FindingSeverity ParseSeverity(string value) => value.ToLowerInvariant() switch
    {
        "info" => FindingSeverity.Info,
        "low" => FindingSeverity.Low,
        "medium" => FindingSeverity.Medium,
        "high" => FindingSeverity.High,
        "critical" => FindingSeverity.Critical,
        _ => FindingSeverity.Info
    };
}
