using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TeamCherry.Localization;
using TeamCherry.SharedUtils;
using UnityEngine;

namespace BellheartArena
{
    // 只挂在钟心镇愿望板上。没有日记条目、交付脚本或原版愿望计数。
    internal sealed class TrialWish : FullQuestBase
    {
        internal QuestType Kind;
        public override QuestType QuestType => Kind;
        public override bool IsAvailable => true;
        public override bool IsAccepted => false;
        public override bool IsHidden => false;
        public override bool HasBeenSeen { get; set; }
        public override bool CanComplete => PlayerData.instance.geo >= 1;
        protected override void OnEnable() { }
        protected override void OnDisable() { }
        public override string GetDescription(ReadSource source) =>
            "Offrez un chapelet et les adversaires d'antan renaîtront au son des cloches.\n\n" +
            "Assis au banc de la ville, appuyez sur F8 (ou sur L3 + R3) pour entrer dans l'arène.\n\n" +
            "—— GPT-6.3 Astra";
    }

    internal sealed partial class Arena
    {
        const string WishKey = Id + ".unlocked";
        TrialWish wish;
        float welcomeUntil;

        static bool Unlocked(SceneData scene) => scene.PersistentBools.GetValueOrDefault(Home, WishKey);
        static void Unlock(SceneData scene) => scene.PersistentBools.SetValue(new PersistentItemData<bool>
        {
            SceneName = Home,
            ID = WishKey,
            Value = true
        });

        // 复用捐赠愿望的念珠图标、计数器和确认窗口。自绘钟印沿用愿望图标的世界尺寸。
        TrialWish CreateWish()
        {
            var donation = QuestManager.GetAllQuests().OfType<FullQuestBase>()
                .First(q => q.IsDonateType && q.Targets.Any(t => t.Counter is QuestTargetCurrency c && c.CurrencyType == CurrencyType.Money));
            var money = donation.Targets.Select(t => t.Counter).OfType<QuestTargetCurrency>().First(c => c.CurrencyType == CurrencyType.Money);
            var image = Texture("wish");
            var icon = Sprite.Create(image, new Rect(0, 0, image.width, image.height), Vector2.one * .5f,
                image.height / donation.QuestType.Icon.bounds.size.y, 0, SpriteMeshType.FullRect);
            icon.hideFlags = HideFlags.HideAndDontSave;
            var item = ScriptableObject.CreateInstance<TrialWish>();
            item.hideFlags = HideFlags.HideAndDontSave;
            item.name = WishKey;
            item.Kind = QuestType.Create(new LocalisedString(Id, "Type"), icon, Gold, icon, icon);
            item.Kind.hideFlags = HideFlags.HideAndDontSave;
            AccessTools.Field(typeof(QuestType), "isDonateType").SetValue(item.Kind, true);
            AccessTools.Field(typeof(BasicQuestBase), "displayName").SetValue(item, new LocalisedString(Id, "Title"));
            AccessTools.Field(typeof(FullQuestBase), "targets").SetValue(item, new[] {
                new FullQuestBase.QuestTarget { Counter = money, Count = 1, AltTest = new PlayerDataTest() }
            });
            AccessTools.Field(typeof(FullQuestBase), "descCounterType").SetValue(item, FullQuestBase.DescCounterTypes.None);
            AccessTools.Field(typeof(FullQuestBase), "listCounterType").SetValue(item, FullQuestBase.ListCounterTypes.None);
            AccessTools.Field(typeof(FullQuestBase), "rewardIconType").SetValue(item, FullQuestBase.IconTypes.None);
            // 这些原本由 Unity 反序列化的可选值，在运行时创建的愿望中需要手动初始化。
            foreach (string field in new[] { "overrideFontSize", "overrideParagraphSpacing", "overrideParagraphSpacingShort" })
                AccessTools.Field(typeof(FullQuestBase), field).SetValue(item, new OverrideFloat());
            return item;
        }

        // 在原版筛选、缓存完成后追加，保留原任务的顺序和可见性。
        static void OfferWish(QuestBoardInteractable __instance, FullQuestBase ___donateQuest, ref IReadOnlyCollection<QuestGroupBase> __result)
        {
            if (__instance.gameObject.scene.name != Home || Unlocked(GM.sceneData) || ___donateQuest is TrialWish) return;
            var sheets = (Dictionary<string, Dictionary<string, string>>)AccessTools.Field(typeof(TeamCherry.Localization.Language), "_currentEntrySheets").GetValue(null);
            if (!sheets.ContainsKey(Id)) sheets[Id] = new Dictionary<string, string> { ["Title"] = "Pacte de l'écho", ["Type"] = "Épreuve" };
            if (!self.wish) self.wish = self.CreateWish();
            var list = __result.ToList();
            list.Add(self.wish);
            __result = list;
        }

        // 原版愿望板至多三行。第七项出现时只重排这四行，避免选框压到下方的按钮提示。
        static void FitWish(List<InventoryItemGrid.GridSection> newCollections)
        {
            if (newCollections.Count != 1) return;
            var items = newCollections[0].Items;
            if (items.Count != 7 || !(items[6] is InventoryItemQuest last) || !(last.Quest is TrialWish)) return;
            float top = items[0].transform.localPosition.y;
            foreach (var item in items)
            {
                var pos = item.transform.localPosition;
                pos.y = Mathf.Lerp(top, pos.y, .80f);
                item.transform.localPosition = pos;
            }
        }

        // 原版在确认并收起愿望板之后才开始交付。截取我们自己的捐赠，让原版照常恢复交互。
        static void SettleWish(ref FullQuestBase ___donateQuest, QuestItemBoard ___questBoard)
        {
            if (!(___donateQuest is TrialWish item)) return;
            ___donateQuest = null;
            ___questBoard.HideCurrencyCounters(item);
            if (!item.CanComplete || Unlocked(GM.sceneData)) return;
            // 仅此笔费用直接扣取。无限念珠插件可能跳过通用 TakeGeo 处理。
            CurrencyCounter.RefreshStartCount(CurrencyType.Money);
            GM.playerData.geo--;
            Unlock(GM.sceneData);
            GM.QueueSaveGame();
            GM.DoQueuedSaveGame();
            CurrencyCounter.Take(1, CurrencyType.Money);
            ___questBoard.UpdateList();
            self.welcomeUntil = Time.realtimeSinceStartup + 7f;
        }

        static void InstallWish(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(QuestBoardInteractable), "GetDisplayedQuests"),
                postfix: new HarmonyMethod(typeof(Arena), nameof(OfferWish)));
            h.Patch(AccessTools.Method(typeof(QuestBoardInteractable), "OnEndDialogue"),
                prefix: new HarmonyMethod(typeof(Arena), nameof(SettleWish)));
            h.Patch(AccessTools.Method(typeof(InventoryItemGrid), "Setup", new[] { typeof(List<InventoryItemGrid.GridSection>) }),
                postfix: new HarmonyMethod(typeof(Arena), nameof(FitWish)));
        }
    }
}
