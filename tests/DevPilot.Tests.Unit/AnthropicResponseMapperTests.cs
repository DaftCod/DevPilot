using System.Text.Json;
using DevPilot.Application.DTOs;
using DevPilot.Domain.Enums;
using DevPilot.Domain.Exceptions;
using DevPilot.Infrastructure.Services;
using FluentAssertions;

namespace DevPilot.Tests.Unit;

public class AnthropicResponseMapperTests
{
    private static string BuildResponse(string toolInputJson) => $$"""
        {
          "id": "msg_test",
          "type": "message",
          "role": "assistant",
          "content": [
            {
              "type": "tool_use",
              "id": "toolu_test",
              "name": "submit_review",
              "input": {{toolInputJson}}
            }
          ],
          "model": "claude-sonnet-4-6",
          "stop_reason": "tool_use"
        }
        """;

    [Fact]
    public void ParseResponse_HappyPath_ReturnsMappedResult()
    {
        var inputJson = """
            {
              "summary": "Code looks good overall.",
              "overall_score": 85,
              "findings": [
                {
                  "file": "src/Foo.cs",
                  "line": 42,
                  "category": "security",
                  "severity": "high",
                  "message": "Potential SQL injection.",
                  "suggestion": "Use parameterized queries."
                }
              ]
            }
            """;

        var result = ParseResponse(BuildResponse(inputJson));

        result.Summary.Should().Be("Code looks good overall.");
        result.OverallScore.Should().Be(85);
        result.Findings.Should().HaveCount(1);
        result.Findings[0].Category.Should().Be(FindingCategory.Security);
        result.Findings[0].Severity.Should().Be(FindingSeverity.High);
        result.Findings[0].Line.Should().Be(42);
        result.Findings[0].Suggestion.Should().Be("Use parameterized queries.");
    }

    [Fact]
    public void ParseResponse_EmptyFindings_ReturnsEmptyList()
    {
        var inputJson = """{ "summary": "No issues.", "overall_score": 100, "findings": [] }""";

        var result = ParseResponse(BuildResponse(inputJson));

        result.Findings.Should().BeEmpty();
        result.OverallScore.Should().Be(100);
    }

    [Fact]
    public void ParseResponse_MissingOptionalFields_DefaultsCorrectly()
    {
        var inputJson = """
            {
              "summary": "Minor issues.",
              "overall_score": 70,
              "findings": [
                {
                  "file": "src/Bar.cs",
                  "category": "conventions",
                  "severity": "low",
                  "message": "Naming convention violation."
                }
              ]
            }
            """;

        var result = ParseResponse(BuildResponse(inputJson));

        result.Findings[0].Line.Should().BeNull();
        result.Findings[0].Suggestion.Should().BeNull();
    }

    [Fact]
    public void ParseResponse_MalformedJson_ThrowsReviewParseException()
    {
        var badResponse = """
            {
              "content": [
                {
                  "type": "tool_use",
                  "name": "submit_review",
                  "input": "this is not valid json {"
                }
              ]
            }
            """;

        var act = () => ParseResponse(badResponse);

        act.Should().Throw<ReviewParseException>();
    }

    private static ReviewResult ParseResponse(string responseBody)
    {
        var method = typeof(AnthropicReviewService)
            .GetMethod("ParseResponse", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        try
        {
            return (ReviewResult)method.Invoke(null, [responseBody])!;
        }
        catch (System.Reflection.TargetInvocationException ex) when (ex.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }
}
