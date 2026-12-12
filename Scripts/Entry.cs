using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Patching.Core;

namespace RandomerSpire;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    public const string ModId = "RandomerSpire";
    internal static bool Enabled { get; private set; } = true;

    public static void Initialize()
    {
        Settings.Register();
        var patcher = RitsuLibFramework.CreatePatcher(ModId, "card_selection");
        patcher.RegisterPatch<CardSelectionPatch>();
        RitsuLibFramework.ApplyRequiredPatcher(patcher, () => Enabled = false);
    }
}
