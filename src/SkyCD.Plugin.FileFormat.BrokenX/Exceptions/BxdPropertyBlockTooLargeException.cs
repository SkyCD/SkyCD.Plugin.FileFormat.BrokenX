using System;

namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdPropertyBlockTooLargeException() : InvalidOperationException("A property block holds at most 255 properties.");
