using UnityEngine;

namespace Mage
{
    /// <summary>노리는 사람이 어느 쪽으로 얼마나 빨리 걷는지 잼 (앞질러 겨누는 기믹이 하나씩 들고 있음). 몸이 살필 때마다 그사이 간 거리로 재서, 방향을 바꾸면 다음에 살필 때까지 모름</summary>
    public sealed class WalkDetector
    {
        /// <summary>재는 사람</summary>
        FieldUnitController _person;

        /// <summary>지난번 살필 때 그 사람이 있던 자리</summary>
        Vector3 _at;

        /// <summary>지난번 살핀 다음 흐른 시간 (초)</summary>
        float _since;

        /// <summary>그 사람이 걷는 속도 (m/s, 방향 포함. 재기 시작해서 다음에 살필 때까지는 0)</summary>
        public Vector3 Velocity { get; private set; }

        #region Begin - 이 사람을 처음부터 잼
        /// <param name="person">잴 사람</param>
        public void Begin(FieldUnitController person)
        {
            _person = person;
            _at = person.transform.position;
            _since = 0f;
            Velocity = Vector3.zero;
        }
        #endregion

        #region Look - 살필 차례면 그사이 간 거리로 속도를 잼 (매 프레임 부름). 다른 사람이면 처음부터
        /// <param name="person">잴 사람</param>
        /// <param name="sensing">몸이 이번 프레임에 살피는지</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public void Look(FieldUnitController person, bool sensing, float dt)
        {
            if (person != _person) Begin(person);
            _since += dt;
            if (!sensing) return;
            // 지금 그 사람 자리
            Vector3 at = person.transform.position;
            Velocity = Vector3.ProjectOnPlane(at - _at, Vector3.up) / _since;
            _at = at;
            _since = 0f;
        }
        #endregion
    }
}
