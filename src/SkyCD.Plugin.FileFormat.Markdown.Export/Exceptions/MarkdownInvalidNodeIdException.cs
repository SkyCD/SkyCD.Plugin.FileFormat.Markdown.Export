using System;

namespace SkyCD.Plugin.FileFormat.Markdown.Export.Exceptions;

public sealed class MarkdownInvalidNodeIdException()
    : ArgumentException("Markdown export requires a nonblank, unique node ID for every record.", "records");
