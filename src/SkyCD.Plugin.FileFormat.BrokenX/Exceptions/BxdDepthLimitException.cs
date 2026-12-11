namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdDepthLimitException(int limit)
    : BxdCorruptException($"nesting depth exceeds {limit} levels.");
