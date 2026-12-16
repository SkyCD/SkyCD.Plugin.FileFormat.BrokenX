[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.BrokenX?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.BrokenX?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Broken X Disk Manager

This plugin lets SkyCD open catalogs made by [Broken X Disk Manager](https://www.brokenx.com/dm/),
an older file manager that keeps a catalog of folders, files and disk contents. With it installed,
those `.bxd` catalog files appear in SkyCD as ordinary catalogs: you can browse the folders and
files the catalog recorded, search for entries, and see the sizes and properties stored in it. The
plugin also saves back, so edits you make are written in the same format and the original program
can still read the files.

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

## Opening a catalog

Choose **File → Open…** (`Ctrl+O`), set the file type list to **Broken X Database** or
**All supported files**, and pick a catalog file, for example `backup-2004.bxd`. SkyCD recognizes
the file by its contents, so even a misnamed file still opens. The plugin adds no settings page and
no window of its own.

## What this plugin supports

Imported from each Broken X database:

- **Folders and files**: each top level item becomes a top level entry. Items that hold other
  items, or that the catalog marked as directories, become folders, and leaf items become files,
  keeping the names and the hierarchy the catalog stored.
- **Sizes and dates**: a file entry carries the size the catalog recorded, and an entry carries
  `last_write_time` when the catalog stored one.
- **Checksums**: an entry carries `skycd.bxd_md5` when the catalog stored an MD5 checksum for it.
- **Stored properties**: every property the catalog stored travels with the entry, including
  properties this plugin does not interpret, so they survive a save.

When you save the catalog, SkyCD writes the `.bxd` file again. A catalog you did not change is
saved byte-for-byte identical to the original: names, hierarchy, sizes, dates and every stored
property, including fields this plugin does not know about, are written back verbatim.

Not supported:

- **Password-protected records**: a record that is password-protected inside Broken X Disk Manager
  cannot be imported. SkyCD shows a message naming the record.
- **Other database versions**: only Broken X database version 0x40 imports.
- **Size limits**: a database over 256 MiB, a catalog with more than 1,000,000 items, or nesting
  deeper than 64 levels produces an error message.
- **Damaged files**: a truncated field, invalid text encoding, or unexpected data after the last
  item produces an error message instead of a half imported catalog.

## API

Two helper classes are public for code that composes with this format:

- `BxdMergeService.Merge` combines several imported catalogs into one document, for example when
  you split an archive across multiple `.bxd` files.
- `BxdSubtreeSelector.Select` picks a set of entries plus everything under them, which supports
  exporting part of a catalog instead of the whole thing.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.BrokenX/issues).
- To add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; restore requires access to the SkyCD GitHub Packages feed, which
  hosts the `SkyCD.SDK` package this plugin builds against. No local SkyCD checkout is needed.
- Build and test:
  `dotnet build src/SkyCD.Plugin.FileFormat.BrokenX/SkyCD.Plugin.FileFormat.BrokenX.csproj -c Release`
  and
  `dotnet test tests/SkyCD.Plugin.FileFormat.BrokenX.Tests/SkyCD.Plugin.FileFormat.BrokenX.Tests.csproj -c Release`.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.