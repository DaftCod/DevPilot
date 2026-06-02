using DevPilot.Application.Commands;
using FluentAssertions;

namespace DevPilot.Tests.Unit;

public class DiffParserTests
{
    [Fact]
    public void Parse_AdditionsOnly_ReturnsFileWithAdditions()
    {
        var diff = """
            diff --git a/src/Foo.cs b/src/Foo.cs
            index abc..def 100644
            --- a/src/Foo.cs
            +++ b/src/Foo.cs
            @@ -0,0 +1,3 @@
            +using System;
            +
            +public class Foo {}
            """;

        var files = DiffParser.Parse(diff);

        files.Should().HaveCount(1);
        files[0].Filename.Should().Be("src/Foo.cs");
        files[0].Additions.Should().Be(3);
        files[0].Deletions.Should().Be(0);
        files[0].Patch.Should().NotBeNull();
    }

    [Fact]
    public void Parse_DeletionsOnly_ReturnsFileWithDeletions()
    {
        var diff = """
            diff --git a/src/Old.cs b/src/Old.cs
            index abc..def 100644
            --- a/src/Old.cs
            +++ b/src/Old.cs
            @@ -1,3 +0,0 @@
            -using System;
            -
            -public class Old {}
            """;

        var files = DiffParser.Parse(diff);

        files.Should().HaveCount(1);
        files[0].Deletions.Should().Be(3);
        files[0].Additions.Should().Be(0);
    }

    [Fact]
    public void Parse_BinaryFile_HasNullPatch()
    {
        var diff = """
            diff --git a/assets/logo.png b/assets/logo.png
            Binary files a/assets/logo.png and b/assets/logo.png differ
            """;

        var files = DiffParser.Parse(diff);

        files.Should().BeEmpty("binary files produce no patch and are excluded");
    }

    [Fact]
    public void Parse_NullPatchFile_IsFilteredByHandler()
    {
        var diff = """
            diff --git a/docs/notes.txt b/docs/notes.txt
            new file mode 100644
            index 000..abc
            """;

        var files = DiffParser.Parse(diff);
        var withPatch = files.Where(f => f.Patch is not null).ToList();

        withPatch.Should().BeEmpty();
    }

    [Fact]
    public void Parse_MultiFileDiff_ReturnsAllFiles()
    {
        var diff = """
            diff --git a/src/A.cs b/src/A.cs
            index abc..def 100644
            --- a/src/A.cs
            +++ b/src/A.cs
            @@ -1 +1,2 @@
            +// added
             existing line
            diff --git a/src/B.cs b/src/B.cs
            index 111..222 100644
            --- a/src/B.cs
            +++ b/src/B.cs
            @@ -5,2 +5,3 @@
            +// new line
             context
            -old line
            """;

        var files = DiffParser.Parse(diff);

        files.Should().HaveCount(2);
        files.Select(f => f.Filename).Should().BeEquivalentTo(["src/A.cs", "src/B.cs"]);
    }
}
