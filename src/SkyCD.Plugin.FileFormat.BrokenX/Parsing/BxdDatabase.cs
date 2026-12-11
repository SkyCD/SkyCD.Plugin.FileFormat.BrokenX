using System;
using System.Collections.Generic;
using SkyCD.Plugin.FileFormat.BrokenX.Models;

namespace SkyCD.Plugin.FileFormat.BrokenX.Parsing;

/// <summary>
/// A Broken X database: root properties plus top-level item records.
/// </summary>
public sealed class BxdDatabase
{
    public List<BxdProperty> RootProperties { get; } = [];

    internal bool UsesNativeRecordFlags => RootProperties.Exists(property =>
        property.Descriptor == BxdFormat.CategoriesPropertyDescriptor &&
        property.RawBytes.AsSpan().StartsWith("Broken X Categories\r\n\x1a\0"u8));

    public List<BxdItem> Roots { get; } = [];
}
