[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export/plugin-tests.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export/actions/workflows/plugin-tests.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Markdown Catalog Export

This plugin exports your SkyCD catalog to a Markdown file. Markdown is a plain-text format that
displays as formatted text on websites like GitHub and in many note-taking apps, so the exported
file is readable anywhere, without SkyCD. You get a snapshot of your catalog: every folder and
file, its size, and the folder structure, kept as an indented list you can open in any text
editor, share, or paste into a document or wiki.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Markdown Catalog Export" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.Markdown.Export.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export/releases).
2. A `.nupkg` file is a ZIP archive. Extract it and copy the plugin files into a new folder under
   your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

1. Install the plugin and open a catalog in SkyCD.
2. Choose **File → Export...** on the main menu.
3. In the save dialog, pick **SkyCD Markdown Export** as the file type and choose where to save
   the file.
4. Open the saved `.md` file in any text editor.

The file starts with a `# SkyCD Catalog Export` heading and a `## Nodes` section. Each catalog
entry becomes one list item with its kind (`folder`, `file`, and so on), its name, its node ID,
and its size in bytes. Child entries are indented under their parent, so the catalog structure is
preserved as a nested list:

```markdown
# SkyCD Catalog Export

## Nodes
- `folder` Albums (`nodeId=album-1`) (`sizeBytes=0`)
  - `file` Track One (`nodeId=track-1`) (`sizeBytes=3145728`)
- `file` Readme (`nodeId=readme-1`) (`sizeBytes=1024`)
```

Markdown characters in names are escaped so they display exactly as typed, and line breaks inside
a name appear as `␊`.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Markdown.Export/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; restore requires access to the SkyCD GitHub Packages
  feed. This repository builds against the published SkyCD.SDK package and needs no separate
  SkyCD checkout.
- Build and test: `dotnet build src/SkyCD.Plugin.FileFormat.Markdown.Export -c Release` and
  `dotnet test tests/SkyCD.Plugin.FileFormat.Markdown.Export.Tests -c Release --no-build`.

## License

[MIT](LICENSE).