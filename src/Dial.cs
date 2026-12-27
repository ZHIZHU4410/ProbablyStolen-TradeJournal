using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using static TradeJournal.DeskUI;

namespace TradeJournal
{
    // Local coordinates are measured from the upper left of the dial.
    public sealed class Gauge : MaskableGraphic, IScrollHandler
    {
        internal const float Step = .29f;
        internal Action<int> Turn;
        internal float Position;
        internal static Vector2 Point(float angle) =>
            new Vector2(560 + 494 * Mathf.Sin(angle), -152 - 212 * (1 - Mathf.Cos(angle)));

        public void OnScroll(PointerEventData e)
        {
            float amount = e.scrollDelta.y != 0 ? e.scrollDelta.y : -e.scrollDelta.x;
            if (amount != 0) Turn(amount > 0 ? -1 : 1);
            e.Use();
        }

        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            var offset = Vector2.Perpendicular(b - a).normalized * (width / 2);
            int first = mesh.currentVertCount;
            mesh.AddVert(a + offset, tint, Vector2.zero);
            mesh.AddVert(b + offset, tint, Vector2.zero);
            mesh.AddVert(b - offset, tint, Vector2.zero);
            mesh.AddVert(a - offset, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = -96; i < 96; i++)
            {
                float a = i * Mathf.PI / 192;
                float b = (i + 1) * Mathf.PI / 192;
                Line(mesh, Point(a), Point(b), 4, Edge);
                Line(mesh, Point(a) + Vector2.down * 5, Point(b) + Vector2.down * 5, 1, Card);
            }
            float fraction = Position - Mathf.Floor(Position);
            for (int i = -42; i <= 49; i++)
            {
                float angle = (i / 8f - fraction) * Step;
                if (Mathf.Abs(angle) > Mathf.PI / 2) continue;
                var p = Point(angle);
                var inward = new Vector2(-Mathf.Sin(angle), -Mathf.Cos(angle));
                bool day = i % 8 == 0;
                Line(mesh, p, p + inward * (day ? 22 : 9), day ? 4 : 2, day ? Paper : Edge);
            }
            mesh.AddVert(new Vector2(560, -149), Amber, Vector2.zero);
            mesh.AddVert(new Vector2(548, -176), Amber, Vector2.zero);
            mesh.AddVert(new Vector2(572, -176), Amber, Vector2.zero);
            int end = mesh.currentVertCount;
            mesh.AddTriangle(end - 3, end - 2, end - 1);
        }
    }

    public sealed class Mark : MaskableGraphic
    {
        internal int Direction;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var center = rectTransform.rect.center;
            mesh.AddVert(center + new Vector2(0, 7 * Direction), color, Vector2.zero);
            mesh.AddVert(center + new Vector2(-8, -6 * Direction), color, Vector2.zero);
            mesh.AddVert(center + new Vector2(8, -6 * Direction), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
        }
    }

    internal sealed class Dial
    {
        private sealed class DateTile
        {
            internal int Day;
            internal Image Plate;
            internal TextMeshProUGUI Number, Profit;
            internal readonly List<Graphic> Marks = new List<Graphic>();
        }

        private readonly Dictionary<int, DayInfo> cache = new Dictionary<int, DayInfo>();
        private readonly List<DateTile> tiles = new List<DateTile>();
        private readonly PlayerStore owner = PlayerStore.Instance;
        private readonly int today = JournalMod.Today;
        private static readonly Color Blue = new Color32(142, 186, 251, 255);
        private int selected, shown = -1;
        private float position, velocity, refreshAt;
        private Vector3 lastSelection;
        private Gauge gauge;
        private TMP_InputField memo;
        private TextMeshProUGUI heading, cash, assets, detailTitle, detail, noteLabel;
        private ScrollRect scroll;
        internal CustomUIWindow WindowHandle { get; private set; }
        internal bool Alive => WindowHandle != null && WindowHandle.IsVisible && owner == PlayerStore.Instance
            && today == JournalMod.Today;

        internal void Open()
        {
            WindowHandle = Window(JournalMod.Id, "商行情报    /    时间线    F8", 1120, 806);
            var root = WindowHandle.ContentRoot;
            var face = Box(root, Ink, 0, 0, 1120, 376);
            gauge = Rect(face.transform, "Dial", 0, 0, 1120, 376).gameObject.AddComponent<Gauge>();
            gauge.Turn = delta => Select(selected + delta);
            Text(root, "今日   第 " + today + " 天", 24, 6, 250, 42, 20, Amber);
            Text(root, "滚轮翻动日期    ·    悬停预览    ·    点击选中", 260, 6, 600, 42, 17, Soft, TextAlignmentOptions.Center);
            ActionButton(root, "回到今天", 944, 8, 152, 40, () => Select(today));
            Box(root, Edge, 24, 55, 1072, 1);
            for (int i = 0; i < 9; i++) tiles.Add(CreateDate());
            heading = Text(gauge.transform, "", 310, 188, 500, 58, 36, Paper, TextAlignmentOptions.Center);
            cash = Text(gauge.transform, "", 210, 249, 700, 34, 21, Soft, TextAlignmentOptions.Center);
            assets = Text(gauge.transform, "", 210, 284, 700, 34, 21, Paper, TextAlignmentOptions.Center);
            ActionButton(gauge.transform, "前一天", 210, 223, 112, 44, () => Select(selected - 1));
            ActionButton(gauge.transform, "后一天", 798, 223, 112, 44, () => Select(selected + 1));
            Legend(root, 306, Mint, 1, "涨价");
            Legend(root, 442, Red, -1, "跌价");
            Legend(root, 578, Amber, 0, "事件");
            Legend(root, 714, Blue, 0, "备忘");

            Box(root, Card, 20, 388, 1080, 48);
            detailTitle = Text(root, "", 38, 388, 1040, 48, 21, Amber);
            scroll = Scroll(root, 34, 452, 1052, 236);
            detail = Text(scroll.content, "", 0, 0, 1036, 236, 20, Paper, TextAlignmentOptions.TopLeft);
            detail.richText = true;
            detail.enableWordWrapping = true;
            detail.overflowMode = TextOverflowModes.Overflow;
            detail.lineSpacing = 12;
            Box(root, Edge, 20, 700, 1080, 1);
            noteLabel = Text(root, "", 26, 705, 1060, 36, 17, Soft);
            memo = Field(root, "写一条备忘，清空即可删除", 24, 742, 1072, 180);
            memo.restoreOriginalTextOnEscape = false;
            memo.onValueChanged.AddListener(SaveMemo);
            position = today;
            Select(today);
        }

        private static Graphic Symbol(Transform root, Color color, int direction)
        {
            if (direction == 0)
            {
                var square = Box(root, color, 0, 0, 11, 11);
                square.rectTransform.pivot = new Vector2(.5f, .5f);
                square.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                return square;
            }
            var mark = Rect(root, "Change", 0, 0, 16, 16).gameObject.AddComponent<Mark>();
            mark.rectTransform.pivot = new Vector2(.5f, .5f);
            mark.color = color;
            mark.raycastTarget = false;
            mark.Direction = direction;
            return mark;
        }

        private static void Legend(Transform root, int x, Color tint, int direction, string text)
        {
            Symbol(root, tint, direction).rectTransform.anchoredPosition = new Vector2(x, -352);
            Text(root, text, x + 18, 333, 100, 38, 18, Soft);
        }

        private DateTile CreateDate()
        {
            var tile = new DateTile { Plate = Box(gauge.transform, Ink, 0, 0, 80, 86) };
            ButtonOn(tile.Plate, () => Select(tile.Day));
            var root = tile.Plate.transform;
            tile.Number = Text(root, "", 0, 0, 80, 34, 23, Paper, TextAlignmentOptions.Center);
            tile.Profit = Text(root, "", -10, 54, 100, 30, 15, Soft, TextAlignmentOptions.Center);
            tile.Marks.Add(Symbol(root, Mint, 1));
            tile.Marks.Add(Symbol(root, Red, -1));
            tile.Marks.Add(Symbol(root, Amber, 0));
            tile.Marks.Add(Symbol(root, Blue, 0));
            return tile;
        }

        private void Select(int day)
        {
            lastSelection = Input.mousePosition;
            selected = Mathf.Max(1, day);
            if (Mathf.Abs(position - selected) > 12)
            {
                position = selected + Mathf.Sign(position - selected) * 3;
                velocity = 0;
            }
            memo.SetTextWithoutNotify(Info(selected).Note);
            noteLabel.text = $"第 {selected} 天备忘    ·    随存档保存";
            shown = -1;
        }

        private void SaveMemo(string value)
        {
            if (!Alive) return;
            if (string.IsNullOrWhiteSpace(value))
                ModHelper.RemoveModData(JournalMod.Id, DayInfo.NoteKey(selected));
            else
                ModHelper.SetModData(JournalMod.Id, DayInfo.NoteKey(selected), value);
            Info(selected).Note = value;
            shown = -1;
        }

        internal void Invalidate()
        {
            cache.Clear();
            shown = -1;
        }

        private DayInfo Info(int day)
        {
            if (!cache.TryGetValue(day, out var data))
                cache[day] = data = DayInfo.Read(day);
            return data;
        }

        internal void Update()
        {
            if (Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + 1f;
                cache.Remove(today);
                if (shown == today) shown = -1;
            }
            float next = Mathf.SmoothDamp(position, selected, ref velocity, .19f, 35f, Time.unscaledDeltaTime);
            if (Mathf.Abs(next - selected) < .001f) next = selected;
            if (gauge.Position != next)
            {
                position = gauge.Position = next;
                gauge.SetVerticesDirty();
            }
            int center = Mathf.RoundToInt(position);
            int preview = selected;
            for (int i = 0; i < tiles.Count; i++)
            {
                int day = center + i - 4;
                var tile = tiles[i];
                tile.Plate.gameObject.SetActive(day > 0);
                if (day <= 0) continue;
                tile.Day = day;
                var point = Gauge.Point((day - position) * Gauge.Step);
                tile.Plate.rectTransform.anchoredPosition = point + new Vector2(-40, 89);
                if ((Input.mousePosition - lastSelection).sqrMagnitude > 4 && Mathf.Abs(position - selected) < .08f
                    && RectTransformUtility.RectangleContainsScreenPoint(tile.Plate.rectTransform, Input.mousePosition, null))
                    preview = day;
                DrawDate(tile, Info(day));
            }
            if (preview != shown) ShowDetail(preview);
        }

        private void DrawDate(DateTile tile, DayInfo info)
        {
            tile.Plate.color = tile.Day == selected ? Edge : Card;
            tile.Number.text = tile.Day == today ? "今天" : tile.Day.ToString();
            tile.Number.color = tile.Day == today || tile.Day == selected ? Amber : Paper;
            tile.Profit.text = info.Net.HasValue ? DayInfo.Signed(info.Net.Value) : "";
            tile.Profit.color = info.Net > 0 ? Mint : info.Net < 0 ? Red : Soft;
            tile.Marks[0].enabled = info.Rise;
            tile.Marks[1].enabled = info.Fall;
            tile.Marks[2].enabled = info.Other;
            tile.Marks[3].enabled = !string.IsNullOrWhiteSpace(info.Note);
            int count = 0;
            foreach (var mark in tile.Marks)
                if (mark.enabled) count++;
            float x = 40 - (count - 1) * 9;
            foreach (var mark in tile.Marks)
            {
                if (!mark.enabled) continue;
                mark.rectTransform.anchoredPosition = new Vector2(x, -44);
                x += 18;
            }
        }

        private void ShowDetail(int day)
        {
            var info = Info(day);
            string relative = day == today ? "今日" : day > today ? "预告" : "回顾";
            heading.text = $"第 {day} 天    ·    {relative}";
            cash.text = info.Cash != null ? "金币余额    " + info.Cash : day > today ? "尚未结算" : "暂无结算记录";
            assets.text = info.Assets != null ? "总资产估值    " + info.Assets : "";
            assets.color = info.Net > 0 ? Mint : info.Net < 0 ? Red : Paper;
            string body = string.Join("\n\n", info.Events);
            if (!string.IsNullOrWhiteSpace(info.Note))
                body = "<color=#8EBAFB>备忘</color>    " + info.Note.Replace("<", "＜") + "\n\n" + body;
            if (body.Length == 0) body = day < today ? "当天没有记录" : "暂无已知事件";
            if (shown > 0 && shown != day)
            {
                scroll.StopMovement();
                scroll.content.anchoredPosition = Vector2.zero;
            }
            shown = day;
            if (detail.text != body)
            {
                detail.text = body;
                float height = Mathf.Max(236, detail.GetPreferredValues(body, 1036, 10000).y + 12);
                detail.rectTransform.sizeDelta = new Vector2(1036, height);
                scroll.content.sizeDelta = new Vector2(1052, height);
            }
            detailTitle.text = $"第 {day} 天    /    {info.Events.Count} 项事件" + (day == selected ? "" : "    ·    悬停预览");
            if (scroll.content.sizeDelta.y > 236) detailTitle.text += "    ·    下方可滚动";
        }
    }
}
