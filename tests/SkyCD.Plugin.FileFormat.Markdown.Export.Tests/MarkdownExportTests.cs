using SkyCD.SDK.FileFormats.DataLoss;
using SkyCD.Testing;
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.Plugin.FileFormat.Markdown.Export.Exceptions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using SkyCD.SDK.FileFormats.Reading;
using SkyCD.SDK.FileFormats.Writing;
using Xunit;

namespace SkyCD.Plugin.FileFormat.Markdown.Export.Tests;

public sealed class MarkdownExportTests : IDisposable
{
    private readonly DirectoryInfo workspace = Directory.CreateTempSubdirectory("skycd-markdown-export-");

    public void Dispose() => workspace.Delete(recursive: true);

    [Fact]
    public void SupportsOnlyTheExporterRole()
    {
        var plugin = new MarkdownCatalogExportPlugin(new RecordingTranslationService());

        Assert.IsAssignableFrom<IFileExporterCapability>(plugin);
        Assert.IsNotAssignableFrom<IFileReaderCapability>(plugin);
        Assert.Equal("skycd-md", plugin.SupportedFormat.FormatId);
        Assert.Contains(".md", plugin.SupportedFormat.Extensions);
        Assert.False(plugin.SupportedFormat.CanRead);
        Assert.True(plugin.SupportedFormat.CanWrite);
    }

    [Fact]
    public async Task WritesCatalogNamesWithParentHierarchyAndEscapesMarkdown()
    {
        var path = Path.Combine(workspace.FullName, "catalog.md");
        CatalogItem[] records =
        [
            new("tr`ack", "Track [_~]\nSecond", CatalogItemKind.File) { ParentId = "root", Size = 512 },
            new("root", "Album", CatalogItemKind.Folder)
        ];

        var length = await new MarkdownCatalogExportPlugin(new RecordingTranslationService()).WriteAsync(path, new InMemoryCatalogRepository(records));

        await using var target = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        Assert.Equal(target.Length, length);
        using var reader = new StreamReader(target);
        var markdown = await reader.ReadToEndAsync();
        Assert.StartsWith("# SkyCD Catalog Export" + Environment.NewLine, markdown);
        Assert.Contains("- `folder` Album (`nodeId=root`) (`sizeBytes=0`)", markdown);
        Assert.Contains("""  - `file` Track \[\_\~\]␊Second (``nodeId=tr`ack``) (`sizeBytes=512`)""", markdown);
    }

    [Fact]
    public async Task PreservesSiblingInputOrder()
    {
        var path = Path.Combine(workspace.FullName, "ordered.md");
        CatalogItem[] records =
        [
            new("z", "Second", CatalogItemKind.File) { ParentId = "root" },
            new("root", "Album", CatalogItemKind.Folder),
            new("a", "First", CatalogItemKind.File) { ParentId = "root" }
        ];

        await new MarkdownCatalogExportPlugin(new RecordingTranslationService()).WriteAsync(path, new InMemoryCatalogRepository(records));

        var content = await File.ReadAllTextAsync(path);
        Assert.True(content.IndexOf("Second", StringComparison.Ordinal) < content.IndexOf("First", StringComparison.Ordinal));
    }

    [Fact]
    public async Task InvalidAndDuplicateIdsAreRejectedBeforeOpeningOutput()
    {
        var path = Path.Combine(workspace.FullName, "invalid.md");
        var plugin = new MarkdownCatalogExportPlugin(new RecordingTranslationService());
        var entry = new CatalogItem("valid", "Valid", CatalogItemKind.File);

        await Assert.ThrowsAsync<MarkdownInvalidNodeIdException>(() => plugin.WriteAsync(path, new InMemoryCatalogRepository(new CatalogItem[] { entry with { Id = " " } })));
        await Assert.ThrowsAsync<MarkdownInvalidNodeIdException>(() => plugin.WriteAsync(path, new InMemoryCatalogRepository(new CatalogItem[] { entry, entry })));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task CancellationAndExistingFilesAreHandledWithoutOverwriting()
    {
        var path = Path.Combine(workspace.FullName, "existing.md");
        var plugin = new MarkdownCatalogExportPlugin(new RecordingTranslationService());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            plugin.WriteAsync(path, new InMemoryCatalogRepository(), cancellationToken: cancellation.Token));
        Assert.False(File.Exists(path));

        await File.WriteAllTextAsync(path, "existing");
        await Assert.ThrowsAsync<IOException>(() => plugin.WriteAsync(path, new InMemoryCatalogRepository()));
        Assert.Equal("existing", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task AssessesLossOfStatusAndCustomProperties()
    {
        var plugin = new MarkdownCatalogExportPlugin(new RecordingTranslationService());
        var entry = new CatalogItem("track", "Track", CatalogItemKind.File)
        {
            ParentId = "root",
            Size = 512,
            Status = "tracked",
            Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection { ["Note"] = "Example" }
        };
        var loss = await plugin.AssessDataLossAsync("catalog.md", new InMemoryCatalogRepository(new[] { entry }));

        Assert.True(loss[FileFormatDataLossCategories.EntryStatuses] > 0);
        Assert.True(loss[FileFormatDataLossCategories.EntryProperties] > 0);
    }

}
