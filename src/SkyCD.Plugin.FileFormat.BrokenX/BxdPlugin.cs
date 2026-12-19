using SkyCD.SDK.Services;
using SkyCD.SDK.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using SkyCD.SDK.Capabilities.Catalog;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.Plugin.FileFormat.BrokenX.Export;
using SkyCD.Plugin.FileFormat.BrokenX.Import;
using SkyCD.Plugin.FileFormat.BrokenX.Models;
using SkyCD.Plugin.FileFormat.BrokenX.Parsing;

namespace SkyCD.Plugin.FileFormat.BrokenX;

/// <summary>
/// File format capability plugin for Broken X Disk Manager databases (<c>.bxd</c>, version <c>0x40</c>).
/// </summary>
/// <remarks>
/// Reads a database into the shared flat node rows and writes rows back to a byte-identical archive
/// when the catalog is unchanged: base flags, fixed fields and every property (including unknown
/// descriptors and their order) round-trip verbatim. Merge-import and selected-subtree export are
/// exposed through <see cref="BxdMergeService"/> and <see cref="BxdSubtreeSelector"/>.
/// </remarks>
public sealed class BxdPlugin : IFileReader, IFileWriter, IContentAwareFileFormatCapability
{
    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "brokenx-bxd",
            DisplayName: "Broken X Database",
            Extensions: [".bxd"],
            MimeTypes: ["application/x-brokenx-database"],
            CanRead: true,
            CanWrite: true);

    public async Task<IReadOnlyList<FileFormatDataLossItem>> AssessDataLossAsync(string fileName,
        ICatalog catalog, CancellationToken cancellationToken = default)
    {
        var records = catalog.Items.GetAll(cancellationToken);
        var entries = new List<FileFormatDataLossEntry>();
        await foreach (var record in records.WithCancellation(cancellationToken))
        {
            var properties = record.Properties.ToDictionary(static pair => pair.Key,
                static pair => Convert.ToString(pair.Value, CultureInfo.InvariantCulture), StringComparer.Ordinal);
            entries.Add(new FileFormatDataLossEntry(record.Id, record.ParentId, record.Name, record.Kind.ToString(),
                record.Size, record.Status, properties)
            { ContentsState = record.ContentsState.ToString() });
        }

        var losses = FileFormatDataLossAssessmentBuilder.AssessEntries(
            new FileFormatDataLossRequest(SupportedFormat.FormatId, fileName, entries, [], CultureInfo.CurrentUICulture.Name),
            FileFormatEntryFieldSupport.Id | FileFormatEntryFieldSupport.ParentId |
            FileFormatEntryFieldSupport.Kind | FileFormatEntryFieldSupport.Properties).ToList();
        var media = entries.Where(entry => entry.Kind == nameof(CatalogItemKind.Media)).ToArray();
        if (media.Length > 0)
        {
            losses.Add(new FileFormatDataLossItem(FileFormatDataLossCategories.Entries,
                FileFormatDataLossFields.Kind, media.Length, media[0].Name));
        }
        return losses;
    }

    /// <summary>
    /// Claims a stream only when it starts with the exact 21-byte signature and version byte.
    /// The extension alone never claims a file. Preserves the stream position.
    /// </summary>
    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (!stream.CanRead)
        {
            return false;
        }

        var initialPosition = stream.CanSeek ? stream.Position : -1;
        try
        {
            var header = new byte[BxdFormat.SignatureLength + 1];
            if (ReadFull(stream, header) < header.Length)
            {
                return false;
            }

            for (var i = 0; i < BxdFormat.SignatureLength; i++)
            {
                if (header[i] != BxdFormat.Signature[i])
                {
                    return false;
                }
            }

            return header[BxdFormat.SignatureLength] == BxdFormat.SupportedVersion;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (initialPosition >= 0 && stream.CanSeek)
            {
                stream.Position = initialPosition;
            }
        }
    }

    public async Task ReadAsync(string sourcePath, ICatalog catalog, CancellationToken cancellationToken = default)
    {
        var metadata = new Dictionary<string, object?>(StringComparer.Ordinal);
        await catalog.Items.ReplaceAsync(ReadRecordsAsync(sourcePath, metadata, cancellationToken), cancellationToken);
        foreach (var (name, value) in metadata)
        {
            catalog.Properties[name] = value;
        }
    }

    private static async IAsyncEnumerable<CatalogItem> ReadRecordsAsync(
        string path,
        Dictionary<string, object?> metadata,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var source = File.OpenRead(path);
        var database = await Task.Run(() => BxdReader.Read(source, cancellationToken), cancellationToken)
            .ConfigureAwait(false);
        var document = BxdReportBuilder.Build(database, Path.GetFileNameWithoutExtension(path), CountItems(database));
        foreach (var row in document.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new CatalogItem((string)row["nodeId"]!, (string)row["name"]!, row["kind"] switch
            {
                "media" => CatalogItemKind.Media,
                "folder" => CatalogItemKind.Folder,
                _ => CatalogItemKind.File
            })
            {
                ParentId = (string?)row["parentId"],
                Size = long.Parse((string)row["sizeBytes"]!, CultureInfo.InvariantCulture),
                Properties = new SkyCD.SDK.Properties.PropertiesCollection((Dictionary<string, object?>)row["properties"]!)
            };
        }

        metadata["importSummary"] = document.Summary;
    }

    public async Task<long> WriteAsync(
        string destinationPath,
        ICatalog catalog,
        CancellationToken cancellationToken = default)
    {
        var records = catalog.Items.GetAll(cancellationToken);
        var rows = new List<Dictionary<string, object?>>();
        await foreach (var record in records.WithCancellation(cancellationToken))
        {
            rows.Add(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["nodeId"] = record.Id,
                ["parentId"] = record.ParentId,
                ["kind"] = record.Kind.ToString(),
                ["name"] = record.Name,
                ["properties"] = new Dictionary<string, object?>(record.Properties, StringComparer.OrdinalIgnoreCase)
            });
        }

        cancellationToken.ThrowIfCancellationRequested();
        var database = BxdReportBuilder.ToDatabase(rows);
        await using var target = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await Task.Run(() => BxdWriter.Write(target, database, cancellationToken), cancellationToken)
            .ConfigureAwait(false);
        return target.Length;
    }

    private static int CountItems(BxdDatabase database)
    {
        var count = 0;
        var stack = new Stack<BxdItem>(database.Roots);
        while (stack.Count > 0)
        {
            var item = stack.Pop();
            count++;
            foreach (var child in item.Children)
            {
                stack.Push(child);
            }
        }

        return count;
    }

    private static int ReadFull(Stream stream, byte[] buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = stream.Read(buffer, total, buffer.Length - total);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }
}
