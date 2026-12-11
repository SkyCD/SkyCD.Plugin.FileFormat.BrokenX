namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdTruncatedFieldException(string what)
    : BxdCorruptException($"truncated {what}.");
