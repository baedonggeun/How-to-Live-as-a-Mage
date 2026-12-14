using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>칸 판정 결과</summary>
    public enum SpellSlotJudge
    {
        /// <summary>아직 덜 그림 (선은 그대로)</summary>
        Pending,

        /// <summary>룬이 켜짐 (80% 넘게 따라 그림)</summary>
        Lit,

        /// <summary>틀(원)을 넘음 (그 칸 선을 지움)</summary>
        Crossed,

        /// <summary>룬 그림에서 먼 선이 많음 (그 칸 선을 지움)</summary>
        Stray,
    }

    /// <summary>마법진 칸 판정 (static pure function): 그은 획은 무게중심에 가장 가까운 칸으로 감. 칸에 쌓인 선이 틀을 넘으면 Crossed, 룬 그림에서 먼 점이 많으면 Stray, 룬 그림 점의 80%가 가까이 덮이면 Lit, 아니면 Pending. 거리는 칸 룬 그림 배율 대비 (임시 값). 좌표는 마법진 단위</summary>
    public static class SpellSlotJudgeCalculator
    {
        /// <summary>틀 여유 (마법진 단위. 틀 선 굵기만큼은 봐줌)</summary>
        public const float FrameSlack = 3f;

        /// <summary>룬이 켜지는 덮인 비율</summary>
        public const float LitCoverage = 0.8f;

        /// <summary>다시 뽑는 점 간격 (룬 그림 배율 대비)</summary>
        const float StepRatio = 0.05f;

        /// <summary>룬 그림 점이 덮였다고 보는 거리 (룬 그림 배율 대비)</summary>
        const float HitRatio = 0.2f;

        /// <summary>그은 점이 룬 그림에서 멀다고 보는 거리 (룬 그림 배율 대비)</summary>
        const float StrayRatio = 0.35f;

        /// <summary>먼 점 비율이 이보다 크면 Stray</summary>
        const float StrayLimit = 0.1f;

        #region Nearest - 획 무게중심에 가장 가까운 칸 번호 (칸이나 점이 없으면 -1)
        /// <param name="spec">주문 배치</param>
        /// <param name="stroke">그은 획 (마법진 단위)</param>
        public static int Nearest(MagicCircleSpec spec, IReadOnlyList<Vector2> stroke)
        {
            if (stroke == null || stroke.Count == 0 || spec.Slots.Count == 0) return -1;
            // 무게중심
            Vector2 sum = Vector2.zero;
            foreach (Vector2 p in stroke) sum += p;
            Vector2 centroid = sum / stroke.Count;
            // 가장 가까운 칸, 그 거리 제곱
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < spec.Slots.Count; i++)
            {
                // 이 칸까지 거리 제곱
                float distance = (spec.Slots[i].Center - centroid).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region Judge - 칸에 쌓인 선 판정: 틀을 넘은 점이 있으면 Crossed, 먼 점 비율이 한도를 넘으면 Stray, 덮인 비율이 80% 이상이면 Lit, 아니면 Pending (선이 없으면 Pending)
        /// <param name="slot">칸</param>
        /// <param name="strokes">그 칸에 쌓인 선 (마법진 단위)</param>
        public static SpellSlotJudge Judge(MagicCircleSlotSpec slot, IReadOnlyList<Vector2[]> strokes)
        {
            if (strokes == null || strokes.Count == 0) return SpellSlotJudge.Pending;
            foreach (Vector2[] stroke in strokes)
                foreach (Vector2 p in stroke)
                    if (!slot.IsInside(p, FrameSlack)) return SpellSlotJudge.Crossed;
            // 다시 뽑는 간격
            float step = StepRatio * slot.Scale;
            // 그은 점, 룬 그림 점
            List<Vector2> drawn = Sample(strokes, step);
            List<Vector2> template = Sample(slot.Template, step);
            if (drawn.Count == 0 || template.Count == 0) return SpellSlotJudge.Pending;
            // 덮였다고 보는 거리 제곱, 멀다고 보는 거리 제곱
            float hit = HitRatio * slot.Scale, stray = StrayRatio * slot.Scale;
            float hitSq = hit * hit, straySq = stray * stray;
            // 먼 그은 점 수
            int far = 0;
            foreach (Vector2 d in drawn)
                if (MinDistanceSq(d, template) > straySq) far++;
            if ((float)far / drawn.Count > StrayLimit) return SpellSlotJudge.Stray;
            // 덮인 룬 그림 점 수
            int covered = 0;
            foreach (Vector2 t in template)
                if (MinDistanceSq(t, drawn) <= hitSq) covered++;
            return (float)covered / template.Count >= LitCoverage ? SpellSlotJudge.Lit : SpellSlotJudge.Pending;
        }
        #endregion

        #region Sample - 획마다 길이 기준 간격으로 다시 뽑아 한 목록으로 (점 1개짜리 획은 그 점 하나)
        /// <param name="strokes">획</param>
        /// <param name="step">점 간격 (0보다 커야 함)</param>
        static List<Vector2> Sample(IReadOnlyList<Vector2[]> strokes, float step)
        {
            // 뽑은 점
            var points = new List<Vector2>();
            if (strokes == null || !(step > 0f)) return points;
            foreach (Vector2[] stroke in strokes)
            {
                if (stroke == null || stroke.Length == 0) continue;
                // 이 획 점 수
                int count = Mathf.Max(2, Mathf.CeilToInt(PathLength(stroke) / step) + 1);
                points.AddRange(Resample(stroke, count));
            }
            return points;
        }
        #endregion

        #region MinDistanceSq - 점에서 점 목록까지 가장 가까운 거리 제곱
        /// <param name="point">점</param>
        /// <param name="points">점 목록 (1개 이상)</param>
        static float MinDistanceSq(Vector2 point, List<Vector2> points)
        {
            // 지금까지 가장 가까운 거리 제곱
            float best = float.PositiveInfinity;
            foreach (Vector2 p in points)
            {
                // 이 점까지 거리 제곱
                float distance = (p - point).sqrMagnitude;
                if (distance < best) best = distance;
            }
            return best;
        }
        #endregion

        #region PathLength - 점 줄 길이 (null이면 0)
        /// <param name="points">점 줄</param>
        public static float PathLength(IReadOnlyList<Vector2> points)
        {
            if (points == null) return 0f;
            // 지금까지 길이
            float length = 0f;
            for (int i = 1; i < points.Count; i++) length += Vector2.Distance(points[i - 1], points[i]);
            return length;
        }
        #endregion

        #region Resample - 획 하나를 길이 기준 count개 점으로 다시 뽑음 (길이가 0이면 첫 점 count개)
        /// <param name="points">획 (점 1개 이상)</param>
        /// <param name="count">뽑을 점 수 (2 이상)</param>
        public static Vector2[] Resample(IReadOnlyList<Vector2> points, int count)
        {
            if (points == null || points.Count == 0) throw new ArgumentException("빈 획", nameof(points));
            if (count < 2) throw new ArgumentOutOfRangeException(nameof(count), count, "점 수는 2 이상");
            // 다시 뽑는 중인 점 (사이에 새 점을 끼워 넣음)
            var pts = new List<Vector2>(points);
            // 점 사이 간격
            float interval = PathLength(pts) / (count - 1);
            if (!(interval > 0f)) return Fill(pts[0], count);
            // 뽑은 점
            var result = new List<Vector2>(count) { pts[0] };
            // 마지막으로 뽑은 뒤 지난 길이
            float walked = 0f;
            Walk(pts, interval, ref walked, result);
            return Finish(result, pts[pts.Count - 1], count);
        }
        #endregion

        #region Walk - 점 줄을 따라가며 간격마다 점을 뽑아 넣음 (뽑은 자리를 줄에 끼워 거기서 다시 셈)
        /// <param name="pts">따라갈 점 줄 (뽑은 점이 끼워짐)</param>
        /// <param name="interval">점 사이 간격</param>
        /// <param name="walked">마지막으로 뽑은 뒤 지난 길이 (이어서 씀)</param>
        /// <param name="result">뽑은 점을 넣을 목록</param>
        static void Walk(List<Vector2> pts, float interval, ref float walked, List<Vector2> result)
        {
            for (int i = 1; i < pts.Count; i++)
            {
                // 이번 선분
                Vector2 a = pts[i - 1], b = pts[i];
                float d = Vector2.Distance(a, b);
                if (walked + d >= interval && d > 0f)
                {
                    // 간격이 차는 자리
                    Vector2 q = a + (interval - walked) / d * (b - a);
                    result.Add(q);
                    pts.Insert(i, q);
                    walked = 0f;
                }
                else
                {
                    walked += d;
                }
            }
        }
        #endregion

        #region Finish - 모자라면 마지막 점으로 채우고 넘치면 자름 (반올림 오차)
        /// <param name="result">뽑은 점</param>
        /// <param name="last">채울 점</param>
        /// <param name="count">점 수</param>
        static Vector2[] Finish(List<Vector2> result, Vector2 last, int count)
        {
            while (result.Count < count) result.Add(last);
            if (result.Count > count) result.RemoveRange(count, result.Count - count);
            return result.ToArray();
        }
        #endregion

        #region Fill - 같은 점 count개
        /// <param name="point">채울 점</param>
        /// <param name="count">점 수</param>
        static Vector2[] Fill(Vector2 point, int count)
        {
            // 같은 점 배열
            var result = new Vector2[count];
            for (int i = 0; i < count; i++) result[i] = point;
            return result;
        }
        #endregion
    }
}