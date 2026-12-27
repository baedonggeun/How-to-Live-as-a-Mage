using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Mage
{
    /// <summary>드라이어드 숲 하나: 나무를 태우거나 거기 사는 몬스터를 건드리면 숲을 해친 것이 되어 싸움이 시작됨. 싸우는 동안 나무가 한 그루 탈 때마다 서 있는 나무 하나가 트렌트로 깸. 숲을 닫으면 둘레에 가시덤불이 솟음. 숲 안에 파티가 없거나 지키는 몬스터가 다 쓰러지면 싸움이 끝나고, 덤불은 지고 더 깬 트렌트는 나무로 돌아감. 어떻게 덤비는지는 사는 몬스터의 기믹이 정함. 거미굴 둘레의 나무도 이것으로 묶음: 숲의 거미굴이면 첫 나무가 탈 때부터 트렌트가 깨고, 숲이 아닌 곳의 거미굴이면 타기만 함</summary>
    public sealed class GroveController : MonoBehaviour
    {
        /// <summary>주문이 떨어진 자리에서 이 안에 선 가장 가까운 나무가 맞은 것 (m, 임시)</summary>
        const float TreeReach = 1.5f;

        /// <summary>주문이 가시덤불에서 이 안에 떨어지면 덤불이 맞은 것 (m, 임시)</summary>
        const float BrambleReach = 1f;

        /// <summary>불이 아닌 주문 하나에 덤불이 해지는 정도 (세 번이면 뚫림, 임시)</summary>
        const float SpellWear = 0.34f;

        /// <summary>숲 가장자리에서 이만큼까지는 아직 숲 안 (m)</summary>
        const float EdgeSlack = 4f;

        /// <summary>숲 가장자리에서 가시덤불 안쪽까지 (m)</summary>
        const float HedgeDepth = 2f;

        /// <summary>숲 안에 파티가 없은 지 이만큼 지나면 싸움이 끝남 (초, 임시)</summary>
        const float CalmSeconds = 5f;

        /// <summary>싸움이 끝났는지 보는 간격 (초)</summary>
        const float CheckSeconds = 0.5f;

        /// <summary>드라이어드가 옮겨 갈 나무는 사람에게서 이만큼은 떨어져 있음 (m, 임시)</summary>
        const float FarEnough = 5f;

        /// <summary>숲의 반지름 (m, 평면)</summary>
        [SerializeField, Min(0f)] float _radius = 14f;

        /// <summary>숲의 나무</summary>
        [SerializeField] GroveTreeController[] _trees;

        /// <summary>숲 둘레의 나무 사이마다 솟는 가시덤불 (거미굴 둘레의 나무면 비움)</summary>
        [SerializeField] BrambleController[] _brambles;

        /// <summary>나무에서 깨어나는 트렌트와 그 데이터 (숲이 아닌 곳의 나무면 비움: 타기만 함)</summary>
        [SerializeField] EnemyController _treantPrefab;
        [SerializeField] MonsterSO _treant;

        /// <summary>지키는 몬스터가 안 사는 곳인지 (숲의 거미굴 둘레. 첫 나무가 탈 때부터 트렌트가 깸)</summary>
        [SerializeField] bool _unguarded;

        /// <summary>깨어난 트렌트와 그 나무</summary>
        readonly List<(EnemyController treant, GroveTreeController tree)> _awake = new();

        /// <summary>숲에 사는 몬스터 (쓰러진 것 포함)</summary>
        readonly List<EnemyController> _dwellers = new();

        /// <summary>숲 안의 파티를 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>깨어난 트렌트의 무리 번호</summary>
        int _pack;

        /// <summary>다음에 볼 때까지, 파티가 없은 시간 (초)</summary>
        float _checkLeft;
        float _emptySeconds;

        /// <summary>숲의 반지름 (m, 평면)</summary>
        public float Radius => _radius;

        /// <summary>숲의 나무</summary>
        public IReadOnlyList<GroveTreeController> Trees => _trees;

        /// <summary>타거나 트렌트로 깨서 안 서 있는 나무가 있는지</summary>
        public bool IsDamaged => Array.Exists(_trees, tree => !tree.IsStanding);

        /// <summary>누가 숲을 해쳐서 싸우는 중인지</summary>
        public bool IsHarmed { get; private set; }

        /// <summary>이번 싸움에서 숲을 닫았는지 (덤불이 뚫려도 다시 안 닫음)</summary>
        public bool IsClosed { get; private set; }

        /// <summary>드라이어드가 옮겨 갈 빈 나무가 남았는지</summary>
        public bool HasFreeTree => NearestFree(transform.position) != null;

        /// <summary>지금 숲을 닫으면 가시덤불 안에 갇힐 사람이 있는지 (없을 때 닫으면 트렌트만 갇힘)</summary>
        public bool CanTrap => CountPeople(_radius - HedgeDepth) > 0;

        #region Init - 현장 규칙과 이 숲에서 깨는 트렌트의 무리 번호를 받고, 주문이 떨어지는지와 나무가 타는지 듣기 시작
        /// <param name="field">현장 규칙</param>
        /// <param name="pack">이 숲에서 깨는 트렌트의 무리 번호</param>
        public void Init(FieldService field, int pack)
        {
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _pack = pack;
            foreach (BrambleController bramble in _brambles) bramble.Init(field);
            foreach (GroveTreeController tree in _trees) tree.Burnt += OnTreeBurnt;
            _field.SpellLanded += OnSpellLanded;
        }
        #endregion

        #region Contains - 그 자리가 숲 안인지 (평면 거리, 가장자리 조금 바깥까지)
        /// <param name="position">볼 자리</param>
        public bool Contains(Vector3 position) => FlatDistance(transform.position, position) <= _radius + EdgeSlack;
        #endregion

        #region Join - 숲에 사는 몬스터로 넣음: 누가 때리면 숲을 해친 것이 됨 (이미 있으면 무시)
        /// <param name="dweller">숲에 사는 몬스터</param>
        public void Join(EnemyController dweller)
        {
            if (_dwellers.Contains(dweller)) return;
            _dwellers.Add(dweller);
            dweller.Unit.Damaged += OnDwellerDamaged;
        }
        #endregion

        #region OnDwellerDamaged - 숲에 사는 몬스터를 누가 때림 (몸 알림)
        /// <param name="unit">맞은 몸</param>
        /// <param name="amount">실제 피해</param>
        /// <param name="source">때린 몸 (없으면 null)</param>
        void OnDwellerDamaged(FieldUnitController unit, float amount, FieldUnitController source)
        {
            if (source != null) Harm();
        }
        #endregion

        #region Harm - 숲을 해침: 숲에 사는 몬스터가 덤비기 시작함 (나무가 타거나, 사는 몬스터를 건드리거나, 만드라고라를 캘 때)
        public void Harm()
        {
            IsHarmed = true;
            _emptySeconds = 0f;
        }
        #endregion

        #region Close - 숲을 닫음: 둘레의 나무 사이마다 가시덤불이 솟음 (이번 싸움에서 이미 닫았으면 아무 일 없음)
        public void Close()
        {
            if (IsClosed) return;
            IsClosed = true;
            foreach (BrambleController bramble in _brambles) bramble.Rise();
        }
        #endregion

        #region Regrow - 싸움을 끝내고, 타거나 자리를 비운 나무를 다 되돌림 (깨어났던 트렌트는 쓰러졌어도 바로 나무가 됨)
        public void Regrow()
        {
            Calm();
            for (int i = _awake.Count - 1; i >= 0; i--)
                if (_awake[i].treant != null) Return(_awake[i].treant);
            _awake.Clear();
            foreach (GroveTreeController tree in _trees) tree.Regrow();
        }
        #endregion

        #region NextTree - 드라이어드가 옮겨 갈 나무: 가장 가까운 사람이 5m 밖, 쏘는 거리 안에 보이는 빈 나무 중 하나를 무작위로. 그런 나무가 없으면 아무 빈 나무나 (빈 나무가 없으면 null)
        /// <param name="range">쏘는 거리 (m)</param>
        /// <param name="height">쏘는 높이 (m)</param>
        public GroveTreeController NextTree(float range, float height)
        {
            // 처음 볼 나무, 아무 빈 나무
            int first = Random.Range(0, _trees.Length);
            GroveTreeController spare = null;
            for (int i = 0; i < _trees.Length; i++)
            {
                // 이번 나무와 그 자리
                GroveTreeController tree = _trees[(first + i) % _trees.Length];
                Vector3 at = tree.transform.position;
                if (!tree.IsFree) continue;
                if (spare == null) spare = tree;
                // 이 나무에서 가장 가까운 사람
                FieldUnitController person = _field.Nearest(FieldTeam.Party, at, range);
                if (person != null && FlatDistance(at, person.transform.position) > FarEnough && !_field.IsBlocked(at + Vector3.up * height, person.AimPoint)) return tree;
            }
            return spare;
        }
        #endregion

        #region NearestFree - 그 자리에서 가장 가까운 빈 나무 (없으면 null)
        /// <param name="from">기준점</param>
        public GroveTreeController NearestFree(Vector3 from) => Nearest(from, float.MaxValue, true);
        #endregion

        #region TreeOf - 그 트렌트가 깨어난 나무 (나무에서 깬 트렌트가 아니면 null)
        /// <param name="treant">트렌트</param>
        public GroveTreeController TreeOf(EnemyController treant)
        {
            foreach (var (awake, tree) in _awake)
                if (awake == treant) return tree;
            return null;
        }
        #endregion

        #region Return - 깨어났던 트렌트가(시체도) 없어지고 그 나무가 다시 섬 (싸움이 끝난 다음에 부름)
        /// <param name="treant">깨어났던 트렌트</param>
        public void Return(EnemyController treant)
        {
            // 깨어났던 나무
            GroveTreeController tree = TreeOf(treant);
            tree.Regrow();
            _awake.Remove((treant, tree));
            _dwellers.Remove(treant);
            _field.RemoveEnemy(treant);
            Destroy(treant.gameObject);
        }
        #endregion

        #region Update - 이번 프레임 시간만큼 흐름
        void Update() => Step(Time.deltaTime);
        #endregion

        #region Step - 싸우는 동안 0.5초마다 봄: 숲 안에 파티가 없은 지 오래거나 지키는 몬스터가 다 쓰러졌으면 싸움이 끝남
        /// <param name="dt">흐른 시간 (초)</param>
        void Step(float dt)
        {
            if (!IsHarmed || dt <= 0f) return;
            _checkLeft -= dt;
            if (_checkLeft > 0f) return;
            _checkLeft = CheckSeconds;
            _emptySeconds = CountPeople(_radius + EdgeSlack) > 0 ? 0f : _emptySeconds + CheckSeconds;
            if (_emptySeconds >= CalmSeconds || !HasDweller()) Calm();
        }
        #endregion

        #region CountPeople - 숲 가운데에서 그 거리 안에 있는 파티 수
        /// <param name="radius">거리 (m)</param>
        int CountPeople(float radius)
        {
            _field.FindInRadius(FieldTeam.Party, transform.position, radius, _people);
            return _people.Count;
        }
        #endregion

        #region HasDweller - 숲을 지키는 몬스터가 살아 있는지
        bool HasDweller()
        {
            foreach (EnemyController dweller in _dwellers)
                if (dweller != null && dweller.Unit.IsAlive) return true;
            return false;
        }
        #endregion

        #region Calm - 싸움이 끝남: 가시덤불이 지고, 사는 몬스터가 모두 쫓기를 그만둠 (그다음 어디로 돌아가는지는 저마다의 기믹이 정함)
        void Calm()
        {
            IsHarmed = false;
            IsClosed = false;
            foreach (BrambleController bramble in _brambles) bramble.Wither();
            _dwellers.RemoveAll(dweller => dweller == null);
            foreach (EnemyController dweller in _dwellers)
                if (dweller.Unit.IsAlive) dweller.GiveUp();
        }
        #endregion

        #region OnSpellLanded - 주문이 떨어짐: 맞은 가시덤불이 해지고, 가장 가까운 나무가 불에 타거나 거기 숨은 드라이어드가 맞음. 둘 다 숲을 해친 것
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문의 원소</param>
        void OnSpellLanded(Vector3 position, SpellElement element)
        {
            if (!FieldService.SameLevel(position, transform.position)) return;
            // 불 주문인지
            bool fire = (element & SpellElement.Fire) != 0;
            foreach (BrambleController bramble in _brambles)
                if (bramble.DistanceTo(position) <= BrambleReach) bramble.Wear(fire ? 1f : SpellWear);
            // 맞은 나무, 거기 숨은 드라이어드
            GroveTreeController tree = Nearest(position, TreeReach, false);
            FieldUnitController guest = tree != null && tree.IsBlooming ? tree.Guest : null;
            if (tree == null || (!fire && guest == null)) return;
            if (fire) tree.Burn();
            else Harm();
            if (guest != null) guest.TakeSpell(0f, FieldStatus.None, element, null);
        }
        #endregion

        #region OnTreeBurnt - 나무가 탐 (나무 알림. 불 주문이든 매달린 거미줄이 타서든): 숲을 해친 것. 이미 싸우는 중이거나 지키는 몬스터가 안 사는 곳이면 나무 하나가 트렌트로 깸
        /// <param name="tree">탄 나무</param>
        void OnTreeBurnt(GroveTreeController tree)
        {
            // 벌써 싸우는 중이었는지
            bool fighting = IsHarmed;
            Harm();
            if (fighting || _unguarded) WakeTreant(tree.transform.position);
        }
        #endregion

        #region WakeTreant - 그 자리에서 가장 가까운 빈 나무가 트렌트로 깸 (빈 나무가 없거나 숲이 아닌 곳이면 아무 일 없음)
        /// <param name="near">기준점</param>
        void WakeTreant(Vector3 near)
        {
            if (_treantPrefab == null) return;
            // 깨어날 나무
            GroveTreeController tree = NearestFree(near);
            if (tree == null) return;
            tree.Wake();
            // 깨어난 트렌트
            EnemyController treant = Instantiate(_treantPrefab, tree.transform.position, tree.transform.rotation, transform);
            treant.Init(_treant, _field, string.Empty, _pack);
            _awake.Add((treant, tree));
        }
        #endregion

        #region Nearest - 그 거리 안에서 가장 가까운 멀쩡한 나무 (없으면 null)
        /// <param name="from">기준점</param>
        /// <param name="maxDistance">찾는 거리 (m, 평면)</param>
        /// <param name="free">아무도 안 깃든 나무만 찾을지</param>
        GroveTreeController Nearest(Vector3 from, float maxDistance, bool free)
        {
            // 찾은 나무와 거리
            GroveTreeController best = null;
            float bestDistance = maxDistance;
            foreach (GroveTreeController tree in _trees)
            {
                if (free ? !tree.IsFree : !tree.IsStanding) continue;
                // 줄기까지 평면 거리
                float distance = FlatDistance(from, tree.transform.position);
                if (distance > bestDistance) continue;
                best = tree;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region FlatDistance - 두 곳 사이 평면 거리
        /// <param name="a">한 곳</param>
        /// <param name="b">다른 곳</param>
        static float FlatDistance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(b - a, Vector3.up).magnitude;
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy()
        {
            if (_field != null) _field.SpellLanded -= OnSpellLanded;
        }
        #endregion

#if UNITY_EDITOR
        #region DebugStep - 시험에서 시간을 흘림 (에디터 전용)
        /// <param name="dt">흐른 시간 (초)</param>
        public void DebugStep(float dt)
        {
            Step(dt);
            foreach (BrambleController bramble in _brambles) bramble.DebugStep(dt);
        }
        #endregion
#endif
    }
}
