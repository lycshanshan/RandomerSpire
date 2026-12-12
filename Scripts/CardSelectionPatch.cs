using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Models;

namespace RandomerSpire;

public sealed class CardSelectionPatch : IPatchMethod
{
    public static string PatchId => "weighted_cards";
    public static string Description => "按当前牌组调整随机新牌的出现概率";

    public static ModPatchTarget[] GetTargets() =>
    [
        PatchTarget.Method(typeof(CardFactory), "CreateForReward", typeof(Player), typeof(IEnumerable<CardModel>), typeof(CardCreationOptions)),
        PatchTarget.Method(typeof(CardFactory), "CreateForMerchant", typeof(Player), typeof(IEnumerable<CardModel>), typeof(IEnumerable<CardModel>), typeof(CardType)),
        PatchTarget.Method(typeof(CardFactory), "CreateForMerchant", typeof(Player), typeof(IEnumerable<CardModel>), typeof(IEnumerable<CardModel>), typeof(CardRarity)),
        PatchTarget.Method(typeof(CardFactory), "CreateRandomCardForTransform", typeof(CardModel), typeof(bool), typeof(Rng)),
        PatchTarget.Method(typeof(CardFactory), "CreateRandomCardForTransform", typeof(CardModel), typeof(IEnumerable<CardModel>), typeof(bool), typeof(Rng)),
        PatchTarget.Method<ScrollBoxes>(nameof(ScrollBoxes.GenerateRandomBundles)),
        PatchTarget.Method<DustyTome>(nameof(DustyTome.SetupForPlayer)),
        PatchTarget.AsyncMethod<TrashHeap>("Grab")
    ];

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var next = AccessTools.Method(typeof(Rng), nameof(Rng.NextItem)).MakeGenericMethod(typeof(CardModel));
        bool transform = original.Name == nameof(CardFactory.CreateRandomCardForTransform);
        var picker = AccessTools.Method(typeof(CardSelection), transform ? nameof(CardSelection.Transform) : nameof(CardSelection.Pick));
        int count = 0;
        foreach (var op in instructions)
        {
            if (!op.Calls(next))
            {
                yield return op;
                continue;
            }

            // 保留栈上的原随机数源和候选集合，只为选牌补上所属玩家或变化上下文。
            count++;
            var argument = CodeInstruction.LoadArgument(original.DeclaringType == typeof(DustyTome) ? 1 : 0);
            yield return argument.MoveLabelsFrom(op);
            if (transform)
                yield return CodeInstruction.LoadArgument(original.GetParameters().Length - 2);
            else if (original.DeclaringType?.DeclaringType == typeof(TrashHeap))
            {
                var owner = AccessTools.GetDeclaredFields(original.DeclaringType).Single(f => f.FieldType == typeof(TrashHeap));
                yield return new CodeInstruction(OpCodes.Ldfld, owner);
                yield return new CodeInstruction(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(EventModel), nameof(EventModel.Owner)));
            }
            op.opcode = OpCodes.Call;
            op.operand = picker;
            yield return op;
        }

        int expected = original.DeclaringType == typeof(ScrollBoxes) ? 2 : 1;
        if (count != expected)
            throw new InvalidOperationException($"{original.Name} 中的卡牌抽取次数与预期不符：{count}/{expected}");
    }
}
