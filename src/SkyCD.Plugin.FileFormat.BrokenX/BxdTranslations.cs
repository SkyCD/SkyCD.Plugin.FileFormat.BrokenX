using SkyCD.SDK.Localization;
using System;
using SkyCD.SDK.Plugins;

namespace SkyCD.Plugin.FileFormat.BrokenX;

public sealed class BxdTranslations : IPluginCapability
{
    public BxdTranslations(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(BxdTranslations).Assembly,
            "SkyCD.Plugin.FileFormat.BrokenX.Translations."));
    }
}
