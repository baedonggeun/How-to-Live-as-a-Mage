using System;
using UnityEngine;

namespace Mage
{
    /// <summary>쓰러뜨린 몬스터 하나의 기록 (HerdEntry가 들고 다님): 무엇이 어디에 며칠째부터 누워 있는지. HerdService만 만짐</summary>
    public sealed class CorpseEntry
    {
        /// <summary>쓰러진 몬스터 (데이터, 프리팹, 보이는 거리)</summary>
        public HerdRoleEntry Role { get; }

        /// <summary>쓰러진 날 (N일째)</summary>
        public int Day { get; }

        /// <summary>누워 있는 곳 (하늘에서 쓰러졌으면 떨어진 다음 고침)</summary>
        public Vector3 At { get; set; }

        /// <summary>시체를 먹는 짐승이 벌써 먹었거나 둥지로 가져갔는지 (다시 안 찾아옴)</summary>
        public bool IsEaten { get; set; }

        #region CorpseEntry - 쓰러진 몬스터와 날과 곳을 받음
        /// <param name="role">쓰러진 몬스터</param>
        /// <param name="day">쓰러진 날</param>
        /// <param name="at">쓰러진 곳</param>
        public CorpseEntry(HerdRoleEntry role, int day, Vector3 at)
        {
            Role = role ?? throw new ArgumentNullException(nameof(role));
            Day = day;
            At = at;
        }
        #endregion
    }
}
