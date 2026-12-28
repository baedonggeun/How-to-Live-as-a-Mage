using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>차원문 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 판 데이터와 차원문 표지, 열린 자리를 묻는 함수를 받아, 차원문을 그 판에 열린 후보 자리에 놓고 둘레의 변이한 지역을 물들임 (어디에 열렸는지는 생태계가 새 게임 첫날 뽑음). 마법사가 문에서 36m 안(같은 층)에 들어오면 발견: 판 데이터에 남기고 Found로 지역 번호를 알림. 지도에 보일 발견한 자리를 줌</summary>
    public sealed partial class PortalService
    {
        /// <summary>이 거리 안에 들어오면 발견 (m)</summary>
        const float FindRadius = 36f;

        /// <summary>차원문 판 데이터</summary>
        readonly PortalEntry _data;

        /// <summary>차원문 표지</summary>
        readonly PortalView[] _portals;

        /// <summary>그 차원문이 후보 자리 가운데 몇째에 열렸는지 (차원문 id로 물음)</summary>
        readonly Func<string, int> _openedSite;

        /// <summary>차원문 수 (빈 칸 뺌)</summary>
        public int Total { get; }

        /// <summary>발견한 차원문 수</summary>
        public int FoundCount => _data.Found.Count;

        /// <summary>차원문을 발견함 (그 차원문 지역 번호)</summary>
        public event Action<int> Found;

        #region PortalService - 판 데이터·차원문 표지·열린 자리를 묻는 함수를 받고 차원문 수를 셈
        /// <param name="data">차원문 판 데이터</param>
        /// <param name="portals">차원문 표지</param>
        /// <param name="openedSite">그 차원문이 후보 자리 가운데 몇째에 열렸는지</param>
        public PortalService(PortalEntry data, PortalView[] portals, Func<string, int> openedSite)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _portals = portals ?? throw new ArgumentNullException(nameof(portals));
            _openedSite = openedSite ?? throw new ArgumentNullException(nameof(openedSite));
            // 빈 칸 뺀 차원문 수
            int total = 0;
            foreach (PortalView portal in _portals)
                if (portal != null) total++;
            Total = total;
        }
        #endregion

        #region Place - 차원문을 열린 후보 자리에 놓고 (빈 칸·id나 그 후보 자리가 없는 표지는 경고 후 건너뜀), 거기서 잰 변이한 지역을 폄
        public void Place()
        {
            foreach (PortalView portal in _portals)
            {
                // 몇째 후보 자리인지
                int index = portal != null && !string.IsNullOrEmpty(portal.Id) ? _openedSite(portal.Id) : 0;
                if (portal == null || string.IsNullOrEmpty(portal.Id) || portal.Sites == null || index >= portal.Sites.Length)
                {
                    Debug.LogWarning("[Portal] 비었거나 id·후보 자리가 없는 차원문 표지", portal);
                    continue;
                }
                portal.transform.SetPositionAndRotation(portal.Sites[index].position, portal.Sites[index].rotation);
                if (portal.Area != null) portal.Area.Open(index);
            }
            ShowAreas();
        }
        #endregion

        #region Check - 아직 발견 안 한 차원문 중 마법사 자리에서 36m 안(같은 층)이면 발견: 판 데이터에 남기고 지역 번호를 알림
        /// <param name="position">마법사 자리</param>
        public void Check(Vector3 position)
        {
            foreach (PortalView portal in _portals)
            {
                if (portal == null || string.IsNullOrEmpty(portal.Id) || _data.Found.Contains(portal.Id)) continue;
                // 차원문 자리
                Vector3 at = portal.transform.position;
                if (!FieldService.SameLevel(at, position) || FlatSqr(at, position) > FindRadius * FindRadius) continue;
                _data.Found.Add(portal.Id);
                Found?.Invoke(portal.Region);
            }
        }
        #endregion

        #region CopyFound - 발견한 차원문 자리를 result에 채움 (먼저 비움. 지도 표시)
        /// <param name="result">채울 목록</param>
        public void CopyFound(List<Vector3> result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            foreach (PortalView portal in _portals)
                if (portal != null && _data.Found.Contains(portal.Id)) result.Add(portal.transform.position);
        }
        #endregion

        #region FlatSqr - 두 자리 평면 거리 제곱
        /// <param name="a">자리</param>
        /// <param name="b">자리</param>
        static float FlatSqr(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude;
        #endregion
    }
}
