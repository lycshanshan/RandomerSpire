using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;
using static STS2RitsuLib.Settings.ModSettingsText;

namespace RandomerSpire;

public enum Strength { Low, Medium, High, ExtraHigh, Ultra }

public sealed class Preferences
{
    public Strength Intensity { get; set; } = Strength.Medium;
    public string TagsPath { get; set; } = "";
    public string CardsPath { get; set; } = "";
}

internal static class Settings
{
    private const string Key = "settings";
    private static readonly string DirectoryPath = Path.Combine(ModManager.Mods.First(mod =>
        mod.manifest?.id == Entry.ModId && mod.state is ModLoadState.None or ModLoadState.Loaded).path, "data");
    private static string _status = "";
    internal static TagTable? Data { get; private set; }
    internal static Preferences Current => RitsuLibFramework.GetDataStore(Entry.ModId).Get<Preferences>(Key);

    internal static void Register()
    {
        using (RitsuLibFramework.BeginModDataRegistration(Entry.ModId))
        {
            RitsuLibFramework.GetDataStore(Entry.ModId).Register(Key, "settings.json", SaveScope.Global,
                defaultFactory: () => new Preferences(), autoCreateIfMissing: true);
        }
        var settings = Current;
        if (!Enum.IsDefined(settings.Intensity))
            settings.Intensity = Strength.Medium;
        Reload(settings);
        RitsuLibFramework.RegisterModSettings(Entry.ModId, page => page
            .WithTitle(Literal(Entry.ModId))
            .WithModDisplayName(Literal(Entry.ModId))
            .AddSection("cards", section => section.WithTitle(Literal("卡牌出现概率"))
                .AddChoice("strength", Literal("调整强度"), Bind(s => s.Intensity, (s, v) => s.Intensity = v),
                    new ModSettingsChoiceOption<Strength>[]
                    {
                        new(Strength.Low, Literal("低 · Low")),
                        new(Strength.Medium, Literal("中 · Medium")),
                        new(Strength.High, Literal("高 · High")),
                        new(Strength.ExtraHigh, Literal("极高 · Extra High")),
                        new(Strength.Ultra, Literal("Ultra"))
                    }, Literal("仅对原版六角色的单人对局生效，每日挑战除外。调整从下次生成新牌时生效。")))
            .AddSection("data", section => section.WithTitle(Literal("标签数据"))
                .AddString("tags", Literal("标签定义"), FileBinding(s => s.TagsPath, (s, v) => s.TagsPath = v),
                    Literal("data/tags.JSON"), 4096, Literal("填写完整文件路径，留空使用随模组安装的文件。"))
                .AddString("cards", Literal("卡牌标签"), FileBinding(s => s.CardsPath, (s, v) => s.CardsPath = v),
                    Literal("data/card-tags.JSON"), 4096)
                .AddButton("reload", Literal("数据文件"), Literal("重新加载"), host =>
                {
                    Reload(Current);
                    host.RequestRefresh();
                })
                .AddParagraph("status", Dynamic(() => Entry.Enabled ? _status : "模组未启用，请检查游戏和 RitsuLib 版本。"))));
    }

    private static ModSettingsValueBinding<Preferences, T> Bind<T>(Func<Preferences, T> get, Action<Preferences, T> set) =>
        new(Entry.ModId, Key, SaveScope.Global, get, set);

    private static ModSettingsValueBinding<Preferences, string> FileBinding(Func<Preferences, string> get, Action<Preferences, string> set) =>
        Bind(get, (s, path) =>
        {
            set(s, path.Trim().Trim('"'));
            Reload(s);
        });

    private static string Resolve(string path, string filename)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            var local = Path.Combine(DirectoryPath, filename + ".json");
            return File.Exists(local) ? local : Path.ChangeExtension(local, ".JSON");
        }
        if (!Path.IsPathFullyQualified(path))
            throw new InvalidDataException($"{filename}.json 需要完整文件路径。");
        return path;
    }

    private static void Reload(Preferences settings)
    {
        try
        {
            Data = TagTable.Load(Resolve(settings.TagsPath, "tags"), Resolve(settings.CardsPath, "card-tags"));
            _status = $"已加载 {Data.TagCount} 个标签，{Data.CardCount} 张卡牌。";
            Log.Info($"{Entry.ModId} {_status}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            Data = null;
            _status = $"已恢复原版概率。{ex.Message}";
            Log.Warn($"{Entry.ModId} {_status}");
        }
    }
}
