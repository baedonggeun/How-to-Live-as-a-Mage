using UnityEngine;

namespace Mage
{
    // 사는 곳 (전초기지 밖 사는 자리의 무리만): 무리 캡슐이 때마다 있을 곳과 하는 일을 알려 주면, 거기로 걸어가서 둘레를 돌거나 웅크려 쉼
    public sealed partial class EnemyController
    {
        /// <summary>있을 곳에 이만큼 다가가면 다 온 것 (m)</summary>
        const float SettledDistance = 0.8f;

        /// <summary>떠나기 전에 우는 시간 (초)</summary>
        const float CrySeconds = 2.5f;

        /// <summary>쉬면서 볼 쪽으로 도는 속도 (도/초)</summary>
        const float RestTurnSpeed = 180f;

        /// <summary>지금 때에 하는 일 (무리 캡슐이 안 정했으면 null. 집 둘레만 돎)</summary>
        HauntEntry _haunt;

        /// <summary>쉬면서 볼 곳</summary>
        Vector3 _look;

        /// <summary>있을 곳까지 가는 빠르기 (제 속도 대비)</summary>
        float _pace;

        /// <summary>떠나기 전에 울 남은 시간 (초)</summary>
        float _cry;

        /// <summary>있을 곳에 다 왔는지</summary>
        bool _settled;

        /// <summary>쫓아갈 수 있는 사람인지 묻는 함수 (멀리 안 쫓는 종만 만듦. 물을 때마다 새로 안 만들게)</summary>
        System.Predicate<FieldUnitController> _inLeash;

        /// <summary>전초기지 밖 사는 자리의 무리인지 (던전과 시험용 평지의 몬스터, 싸우다가 태어난 몬스터는 아님)</summary>
        public bool IsWild { get; private set; }

        /// <summary>사는 자리에서 쉬는 곳 (굴, 둥지). 무리가 아니면 태어난 자리</summary>
        public Vector3 Lair { get; private set; }

        /// <summary>알아채는 거리와 듣는 거리 배율 (정찰조는 멀리 보고, 깊이 숨은 종은 덜 들음)</summary>
        public float Sense => _haunt != null ? _haunt.Sense : 1f;

        /// <summary>지금이 쉬는 때이고 알아챈 사람이 없는지 (나는 종은 둥지에 내려앉음)</summary>
        public bool WantsRest => _haunt != null && _haunt.Has(HauntHabit.Rests) && Noticed == null;

        /// <summary>땅속에 사는 종이 지금은 땅 위에 있을 때이고 알아챈 사람이 없는지 (비가 옴)</summary>
        public bool WantsSurface => _haunt != null && _haunt.Has(HauntHabit.Surfaces) && Noticed == null;

        /// <summary>하늘을 나는 속도에 곱하는 수 (느긋한 때에도 제 속도로 날고, 파티를 찾아갈 때만 더 빠름)</summary>
        public float Haste => Mathf.Max(1f, _pace);

        /// <summary>알아채고 쫓을 사람을 고르는 조건 (둥지에서 멀리 안 쫓는 종만. 아니면 null)</summary>
        System.Predicate<FieldUnitController> Leashed => _haunt != null && _haunt.Leash > 0f ? _inLeash ??= InLeash : null;

        /// <summary>떠나기 전에 우는 중인지</summary>
        bool IsCrying => _cry > 0f && _state == EnemyState.Idle && _gimmick == null;

        /// <summary>있을 곳에 다 와서 쉬는 중인지</summary>
        bool IsResting => _settled && WantsRest && _state == EnemyState.Idle && _gimmick == null;

        #region Settle - 쉬는 곳과, 지금 있을 곳과, 쉬면서 볼 곳과, 거기서 하는 일을 받음 (무리 캡슐이 때마다 부름). 쉬던 몸은 거기로 가고, 쫓던 몸은 다 쫓은 다음에 감
        /// <param name="lair">사는 자리에서 쉬는 곳</param>
        /// <param name="home">지금 있을 곳</param>
        /// <param name="look">쉬면서 볼 곳 (있을 곳과 같으면 아무 쪽이나)</param>
        /// <param name="haunt">거기서 하는 일 (없으면 그 둘레만 돎)</param>
        /// <param name="pace">거기까지 가는 빠르기 (제 속도 대비)</param>
        public void Settle(Vector3 lair, Vector3 home, Vector3 look, HauntEntry haunt, float pace)
        {
            IsWild = true;
            Lair = lair;
            _home = home;
            _look = look;
            _haunt = haunt;
            _pace = pace;
            _cry = haunt != null && haunt.Has(HauntHabit.Cries) && FlatDistance(home) > SettledDistance ? CrySeconds : 0f;
            if (_state == EnemyState.Idle) Depart();
        }
        #endregion

        #region InLeash - 그 사람이 쉬는 곳에서 쫓아갈 수 있는 거리 안에 있는지 (거리를 안 정한 종은 늘 그렇다고 함)
        /// <param name="person">볼 사람</param>
        bool InLeash(FieldUnitController person) =>
            _haunt == null || _haunt.Leash <= 0f || Vector3.ProjectOnPlane(person.transform.position - Lair, Vector3.up).sqrMagnitude <= _haunt.Leash * _haunt.Leash;
        #endregion

        #region Shift - 있을 곳만 옮김 (파티를 찾아가는 조가 파티를 따라 쪽을 고칠 때). 걸음을 안 멈추고 바로 그쪽으로 감
        /// <param name="home">옮긴 곳</param>
        public void Shift(Vector3 home)
        {
            _home = _look = home;
            _settled = false;
            if (_state == EnemyState.Idle && _gimmick == null && !IsAfraid) MoveTo(home, Speed * _pace);
        }
        #endregion

        #region Depart - 있을 곳으로 다시 감 (갈 길을 새로 구하게 함)
        void Depart()
        {
            _settled = false;
            _repath = 0f;
            if (_agent.isOnNavMesh) _agent.ResetPath();
        }
        #endregion

        #region Arrive - 있을 곳으로 감: 울고 떠나는 종은 울고 나서, 정한 빠르기로 걸어가고, 쉬는 때면 다 온 자리에서 볼 쪽으로 돌아 웅크림. 다 왔고 쉬는 때도 아니면 false (둘레를 돎)
        /// <param name="dt">프레임 시간 (초)</param>
        bool Arrive(float dt)
        {
            if (_cry > 0f)
            {
                _cry -= dt * _unit.AttackRate;
                return true;
            }
            if (!_settled && FlatDistance(_home) > SettledDistance)
            {
                // 길은 한 번만 구하고, 없어졌거나 멈췄을 때만 다시 구함 (먼 길이라 자주 구하면 무거움)
                if (WalkDue && _agent.isOnNavMesh && !_agent.pathPending && (!_agent.hasPath || _agent.isStopped)) Walk(_home, Speed * _pace);
                return true;
            }
            _settled = true;
            if (!WantsRest) return false;
            Halt();
            Turn(_look - transform.position, RestTurnSpeed, dt);
            return true;
        }
        #endregion
    }
}
