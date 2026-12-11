namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdInvalidPropertyDescriptorException(string what, int descriptor)
    : BxdCorruptException($"{what} has invalid descriptor 0x{descriptor:X2}.");
