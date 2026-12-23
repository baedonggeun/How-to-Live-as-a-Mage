#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>현장 적 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 쓰러뜨린 수·다음에 다시 생기는 날 값 줄, 다시 생길 날을 오늘로, 살아 있는 적 목록, 차례로 가 볼 무리 자리 (숲 상태가 씀)</summary>
    public sealed partial class ForestEnemyService
    {
        /// <summary>마지막으로 가 본 무리 자리 번호</summary>
        int _debugPoint = -1;

        #region DebugStatus - 쓰러져 있는 적 / 적 자리 수 합, 가장 먼저 다시 생기는 날
        [DebugControl("숲", "숲 적")]
        string DebugStatus => DeadCount == 0
            ? string.Format(CultureInfo.InvariantCulture, "쓰러뜨림 0 / {0}", Total)
            : string.Format(CultureInfo.InvariantCulture, "쓰러뜨림 {0} / {1} (다시 생기는 날: {2}일째부터)", DeadCount, Total, _data.Dead.Values.Min(corpse => corpse.ReturnDay));
        #endregion

        #region DebugReturnToday - 쓰러뜨린 적이 다시 생기는 날을 다 오늘로 (100m 넘게 떨어진 것은 다음 날이 될 때, 나갔다 오면 바로 다시 생김)
        [DebugControl("숲", "쓰러뜨린 적 오늘 돌아오게")]
        string DebugReturnToday()
        {
            if (DeadCount == 0) return "쓰러뜨린 적 없음";
            // 다시 생기는 날을 바꿀 키
            string[] keys = _data.Dead.Keys.ToArray();
            foreach (string key in keys) _data.Dead[key] = new CorpseSpec(_data.Dead[key].At, _today());
            return string.Format(CultureInfo.InvariantCulture, "{0}마리 → 나갔다 다시 들어오거나, 100m 넘게 떨어진 채 하루가 지나면 자기 자리에 다시 생김", keys.Length);
        }
        #endregion

        #region DebugAlive - 살아 있는 적을 result에 채움 (먼저 비움)
        /// <param name="result">채울 목록</param>
        public void DebugAlive(List<EnemyController> result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            foreach (Slot slot in _slots)
                if (slot.Enemy != null && slot.Enemy.Unit.IsAlive) result.Add(slot.Enemy);
        }
        #endregion

        #region DebugNextPack - 누를 때마다 다음 무리 자리 (자리가 없으면 null)
        public SpawnPointView DebugNextPack()
        {
            // 쓸 수 있는 자리
            SpawnPointView[] points = _points.Where(point => point != null).ToArray();
            if (points.Length == 0) return null;
            _debugPoint = (_debugPoint + 1) % points.Length;
            return points[_debugPoint];
        }
        #endregion

        #region DebugPoint - 그 id의 무리 자리 (없으면 null)
        /// <param name="id">자리 id</param>
        public SpawnPointView DebugPoint(string id) => _points.FirstOrDefault(point => point != null && string.Equals(point.Id, id, StringComparison.Ordinal));
        #endregion
    }
}
#endif
