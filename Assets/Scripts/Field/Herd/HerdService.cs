using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>전초기지 밖 무리 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 사는 자리와 무리 데이터, 그 자리에 지금 몇 마리가 사는지 묻는 함수를 받아, 파티가 가까이 가면 그 수만큼 놓고 멀어지면 치움. 한 번 나타난 자리에는 파티가 멀어질 때까지 새로 안 나옴. 사는 수는 스스로 안 고치고, 하나가 쓰러졌다고 알리기만 함. 놓기는 HerdService.Place.cs, 시체는 HerdService.Corpse.cs</summary>
    public sealed partial class HerdService
    {
        /// <summary>나타나는 거리의 몇 배 멀어지면 치우는지 (그 거리에 서 있을 때 나타났다 사라졌다 하지 않게)</summary>
        const float HideRatio = 1.15f;

        /// <summary>파티와의 거리를 다시 재는 간격 (초)</summary>
        const float CheckSeconds = 0.25f;

        /// <summary>파티가 한 번에 이보다 멀리 가면 옮겨진 것 (m). 화면이 덮여 있으니 둘레의 무리를 바로 다 놓음</summary>
        const float JumpDistance = 30f;

        /// <summary>사는 자리 하나와 거기서 나온 무리 (이번에 들어와 있는 동안만)</summary>
        sealed class Herd
        {
            /// <summary>사는 자리</summary>
            public SpawnPointView Point;

            /// <summary>무리 데이터</summary>
            public HerdSO Data;

            /// <summary>파티가 가까이 와서 나타난 뒤인지 (멀어지면 꺼짐)</summary>
            public bool IsMet;

            /// <summary>산 몬스터 → 무엇으로 나왔는지</summary>
            public readonly Dictionary<EnemyController, HerdRoleEntry> Alive = new();

            /// <summary>싸우다가 태어난 몬스터 (나뉜 조각, 불려 나온 부하). 사는 수에 안 셈</summary>
            public readonly List<EnemyController> Born = new();

            /// <summary>아직 안 놓은 몬스터</summary>
            public readonly List<HerdRoleEntry> Waiting = new();

            /// <summary>다음에 놓을 자리 번호</summary>
            public int NextSpot;

            /// <summary>무리를 통째로 돌린 각도 (도)</summary>
            public float Turn;

            /// <summary>지금 놓는 무리의 번호와 그 번호로 놓은 수</summary>
            public int Pack, Packed;

            /// <summary>이 자리에 산 채로 나와 있는 수 (아직 안 놓은 것까지)</summary>
            public int Left => Alive.Count + Waiting.Count;
        }

        /// <summary>무리 판 데이터</summary>
        readonly HerdEntry _data;

        /// <summary>공용 적 프리팹 (무리 데이터에 프리팹이 없을 때)</summary>
        readonly EnemyController _prefab;

        /// <summary>현장 규칙</summary>
        readonly FieldService _field;

        /// <summary>자리 id로 지금 모습을 묻는 함수</summary>
        readonly Func<string, HabitatSpec> _look;

        /// <summary>오늘이 며칠째인지</summary>
        readonly Func<int> _today;

        /// <summary>사는 자리마다 무리 (자리 차례)</summary>
        readonly List<Herd> _herds = new();

        /// <summary>자리 id → 무리</summary>
        readonly Dictionary<string, Herd> _byId = new(StringComparer.Ordinal);

        /// <summary>마지막으로 본 파티 자리</summary>
        Vector3 _party;

        /// <summary>다음에 거리를 잴 때까지 (초)</summary>
        float _wait;

        /// <summary>사는 자리에서 하나가 쓰러짐 (자리 id)</summary>
        public event Action<string> Killed;

        /// <summary>시체를 놓음</summary>
        public event Action<EnemyController> CorpseSpawned;

        #region HerdService - 판 데이터, 사는 자리, 종마다 무리 데이터, 공용 적 프리팹, 현장 규칙, 자리의 지금 모습과 오늘을 묻는 함수를 받음 (무리 데이터가 없는 자리는 비워 둠)
        /// <param name="data">무리 판 데이터</param>
        /// <param name="points">사는 자리</param>
        /// <param name="kinds">종마다 무리 데이터</param>
        /// <param name="prefab">공용 적 프리팹</param>
        /// <param name="field">현장 규칙</param>
        /// <param name="look">자리 id로 지금 모습을 묻는 함수</param>
        /// <param name="today">오늘이 며칠째인지 묻는 함수</param>
        public HerdService(HerdEntry data, IReadOnlyList<SpawnPointView> points, IReadOnlyList<HerdSO> kinds, EnemyController prefab, FieldService field, Func<string, HabitatSpec> look, Func<int> today)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (kinds == null) throw new ArgumentNullException(nameof(kinds));
            _prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _look = look ?? throw new ArgumentNullException(nameof(look));
            _today = today ?? throw new ArgumentNullException(nameof(today));
            foreach (SpawnPointView point in points)
            {
                // 이 자리에 사는 종의 무리 데이터
                HabitatSpec habitat = point != null ? look(point.Id) : default;
                HerdSO kind = null;
                foreach (HerdSO next in kinds)
                    if (habitat.IsKnown && next.Kind == habitat.Kind) kind = next;
                if (kind == null)
                {
                    Debug.LogWarning("[Field] 비었거나 생태계에 없는 사는 자리", point);
                    continue;
                }
                var herd = new Herd { Point = point, Data = kind };
                _herds.Add(herd);
                _byId[point.Id] = herd;
            }
            _field.EnemyRegistered += OnEnemyRegistered;
        }
        #endregion

        #region Open - 파티 둘레의 무리와 시체를 바로 다 놓음 (들어올 때, 파티가 옮겨졌을 때. 화면이 덮여 있는 동안)
        /// <param name="party">파티 자리</param>
        public void Open(Vector3 party)
        {
            _party = party;
            _wait = CheckSeconds;
            Check();
            while (PlaceNext()) { }
        }
        #endregion

        #region Step - 매 프레임: 0.25초마다 거리를 재서 가까운 자리는 놓을 차례에 넣고 먼 자리는 치움. 놓는 건 한 프레임에 하나 (한꺼번에 놓으면 끊김). 던전 안이나 시험용 평지에 있으면 안 함
        /// <param name="party">파티 자리</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public void Step(Vector3 party, float dt)
        {
            if (!FieldService.IsOutside(party)) return;
            if (HerdCalculator.FlatDistance(party, _party) > JumpDistance)
            {
                Open(party);
                return;
            }
            _party = party;
            _wait -= dt;
            if (_wait <= 0f)
            {
                _wait = CheckSeconds;
                Check();
            }
            PlaceNext();
        }
        #endregion

        #region IsOut - 그 자리의 무리가 산 채로 나와 있는지 (날이 바뀌어도 눈앞에서 수가 안 변하게 생태계가 물음)
        /// <param name="id">자리 id</param>
        public bool IsOut(string id) => _byId.TryGetValue(id, out Herd herd) && herd.Left > 0;
        #endregion

        #region PositionOf - 사는 자리가 있는 곳 (차원문 둘레 자리는 차원문을 따라감. 모르는 자리면 null)
        /// <param name="id">자리 id</param>
        public Vector3? PositionOf(string id) => _byId.TryGetValue(id, out Herd herd) ? herd.Point.transform.position : null;
        #endregion

        #region Clear - 그 자리의 무리를 바로 치움 (던전을 깨서 정문 동굴이 빔)
        /// <param name="id">자리 id</param>
        public void Clear(string id)
        {
            if (_byId.TryGetValue(id, out Herd herd)) Hide(herd);
        }
        #endregion

        #region Check - 자리마다 파티와의 거리를 재서 가까우면 나타나고 멀면 치움. 시체도 같음
        void Check()
        {
            foreach (Herd herd in _herds)
            {
                DropMissing(herd);
                // 파티까지 거리와 나타나는 거리
                float distance = HerdCalculator.FlatDistance(herd.Point.transform.position, _party);
                float sight = herd.Data.Sight;
                if (!herd.IsMet && distance <= sight) Meet(herd);
                else if (herd.IsMet && distance > sight * HideRatio && IsFar(herd, sight * HideRatio)) Hide(herd);
            }
            CheckCorpses();
        }
        #endregion

        #region DropMissing - 쓰러지지 않고 없어진 몬스터를 뺌 (퀸에게 합쳐진 슬라임)
        /// <param name="herd">무리</param>
        static void DropMissing(Herd herd)
        {
            // 없어진 것 (한 번에 하나씩 찾음)
            EnemyController missing;
            do
            {
                missing = null;
                foreach (EnemyController body in herd.Alive.Keys)
                    if (body == null) missing = body;
            } while (!ReferenceEquals(missing, null) && herd.Alive.Remove(missing));
            herd.Born.RemoveAll(body => body == null);
        }
        #endregion

        #region IsFar - 무리가 모두 파티에게서 그 거리보다 멀고, 싸우거나 사람을 잡고 있거나 금화를 나르는 것이 없는지
        /// <param name="herd">무리</param>
        /// <param name="distance">거리 (m)</param>
        bool IsFar(Herd herd, float distance)
        {
            foreach (EnemyController body in herd.Alive.Keys)
                if (body.IsBusy || HerdCalculator.FlatDistance(body.transform.position, _party) <= distance) return false;
            foreach (EnemyController body in herd.Born)
                if (body.IsBusy || HerdCalculator.FlatDistance(body.transform.position, _party) <= distance) return false;
            return true;
        }
        #endregion

        #region Hide - 무리를 치움 (쓰러진 것이 아니라 죽음 알림은 없음). 다음에 가까이 가면 그때 사는 수만큼 다시 나타남
        /// <param name="herd">무리</param>
        void Hide(Herd herd)
        {
            foreach (EnemyController body in herd.Alive.Keys) Remove(body);
            foreach (EnemyController body in herd.Born) Remove(body);
            herd.Alive.Clear();
            herd.Born.Clear();
            herd.Waiting.Clear();
            herd.IsMet = false;
        }
        #endregion

        #region Remove - 몬스터 하나를 현장에서 뺌: 쫓기를 그만두게 하고 등록을 지움
        /// <param name="body">뺄 몬스터 (벌써 없어졌으면 무시)</param>
        void Remove(EnemyController body)
        {
            if (body == null) return;
            body.Died -= OnDied;
            if (body.Unit.IsAlive) body.GiveUp();
            _field.RemoveEnemy(body);
            Object.Destroy(body.gameObject);
        }
        #endregion

        #region OnDied - 하나가 쓰러짐: 시체를 적고, 나와 있는 것이 사는 수보다 적어졌으면 그 자리에서 하나 잡은 것으로 알림. 나온 것을 다 잡았으면 그 자리는 빔 (합쳐져 없어진 슬라임까지)
        /// <param name="enemy">쓰러진 몬스터</param>
        void OnDied(EnemyController enemy)
        {
            enemy.Died -= OnDied;
            // 쓰러진 몬스터의 무리
            Herd herd = _byId[enemy.SpawnKey];
            if (!herd.Alive.Remove(enemy, out HerdRoleEntry role)) return;
            KeepCorpse(enemy, role);
            DropMissing(herd);
            // 그 자리에 사는 수, 잡은 수
            int count = _look(enemy.SpawnKey).Count;
            int kills = herd.Left == 0 ? count : Mathf.Min(1, count - herd.Left);
            for (int i = 0; i < kills; i++) Killed?.Invoke(enemy.SpawnKey);
        }
        #endregion
    }
}
