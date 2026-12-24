using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Mage
{
    /// <summary>현장 적 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 판 데이터·적 자리·공용 적 프리팹·현장 규칙·오늘을 받아, 현장에 들어올 때 자리마다 무리를 놓음 (쓰러뜨린 적은 쓰러진 곳에 시체). 쓰러뜨리면 쓰러진 곳과 다시 생기는 날을 남기고, 그날이 되면 원래 자리에 다시 놓음 (현장에 있는 동안에는 하루가 지날 때 파티에게서 먼 것만). 놓음·쓰러짐은 이벤트로 알림</summary>
    public sealed partial class ForestEnemyService
    {
        /// <summary>적 자리 키 형식 ({자리 id}.{번호})</summary>
        const string SpawnKeyFormat = "{0}.{1}";

        /// <summary>현장에 있는 동안 다시 생기려면 파티에게서 떨어져야 하는 거리 (m, 눈앞에서 생기지 않게. 임시)</summary>
        const float ReturnClearance = 100f;

        /// <summary>적 하나가 놓이는 칸 (이번에 들어와 있는 동안만)</summary>
        sealed class Slot
        {
            /// <summary>적 자리 키</summary>
            public string Key;

            /// <summary>적 자리</summary>
            public SpawnPointView Point;

            /// <summary>놓을 몬스터</summary>
            public SpawnEntry Member;

            /// <summary>무리 번호</summary>
            public int Pack;

            /// <summary>놓은 적 (쓰러졌으면 시체)</summary>
            public EnemyController Enemy;
        }

        /// <summary>현장 적 판 데이터</summary>
        readonly ForestEntry _data;

        /// <summary>적 무리 자리</summary>
        readonly SpawnPointView[] _points;

        /// <summary>공용 적 프리팹 (자리에 프리팹이 없을 때)</summary>
        readonly EnemyController _prefab;

        /// <summary>현장 규칙</summary>
        readonly FieldService _field;

        /// <summary>오늘이 며칠째인지</summary>
        readonly Func<int> _today;

        /// <summary>이번에 놓은 칸 (자리 순서)</summary>
        readonly List<Slot> _slots = new();

        /// <summary>적 자리 수 합</summary>
        public int Total => _slots.Count;

        /// <summary>쓰러져 있는 적 수 (아직 다시 안 생긴 것)</summary>
        public int DeadCount => _data.Dead.Count;

        /// <summary>살아 있는 적을 놓음 (적, 자리 id. 들어올 때와 다시 생길 때)</summary>
        public event Action<EnemyController, string> EnemySpawned;

        /// <summary>시체를 놓음 (들어올 때)</summary>
        public event Action<EnemyController> CorpseSpawned;

        /// <summary>적이 쓰러짐</summary>
        public event Action<EnemyController> EnemyDied;

        /// <summary>적이 쓰러진 자리 (자리 id. 생태계가 그 자리의 수를 줄임)</summary>
        public event Action<string> Killed;

        #region ForestEnemyService - 판 데이터·적 자리·공용 적 프리팹·현장 규칙·오늘을 묻는 함수를 받음
        /// <param name="data">현장 적 판 데이터</param>
        /// <param name="points">적 무리 자리</param>
        /// <param name="prefab">공용 적 프리팹</param>
        /// <param name="field">현장 규칙</param>
        /// <param name="today">오늘이 며칠째인지</param>
        public ForestEnemyService(ForestEntry data, SpawnPointView[] points, EnemyController prefab, FieldService field, Func<int> today)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _points = points ?? throw new ArgumentNullException(nameof(points));
            _prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _today = today ?? throw new ArgumentNullException(nameof(today));
        }
        #endregion

        #region Spawn - 적 자리마다 몬스터 칸의 수만큼 놓음: 쓰러져 있는 키는 쓰러진 곳에 시체, 아니면 자리 둘레에 살아 있는 적 (놓을 때마다 알림). 무리 번호는 자리 순서
        public void Spawn()
        {
            // 무리 번호 (자리마다 하나)
            int pack = 0;
            _slots.Clear();
            foreach (SpawnPointView point in _points)
            {
                if (point == null || point.Members == null || point.Members.Length == 0)
                {
                    Debug.LogWarning("[Field] 비었거나 몬스터가 없는 적 자리", point);
                    continue;
                }
                pack++;
                // 자리 안 번호 (몬스터 칸을 이어서 셈)
                int index = 0;
                foreach (SpawnEntry member in point.Members)
                    for (int i = 0; i < member.Count; i++)
                    {
                        // 이 적이 놓이는 칸
                        var slot = new Slot { Key = KeyOf(point, index++), Point = point, Member = member, Pack = pack };
                        _slots.Add(slot);
                        Place(slot);
                    }
            }
        }
        #endregion

        #region Return - 하루가 지남: 다시 생길 날이 된 적 중 시체도 원래 자리도 파티에게서 100m 넘게 떨어진 것을 자기 자리에 다시 놓음 (가까우면 다음 날 다시 봄)
        /// <param name="party">마법사 자리</param>
        public void Return(Vector3 party)
        {
            foreach (Slot slot in _slots)
            {
                if (!_data.Dead.TryGetValue(slot.Key, out CorpseSpec corpse) || _today() < corpse.ReturnDay) continue;
                if (IsNear(corpse.At, party) || IsNear(slot.Point.transform.position, party)) continue;
                if (slot.Enemy != null) Object.Destroy(slot.Enemy.gameObject);
                Place(slot);
            }
        }
        #endregion

        #region Place - 칸에 적을 놓음: 쓰러져 있고 다시 생길 날 전이면 쓰러진 곳에 시체, 아니면 쓰러진 기록을 지우고 자리 둘레에 살아 있는 적
        /// <param name="slot">놓을 칸</param>
        void Place(Slot slot)
        {
            // 아직 쓰러져 있는지, 쓰러진 기록
            bool dead = _data.Dead.TryGetValue(slot.Key, out CorpseSpec corpse) && _today() < corpse.ReturnDay;
            if (!dead) _data.Dead.Remove(slot.Key);
            slot.Enemy = Object.Instantiate(slot.Member.Prefab != null ? slot.Member.Prefab : _prefab,
                FieldService.Sample(dead ? corpse.At : SpawnPosition(slot.Point)), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            if (dead)
            {
                slot.Enemy.InitCorpse(slot.Member.Monster, slot.Key, slot.Pack);
                CorpseSpawned?.Invoke(slot.Enemy);
                return;
            }
            slot.Enemy.Init(slot.Member.Monster, _field, slot.Key, slot.Pack);
            slot.Enemy.Died += OnEnemyDied;
            EnemySpawned?.Invoke(slot.Enemy, slot.Point.Id);
        }
        #endregion

        #region OnEnemyDied - 쓰러진 곳과 다시 생기는 날을 판 데이터에 남기고 알림
        /// <param name="enemy">쓰러진 적</param>
        void OnEnemyDied(EnemyController enemy)
        {
            enemy.Died -= OnEnemyDied;
            // 이 적의 칸
            Slot slot = _slots.Find(s => s.Enemy == enemy);
            if (slot != null)
            {
                _data.Dead[slot.Key] = new CorpseSpec(enemy.transform.position, _today() + slot.Point.ReturnDays);
                Killed?.Invoke(slot.Point.Id);
            }
            EnemyDied?.Invoke(enemy);
        }
        #endregion

        #region HasAlive - 그 자리의 무리에 산 적이 있는지
        /// <param name="id">자리 id</param>
        public bool HasAlive(string id) => _slots.Exists(s => s.Point.Id == id && !_data.Dead.ContainsKey(s.Key));
        #endregion

        #region EmptyPacks - 하나도 안 남은 무리: 자리 id → 그 무리가 다시 생기기 시작하는 날
        public Dictionary<string, int> EmptyPacks()
        {
            // 다 쓰러진 무리
            var empty = new Dictionary<string, int>(StringComparer.Ordinal);
            // 하나라도 살아 있는 무리
            var alive = new HashSet<string>(StringComparer.Ordinal);
            foreach (Slot slot in _slots)
            {
                // 무리의 자리 id
                string id = slot.Point.Id;
                if (!_data.Dead.TryGetValue(slot.Key, out CorpseSpec corpse)) alive.Add(id);
                else empty[id] = empty.TryGetValue(id, out int day) ? Mathf.Min(day, corpse.ReturnDay) : corpse.ReturnDay;
            }
            foreach (string id in alive) empty.Remove(id);
            return empty;
        }
        #endregion

        #region IsNear - 파티에게서 다시 생기면 안 되는 거리 안인지 (평면)
        /// <param name="at">자리</param>
        /// <param name="party">마법사 자리</param>
        static bool IsNear(Vector3 at, Vector3 party) => new Vector2(at.x - party.x, at.z - party.z).sqrMagnitude < ReturnClearance * ReturnClearance;
        #endregion

        #region KeyOf - 적 자리의 그 번호 적 키
        /// <param name="point">적 자리</param>
        /// <param name="index">번호 (0부터)</param>
        static string KeyOf(SpawnPointView point, int index) => string.Format(CultureInfo.InvariantCulture, SpawnKeyFormat, point.Id, index);
        #endregion

        #region SpawnPosition - 적 자리 둘레 흩어 놓는 반지름 안 아무 곳
        /// <param name="point">적 자리</param>
        static Vector3 SpawnPosition(SpawnPointView point)
        {
            // 흩어 놓는 거리
            Vector2 offset = Random.insideUnitCircle * point.Spread;
            return point.transform.position + new Vector3(offset.x, 0f, offset.y);
        }
        #endregion
    }
}
