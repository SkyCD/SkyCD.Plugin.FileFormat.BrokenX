using SkyCD.Testing;
using SkyCD.SDK.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using SkyCD.Plugin.FileFormat.BrokenX.Export;
using SkyCD.Plugin.FileFormat.BrokenX.Models;
using SkyCD.Plugin.FileFormat.BrokenX.Parsing;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;

namespace SkyCD.Plugin.FileFormat.BrokenX.Tests;

public sealed class BxdWriterTests
{
    [Fact]
    public async Task MediaRootReportsKindLoss()
    {
        var records = new[] { new CatalogItem("disk", "Disk", CatalogItemKind.Media) };
        var losses = await new BxdPlugin().AssessDataLossAsync("catalog.bxd", new InMemoryCatalogRepository(records));

        Assert.Contains(losses, item => item.Category == FileFormatDataLossCategories.Entries &&
            item.Name == FileFormatDataLossFields.Kind && item.AffectedCount == 1);
    }

    [Fact]
    public void Write_EmptyDatabase_EmitsCanonicalBytes()
    {
        using var target = new MemoryStream();
        BxdWriter.Write(target, BxdFixture.EmptyDatabase());
        Assert.Equal(BxdFixture.CanonicalEmpty(), target.ToArray());
    }

    [Fact]
    public void Write_LargeBlob_UsesUint32Length()
    {
        using var target = new MemoryStream();
        BxdWriter.Write(target, BxdFixture.LargeBlobDatabase(70000));
        var bytes = target.ToArray();
        // Blob payloads always use a uint32 length: descriptor 0xC1 followed by 70000 = 0x11170.
        Assert.NotEqual(-1, IndexOf(bytes, [0xC1, 0x70, 0x11, 0x01, 0x00]));
    }

    [Fact]
    public void Write_LongName_UsesLongLengthForm()
    {
        var database = BxdFixture.EmptyDatabase();
        database.Roots.Add(new BxdItem { Flags = 0, Name = new string('n', 70000) });
        using var target = new MemoryStream();
        BxdWriter.Write(target, database);
        var bytes = target.ToArray();
        // Names of 65535 bytes or more use marker FF, 0xFFFF, then the uint32 length.
        Assert.NotEqual(-1, IndexOf(bytes, [0xFF, 0xFF, 0xFF, 0x70, 0x11, 0x01, 0x00]));
        var reread = BxdReader.Read(new MemoryStream(bytes), default);
        Assert.Equal(70000, reread.Roots[0].Name.Length);
    }

    private static int IndexOf(byte[] haystack, byte[] needle)
    {
        for (var i = 0; i + needle.Length <= haystack.Length; i++)
        {
            var match = true;
            for (var j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                return i;
            }
        }

        return -1;
    }

    [Theory]
    [MemberData(nameof(RoundTripDatabases))]
    public void RoundTrip_PreservesBytes(BxdDatabase database)
    {
        var original = BxdFixture.Serialize(database);
        var reread = BxdReader.Read(new MemoryStream(original), default);
        using var rewritten = new MemoryStream();
        BxdWriter.Write(rewritten, reread);
        Assert.Equal(original, rewritten.ToArray());
    }

    public static IEnumerable<object[]> RoundTripDatabases()
    {
        yield return new object[] { BxdFixture.EmptyDatabase() };
        yield return new object[] { BxdFixture.OneItemDatabase() };
        yield return new object[] { BxdFixture.SiblingDatabase() };
        yield return new object[] { BxdFixture.NestedDatabase(4) };
        yield return new object[] { BxdFixture.UnicodeDatabase() };
        yield return new object[] { BxdFixture.UnknownPropertyDatabase() };
        yield return new object[] { BxdFixture.LargeBlobDatabase(4096) };
    }

    [Fact]
    public async Task PluginWrite_ReadDocument_RoundTrips()
    {
        using var source = BxdFixture.StreamOf(BxdFixture.Serialize(BxdFixture.NestedDatabase(3)));
        var first = await BxdFixture.ReadReportAsync(source);

        using var target = new MemoryStream();
        await BxdFixture.WriteReportAsync(target, first.Rows);

        using var reread = BxdFixture.StreamOf(target.ToArray());
        var again = await BxdFixture.ReadReportAsync(reread);
        Assert.Equal(first.Count, again.Count);
        target.Position = 0;
        var upgraded = BxdReader.Read(target, default);
        Assert.Contains(upgraded.RootProperties, property => property.Descriptor == 0xC6);
        Assert.Equal(1, Assert.Single(upgraded.Roots).Flags & 1);
        Assert.Equal(
            first.Rows.Select(r => r["nodeId"]?.ToString()),
            again.Rows.Select(r => r["nodeId"]?.ToString()));
    }

    [Theory]
    [InlineData(CatalogItemKind.Folder)]
    [InlineData(CatalogItemKind.Media)]
    public async Task PluginWrite_UsesNativeFlagsForFolders(CatalogItemKind rootKind)
    {
        using var workspace = new SkyCD.TestSupport.TestWorkspace();
        var path = workspace.GetPath("catalog.bxd");
        var records = new[]
        {
            new CatalogItem("library", "Library", rootKind),
            new CatalogItem("music", "Music", CatalogItemKind.Folder) { ParentId = "library" },
            new CatalogItem("song", "song.mp3", CatalogItemKind.File) { ParentId = "music" },
            new CatalogItem("empty", "Empty", CatalogItemKind.Folder) { ParentId = "library" }
        };

        await new BxdPlugin().WriteAsync(path, new InMemoryCatalogRepository(records));

        await using var saved = File.OpenRead(path);
        var database = BxdReader.Read(saved, default);
        Assert.Contains(database.RootProperties, property => property.Descriptor == 0xC6);
        var library = Assert.Single(database.Roots);
        Assert.Equal(0x2001, library.Flags);
        Assert.Collection(library.Children,
            music =>
            {
                Assert.Equal("Music", music.Name);
                Assert.Equal(0x0001, music.Flags);
                Assert.Equal(0x6000, Assert.Single(music.Children).Flags);
            },
            empty =>
            {
                Assert.Equal("Empty", empty.Name);
                Assert.Equal(0x6001, empty.Flags);
            });
        using var rereadCatalog = new InMemoryCatalogRepository();
        await new BxdPlugin().ReadAsync(path, rereadCatalog);
        var reread = await rereadCatalog.Items.GetAll().ToArrayAsync();
        Assert.Equal(new[] { CatalogItemKind.Folder, CatalogItemKind.Folder, CatalogItemKind.File,
            CatalogItemKind.Folder }, reread.Select(record => record.Kind));
    }

    [Fact]
    public async Task PluginWrite_GenericRows_WritesFreshDatabase()
    {
        var rows = new List<Dictionary<string, object?>>
        {
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["nodeId"] = "media:Disk",
                ["parentId"] = null,
                ["kind"] = "media",
                ["name"] = "Disk",
                ["sizeBytes"] = "0",
                ["properties"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            },
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["nodeId"] = "file:Disk/a.txt",
                ["parentId"] = "media:Disk",
                ["kind"] = "file",
                ["name"] = "a.txt",
                ["sizeBytes"] = "0",
                ["properties"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            }
        };

        using var target = new MemoryStream();
        await BxdFixture.WriteReportAsync(target, rows);

        using var reread = BxdFixture.StreamOf(target.ToArray());
        var document = await BxdFixture.ReadReportAsync(reread);
        var root = Assert.Single(document.Rows, r => r["name"]?.ToString() == "Disk");
        var file = Assert.Single(document.Rows, r => r["name"]?.ToString() == "a.txt");
        Assert.Equal("folder", root["kind"]);
        Assert.Null(root["parentId"]);
        Assert.Equal(root["nodeId"], file["parentId"]);
    }
}
