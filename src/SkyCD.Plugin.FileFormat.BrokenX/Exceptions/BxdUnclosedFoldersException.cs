namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdUnclosedFoldersException()
    : BxdCorruptException("unclosed folders at the end of the record stream.");
