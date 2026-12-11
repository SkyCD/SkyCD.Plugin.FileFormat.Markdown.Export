using SkyCD.Plugin.FileFormat.Markdown.Export.Exceptions;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.FileFormat.Markdown.Export.Tests;

public sealed class ExceptionCatalogTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("lt")]
    public void RegistersValidationErrorTranslations(string culture)
    {
        Assert.Single(typeof(MarkdownCatalogExportPlugin).GetConstructors());
        var registry = new RecordingTranslationRegistry();
        _ = new MarkdownCatalogExportPlugin(registry);

        var catalog = Assert.IsType<EmbeddedTranslationCatalog>(registry.Catalog);
        var yaml = Assert.IsType<string>(catalog.GetCatalog(culture));
        var key = ExceptionTranslationKey.FromType(typeof(MarkdownInvalidNodeIdException));
        Assert.Contains($"              {key[(key.LastIndexOf('.') + 1)..]}: \"", yaml);
    }
}
