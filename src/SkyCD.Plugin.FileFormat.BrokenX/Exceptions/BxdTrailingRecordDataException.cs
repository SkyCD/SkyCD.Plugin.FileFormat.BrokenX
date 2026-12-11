namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdTrailingRecordDataException()
    : BxdCorruptException("trailing data after the last item record.");
