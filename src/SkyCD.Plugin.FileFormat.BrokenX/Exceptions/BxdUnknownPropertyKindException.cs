using System.Collections.Generic;
using SkyCD.SDK.Localization;
namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdUnknownPropertyKindException(int descriptor)
    : BxdCorruptException($"unknown property kind for descriptor 0x{descriptor:X2}."), IExceptionTranslationArguments
{
    public IReadOnlyList<object> TranslationArguments { get; } = [descriptor];
}
