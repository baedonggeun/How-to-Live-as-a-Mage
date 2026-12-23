using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>마법진 배치 (static pure function, 기획 마법진 노트의 그림 규칙): 주문 룬을 세 층으로 놓음 — 가운데 핵심(맨 앞 룬), 확장 띠(나머지를 카테고리 무리로 맨 위에서 시계 방향), 장식(띠 룬 23개·톱니·보석, 모든 마법진이 같음). 룬 차례는 카테고리(원소 → 대상 → 형태 → 물리 → 연산 → 시간) → 단계 → 룬 그림 차례, 원소가 둘 이상이면 같은 카테고리 안을 거꾸로 (높은 단계 먼저). 결합 룬은 재료를 맞붙은 원에 그림 (핵심이면 좌우·세모, 띠면 한 줄). 좌표는 마법진 단위 (가운데 0,0, 맨 바깥 반지름 198, y 위가 +, 각도는 맨 위에서 시계 방향 라디안). 크기 값은 모형 값 (기획 '배치 세부값' 미정). 룬 그림 경로 글자도 여기서 읽음</summary>
    public static class MagicCircleLayoutCalculator
    {
        /// <summary>맨 바깥 원 반지름 (그리기 칸·장 그림은 이 원을 칸 짧은 변에 맞춤)</summary>
        public const float Radius = 198f;

        /// <summary>장식 띠 룬 자리 수 (그림 있는 룬 23개)</summary>
        public const int BandCount = 23;

        /// <summary>가운데 겹원 안쪽 반지름 (낱개 핵심 룬의 틀)</summary>
        const float CoreRing = 63f;

        /// <summary>가운데 겹원 바깥 반지름</summary>
        const float CoreRingOuter = 67.5f;

        /// <summary>안쪽 원 반지름 (낱개 확장 룬 틀의 안쪽)</summary>
        const float InnerRing = 79f;

        /// <summary>확장 띠 반지름 (확장 룬 가운데)</summary>
        const float BandRadius = 117f;

        /// <summary>확장 룬 자리 반지름</summary>
        const float BandSeat = 30f;

        /// <summary>같은 카테고리 무리 안 룬 사이 길이</summary>
        const float GroupGap = 26f;

        /// <summary>낱개 핵심 룬 자리 반지름</summary>
        const float CoreSeat = 45f;

        /// <summary>결합 핵심 룬 재료 원 반지름</summary>
        const float CoreMember = 27.75f;

        /// <summary>룬이 하나뿐인 주문(룬 주문)의 가운데 배율</summary>
        const float SoloScale = 1.55f;

        /// <summary>홑줄 끝과 낱개 룬 가운데 사이</summary>
        const float LineEnd = 31f;

        /// <summary>홑줄 끝과 결합 룬 끝 사이</summary>
        const float LinePad = 5f;

        /// <summary>겹줄 살이 가운데 겹원 바깥에서 떨어진 거리</summary>
        const float SpokeStart = 3f;

        /// <summary>겹줄 살 두 줄 사이의 반</summary>
        const float SpokeHalf = 3f;

        /// <summary>무리 사이 점·보석 가운데 점 반지름</summary>
        const float DotRadius = 2f;

        /// <summary>낱개 핵심 룬 그림 배율 (자리 반지름 대비)</summary>
        const float CoreGlyph = 0.8f;

        /// <summary>나머지 룬 그림 배율 (자리 반지름 대비)</summary>
        const float SeatGlyph = 0.78f;

        /// <summary>장식 안쪽 원 반지름 (낱개 확장 룬 틀의 바깥)</summary>
        const float DecorInner = 160f;

        /// <summary>띠 안 원 반지름</summary>
        const float BandInner = 163f;

        /// <summary>띠 바깥 원 반지름</summary>
        const float BandOuter = 185f;

        /// <summary>띠 룬 가운데 반지름</summary>
        const float BandGlyphRadius = 174f;

        /// <summary>띠 룬 그림 배율</summary>
        const float BandGlyphScale = 9f;

        /// <summary>톱니 안쪽 반지름</summary>
        const float TeethInner = 188f;

        /// <summary>톱니 바깥 반지름</summary>
        const float TeethOuter = 195f;

        /// <summary>톱니 수</summary>
        const int TeethCount = 72;

        /// <summary>보석 반지름</summary>
        const float GemRadius = 5f;

        /// <summary>보석 수 (위에서 45도마다)</summary>
        const int GemCount = 8;

        /// <summary>결합 룬 재료를 풀어 볼 최대 깊이 (재료가 자기를 가리켜도 멈춤)</summary>
        const int MaxDepth = 4;

        /// <summary>띠 룬 사이 작은 마름모 (세로가 바깥을 향함)</summary>
        static readonly Vector2[] Diamond = { new(0f, 3f), new(2.2f, 0f), new(0f, -3f), new(-2.2f, 0f), new(0f, 3f) };

        /// <summary>룬 자리 하나 (배치하는 동안만 씀)</summary>
        sealed class Seat
        {
            /// <summary>주문 룬</summary>
            public RuneSO Rune;

            /// <summary>그리는 룬 (결합 룬이면 재료, 아니면 자기 하나)</summary>
            public List<RuneSO> Parts;

            /// <summary>핵심 자리인지</summary>
            public bool Core;

            /// <summary>재료 원 반지름 (낱개면 자리 반지름)</summary>
            public float SeatRadius;

            /// <summary>확장 띠를 따라 차지하는 길이의 반</summary>
            public float Extent;

            /// <summary>확장 띠 각도 (라디안, 맨 위에서 시계 방향)</summary>
            public float Angle;

            /// <summary>자리 가운데 (핵심은 0,0)</summary>
            public Vector2 Center;
        }

        #region Build - 주문 룬을 핵심·확장 띠에 놓고 칸·바탕 획을 만듦 (빈 칸은 건너뜀, 룬이 없으면 빈 배치)
        /// <param name="runes">주문 룬 (차례 상관없음)</param>
        public static MagicCircleSpec Build(IReadOnlyList<RuneSO> runes)
        {
            // 놓을 룬 (빈 칸 뺌)
            var sorted = new List<RuneSO>();
            if (runes != null)
                foreach (RuneSO rune in runes)
                    if (rune != null) sorted.Add(rune);
            if (sorted.Count == 0) return default;
            // 원소 룬 수
            int elements = 0;
            foreach (RuneSO rune in sorted)
                if (rune.Category == RuneCategory.Element) elements++;
            // 같은 카테고리 안 차례를 거꾸로 할지 (원소가 둘 이상)
            bool reverse = elements > 1;
            sorted.Sort((a, b) => Compare(a, b, reverse));
            // 가운데 배율 (룬이 하나뿐이면 크게)
            float coreScale = sorted.Count > 1 ? 1f : SoloScale;
            // 핵심 자리
            Seat core = MakeSeat(sorted[0], true, coreScale);
            // 확장 룬 자리 (차례대로)
            var band = new List<Seat>();
            for (int i = 1; i < sorted.Count; i++) band.Add(MakeSeat(sorted[i], false, 1f));
            // 카테고리 무리
            List<List<Seat>> groups = GroupsOf(band);
            // 무리 사이 점 각도
            List<float> dots = Lay(groups);
            // 칸, 바탕 획
            var slots = new List<MagicCircleSlotSpec>();
            var frame = new List<Vector2[]>();
            AddBase(groups, dots, coreScale, frame);
            AddSlots(core, coreScale, slots, frame);
            foreach (Seat seat in band) AddSlots(seat, coreScale, slots, frame);
            return new MagicCircleSpec(slots.ToArray(), frame.ToArray());
        }
        #endregion

        #region Decoration - 장식 획 (모든 마법진이 같음): 장식 안쪽 원·띠 안팎 원, 띠 룬 23개(윗변이 바깥, 그림 없는 자리는 비움)와 사이 마름모, 톱니 테두리와 안팎 원, 맨 바깥 원, 보석 8개
        /// <param name="runes">룬 전부 (띠 자리가 있는 그림 룬만 씀, 빈 칸은 건너뜀)</param>
        public static List<Vector2[]> Decoration(IReadOnlyList<RuneSO> runes)
        {
            // 장식 획
            var strokes = new List<Vector2[]> { Circle(Vector2.zero, DecorInner), Circle(Vector2.zero, BandInner), Circle(Vector2.zero, BandOuter) };
            // 띠 자리마다 룬 (없으면 null)
            var seats = new RuneSO[BandCount];
            if (runes != null)
                foreach (RuneSO rune in runes)
                    if (rune != null && rune.Band >= 0 && rune.Band < BandCount && rune.Strokes.Count > 0) seats[rune.Band] = rune;
            // 띠 자리 사이 각
            float step = 2f * Mathf.PI / BandCount;
            for (int i = 0; i < BandCount; i++)
            {
                // 이 자리 각, 다음 자리와 사이 각
                float a = i * step, b = a + step * 0.5f;
                if (seats[i] != null)
                    foreach (Vector2[] glyph in seats[i].Strokes) strokes.Add(Turn(glyph, BandGlyphScale, a, Polar(BandGlyphRadius, a)));
                strokes.Add(Turn(Diamond, 1f, b, Polar(BandGlyphRadius, b)));
            }
            strokes.Add(Circle(Vector2.zero, TeethInner));
            // 톱니 (안팎을 번갈아, 처음 점으로 닫음)
            var teeth = new Vector2[2 * TeethCount + 1];
            for (int i = 0; i < 2 * TeethCount; i++) teeth[i] = Polar(i % 2 == 0 ? TeethInner : TeethOuter, i * Mathf.PI / TeethCount);
            teeth[2 * TeethCount] = teeth[0];
            strokes.Add(teeth);
            strokes.Add(Circle(Vector2.zero, TeethOuter));
            strokes.Add(Circle(Vector2.zero, Radius));
            for (int k = 0; k < GemCount; k++)
            {
                // 보석 가운데
                Vector2 gem = Polar((TeethInner + TeethOuter) * 0.5f, k * 2f * Mathf.PI / GemCount);
                strokes.Add(Circle(gem, GemRadius));
                strokes.Add(Circle(gem, DotRadius));
            }
            return strokes;
        }
        #endregion

        #region Complete - 완성된 마법진 획: 장식 + 바탕 + 모든 칸의 룬 그림 (코덱스 장·메뉴 주문 도감 그림)
        /// <param name="spec">주문 배치</param>
        /// <param name="decoration">장식 획 (없으면 null)</param>
        public static List<Vector2[]> Complete(MagicCircleSpec spec, IReadOnlyList<Vector2[]> decoration)
        {
            // 완성 획
            var strokes = new List<Vector2[]>();
            if (decoration != null) strokes.AddRange(decoration);
            strokes.AddRange(spec.Frame);
            foreach (MagicCircleSlotSpec slot in spec.Slots) strokes.AddRange(slot.Template);
            return strokes;
        }
        #endregion

        #region ParseGlyph - 룬 그림 경로 글자(SVG path의 M·L·Z, 절대 좌표, y 아래가 +)를 획으로 (y를 뒤집어 위가 +. 점 2개 미만 획은 뺌, 모르는 글자를 만나면 거기서 멈춤)
        /// <param name="path">경로 글자 (비면 획 없음)</param>
        public static Vector2[][] ParseGlyph(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return Array.Empty<Vector2[]>();
            // 만든 획
            var strokes = new List<Vector2[]>();
            // 그리는 중인 획
            var current = new List<Vector2>();
            // 지금 획 첫 점 (Z로 닫을 때)
            Vector2 start = Vector2.zero;
            // 지금 명령 (M 다음 좌표는 L로 봄)
            char command = 'M';
            // 읽는 자리
            int index = 0;
            while (index < path.Length)
            {
                // 지금 글자
                char c = path[index];
                if (c == 'M' || c == 'L')
                {
                    command = c;
                    index++;
                    continue;
                }
                if (c == 'Z' || c == 'z')
                {
                    if (current.Count > 0) current.Add(start);
                    EndStroke(current, strokes);
                    command = 'M';
                    index++;
                    continue;
                }
                if (c == ',' || char.IsWhiteSpace(c))
                {
                    index++;
                    continue;
                }
                if (!ReadNumber(path, ref index, out float x)) break;
                while (index < path.Length && (path[index] == ',' || char.IsWhiteSpace(path[index]))) index++;
                if (!ReadNumber(path, ref index, out float y)) break;
                // 읽은 점 (위가 +)
                var point = new Vector2(x, -y);
                if (command == 'M')
                {
                    EndStroke(current, strokes);
                    start = point;
                    command = 'L';
                }
                current.Add(point);
            }
            EndStroke(current, strokes);
            return strokes.ToArray();
        }
        #endregion

        #region Polar - 반지름·각도(맨 위에서 시계 방향 라디안)의 점
        /// <param name="radius">반지름</param>
        /// <param name="angle">각도 (라디안)</param>
        public static Vector2 Polar(float radius, float angle) => new(radius * Mathf.Sin(angle), radius * Mathf.Cos(angle));
        #endregion

        #region Compare - 룬 차례: 카테고리 → 단계 → 룬 그림 차례 (거꾸로면 같은 카테고리 안만 거꾸로)
        /// <param name="a">룬</param>
        /// <param name="b">룬</param>
        /// <param name="reverse">같은 카테고리 안을 거꾸로 할지</param>
        static int Compare(RuneSO a, RuneSO b, bool reverse)
        {
            // 카테고리 차례
            int category = a.Category.CompareTo(b.Category);
            if (category != 0) return category;
            // 같은 카테고리 안 차례 (단계 → 룬 그림 차례)
            int inside = a.Tier != b.Tier ? a.Tier.CompareTo(b.Tier) : a.Order.CompareTo(b.Order);
            return reverse ? -inside : inside;
        }
        #endregion

        #region MakeSeat - 룬 자리 하나: 그리는 룬(결합 룬은 재료를 끝까지 풀어서), 재료 원 반지름, 확장 띠에서 차지하는 길이의 반
        /// <param name="rune">주문 룬</param>
        /// <param name="core">핵심 자리인지</param>
        /// <param name="coreScale">가운데 배율</param>
        static Seat MakeSeat(RuneSO rune, bool core, float coreScale)
        {
            // 그리는 룬
            var parts = new List<RuneSO>();
            Flatten(rune, parts, 0);
            // 재료 수, 재료 원 반지름
            int m = parts.Count;
            float r = core ? (m == 1 ? CoreSeat : CoreMember) * coreScale : BandSeat;
            return new Seat
            {
                Rune = rune,
                Parts = parts,
                Core = core,
                SeatRadius = r,
                Extent = core ? r : m * BandRadius * Mathf.Asin(r / BandRadius),
            };
        }
        #endregion

        #region Flatten - 결합 룬을 그리는 룬으로 풂 (에테르 = 빛 + 마나 → 불·전기·마나). 재료가 없거나 너무 깊으면 자기
        /// <param name="rune">풀 룬</param>
        /// <param name="parts">그리는 룬을 넣을 목록</param>
        /// <param name="depth">지금 깊이</param>
        public static void Flatten(RuneSO rune, List<RuneSO> parts, int depth)
        {
            if (rune.Materials.Count == 0 || depth >= MaxDepth)
            {
                parts.Add(rune);
                return;
            }
            // 풀기 전 수 (재료가 다 비었으면 자기를 넣으려고)
            int before = parts.Count;
            for (int i = 0; i < rune.Materials.Count; i++)
                if (rune.Materials[i] != null) Flatten(rune.Materials[i], parts, depth + 1);
            if (parts.Count == before) parts.Add(rune);
        }
        #endregion

        #region GroupsOf - 확장 룬을 차례대로 이어진 같은 카테고리끼리 무리로
        /// <param name="band">확장 룬 자리 (차례대로)</param>
        static List<List<Seat>> GroupsOf(List<Seat> band)
        {
            // 무리
            var groups = new List<List<Seat>>();
            for (int i = 0; i < band.Count; i++)
            {
                if (i > 0 && band[i - 1].Rune.Category == band[i].Rune.Category) groups[groups.Count - 1].Add(band[i]);
                else groups.Add(new List<Seat> { band[i] });
            }
            return groups;
        }
        #endregion

        #region Lay - 확장 띠 배치: 첫 무리 가운데를 맨 위에 두고 시계 방향으로, 무리 안은 GroupGap 간격, 무리 사이는 똑같이. 무리 사이 점 각도를 돌려줌
        /// <param name="groups">카테고리 무리 (자리 각도·가운데를 채움)</param>
        static List<float> Lay(List<List<Seat>> groups)
        {
            // 무리 사이 점 각도
            var dots = new List<float>();
            // 무리 수
            int m = groups.Count;
            if (m == 0) return dots;
            // 무리 안 이웃 사이 각, 무리 폭(각), 폭 합
            var steps = new float[m][];
            var widths = new float[m];
            float total = 0f;
            for (int j = 0; j < m; j++)
            {
                // 이 무리
                List<Seat> group = groups[j];
                steps[j] = new float[group.Count - 1];
                for (int i = 1; i < group.Count; i++)
                {
                    steps[j][i - 1] = (group[i - 1].Extent + group[i].Extent + GroupGap) / BandRadius;
                    widths[j] += steps[j][i - 1];
                }
                total += widths[j];
            }
            // 무리 사이 각 (똑같이)
            float gap = (2f * Mathf.PI - total) / m;
            // 지금 각 (첫 무리 가운데가 맨 위)
            float a = -widths[0] * 0.5f;
            for (int j = 0; j < m; j++)
            {
                // 이 무리
                List<Seat> group = groups[j];
                for (int i = 0; i < group.Count; i++)
                {
                    if (i > 0) a += steps[j][i - 1];
                    group[i].Angle = a;
                    group[i].Center = Polar(BandRadius, a);
                }
                // 이 무리 끝 자리, 다음 무리 첫 자리
                Seat last = group[group.Count - 1], next = groups[(j + 1) % m][0];
                dots.Add(a + (gap + (last.Extent - next.Extent) / BandRadius) * 0.5f);
                a += gap;
            }
            return dots;
        }
        #endregion

        #region AddBase - 미리 그려진 바탕: 가운데 겹원, (확장 룬이 있으면) 안쪽 원·카테고리 첫 룬 쪽 겹줄 살·같은 카테고리 이웃 사이 홑줄·무리 사이 점
        /// <param name="groups">카테고리 무리 (배치 끝)</param>
        /// <param name="dots">무리 사이 점 각도</param>
        /// <param name="coreScale">가운데 배율</param>
        /// <param name="frame">바탕 획을 넣을 목록</param>
        static void AddBase(List<List<Seat>> groups, List<float> dots, float coreScale, List<Vector2[]> frame)
        {
            frame.Add(Circle(Vector2.zero, CoreRing * coreScale));
            frame.Add(Circle(Vector2.zero, CoreRingOuter * coreScale));
            if (groups.Count == 0) return;
            frame.Add(Circle(Vector2.zero, InnerRing));
            foreach (List<Seat> group in groups)
            {
                // 카테고리 첫 룬 각도
                float a = group[0].Angle;
                // 살과 수직인 반 간격
                Vector2 side = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * SpokeHalf;
                // 살 안쪽·바깥 끝
                Vector2 from = Polar(CoreRingOuter + SpokeStart, a), to = Polar(InnerRing, a);
                frame.Add(new[] { from + side, to + side });
                frame.Add(new[] { from - side, to - side });
                for (int i = 1; i < group.Count; i++)
                    frame.Add(Arc(BandRadius, group[i - 1].Angle + LineGap(group[i - 1]) / BandRadius, group[i].Angle - LineGap(group[i]) / BandRadius));
            }
            foreach (float a in dots) frame.Add(Circle(Polar(BandRadius, a), DotRadius));
        }
        #endregion

        #region AddSlots - 룬 자리의 칸 (재료마다 하나): 가운데·배율·틀·룬 그림. 결합 룬은 재료 원도 바탕에 그림
        /// <param name="seat">룬 자리 (배치 끝)</param>
        /// <param name="coreScale">가운데 배율</param>
        /// <param name="slots">칸을 넣을 목록</param>
        /// <param name="frame">바탕 획을 넣을 목록</param>
        static void AddSlots(Seat seat, float coreScale, List<MagicCircleSlotSpec> slots, List<Vector2[]> frame)
        {
            // 재료 수, 재료 원 반지름
            int m = seat.Parts.Count;
            float r = seat.SeatRadius;
            // 룬 그림 배율
            float scale = r * (seat.Core && m == 1 ? CoreGlyph : SeatGlyph);
            for (int j = 0; j < m; j++)
            {
                // 이 칸 가운데
                Vector2 center = MemberCenter(seat, j);
                // 틀: 낱개 핵심 = 가운데 겹원 안, 낱개 확장 = 안쪽 원과 장식 안쪽 원 사이, 결합 재료 = 자기 원
                Vector2 frameCenter = m == 1 ? Vector2.zero : center;
                float inner = m == 1 && !seat.Core ? InnerRing : 0f;
                float outer = m > 1 ? r : seat.Core ? CoreRing * coreScale : DecorInner;
                slots.Add(new MagicCircleSlotSpec(seat.Parts[j], center, scale, frameCenter, inner, outer, Place(seat.Parts[j].Strokes, center, scale)));
                if (m > 1) frame.Add(Circle(center, r));
            }
        }
        #endregion

        #region MemberCenter - 재료 원 가운데: 낱개는 자리 가운데, 핵심은 둘이면 좌우·셋이면 세모(앞 둘이 밑변), 띠는 재료 차례대로 시계 방향 한 줄 (넷 이상 핵심은 둘레에 고르게)
        /// <param name="seat">룬 자리</param>
        /// <param name="j">재료 번호</param>
        static Vector2 MemberCenter(Seat seat, int j)
        {
            // 재료 수, 재료 원 반지름
            int m = seat.Parts.Count;
            float r = seat.SeatRadius;
            if (m == 1) return seat.Center;
            if (!seat.Core)
            {
                // 맞붙은 재료 사이 각
                float step = 2f * Mathf.Asin(r / BandRadius);
                return Polar(BandRadius, seat.Angle + (j - (m - 1) * 0.5f) * step);
            }
            if (m == 2) return seat.Center + new Vector2(j == 0 ? -r : r, 0f);
            if (m == 3)
            {
                // 세모 높이
                float h = Mathf.Sqrt(3f) * r;
                return seat.Center + (j == 0 ? new Vector2(-r, -h / 3f) : j == 1 ? new Vector2(r, -h / 3f) : new Vector2(0f, 2f * h / 3f));
            }
            return seat.Center + Polar(r / Mathf.Sin(Mathf.PI / m), j * 2f * Mathf.PI / m);
        }
        #endregion

        #region LineGap - 홑줄 끝이 룬 가운데에서 떨어지는 길이 (낱개 LineEnd, 결합은 끝에서 LinePad)
        /// <param name="seat">룬 자리</param>
        static float LineGap(Seat seat) => seat.Parts.Count == 1 ? LineEnd : seat.Extent + LinePad;
        #endregion

        #region Place - 룬 그림 획을 칸 가운데·배율로 옮김
        /// <param name="glyph">룬 그림 획 (y 위가 +)</param>
        /// <param name="center">칸 가운데</param>
        /// <param name="scale">배율</param>
        static Vector2[][] Place(IReadOnlyList<Vector2[]> glyph, Vector2 center, float scale)
        {
            // 옮긴 획
            var placed = new Vector2[glyph.Count][];
            for (int s = 0; s < glyph.Count; s++)
            {
                placed[s] = new Vector2[glyph[s].Length];
                for (int i = 0; i < glyph[s].Length; i++) placed[s][i] = center + glyph[s][i] * scale;
            }
            return placed;
        }
        #endregion

        #region Turn - 점을 배율만큼 키우고 시계 방향으로 돌려 옮김 (띠 룬·마름모)
        /// <param name="points">점</param>
        /// <param name="scale">배율</param>
        /// <param name="angle">돌릴 각 (라디안, 시계 방향)</param>
        /// <param name="offset">옮길 자리</param>
        static Vector2[] Turn(IReadOnlyList<Vector2> points, float scale, float angle, Vector2 offset)
        {
            // 돌림 값
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            // 돌린 점
            var turned = new Vector2[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                // 키운 점
                Vector2 p = points[i] * scale;
                turned[i] = offset + new Vector2(p.x * cos + p.y * sin, -p.x * sin + p.y * cos);
            }
            return turned;
        }
        #endregion

        #region Circle - 원 (맨 위에서 시계 방향, 처음 점으로 닫음. 점 수는 크기에 맞춰 12~96칸)
        /// <param name="center">가운데</param>
        /// <param name="radius">반지름</param>
        static Vector2[] Circle(Vector2 center, float radius)
        {
            // 칸 수
            int segments = Mathf.Clamp(Mathf.CeilToInt(radius * 0.6f), 12, 96);
            // 원 점
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++) points[i] = center + Polar(radius, i * 2f * Mathf.PI / segments);
            return points;
        }
        #endregion

        #region Arc - 원호 (시작 각에서 끝 각으로, 길이 4마다 점)
        /// <param name="radius">반지름</param>
        /// <param name="from">시작 각 (라디안)</param>
        /// <param name="to">끝 각 (라디안)</param>
        static Vector2[] Arc(float radius, float from, float to)
        {
            // 칸 수
            int segments = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) * radius / 4f));
            // 원호 점
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++) points[i] = Polar(radius, Mathf.Lerp(from, to, (float)i / segments));
            return points;
        }
        #endregion

        #region EndStroke - 그리던 획이 점 2개 이상이면 남기고 비움
        /// <param name="current">그리던 획</param>
        /// <param name="strokes">획을 넣을 목록</param>
        static void EndStroke(List<Vector2> current, List<Vector2[]> strokes)
        {
            if (current.Count >= 2) strokes.Add(current.ToArray());
            current.Clear();
        }
        #endregion

        #region ReadNumber - 수 하나를 읽고 자리를 옮김 (부호, 숫자, 점 하나까지. 못 읽으면 자리 그대로 false)
        /// <param name="text">글자</param>
        /// <param name="index">읽을 자리 (읽은 뒤로 옮김)</param>
        /// <param name="value">읽은 수</param>
        static bool ReadNumber(string text, ref int index, out float value)
        {
            // 수 시작 자리
            int begin = index;
            if (index < text.Length && (text[index] == '-' || text[index] == '+')) index++;
            // 숫자·점을 봤는지
            bool digits = false, dot = false;
            while (index < text.Length)
            {
                // 지금 글자
                char c = text[index];
                if (c >= '0' && c <= '9') digits = true;
                else if (c == '.' && !dot) dot = true;
                else break;
                index++;
            }
            if (digits && float.TryParse(text.Substring(begin, index - begin), NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return true;
            index = begin;
            value = 0f;
            return false;
        }
        #endregion
    }
}