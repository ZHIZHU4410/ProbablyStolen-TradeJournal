using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static TradeJournal.DeskUI;

namespace TradeJournal
{
    [HarmonyPatch]
    public sealed class JournalMod : IMod
    {
        internal const string Id = "TradeJournal";
        private static Dial dial;

        public void Init(ModManifest manifest) { }

        public void OnEnable()
        {
            ModHook.OnNewGameStarted += RecordOpening;
            ModHook.OnGoingSleepEarly += Archive;
            ModHook.OnGameLoadedInit += Close;
        }

        public void OnDisable()
        {
            ModHook.OnNewGameStarted -= RecordOpening;
            ModHook.OnGoingSleepEarly -= Archive;
            ModHook.OnGameLoadedInit -= Close;
            Close();
        }

        private static void RecordOpening(string scenario)
        {
            if (!Ready) return;
            ModHelper.SetModDataInt(Id, "openingDay", Today);
            ModHelper.SetModDataInt(Id, "cash", PlayerStore.Instance.GetCash());
            ModHelper.SetModDataInt(Id, "assets", PlayerStore.Instance.GetTotalEstimatedValue());
        }

        private static void Close()
        {
            dial?.WindowHandle?.Close();
            dial = null;
        }

        internal static int Today => StoreStation.Instance.dayCounter;

        private static void Archive()
        {
            Close();
            var daily = DayInfo.Read(Today);
            if (daily.Events.Count != 0)
                ModHelper.SetModData(Id, "events." + Today, JsonUtility.ToJson(daily));
        }

        [HarmonyPostfix, HarmonyPatch(typeof(StoreEventManager), nameof(StoreEventManager.QueueFuturEvent))]
        private static void Queued(StoreEvent storeEvent, bool IsKnown)
        {
            if (!IsKnown || storeEvent == null || !Ready) return;
            dial?.Invalidate();
            if (storeEvent.negociationDatas == null || storeEvent.negociationDatas.Count == 0) return;
            string range = DayInfo.Range(storeEvent, storeEvent.startDay);
            string key = "intel." + Today;
            string previous = ModHelper.GetModData(Id, key, "");
            string line = "获悉情报    " + storeEvent.GetDisplayName() + "    " + range;
            if (!previous.Split('\n').Contains(line))
                ModHelper.SetModData(Id, key, previous.Length == 0 ? line : previous + "\n" + line);
            if (ReputationUIManager.Instance != null)
                StoreUIManager.Instance.Notify("情报已记录    " + range + "    F8");
        }

        [HarmonyPostfix, HarmonyPatch(typeof(StoreUIManager), "Update")]
        private static void Tick()
        {
            try
            {
                if (dial != null && (!Ready || !dial.Alive)) Close();
                if (Input.GetKeyDown(KeyCode.F8) && !KeyBindHelper.SuppressHotkeys && Ready)
                {
                    if (dial != null) Close();
                    else
                    {
                        CustomUIManager.Instance.CloseWindow("CounterCatalog");
                        CustomUIManager.Instance.CloseWindow("GoldEditor");
                        dial = new Dial();
                        dial.Open();
                    }
                }
                dial?.Update();
            }
            catch (Exception error)
            {
                Close();
                Debug.LogError("[TradeJournal] " + error);
            }
        }
    }

    [Serializable]
    internal sealed class DayInfo
    {
        public List<string> Events = new List<string>();
        public bool Rise, Fall, Other;
        internal string Note;
        internal string Cash, Assets;
        internal long? Net;
        internal static string NoteKey(int day) => "memo." + day;

        private static int Length(StoreEvent e) => Math.Max(1, Math.Max(e.totalDuration, e.duration));

        internal static string Range(StoreEvent e, int start)
        {
            if (e.isPermanent) return "第 " + start + " 天起 · 长期";
            int days = Length(e);
            return days == 1 ? "第 " + start + " 天" :
                $"第 {start} – {start + days - 1} 天 · 共 {days} 天";
        }

        private void Include(StoreEvent e, int start, int day)
        {
            if (e == null || !e.IsKnown || e.isHidden || e.eventType == StoreEvent.EventType.COSMETIC
                || day < start || (!e.isPermanent && day - start >= Length(e))) return;

            var lines = new List<string>();
            if (e.negociationDatas != null)
            {
                foreach (var group in e.negociationDatas.Where(n => n != null && n.value != 0).GroupBy(n => n.value))
                {
                    Rise |= group.Key > 0;
                    Fall |= group.Key < 0;
                    var names = group.Select(n => TypeHelper.GetTypeDisplayName(n.itemType)).Distinct();
                    string color = group.Key > 0 ? "#72DEB7" : "#FF8770";
                    lines.Add($"<color={color}>{group.Key:+0;-0}%</color>   " + string.Join("、", names));
                }
            }
            Other |= lines.Count == 0;
            if (lines.Count == 0 && !string.IsNullOrEmpty(e.newsDescription))
                lines.Add(e.newsDescription);
            string title = e.GetDisplayName();
            if (string.IsNullOrEmpty(title)) title = e.identifier;
            string header = $"<color=#FDC05C>{Range(e, start)}</color>     <b>{title}</b>";
            Events.Add(lines.Count == 0 ? header : header + "\n" + string.Join("\n", lines));
        }

        internal static DayInfo Read(int day)
        {
            var info = new DayInfo();
            int today = JournalMod.Today;
            var manager = StoreStation.Instance.storeEventManager;
            string history = day < today ? ModHelper.GetModData(JournalMod.Id, "events." + day) : null;
            if (!string.IsNullOrEmpty(history))
                info = JsonUtility.FromJson<DayInfo>(history) ?? info;
            else
            {
                foreach (var e in manager.GetActiveEventsForPricing())
                    info.Include(e, e.startDay, day);
                if (day >= today)
                {
                    int count = Math.Min(manager.futurEvents.Count, manager.futurEventsDay.Count);
                    for (int i = 0; i < count; i++)
                        info.Include(manager.futurEvents[i], today + manager.futurEventsDay[i], day);
                }
                string intel = ModHelper.GetModData(JournalMod.Id, "intel." + day, "");
                if (intel.Length > 0)
                {
                    info.Other = true;
                    info.Events.AddRange(intel.Split('\n'));
                }
            }
            info.Note = ModHelper.GetModData(JournalMod.Id, NoteKey(day), "");
            info.ReadBalances(day);
            return info;
        }

        private void ReadBalances(int day)
        {
            if (day > JournalMod.Today) return;
            var stats = RunStats.Current;
            int index = day - stats.seriesStartDay;
            bool current = day == JournalMod.Today;
            if (!current && (index < 0 || index >= stats.creditsByDay.Count || index >= stats.netWorthByDay.Count)) return;
            int cash = current ? PlayerStore.Instance.GetCash() : stats.creditsByDay[index];
            int assets = current ? PlayerStore.Instance.GetTotalEstimatedValue() : stats.netWorthByDay[index];
            Cash = cash.ToString("N0");
            Assets = assets.ToString("N0");
            int prior = index - 1;
            int oldCash, oldAssets;
            if (prior >= 0 && prior < stats.creditsByDay.Count && prior < stats.netWorthByDay.Count)
            {
                oldCash = stats.creditsByDay[prior];
                oldAssets = stats.netWorthByDay[prior];
            }
            else if (ModHelper.GetModDataInt(JournalMod.Id, "openingDay", -1) == day)
            {
                oldCash = ModHelper.GetModDataInt(JournalMod.Id, "cash");
                oldAssets = ModHelper.GetModDataInt(JournalMod.Id, "assets");
            }
            else return;
            Net = (long)assets - oldAssets;
            Cash += "   (" + Signed((long)cash - oldCash) + ")";
            Assets += "   (" + Signed(Net.Value) + ")";
        }

        internal static string Signed(long amount) => amount.ToString("+#,0;-#,0;0");
    }
}
