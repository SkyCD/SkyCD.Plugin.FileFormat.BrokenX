using System.Collections.Generic;
using SkyCD.SDK.Localization;
using System;

namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdUnsupportedPropertyKindException(byte descriptor) : InvalidOperationException($"Unknown property kind for descriptor 0x{descriptor:X2}."), IExceptionTranslationArguments
{
    public IReadOnlyList<object> TranslationArguments { get; } = [descriptor];
}
