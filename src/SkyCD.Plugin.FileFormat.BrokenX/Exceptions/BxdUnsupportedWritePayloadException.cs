namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdUnsupportedWritePayloadException()
    : BxdCorruptException("write payload must be a Broken X report document or node row list.");
