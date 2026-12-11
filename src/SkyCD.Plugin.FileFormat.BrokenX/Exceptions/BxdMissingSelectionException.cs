namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdMissingSelectionException()
    : BxdSelectionException("no records were selected.");
