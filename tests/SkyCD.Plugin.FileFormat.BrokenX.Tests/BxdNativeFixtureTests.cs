using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.BrokenX.Models;
using SkyCD.SDK.Capabilities.FileFormats;
using Xunit;

namespace SkyCD.Plugin.FileFormat.BrokenX.Tests;

public sealed class BxdNativeFixtureTests
{
    private static readonly string FixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "skycd.bxd");
    private readonly BxdPlugin plugin = new();

    [Fact]
    public async Task Read_GenuineDatabase_ProjectsTreeAndFileMetadata()
    {
        await using var source = File.OpenRead(FixturePath);
        var document = await ReadAsync(source);
        var rows = document.Rows;
        Assert.Equal(5031, document.Summary.ImportedRecordsCount);
        Assert.Equal(5032, rows.Count);
        Assert.Equal(160, rows.Count(row => Equals(row["kind"], "folder") && !Equals(row["name"], "sample_archive.zip")));

        var directories = rows.Where(row => ((string)row["name"]!).StartsWith("empty_folder_", StringComparison.Ordinal));
        Assert.Equal(12, directories.Count());
        Assert.All(directories, row =>
        {
            Assert.Equal("folder", row["kind"]);
            Assert.DoesNotContain(rows, candidate => Equals(candidate["parentId"], row["nodeId"]));
        });

        var archive = Assert.Single(rows, row => Equals(row["name"], "sample_archive.zip"));
        Assert.Equal(10, rows.Count(row => Equals(row["parentId"], archive["nodeId"])));
        Assert.Contains(rows, row => Equals(row["name"], "emoji 😀 file name.txt"));
        Assert.Contains(rows, row => Equals(row["name"], "日本語のファイル名.txt"));
        Assert.Contains(rows, row => Equals(row["name"], "Lietuviška knyga – žąsis ir eglė.txt"));
        Assert.Contains(rows, row => Equals(row["name"], "Ελληνικά αρχείο.txt"));
        Assert.Contains(rows, row => Equals(row["name"], "Кириллица файл.dat"));
        Assert.Contains(rows, row => Equals(row["name"], new string('L', 120) + ".txt"));

        // The native attachment records one 0x8C value per scanned file. The reference
        // hash was computed from its name, size and mtime bytes in on-disk order.
        var scannedFiles = rows.Where(row => Properties(row).ContainsKey("BxdProp_8C")).ToArray();
        Assert.Equal(4861, scannedFiles.Length);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var fixedFields = new byte[8];
        foreach (var row in scannedFiles)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(row["name"] + "\0"));
            var size = uint.Parse((string)row["sizeBytes"]!, CultureInfo.InvariantCulture);
            var modified = DateTimeOffset.Parse((string)Properties(row)["last_write_time"]!, CultureInfo.InvariantCulture);
            BinaryPrimitives.WriteUInt32LittleEndian(fixedFields, size);
            BinaryPrimitives.WriteUInt32LittleEndian(fixedFields.AsSpan(4), checked((uint)modified.ToUnixTimeSeconds()));
            hash.AppendData(fixedFields);
        }

        Assert.Equal("2C0F25BD29425D3016B99DA31B2052F04F1583B831245F781ECB69D6233C4950",
            Convert.ToHexString(hash.GetHashAndReset()));
        var missingDigests = scannedFiles.Where(row => !Properties(row).ContainsKey("skycd.bxd_md5")).ToArray();
        Assert.Equal(98, missingDigests.Length);
        Assert.Equal(94, missingDigests.Count(row => Equals(row["sizeBytes"], "0")));
        Assert.Equal(new[] { "large_24MB.bin", "large_48MB.bin", "large_96MB.bin", "willow_executables_0288.msi" },
            missingDigests.Where(row => !Equals(row["sizeBytes"], "0")).Select(row => (string)row["name"]!));
        var digested = Assert.Single(scannedFiles, row => Equals(row["name"], "atlas_3d_0099.glb"));
        Assert.Equal("93a678d38517e2c50658010290e8b890", Properties(digested)["skycd.bxd_md5"]);
    }

    [Fact]
    public async Task Write_GenuineDatabase_RecreatesEveryByte()
    {
        var nativeBytes = await File.ReadAllBytesAsync(FixturePath);
        using var source = BxdFixture.StreamOf(nativeBytes);
        var document = await ReadAsync(source);
        using var target = new MemoryStream();

        var result = await plugin.WriteAsync(new FileFormatWriteRequest
        {
            Target = target,
            FormatId = "brokenx-bxd",
            Payload = document
        });

        Assert.True(result.Success, result.Error);
        Assert.Equal(nativeBytes, target.ToArray());
    }

    [Fact]
    public async Task Write_SelectedNativeRows_RecreatesSmallerDatabaseWithSameKindsOfRecords()
    {
        await using var source = File.OpenRead(FixturePath);
        var document = await ReadAsync(source);
        var rowsById = document.Rows.ToDictionary(row => (string)row["nodeId"]!, StringComparer.Ordinal);
        var selectedIds = new HashSet<string>(StringComparer.Ordinal);
        var selectedNames = new[] { "empty_folder_00", "emoji 😀 file name.txt", "large_96MB.bin", "inner_00.txt" };
        foreach (var name in selectedNames)
        {
            var row = Assert.Single(document.Rows, candidate => Equals(candidate["name"], name));
            while (selectedIds.Add((string)row["nodeId"]!) && row["parentId"] is string parentId)
            {
                row = rowsById[parentId];
            }
        }

        var selectedRows = document.Rows.Where(row => selectedIds.Contains((string)row["nodeId"]!)).ToArray();
        using var target = new MemoryStream();
        var result = await plugin.WriteAsync(new FileFormatWriteRequest
        {
            Target = target,
            FormatId = "brokenx-bxd",
            Payload = selectedRows
        });

        Assert.True(result.Success, result.Error);
        Assert.InRange(target.Length, 109L, source.Length - 1);
        Assert.Empty(BxdStructuralValidator.Validate(target.ToArray()));
        target.Position = 0;
        var recreated = await ReadAsync(target);
        Assert.Equal(selectedRows.Select(row => row["nodeId"]), recreated.Rows.Select(row => row["nodeId"]));
        Assert.Equal(selectedRows.Select(row => row["parentId"]), recreated.Rows.Select(row => row["parentId"]));
        Assert.Equal(selectedRows.Select(row => row["sizeBytes"]), recreated.Rows.Select(row => row["sizeBytes"]));
        Assert.Equal(Properties(selectedRows[0])["BxdRootProp_C6"], Properties(recreated.Rows[0])["BxdRootProp_C6"]);
    }

    private async Task<BxdReportDocument> ReadAsync(Stream source)
    {
        var result = await plugin.ReadAsync(BxdFixture.ReadRequest(source, "skycd.bxd"));
        Assert.True(result.Success, result.Error);
        return Assert.IsType<BxdReportDocument>(result.Payload);
    }

    private static Dictionary<string, object?> Properties(Dictionary<string, object?> row) =>
        Assert.IsType<Dictionary<string, object?>>(row["properties"]);
}
