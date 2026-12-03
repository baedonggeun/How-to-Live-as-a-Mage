using System;
using System.Collections;
using UnityEngine;

namespace Mage
{
    /// <summary>여관 침대에서 자는 연출 (Outpost 씬 Canvas/Sleep): 화면을 검게 덮고 → 다 덮이면 할 일(상태가 날짜를 넘기고 잠 깬 글을 채움) → 잠 깬 글을 띄워 잠깐 둠 → 글과 함께 걷고 끝 알림. 실제 시간</summary>
    public sealed class SleepSequence : MonoBehaviour
    {
        /// <summary>검은 화면 투명도 (같은 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] CanvasGroup _group;

        /// <summary>잠 깬 글 묶음 투명도 (Sleep/Texts. 인스펙터에서만 연결)</summary>
        [SerializeField] CanvasGroup _texts;

        /// <summary>덮거나 걷는 데 걸리는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _fadeSeconds = 0.6f;

        /// <summary>잠 깬 글을 띄우는 데 걸리는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _textSeconds = 0.3f;

        /// <summary>잠 깬 글을 두는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _holdSeconds = 2f;

        /// <summary>지금 도는 연출. 없으면 null</summary>
        Coroutine _routine;

        /// <summary>연출 중인지</summary>
        public bool IsPlaying => _routine != null;

        #region Awake - 연결 확인, 처음엔 투명·클릭 통과
        void Awake()
        {
            if (_group == null || _texts == null)
            {
                Debug.LogError("[Sleep] CanvasGroup 연결 안 됨", this);
                return;
            }
            Hide();
        }
        #endregion

        #region Play - 덮기 → onBlack → 글 띄우기 → 두기 → 걷기 → onDone. 연결이 없거나 이미 도는 중이면 안 틀고 false
        /// <param name="onBlack">다 덮였을 때 할 일 (없으면 null)</param>
        /// <param name="onDone">다 걷힌 뒤 할 일 (없으면 null)</param>
        public bool Play(Action onBlack, Action onDone)
        {
            if (_group == null || _texts == null || _routine != null) return false;
            _routine = StartCoroutine(Run(onBlack, onDone));
            return true;
        }
        #endregion

        #region Stop - 연출을 멈추고 바로 투명하게 (알림 없음. 상태를 나갈 때)
        public void Stop()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            if (_group != null && _texts != null) Hide();
        }
        #endregion

        #region Run - 덮는 동안 클릭을 막고, 덮인 뒤 할 일, 글을 띄워 두고, 걷은 뒤 끝 알림
        /// <param name="onBlack">다 덮였을 때 할 일</param>
        /// <param name="onDone">다 걷힌 뒤 할 일</param>
        IEnumerator Run(Action onBlack, Action onDone)
        {
            _group.blocksRaycasts = true;
            _texts.alpha = 0f;
            yield return FadeTo(_group, 1f, _fadeSeconds);
            onBlack?.Invoke();
            yield return FadeTo(_texts, 1f, _textSeconds);
            yield return new WaitForSecondsRealtime(_holdSeconds);
            yield return FadeTo(_group, 0f, _fadeSeconds);
            Hide();
            _routine = null;
            onDone?.Invoke();
        }
        #endregion

        #region FadeTo - 투명도를 목표까지 정해진 시간 동안 바꿈 (실제 시간)
        /// <param name="group">바꿀 투명도</param>
        /// <param name="target">목표 투명도 (0~1)</param>
        /// <param name="seconds">걸리는 시간 (초)</param>
        static IEnumerator FadeTo(CanvasGroup group, float target, float seconds)
        {
            // 시작 투명도
            float start = group.alpha;
            // 지난 시간 (초)
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, target, elapsed / seconds);
                yield return null;
            }
            group.alpha = target;
        }
        #endregion

        #region Hide - 검은 화면·글을 투명하게, 클릭 통과
        void Hide()
        {
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _texts.alpha = 0f;
        }
        #endregion
    }
}
