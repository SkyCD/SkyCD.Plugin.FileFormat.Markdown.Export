using SkyCD.SDK.Services;
using SkyCD.Plugin.FileFormat.Markdown.Export.Exceptions;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System;

namespace SkyCD.Plugin.FileFormat.Markdown.Export;

public sealed class MarkdownCatalogExportPlugin : IFileExporter
{
    public MarkdownCatalogExportPlugin(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(MarkdownCatalogExportPlugin).Assembly,
            "SkyCD.Plugin.FileFormat.Markdown.Export.Translations."));
    }

    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "skycd-md",
            DisplayName: "SkyCD Markdown Export",
            Extensions: [".md"],
            MimeTypes: ["text/markdown"],
            CanRead: false,
            CanWrite: true);

    public async Task<IReadOnlyList<FileFormatDataLossItem>> AssessDataLossAsync(string fileName,
        ICatalogReadRepository catalog,
        CancellationToken cancellationToken = default)
    {
        var records = catalog.ReadDocumentsAsync(cancellationToken);
        var entries = await records.Select(static record => new FileFormatDataLossEntry(record.Id, record.ParentId,
                record.Name, record.Kind.ToString(), record.Size, record.Status,
                record.Properties.ToDictionary(static pair => pair.Key, static _ => (string?)null)))
            .ToArrayAsync(cancellationToken);
        var request = new FileFormatDataLossRequest(SupportedFormat.FormatId, fileName, entries, [], "en");
        var items = FileFormatDataLossAssessmentBuilder.AssessEntries(request,
            FileFormatEntryFieldSupport.Id | FileFormatEntryFieldSupport.ParentId |
            FileFormatEntryFieldSupport.Kind | FileFormatEntryFieldSupport.Size);
        return items;
    }

    public async Task<long> WriteAsync(string destinationPath, ICatalogReadRepository catalog,
        IReadOnlyDictionary<string, object?>? metadata = null, CancellationToken cancellationToken = default)
    {
        var records = catalog.ReadDocumentsAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var childrenByParent = new Dictionary<string, List<CatalogRecord>>(StringComparer.Ordinal);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        await foreach (var record in records.WithCancellation(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(record.Id) || !ids.Add(record.Id))
            {
                throw new MarkdownInvalidNodeIdException();
            }

            var parentId = record.ParentId ?? string.Empty;
            if (!childrenByParent.TryGetValue(parentId, out var children))
            {
                children = [];
                childrenByParent.Add(parentId, children);
            }

            children.Add(record);
        }

        cancellationToken.ThrowIfCancellationRequested();
        long bytesWritten;
        await using (var output = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write,
                         FileShare.None, bufferSize: 4096, useAsync: true))
        {
            await using var writer = new StreamWriter(output, new UTF8Encoding(false), leaveOpen: true);
            await writer.WriteLineAsync("# SkyCD Catalog Export".AsMemory(), cancellationToken);
            await writer.WriteLineAsync(ReadOnlyMemory<char>.Empty, cancellationToken);
            await writer.WriteLineAsync("## Nodes".AsMemory(), cancellationToken);
            await WriteNodesAsync(writer, childrenByParent, cancellationToken);
            await writer.FlushAsync(cancellationToken);
            bytesWritten = output.Length;
        }

        return bytesWritten;
    }

    private static async Task WriteNodesAsync(StreamWriter writer,
        IReadOnlyDictionary<string, List<CatalogRecord>> childrenByParent, CancellationToken cancellationToken)
    {
        var pending = new Stack<(CatalogRecord Record, int Depth)>();
        AddChildren(string.Empty, 0);
        while (pending.TryPop(out var node))
        {
            var (record, depth) = node;
            var indent = new string(' ', depth * 2);
            var kind = FormatCodeSpan(record.Kind.ToString().ToLowerInvariant());
            var name = EscapeMarkdown(record.Name)
                .Replace("~", "\\~", StringComparison.Ordinal)
                .ReplaceLineEndings("␊");
            var nodeId = FormatCodeSpan($"nodeId={record.Id}");
            var sizeBytes = FormatCodeSpan($"sizeBytes={record.Size.ToString(CultureInfo.InvariantCulture)}");
            await writer.WriteLineAsync($"{indent}- {kind} {name} ({nodeId}) ({sizeBytes})".AsMemory(), cancellationToken);
            AddChildren(record.Id, depth + 1);
        }

        void AddChildren(string parentId, int depth)
        {
            if (!childrenByParent.TryGetValue(parentId, out var children))
            {
                return;
            }

            for (var index = children.Count - 1; index >= 0; index--)
            {
                pending.Push((children[index], depth));
            }
        }
    }

    private static string FormatCodeSpan(string value)
    {
        var longestRun = 0;
        foreach (var run in Regex.EnumerateMatches(value, "`+"))
        {
            longestRun = Math.Max(longestRun, run.Length);
        }

        var delimiter = new string('`', longestRun + 1);
        if (value.StartsWith('`') || value.EndsWith('`') ||
            (value.StartsWith(' ') && value.EndsWith(' ') && value.Trim(' ').Length > 0))
        {
            value = $" {value} ";
        }

        return $"{delimiter}{value}{delimiter}";
    }

    private static string EscapeMarkdown(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("&", "\\&", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("*", "\\*", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal)
            .Replace("]", "\\]", StringComparison.Ordinal)
            .Replace("<", "\\<", StringComparison.Ordinal)
            .Replace(">", "\\>", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal)
            .Replace("`", "\\`", StringComparison.Ordinal);
    }
}
