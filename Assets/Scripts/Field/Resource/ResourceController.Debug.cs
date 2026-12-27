#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>자원 군락 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 종류 고르기, 이 판에 보이는 군락 수, 고른 종류의 다음 군락 (상태가 그 앞으로 옮김), 새 섬으로 바뀐 뒤 다시 보이기</summary>
    public sealed partial class ResourceController
    {
        /// <summary>고른 종류의 군락 가운데 이미 내준 것 (다 내주면 처음부터)</summary>
        readonly HashSet<ResourceView> _debugSeen = new();

        /// <summary>종류 이름 (놓은 차례)</summary>
        string[] _debugKinds;

        /// <summary>고른 종류 번호</summary>
        int _debugKind;

        /// <summary>종류 이름 (처음 물을 때 모음)</summary>
        string[] DebugKinds => _debugKinds ??= _sites.Select(site => site.Kind).Distinct().ToArray();

        #region DebugKind - 고른 종류 번호 (0부터. 바꾸면 내준 기록을 지움)
        [DebugControl("자원", "종류 번호 (0~27)")]
        int DebugKind
        {
            get => _debugKind;
            set
            {
                _debugKind = Mathf.Clamp(value, 0, DebugKinds.Length - 1);
                _debugSeen.Clear();
            }
        }
        #endregion

        #region DebugKindNow - 고른 종류의 이름과 이 판에 보이는 군락 수
        [DebugControl("자원", "고른 종류")]
        string DebugKindNow => string.Format(CultureInfo.InvariantCulture, "{0} (이 판에 {1}곳)", DebugKinds[_debugKind], DebugOf(DebugKinds[_debugKind]).Count());
        #endregion

        #region DebugShown - 이 판에 보이는 군락 수
        [DebugControl("자원", "이 판에 보이는 군락")]
        string DebugShown => string.Format(CultureInfo.InvariantCulture, "{0}곳 (놓은 것 {1}곳)", _sites.Count(site => site.gameObject.activeSelf), _sites.Length);
        #endregion

        #region DebugNext - 고른 종류에서 아직 안 내준 가장 가까운 군락 (다 내줬으면 처음부터. 이 판에 없으면 null)
        /// <param name="from">재는 자리</param>
        public ResourceView DebugNext(Vector3 from)
        {
            // 이 판에 보이는 그 종류의 군락
            ResourceView[] shown = DebugOf(DebugKinds[_debugKind]).ToArray();
            if (shown.All(_debugSeen.Contains)) _debugSeen.Clear();
            ResourceView next = shown.Where(site => !_debugSeen.Contains(site)).OrderBy(site => (site.transform.position - from).sqrMagnitude).FirstOrDefault();
            if (next != null) _debugSeen.Add(next);
            return next;
        }
        #endregion

        #region DebugReopen - 새 섬으로 바뀐 뒤 그 판에 열린 후보의 것만 다시 보임
        public void DebugReopen() => Open();
        #endregion

        #region DebugOf - 이 판에 보이는 그 종류의 군락
        /// <param name="kind">종류 이름</param>
        IEnumerable<ResourceView> DebugOf(string kind) => _sites.Where(site => site.gameObject.activeSelf && site.Kind == kind);
        #endregion
    }
}
#endif
