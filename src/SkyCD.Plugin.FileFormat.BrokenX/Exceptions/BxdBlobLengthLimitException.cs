namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdBlobLengthLimitException(string what)
    : BxdCorruptException($"{what} blob length exceeds the safety limit.");
