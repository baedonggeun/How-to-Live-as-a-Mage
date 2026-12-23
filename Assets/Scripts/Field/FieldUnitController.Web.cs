using System;
using UnityEngine;

namespace Mage
{
    // 거미줄: 몸에 거미줄이 감기면 풀릴 때까지 그 자리에 묶임 (몬스터가 끌고 가면 따라감). 바닥 거미줄에 걸리면 잠깐 느려짐
    public sealed partial class FieldUnitController
    {
        /// <summary>몸에 붙여 둔 거미줄 (처음 감길 때 만들고, 풀리면 꺼 두었다가 다시 씀)</summary>
        CocoonController _cocoon;

        /// <summary>바닥 거미줄에 걸려 느려진 배율과 남은 시간 (초)</summary>
        float _snagScale = 1f;
        float _snagLeft;

        /// <summary>거미줄에 감겨 있는지</summary>
        public bool IsWebbed => _cocoon != null && _cocoon.IsWrapped;

        /// <summary>몸에 감긴 거미줄 (안 감겼으면 null)</summary>
        public CocoonController Cocoon => IsWebbed ? _cocoon : null;

        /// <summary>바닥 거미줄 때문에 느려진 이동 빠르기 배율</summary>
        float SnagScale => _snagLeft > 0f ? _snagScale : 1f;

        /// <summary>거미줄에 감기거나 풀림, 풀기 시작하거나 그침, 남은 초가 바뀜 (이 몸)</summary>
        public event Action<FieldUnitController> WebChanged;

        #region Wrap - 살아 있고 안 잡혀 있으면 거미줄에 감겨 그 자리에 묶임
        /// <param name="prefab">감을 거미줄 프리팹</param>
        /// <param name="field">현장 규칙</param>
        public void Wrap(CocoonController prefab, FieldService field)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            if (!IsAlive || IsHeld) return;
            if (_cocoon == null) _cocoon = Instantiate(prefab, transform);
            _cocoon.Wrap(this, field);
            Rest();
        }
        #endregion

        #region Rest - 감긴 채 지금 자리에 묶임 (자기 자리를 따라다니는 것이라 안 움직임)
        void Rest()
        {
            Holder = null;
            Seat = transform;
            IsSwallowed = false;
            Cover = FieldCover.Inside;
            HeldChanged?.Invoke(this);
        }
        #endregion

        #region ReportWeb - 몸에 감긴 거미줄이 바뀜을 알림 (거미줄이 부름)
        public void ReportWeb() => WebChanged?.Invoke(this);
        #endregion

        #region Snag - 바닥 거미줄에 걸림: 잠깐 느려짐 (걸려 있는 동안 계속 부름)
        /// <param name="scale">이동 빠르기 배율</param>
        /// <param name="seconds">남을 시간 (초)</param>
        public void Snag(float scale, float seconds)
        {
            _snagScale = scale;
            _snagLeft = seconds;
        }
        #endregion
    }
}
