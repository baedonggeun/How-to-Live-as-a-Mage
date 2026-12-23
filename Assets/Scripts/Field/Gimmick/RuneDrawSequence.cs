using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>허공에 룬을 그리는 연출 (고블린 주술사·오크 주술사): 룬을 몸 앞에 나란히 놓고, 받은 비율만큼 획을 따라 선으로 보임. 첫 룬이 마주 본 사람의 왼쪽이고 그 사람에게 바르게 보임. 자기 그림이 없는 결합 룬은 그 자리에 재료 룬을 작게 나란히 그림. 언제 얼마나 그릴지는 기믹(RuneCastGimmick)이 정함</summary>
    public sealed class RuneDrawSequence : MonoBehaviour
    {
        /// <summary>룬 그림 크기 (m, 가운데에서 끝까지)</summary>
        [SerializeField, Min(0.01f)] float _size = 0.4f;

        /// <summary>룬 사이 간격 (m, 가운데에서 가운데까지)</summary>
        [SerializeField, Min(0f)] float _spacing = 0.95f;

        /// <summary>획 하나를 그리는 선 프리팹 (RuneLine.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] LineRenderer _linePrefab;

        /// <summary>만들어 둔 선 (모자라면 더 만들고, 다음 주문에 다시 씀)</summary>
        readonly List<LineRenderer> _lines = new();

        /// <summary>그리는 획 (점, 그림 가운데의 가로 자리(m)와 크기(m), 그리기 시작·끝: 첫 룬이 0~1, 다음 룬이 1~2 …). _lines와 같은 차례</summary>
        readonly List<(Vector2[] points, float x, float size, float from, float to)> _strokes = new();

        /// <summary>룬 하나에서 그릴 그림 (자기 하나, 결합 룬이면 재료). 획을 더하는 동안만 씀</summary>
        readonly List<RuneSO> _parts = new();

        /// <summary>그리는 룬 수</summary>
        int _count;

        #region Show - 이 룬들을 그리기 시작함 (아직 하나도 안 보임)
        /// <param name="runes">그릴 룬 (차례대로)</param>
        public void Show(IReadOnlyList<RuneSO> runes)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            Hide();
            _count = runes.Count;
            for (int i = 0; i < runes.Count; i++) AddRune(runes[i], i);
            while (_lines.Count < _strokes.Count) _lines.Add(Instantiate(_linePrefab, transform));
            SetProgress(0f);
        }
        #endregion

        #region AddRune - 룬 하나의 획을 더함 (획마다 길이만큼 시간을 나눠 가짐). 결합 룬은 재료 룬을 룬 하나 자리에 나란히 줄여 넣음
        /// <param name="rune">룬</param>
        /// <param name="index">몇 번째 룬인지</param>
        void AddRune(RuneSO rune, int index)
        {
            _parts.Clear();
            MagicCircleLayoutCalculator.Flatten(rune, _parts, 0);
            // 획 길이의 합
            float total = 0f;
            foreach (RuneSO part in _parts)
                for (int i = 0; i < part.Strokes.Count; i++) total += Length(part.Strokes[i]);
            // 그림 하나의 크기 (m), 첫 그림 가운데의 가로 자리 (m), 이 획을 그리기 시작하는 때
            float size = _size / _parts.Count;
            float x = (index - (_count - 1) * 0.5f) * _spacing - (_parts.Count - 1) * size;
            float from = index;
            foreach (RuneSO part in _parts)
            {
                for (int i = 0; i < part.Strokes.Count; i++)
                {
                    // 이 획을 다 그리는 때
                    float to = from + Length(part.Strokes[i]) / total;
                    _strokes.Add((part.Strokes[i], x, size, from, to));
                    from = to;
                }
                x += 2f * size;
            }
        }
        #endregion

        #region SetProgress - 전체에서 그 비율만큼 그린 모습으로 (매 프레임 불러도 새로 할당하는 메모리가 없음)
        /// <param name="progress">그린 비율 (0~1)</param>
        public void SetProgress(float progress)
        {
            // 그린 룬 수 (2.5면 셋째 룬을 반쯤 그림)
            float drawn = Mathf.Clamp01(progress) * _count;
            for (int i = 0; i < _strokes.Count; i++)
            {
                // 그릴 획
                var (points, x, size, from, to) = _strokes[i];
                Draw(_lines[i], points, x, size, Mathf.InverseLerp(from, to, drawn));
            }
        }
        #endregion

        #region Draw - 획 하나를 처음부터 그 비율까지 선으로 그림 (0이면 안 보임)
        /// <param name="line">선</param>
        /// <param name="points">획의 점</param>
        /// <param name="x">그림 가운데의 가로 자리 (m)</param>
        /// <param name="size">그림 크기 (m)</param>
        /// <param name="ratio">그린 비율 (0~1)</param>
        static void Draw(LineRenderer line, Vector2[] points, float x, float size, float ratio)
        {
            line.enabled = ratio > 0f;
            if (ratio <= 0f) return;
            // 더 그릴 길이
            float left = Length(points) * ratio;
            line.positionCount = 1;
            line.SetPosition(0, Place(points[0], x, size));
            for (int i = 1; i < points.Length && left > 0f; i++)
            {
                // 이번 마디의 길이
                float length = Vector2.Distance(points[i - 1], points[i]);
                line.positionCount = i + 1;
                line.SetPosition(i, Place(Vector2.Lerp(points[i - 1], points[i], left / length), x, size));
                left -= length;
            }
        }
        #endregion

        #region Place - 룬 그림의 점이 놓일 자리 (이 오브젝트 기준)
        /// <param name="point">룬 그림의 점 (대략 -1~1)</param>
        /// <param name="x">그림 가운데의 가로 자리 (m)</param>
        /// <param name="size">그림 크기 (m)</param>
        static Vector3 Place(Vector2 point, float x, float size) => new(x + point.x * size, point.y * size, 0f);
        #endregion

        #region Length - 획 길이 (룬 그림 단위)
        /// <param name="points">획의 점</param>
        static float Length(Vector2[] points)
        {
            // 마디 길이의 합
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += Vector2.Distance(points[i - 1], points[i]);
            return length;
        }
        #endregion

        #region Hide - 그리던 룬을 다 지움 (선은 남겨 두고 다시 씀)
        public void Hide()
        {
            _strokes.Clear();
            foreach (LineRenderer line in _lines) line.enabled = false;
        }
        #endregion
    }
}
