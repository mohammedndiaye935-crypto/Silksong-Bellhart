using System;
using System.Linq;
using HarmonyLib;
using Binding = BossSequenceController.ChallengeBindings;

namespace BellheartArena
{
    internal sealed partial class Arena
    {
        internal const Binding AllLocks = Binding.Shell | Binding.Charms | Binding.Soul | Binding.Nail;
        static readonly Binding[] Locks = { Binding.Shell, Binding.Charms, Binding.Soul, Binding.Nail };
        Binding bindings;
        bool trialActive;
        bool Bound(Binding kind) => (bindings & kind) != 0;

        void PrepareBindings(PlayerData p)
        {
            if (Bound(Binding.Shell))
            {
                p.maxHealthBase = Math.Min(p.maxHealthBase, 5);
                p.maxHealth = Math.Min(p.maxHealth, 5);
            }
            if (Bound(Binding.Soul)) p.silkMax = Math.Min(p.silkMax, 9);
            // 基础针伤和部分首领的受伤倍率都读强化等级。只在临时角色上恢复到初始针。
            if (Bound(Binding.Nail)) p.nailUpgrades = 0;
            if (!Bound(Binding.Charms)) return;

            // 只改试炼副本，包括额外插槽。保留主动工具与丝技及原本的槽位顺序。
            var slots = p.ToolEquips.GetData(p.CurrentCrestID).Slots;
            if (slots != null)
                for (int i = 0; i < slots.Count; i++) slots[i] = WithoutPassive(slots[i]);
            foreach (var pair in p.ExtraToolEquips.Enumerate().ToArray())
                p.ExtraToolEquips.SetData(pair.Key, WithoutPassive(pair.Value));
        }

        static ToolCrestsData.SlotData WithoutPassive(ToolCrestsData.SlotData slot)
        {
            if (string.IsNullOrEmpty(slot.EquippedTool)) return slot;
            var tool = ToolItemManager.GetToolByName(slot.EquippedTool);
            if (tool && tool.Type is ToolItemType.Blue or ToolItemType.Yellow)
                slot.EquippedTool = null;
            return slot;
        }

        // 丝轴扩容工具会在基础值之上加丝，最终上限也须限制。
        static void SilkCapacity(PlayerData __instance, ref int __result)
        {
            if (self && self.trialActive && self.Bound(Binding.Soul) && __instance == GM.playerData)
                __result = Math.Min(__result, 9);
        }

        // AlwaysCompass 等插件可在没有装备栏位时强制返回已装备。
        // 只对试炼中已开启的护符锁覆盖这两种读取方式，不改其他插件的设置。
        static void CheckPassive(ToolItem __instance, ref bool __result)
        {
            if (__result && self && self.trialActive && self.Bound(Binding.Charms) && __instance &&
                __instance.Type is ToolItemType.Blue or ToolItemType.Yellow) __result = false;
        }

        static void CheckStatus(ToolItem ___tool, ref bool __result) => CheckPassive(___tool, ref __result);

        static void InstallBindings(Harmony h)
        {
            h.Patch(AccessTools.PropertyGetter(typeof(PlayerData), nameof(PlayerData.CurrentSilkMax)),
                postfix: new HarmonyMethod(typeof(Arena), nameof(SilkCapacity)));
            h.Patch(AccessTools.PropertyGetter(typeof(ToolItem), "IsEquipped"),
                postfix: new HarmonyMethod(typeof(Arena), nameof(CheckPassive)));
            h.Patch(AccessTools.PropertyGetter(typeof(ToolItemManager.ToolStatus), "IsEquipped"),
                postfix: new HarmonyMethod(typeof(Arena), nameof(CheckStatus)));
        }
    }
}
