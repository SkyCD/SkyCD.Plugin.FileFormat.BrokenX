namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdInvalidUtf8Exception(string what)
    : BxdCorruptException($"{what} is not valid UTF-8.");
