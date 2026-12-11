using System.Collections.Generic;
using SkyCD.SDK.Localization;
namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdDepthLimitException(int limit)
    : BxdCorruptException($"nesting depth exceeds {limit} levels."), IExceptionTranslationArguments
{
    public IReadOnlyList<object> TranslationArguments { get; } = [limit];
}
