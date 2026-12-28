#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Mage
{
    /// <summary>시험용 평지 (파일 전체가 에디터 전용이라 빌드에 안 들어감. MonoBehaviour 아님. 숲 상태의 디버그 진입점이 만들어 디버그 패널에 붙임): 숲 위에 높이 띄운 평지(나무·바위·토끼 굴·절벽·연못)를 꺼내고, 새 몬스터를 불러내고 치우고, 지금 하는 기믹과 단계를 보임. 프리팹·데이터는 에셋 경로로 읽어서 숲 씬은 모름</summary>
    public sealed partial class TestGroundService
    {
        /// <summary>평지 프리팹 (바닥·나무·바위·숨는 곳·구운 길찾기 자료)</summary>
        const string GroundPath = "Assets/Prefabs/World/TestGround.prefab";

        /// <summary>새 몬스터 프리팹 폴더</summary>
        const string PrefabFolder = "Assets/Prefabs/World/Monsters/";

        /// <summary>새 몬스터 데이터 폴더</summary>
        const string DataFolder = "Assets/Data/Monsters/Island/";

        /// <summary>평지를 띄우는 높이 (m). 섬에서 가장 높은 봉우리보다 훨씬 높아서 바깥과 다른 층 (FieldService.SameLevel). 서로 못 알아챔</summary>
        const float Height = 1000f;

        /// <summary>불러낼 자리를 평지 위에 붙일 때 찾는 거리 (m). 바깥이나 바위 속이면 가장 가까운 평지 위로</summary>
        const float SearchDistance = 80f;

        /// <summary>늑대 무리를 불러내는 거리 (m, 마법사 앞). 알아채는 거리 20m 밖</summary>
        const float WolfDistance = 26f;

        /// <summary>멧돼지 가족을 불러내는 거리 (m, 마법사 앞). 알아채는 거리 14m 밖</summary>
        const float BoarDistance = 20f;

        /// <summary>한 번에 불러내는 떼의 거리 (m, 마법사 둘레)</summary>
        const float CrowdDistance = 30f;

        /// <summary>한 번에 불러내는 떼의 수</summary>
        const int CrowdCount = 100;

        /// <summary>떼를 나누는 무리 하나의 수</summary>
        const int CrowdPack = 8;

        /// <summary>무리가 흩어져 서는 반지름 (m)</summary>
        const float PackSpread = 3f;

        /// <summary>늑대 무리에서 부모 수</summary>
        const int ParentCount = 2;

        /// <summary>불러낸 무리 번호가 시작하는 값 (숲 1부터·던전 1000부터와 안 겹치게)</summary>
        const int FirstPack = 5001;

        /// <summary>늑대 (이름, 프리팹, 데이터)</summary>
        static readonly (string name, string prefab, string data) Wolf = ("늑대", "Wolf", "Wolf");

        /// <summary>부모 늑대</summary>
        static readonly (string name, string prefab, string data) ParentWolf = ("부모 늑대", "WolfParent", "Wolf");

        /// <summary>멧돼지</summary>
        static readonly (string name, string prefab, string data) Boar = ("멧돼지", "Boar", "Boar");

        /// <summary>새끼 멧돼지</summary>
        static readonly (string name, string prefab, string data) BoarCalf = ("새끼 멧돼지", "BoarCalf", "BoarCalf");

        /// <summary>현장 규칙 (불러낸 몬스터가 씀)</summary>
        readonly FieldService _field;

        /// <summary>평지를 둘 씬 (숲. 숲에서 나가면 같이 지워짐)</summary>
        readonly Scene _scene;

        /// <summary>불러낸 몬스터 (쓰러진 것 포함)</summary>
        readonly List<EnemyController> _spawned = new();

        /// <summary>꺼낸 평지 (아직 안 꺼냈으면 null). 가운데가 파티를 놓는 자리</summary>
        Transform _ground;

        /// <summary>다음 무리 번호</summary>
        int _nextPack = FirstPack;

        /// <summary>불러낼 늑대 수 (앞의 둘이 부모)</summary>
        int _wolves = 6;

        /// <summary>불러낼 어른 멧돼지 수</summary>
        int _boars = 2;

        /// <summary>불러낼 새끼 멧돼지 수</summary>
        int _calves = 3;

        #region TestGroundService - 현장 규칙과 평지를 둘 씬을 받음
        /// <param name="field">현장 규칙</param>
        /// <param name="scene">평지를 둘 씬 (숲)</param>
        public TestGroundService(FieldService field, Scene scene)
        {
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _scene = scene;
        }
        #endregion

        #region Open - 평지를 꺼내고 숨는 곳과 변이한 지역과 나무와 거미굴과 드라이어드 숲을 현장 규칙에 등록함 (이미 꺼냈으면 그대로). 파티를 놓을 자리(평지 가운데)
        public Transform Open()
        {
            if (_ground != null) return _ground;
            // 꺼낸 평지
            GameObject ground = Object.Instantiate(Load<GameObject>(GroundPath), Vector3.up * Height, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(ground, _scene);
            _ground = ground.transform;
            foreach (HideoutView hideout in ground.GetComponentsInChildren<HideoutView>()) _field.RegisterHideout(hideout);
            OpenMutatedArea();
            OpenTrees();
            OpenDen();
            OpenGrove();
            _field.EnemyRegistered += OnEnemyRegistered;
            return _ground;
        }
        #endregion

        #region Contains - 그 자리가 꺼낸 평지 위인지 (같은 층인지로 봄)
        /// <param name="position">볼 자리</param>
        public bool Contains(Vector3 position) => _ground != null && FieldService.SameLevel(position, _ground.position);
        #endregion

        #region DebugWolves - 불러낼 늑대 수 (1마리 이상. 앞의 둘이 부모)
        [DebugControl("몬스터", "늑대 수 (부모 둘 포함)")]
        int DebugWolves
        {
            get => _wolves;
            set => _wolves = Mathf.Max(1, value);
        }
        #endregion

        #region DebugSpawnWolves - 정한 수의 늑대 무리를 마법사 앞 26m에
        [DebugControl("몬스터", "늑대 무리 불러내기")]
        string DebugSpawnWolves()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            SpawnWolves(_wolves, Ahead(WolfDistance));
            return string.Format(CultureInfo.InvariantCulture, "늑대 {0}마리(부모 {1})를 앞 {2:F0}m에. 20m 안으로 가면 알아챔", _wolves, Mathf.Min(ParentCount, _wolves), WolfDistance);
        }
        #endregion

        #region DebugBoars - 불러낼 어른 멧돼지 수 (0 이상)
        [DebugControl("몬스터", "멧돼지 어른 수")]
        int DebugBoars
        {
            get => _boars;
            set => _boars = Mathf.Max(0, value);
        }
        #endregion

        #region DebugCalves - 불러낼 새끼 멧돼지 수 (0 이상)
        [DebugControl("몬스터", "멧돼지 새끼 수")]
        int DebugCalves
        {
            get => _calves;
            set => _calves = Mathf.Max(0, value);
        }
        #endregion

        #region DebugSpawnBoars - 정한 수의 멧돼지 가족을 마법사 앞 20m에
        [DebugControl("몬스터", "멧돼지 가족 불러내기")]
        string DebugSpawnBoars()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 가족이 설 곳, 무리 번호
            Vector3 center = Ahead(BoarDistance);
            int pack = _nextPack++;
            for (int i = 0; i < _boars; i++) Spawn(Boar, center, pack);
            for (int i = 0; i < _calves; i++) Spawn(BoarCalf, center, pack);
            return string.Format(CultureInfo.InvariantCulture, "멧돼지 어른 {0}·새끼 {1}마리를 앞 {2:F0}m에. 14m 안으로 가면 알아챔", _boars, _calves, BoarDistance);
        }
        #endregion

        #region DebugSpawnCrowd - 늑대 100마리(8마리씩 무리)를 마법사 둘레 30m에 불러내 바로 덤비게 함 (빠르기 확인)
        [DebugControl("몬스터", "늑대 100마리 한 번에")]
        string DebugSpawnCrowd()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 마법사 자리, 무리 수
            Vector3 from = _field.Player.transform.position;
            int packs = Mathf.CeilToInt(CrowdCount / (float)CrowdPack);
            for (int i = 0; i < packs; i++)
                SpawnWolves(Mathf.Min(CrowdPack, CrowdCount - i * CrowdPack), OnGround(GimmickCalculator.OnRing(from, 360f * i / packs, CrowdDistance)));
            foreach (EnemyController enemy in _spawned)
                if (enemy != null) enemy.Wake(_field.Player);
            return string.Format(CultureInfo.InvariantCulture, "늑대 {0}마리({1}무리)가 바로 덤빔. [초당 프레임]을 볼 것", CrowdCount, packs);
        }
        #endregion

        #region DebugClear - 불러낸 몬스터를 다 치움 (쓰러뜨려 쫓기를 끝낸 뒤 지움). 나무에서 깬 트렌트도 나무로 되돌림
        [DebugControl("몬스터", "불러낸 것 치우기")]
        string DebugClear()
        {
            // 치운 수
            int count = 0;
            foreach (EnemyController enemy in _spawned)
            {
                if (enemy == null) continue;
                enemy.Unit.TakeDamage(float.MaxValue, null);
                _field.DebugForget(enemy);
                Object.Destroy(enemy.gameObject);
                count++;
            }
            _spawned.Clear();
            if (_grove != null) _grove.Regrow();
            return string.Format(CultureInfo.InvariantCulture, "{0}마리 치움", count);
        }
        #endregion

        #region DebugNearest - 마법사와 가장 가까운 불러낸 몬스터가 지금 하는 기믹·단계와 거리
        [DebugControl("몬스터", "가장 가까운 몬스터")]
        string DebugNearest
        {
            get
            {
                // 마법사 자리
                Vector3 from = _field.Player.transform.position;
                // 가장 가까운 몬스터와 거리
                EnemyController best = null;
                float bestDistance = float.MaxValue;
                foreach (EnemyController enemy in _spawned)
                {
                    if (enemy == null || !enemy.Unit.IsAlive || enemy.FlatDistance(from) >= bestDistance) continue;
                    best = enemy;
                    bestDistance = enemy.FlatDistance(from);
                }
                return best != null ? string.Format(CultureInfo.InvariantCulture, "{0} · {1} ({2:F1}m)", best.name, best.DebugDoing, bestDistance) : "-";
            }
        }
        #endregion

        #region DebugCounts - 불러낸 몬스터가 기믹마다 몇인지
        [DebugControl("몬스터", "지금 하는 기믹")]
        string DebugCounts
        {
            get
            {
                // 하는 일마다 수 (처음 나온 차례)
                var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (EnemyController enemy in _spawned)
                {
                    if (enemy == null) continue;
                    // 하는 일
                    string doing = !enemy.Unit.IsAlive ? "쓰러짐" : enemy.DebugGimmick != null ? enemy.DebugGimmick.DebugName : "기본 행동";
                    counts.TryGetValue(doing, out int count);
                    counts[doing] = count + 1;
                }
                // 이어 붙인 글
                var parts = new List<string>();
                foreach (var (doing, count) in counts) parts.Add(string.Format(CultureInfo.InvariantCulture, "{0} {1}", doing, count));
                return parts.Count > 0 ? string.Join(" · ", parts) : "-";
            }
        }
        #endregion

        #region DebugFrameRate - 지금 초당 프레임 (에디터 기준, 부드럽게 한 값)
        [DebugControl("몬스터", "초당 프레임")]
        string DebugFrameRate => (1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f)).ToString("F0", CultureInfo.InvariantCulture);
        #endregion

        #region IsReady - 마법사가 평지 위에 살아 있는지 (불러내기 전)
        bool IsReady() => _field.Player.IsAlive && Contains(_field.Player.transform.position);
        #endregion

        #region Ahead - 마법사가 보는 쪽 앞의 평지 위 자리
        /// <param name="distance">거리 (m)</param>
        Vector3 Ahead(float distance) => OnGround(_field.Player.transform.position + _field.Player.transform.forward * distance);
        #endregion

        #region OnGround - 그 곳에서 가장 가까운 평지 위 자리
        /// <param name="point">곳</param>
        Vector3 OnGround(Vector3 point) => NavMesh.SamplePosition(point, out NavMeshHit hit, SearchDistance, NavMesh.AllAreas) ? hit.position : _ground.position;
        #endregion

        #region SpawnWolves - 늑대 무리 하나를 그 둘레에 (앞의 둘이 부모)
        /// <param name="count">수</param>
        /// <param name="center">무리가 설 곳</param>
        void SpawnWolves(int count, Vector3 center)
        {
            // 무리 번호
            int pack = _nextPack++;
            for (int i = 0; i < count; i++) Spawn(i < ParentCount ? ParentWolf : Wolf, center, pack);
        }
        #endregion

        #region Spawn - 몬스터 하나를 그 둘레에 놓고 시작시킴 (시작하면서 현장 규칙에 등록되면 불러낸 것으로 셈)
        /// <param name="kind">종 (이름, 프리팹, 데이터)</param>
        /// <param name="center">무리가 설 곳</param>
        /// <param name="pack">무리 번호</param>
        /// <param name="spread">흩어져 서는 반지름 (m)</param>
        void Spawn((string name, string prefab, string data) kind, Vector3 center, int pack, float spread = PackSpread)
        {
            // 무리 가운데에서 떨어진 자리
            Vector2 offset = Random.insideUnitCircle * spread;
            // 놓은 몬스터
            EnemyController enemy = Object.Instantiate(Load<EnemyController>(PrefabFolder + kind.prefab + ".prefab"),
                OnGround(center + new Vector3(offset.x, 0f, offset.y)), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), _ground);
            enemy.name = kind.name;
            enemy.Init(Load<MonsterSO>(DataFolder + kind.data + ".asset"), _field, string.Empty, pack);
        }
        #endregion

        #region Load - 에셋 경로로 읽음 (없으면 에러)
        /// <param name="path">에셋 경로</param>
        static T Load<T>(string path) where T : Object
        {
            // 읽은 에셋
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException(path + " 없음");
        }
        #endregion
    }
}
#endif
