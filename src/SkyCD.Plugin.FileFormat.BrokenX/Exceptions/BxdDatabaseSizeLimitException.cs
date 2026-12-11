namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdDatabaseSizeLimitException()
    : BxdCorruptException("database size exceeds the safety limit.");
