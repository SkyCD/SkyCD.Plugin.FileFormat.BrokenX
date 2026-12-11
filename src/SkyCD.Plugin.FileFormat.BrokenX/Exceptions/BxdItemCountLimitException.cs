using System.Collections.Generic;
using SkyCD.SDK.Localization;
namespace SkyCD.Plugin.FileFormat.BrokenX.Exceptions;

public sealed class BxdItemCountLimitException(long itemCount)
    : BxdCorruptException($"item count {itemCount} exceeds the safety limit."), IExceptionTranslationArguments
{
    public IReadOnlyList<object> TranslationArguments { get; } = [itemCount];
}
