namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdFieldLengthLimitException(string what)
    : BxdCorruptException($"{what} length exceeds the safety limit.");
