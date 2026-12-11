using System;

namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdUnsupportedPropertyKindException(byte descriptor) : InvalidOperationException($"Unknown property kind for descriptor 0x{descriptor:X2}.");
