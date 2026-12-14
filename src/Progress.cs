using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using Newtonsoft.Json;
using UnityEngine;
using Binding = BossSequenceController.ChallengeBindings;

namespace BellheartArena
{
    // 每个对手记录全部 16 种组合。分开解开四枚印记不会被误判为四锁同场。
    internal readonly struct Medal
    {
        internal readonly int Clears;
        internal readonly Binding Earned;
        internal bool Normal => Has(Binding.None);
        internal bool Gilded => Has(Arena.AllLocks);
        internal bool Has(Binding mode) => (Clears & (1 << (int)mode)) != 0;

        internal Medal(int clears)
        {
            Clears = clears;
            Earned = Binding.None;
            for (int i = 1; i <= (int)Arena.AllLocks; i++)
                if ((clears & (1 << i)) != 0) Earned |= (Binding)i;
        }
    }

    internal sealed partial class Arena
    {
        Dictionary<string, Dictionary<string, int>> book;
        readonly Medal[] medals = new Medal[Duel.All.Length];
        string recordKey, crestTitle;
        int slotNumber;
        string saveWarning;
        bool unreadable;
        string RecordPath
        {
            get
            {
#if ARENA_PROBE
                if (testing) return Application.consoleLogPath + ".progress.json";
#endif
                return Path.Combine(Paths.ConfigPath, "BellheartArena.progress.json");
            }
        }

        static string CrestKey(int slot, string crest)
        {
            // 猎手、远航者的升级形态有各自的内部 ID，目录中仍算同一枚纹章。
            if (crest is "Hunter_v2" or "Hunter_v3") crest = "Hunter";
            if (crest == "Seafarer_v2") crest = "Seafarer";
            return slot + "/" + crest;
        }

        void ReadBook()
        {
            book = new Dictionary<string, Dictionary<string, int>>();
            if (!File.Exists(RecordPath)) return;
            try
            {
                book = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, int>>>(
                    File.ReadAllText(RecordPath)) ?? throw new JsonException("Empty progress");
            }
            catch (Exception ex)
            {
                // 不用空进度覆盖已有文件。
                unreadable = true;
                saveWarning = "Lecture des records impossible : les résultats ne seront conservés qu'en jeu";
                Logger.LogError(ex);
            }
        }

        void SelectCrest()
        {
            if (book == null) ReadBook();
            slotNumber = GM.profileID;
            string id = GM.playerData.CurrentCrestID;
            var crest = ToolItemManager.GetCrestByName(id);
            crestTitle = id switch
            {
                "Cursed" => "Maudit",
                "Cloakless" => "Sans cape",
                _ => crest ? crest.DisplayName : id
            };
            SelectPage(CrestKey(slotNumber, id));
        }

        void SelectPage(string key)
        {
            if (key == recordKey) return;
            recordKey = key;
            book.TryGetValue(key, out var page);
            for (int i = 0; i < medals.Length; i++)
            {
                int cleared = 0;
                page?.TryGetValue(Duel.All[i].Key, out cleared);
                medals[i] = new Medal(cleared);
            }
        }

        void RecordVictory()
        {
            if (medals[index].Has(bindings) && saveWarning == null) return;
            int clears = medals[index].Clears | (1 << (int)bindings);
            medals[index] = new Medal(clears);
            if (!book.TryGetValue(recordKey, out var page) || page == null)
                book[recordKey] = page = new Dictionary<string, int>();
            page[duel.Key] = clears;
            if (unreadable) return;
            try
            {
                string path = RecordPath;
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonConvert.SerializeObject(book, Formatting.Indented));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                saveWarning = null;
            }
            catch (Exception ex)
            {
                saveWarning = "Écriture des records impossible : résultats gardés en mémoire seulement";
                Logger.LogError(ex);
            }
        }
    }
}
