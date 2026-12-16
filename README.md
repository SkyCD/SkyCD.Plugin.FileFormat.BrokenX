[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.BrokenX?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.BrokenX?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Broken X Disk Manager

[Broken X Disk Manager](https://www.brokenx.com/dm/) is an older file manager that stores its
catalog of folders, files and disk contents in a `.bxd` database file. This plugin lets SkyCD open
those catalogs and save them back. If you kept old Broken X catalogs on disk or floppies, you can
browse them in SkyCD side by side with your other catalogs, and edits you make are written back in
the same format, so the original program can still read the files.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Broken X Disk Manager" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.BrokenX.*.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the plugin files into a new folder under
   your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

1. With the plugin installed, choose **Open Catalog** in SkyCD and select a Broken X database, for
   example `backup-2004.bxd`. SkyCD recognizes the file by its contents, so even a misnamed file
   still opens.
2. The catalog appears in the main window as folders and files with their sizes and properties,
   the same as any other SkyCD catalog.
3. Make your edits, then use **Save Catalog** or **Save Catalog As** and choose the Broken X
   Database format to write the `.bxd` file back. A catalog you did not change is saved
   byte-for-byte identical to the original, including fields this plugin does not know about.

Records that are password-protected inside Broken X Disk Manager cannot be imported; SkyCD shows a
message naming the record.

## API

Two helper classes are public for code that composes with this format:

- `BxdMergeService.Merge` combines several imported catalogs into one document, for example when
  you split an archive across multiple `.bxd` files.
- `BxdSubtreeSelector.Select` picks a set of entries plus everything under them, which supports
  exporting part of a catalog instead of the whole thing.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/issues).
- To add a feature, fork the repository and open a pull request against `main`.
- Development setup: .NET 10; restore requires access to the SkyCD GitHub Packages feed, which
  hosts the `SkyCD.SDK` package this plugin builds against. No local SkyCD checkout is needed.
- Build and test:
  `dotnet build src/SkyCD.Plugin.FileFormat.BrokenX/SkyCD.Plugin.FileFormat.BrokenX.csproj -c Release`
  and
  `dotnet test tests/SkyCD.Plugin.FileFormat.BrokenX.Tests/SkyCD.Plugin.FileFormat.BrokenX.Tests.csproj -c Release`.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.