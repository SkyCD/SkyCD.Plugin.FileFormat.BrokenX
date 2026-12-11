using System.Collections.Generic;
using SkyCD.SDK.Localization;
namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdInvalidPropertyDescriptorException(string what, int descriptor)
    : BxdCorruptException($"{what} has invalid descriptor 0x{descriptor:X2}."), IExceptionTranslationArguments
{
    public IReadOnlyList<object> TranslationArguments { get; } = [descriptor];
}
