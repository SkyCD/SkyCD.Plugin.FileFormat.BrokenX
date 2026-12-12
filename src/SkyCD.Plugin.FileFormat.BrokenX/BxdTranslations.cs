using System;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.FileFormat.BrokenX;

public sealed class BxdTranslations : IPluginCapability
{
    public BxdTranslations(ITranslationRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(BxdTranslations).Assembly,
            "SkyCD.Plugin.FileFormat.BrokenX.Translations."));
    }
}
