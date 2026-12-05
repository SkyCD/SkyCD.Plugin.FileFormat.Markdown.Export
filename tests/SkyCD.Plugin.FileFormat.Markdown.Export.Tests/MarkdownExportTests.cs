using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using Xunit;

namespace SkyCD.Plugin.FileFormat.Markdown.Export.Tests;

public sealed class MarkdownExportTests
{
    [Fact]
    public async Task WritesCatalogNamesWithParentHierarchy()
    {
        await using var target = new MemoryStream();
        var result = await new MarkdownCatalogExportPlugin().WriteAsync(new FileFormatWriteRequest
        {
            FormatId = "skycd-md",
            Target = target,
            Payload = new List<Dictionary<string, object?>>
            {
                new() { ["nodeId"] = "root", ["kind"] = "Folder", ["name"] = "Album" },
                new() { ["nodeId"] = "track", ["parentId"] = "root", ["kind"] = "File", ["name"] = "Track.mp3" }
            }
        });

        Assert.True(result.Success, result.Error);
        var markdown = Encoding.UTF8.GetString(target.ToArray());
        Assert.Contains("Album", markdown);
        Assert.Contains("  - `File` Track.mp3", markdown);
    }
}
