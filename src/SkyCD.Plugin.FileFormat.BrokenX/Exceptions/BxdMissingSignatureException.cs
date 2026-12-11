namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdMissingSignatureException()
    : BxdCorruptException("missing file signature; not a Broken X database.");
