#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    // 짐승 불러내기: 표범(바위 뒤)·변이 짐승·사슴(마법사 앞), 토끼·산양·비버(굴·절벽·연못 앞)
    public sealed partial class TestGroundService
    {
        /// <summary>표범이 숨을 바위를 찾는 거리 (m, 마법사 앞). 알아채는 거리 20m 밖</summary>
        const float LeopardDistance = 28f;

        /// <summary>변이 짐승을 불러내는 거리 (m, 마법사 앞). 알아채는 거리 24m 밖</summary>
        const float MutantDistance = 40f;

        /// <summary>사슴 떼를 불러내는 거리 (m, 마법사 앞). 알아채는 거리 18m 밖</summary>
        const float DeerDistance = 30f;

        /// <summary>숨는 동물을 입구에서 평지 가운데 쪽으로 띄우는 거리 (m)</summary>
        const float HideoutGap = 5f;

        /// <summary>바위 뒤에 설 때 바위 겉에서 띄우는 거리 (m)</summary>
        const float RockGap = 1f;

        /// <summary>표범</summary>
        static readonly (string name, string prefab, string data) Leopard = ("표범", "Leopard", "Leopard");

        /// <summary>변이 짐승</summary>
        static readonly (string name, string prefab, string data) Mutant = ("변이 짐승", "Mutant", "Mutant");

        /// <summary>사슴</summary>
        static readonly (string name, string prefab, string data) Deer = ("사슴", "Deer", "Deer");

        /// <summary>토끼</summary>
        static readonly (string name, string prefab, string data) Rabbit = ("토끼", "Rabbit", "Rabbit");

        /// <summary>산양</summary>
        static readonly (string name, string prefab, string data) Goat = ("산양", "Goat", "Goat");

        /// <summary>비버</summary>
        static readonly (string name, string prefab, string data) Beaver = ("비버", "Beaver", "Beaver");

        /// <summary>한 번에 불러낼 변이 짐승 수</summary>
        int _mutants = 3;

        /// <summary>한 번에 불러낼 사슴·토끼·산양·비버 수</summary>
        int _grazers = 5;

        #region DebugSpawnLeopard - 마법사 앞의 바위 뒤에 표범 하나
        [DebugControl("몬스터", "표범 불러내기 (바위 뒤)")]
        string DebugSpawnLeopard()
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 마법사 자리, 숨을 바위와 바위 뒤로 가는 방향
            Vector3 from = _field.Player.transform.position;
            Transform rock = NearestRock(Ahead(LeopardDistance));
            Vector3 behind = Vector3.ProjectOnPlane(rock.position - from, Vector3.up).normalized;
            // 바위 뒤 자리 (바위 가운데에서 모서리까지 + 띄우는 거리)
            Vector3 at = OnGround(new Vector3(rock.position.x, _ground.position.y, rock.position.z) + behind * (new Vector2(rock.localScale.x, rock.localScale.z).magnitude * 0.5f + RockGap));
            Spawn(Leopard, at, _nextPack++, 0f);
            return "표범이 바위 뒤에 숨음 (" + Where(at) + "). 20m 안으로 가면 알아챔";
        }
        #endregion

        #region DebugMutants - 불러낼 변이 짐승 수 (1마리 이상)
        [DebugControl("몬스터", "변이 짐승 수")]
        int DebugMutants
        {
            get => _mutants;
            set => _mutants = Mathf.Max(1, value);
        }
        #endregion

        #region DebugSpawnMutants - 정한 수의 변이 짐승을 마법사 앞 40m에
        [DebugControl("몬스터", "변이 짐승 불러내기")]
        string DebugSpawnMutants() => SpawnHerd(Mutant, _mutants, Ahead(MutantDistance), "24m 안으로 가면 알아챔. 그 밖에서 주문을 떨어뜨리면 거기로 몰려감");
        #endregion

        #region DebugGrazers - 불러낼 사슴·토끼·산양·비버 수 (1마리 이상)
        [DebugControl("몬스터", "초식 동물 수")]
        int DebugGrazers
        {
            get => _grazers;
            set => _grazers = Mathf.Max(1, value);
        }
        #endregion

        #region DebugSpawnDeer - 정한 수의 사슴 떼를 마법사 앞 30m에
        [DebugControl("몬스터", "사슴 불러내기")]
        string DebugSpawnDeer() => SpawnHerd(Deer, _grazers, Ahead(DeerDistance), "18m 안으로 가거나 25m 안에 주문이 떨어지면 달아남");
        #endregion

        #region DebugSpawnRabbits - 정한 수의 토끼를 굴 앞에
        [DebugControl("몬스터", "토끼 불러내기 (굴 앞)")]
        string DebugSpawnRabbits() => SpawnAtHideout(Rabbit, HideoutKind.Burrow, "12m 안으로 가면 굴로 숨음");
        #endregion

        #region DebugSpawnGoats - 정한 수의 산양을 절벽 앞에
        [DebugControl("몬스터", "산양 불러내기 (절벽 앞)")]
        string DebugSpawnGoats() => SpawnAtHideout(Goat, HideoutKind.Cliff, "10m 안으로 가면 절벽으로 오름");
        #endregion

        #region DebugSpawnBeavers - 정한 수의 비버를 연못 앞에
        [DebugControl("몬스터", "비버 불러내기 (연못 앞)")]
        string DebugSpawnBeavers() => SpawnAtHideout(Beaver, HideoutKind.Pond, "12m 안으로 가면 물속으로 숨음");
        #endregion

        #region SpawnAtHideout - 초식 동물 떼를 그 종류의 가까운 숨는 곳 앞에 (평지가 준비 안 됐으면 안내만)
        /// <param name="kind">종 (이름, 프리팹, 데이터)</param>
        /// <param name="hideout">숨는 곳의 종류</param>
        /// <param name="hint">볼 것</param>
        string SpawnAtHideout((string name, string prefab, string data) kind, HideoutKind hideout, string hint)
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 숨는 곳의 입구
            HideoutView place = _field.NearestHideout(hideout, _ground.position);
            if (place == null) return "평지에 숨는 곳이 없음";
            Vector3 mouth = place.Mouth.position;
            return SpawnHerd(kind, _grazers, mouth + Vector3.ProjectOnPlane(_ground.position - mouth, Vector3.up).normalized * HideoutGap, hint);
        }
        #endregion

        #region SpawnHerd - 한 종으로 된 무리를 그 자리에 놓고, 수·자리·볼 것을 알림 (평지가 준비 안 됐으면 안내만)
        /// <param name="kind">종 (이름, 프리팹, 데이터)</param>
        /// <param name="count">수</param>
        /// <param name="center">무리가 설 곳</param>
        /// <param name="hint">볼 것</param>
        string SpawnHerd((string name, string prefab, string data) kind, int count, Vector3 center, string hint)
        {
            if (!IsReady()) return "먼저 [시험용 평지로]";
            // 무리 번호
            int pack = _nextPack++;
            for (int i = 0; i < count; i++) Spawn(kind, center, pack);
            return string.Format(CultureInfo.InvariantCulture, "{0} {1}마리 ({2}). {3}", kind.name, count, Where(center), hint);
        }
        #endregion

        #region NearestRock - 그 곳에서 가장 가까운 평지의 바위
        /// <param name="point">곳</param>
        Transform NearestRock(Vector3 point)
        {
            // 찾은 바위와 거리 제곱
            Transform best = null;
            float bestSq = float.MaxValue;
            foreach (Transform rock in _ground.Find("Rocks"))
            {
                // 바위까지 거리 제곱
                float sq = (rock.position - point).sqrMagnitude;
                if (sq >= bestSq) continue;
                bestSq = sq;
                best = rock;
            }
            return best;
        }
        #endregion

        #region Where - 마법사가 보는 쪽에서 그 곳이 어느 쪽 몇 m인지 ("왼쪽 앞 37m")
        /// <param name="point">곳</param>
        string Where(Vector3 point)
        {
            // 마법사에서 그 곳까지, 보는 쪽에서 돈 각도 (도, 오른쪽이 +)
            Vector3 to = Vector3.ProjectOnPlane(point - _field.Player.transform.position, Vector3.up);
            float angle = Vector3.SignedAngle(_field.Player.transform.forward, to, Vector3.up);
            // 여덟 쪽 가운데 어느 쪽
            string side = Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 45f) switch
            {
                1 => "오른쪽 앞",
                2 => "오른쪽",
                3 => "오른쪽 뒤",
                4 => "뒤",
                5 => "왼쪽 뒤",
                6 => "왼쪽",
                7 => "왼쪽 앞",
                _ => "앞",
            };
            return string.Format(CultureInfo.InvariantCulture, "{0} {1:F0}m", side, to.magnitude);
        }
        #endregion
    }
}
#endif
