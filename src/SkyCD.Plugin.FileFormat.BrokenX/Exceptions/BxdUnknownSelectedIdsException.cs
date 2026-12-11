namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdUnknownSelectedIdsException(string ids)
    : BxdSelectionException($"unknown record IDs: {ids}.");
