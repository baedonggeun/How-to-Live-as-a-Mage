using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Mage.Tests
{
    // 때마다 있는 곳: 넓은 평지의 길찾기 바닥을 깔고, 때와 날씨를 바꿔 가며 조가 있을 곳과 나타나는 거리를 봄
    public sealed partial class HerdServiceTests
    {
        /// <summary>평지 한 변 (m)</summary>
        const float PlainSize = 2000f;

        /// <summary>평지의 길찾기 자료 (처음 쓸 때 한 번 만듦)</summary>
        static NavMeshData _plain;

        #region Kinds - 때마다 맡는 일이 있는 무리 데이터
        static HerdSO[] Kinds() => AssetDatabase.FindAssets("t:HerdSO").Select(guid => AssetDatabase.LoadAssetAtPath<HerdSO>(AssetDatabase.GUIDToAssetPath(guid))).Where(herd => herd.Duties.Count > 0).ToArray();
        #endregion

        #region EveryoneIsWhereTheHourSays - 종마다, 때마다, 비가 올 때도: 들어온 순간 벌써 조마다 그 때에 있을 만큼 떨어진 곳에 있음
        [TestCaseSource(nameof(Kinds))]
        public void EveryoneIsWhereTheHourSays(HerdSO herd) => OnPlain(() =>
        {
            foreach (DayPart part in Enum.GetValues(typeof(DayPart)))
                foreach (Weather weather in new[] { Weather.Clear, Weather.Rain })
                {
                    _part = part;
                    _field.WeatherNow = () => weather;
                    _homes["here"] = new HabitatSpec(herd.Kind, 8);
                    HerdService herds = Create(new[] { Point("here", Vector3.zero) });
                    _bodies.Clear();
                    herds.Open(Vector3.zero);
                    Assert.That(Alive(), Is.EqualTo(8), $"{part} {weather}");
                    // 사는 자리 가운데에서 가장 먼 조의 자리까지 (m)
                    float camp = herd.PackSpots.Count > 0 ? herd.PackSpots.Max(spot => spot.magnitude) : 0f;
                    // 일마다 있을 거리 안에 있는 조가 하나는 있음 (떨어져 서는 만큼 봐줌)
                    float[] distances = _bodies.GroupBy(body => body.Pack).Select(pack => HerdCalculator.FlatDistance(Middle(pack), Vector3.zero)).ToArray();
                    foreach (HauntEntry haunt in herd.Duties.Select(duty => duty.At(part, weather == Weather.Rain)))
                        Assert.That(distances.Any(distance => distance >= haunt.Near - 12f && distance <= Mathf.Max(haunt.Far, camp) + 12f), Is.True, $"{part} {weather} {haunt.Near}~{haunt.Far}: {string.Join(" ", distances)}");
                    herds.Clear("here");
                }
        });
        #endregion

        #region NobodyPopsUp - 고블린 굴 둘레 어디에 서 있든, 때가 바뀌며 조가 드나드는 동안 눈앞에서 생겨나지 않음 (처음 놓이는 거리가 늘 나타나는 거리의 끝)
        [Test]
        public void NobodyPopsUp() => OnPlain(() =>
        {
            foreach (float distance in new[] { 330f, 400f, 460f })
            {
                _day = 1;
                _part = DayPart.Day;
                _homes["here"] = new HabitatSpec(HerdKind.Goblin, 12, 1);
                HerdService herds = Create(new[] { Point("here", Vector3.zero) });
                // 파티 자리, 지금까지 놓인 수
                Vector3 party = Vector3.forward * distance;
                int seen = 0;
                herds.Open(Vector3.forward * 690f);
                for (Vector3 at = Vector3.forward * 690f; at != party; at = Vector3.MoveTowards(at, party, 2f)) Watch(herds, at, ref seen);
                foreach (DayPart part in new[] { DayPart.Evening, DayPart.Night, DayPart.Dawn, DayPart.Day })
                {
                    _part = part;
                    if (part == DayPart.Day) _day++;
                    for (int i = 0; i < 600; i++) Watch(herds, party, ref seen, 0.25f);
                }
                herds.Clear("here");
                _bodies.Clear();
            }
        });
        #endregion

        #region UnseenOnesWalk - 안 보이는 조는 지도 위의 점으로 걸어서, 때가 바뀐 바로 뒤에는 아직 안 와 있고 걸어올 만큼 지나면 와 있음
        [Test]
        public void UnseenOnesWalk() => OnPlain(() =>
        {
            _homes["here"] = new HabitatSpec(HerdKind.Wolf, 6);
            _herds = Create(new[] { Point("here", Vector3.zero) });
            // 굴에서는 안 보이고, 나온 곳에서는 보일 수도 있는 거리에서 저녁을 맞음
            _herds.Open(Vector3.forward * 260f);
            Assert.That(Alive(), Is.Zero);
            _part = DayPart.Evening;
            for (int i = 0; i < 8; i++) _herds.Step(Vector3.forward * 260f, 0.25f);
            Assert.That(Alive(), Is.Zero);
            for (int i = 0; i < 400; i++) _herds.Step(Vector3.forward * 260f, 0.25f);
            _herds.Open(Vector3.zero);
            // 옮겨 와서 보면 굴이 아니라 사냥터에 있음
            Assert.That(Alive(), Is.EqualTo(6));
            Assert.That(HerdCalculator.FlatDistance(Middle(_bodies.Where(body => body.SpawnKey == "here")), Vector3.zero), Is.InRange(48f, 122f));
        });
        #endregion

        #region NightGathersRoundTheFire - 밤이면 오크가 다 모닥불에 둘러앉아 불을 봄
        [Test]
        public void NightGathersRoundTheFire() => OnPlain(() =>
        {
            _part = DayPart.Night;
            _homes["here"] = new HabitatSpec(HerdKind.Orc, 8, 2);
            _herds = Create(new[] { Point("here", Vector3.zero) });
            _herds.Open(Vector3.zero);
            Assert.That(Alive(), Is.EqualTo(8));
            foreach (EnemyController orc in _bodies)
            {
                Assert.That(HerdCalculator.FlatDistance(orc.Home, Vector3.zero), Is.InRange(3f, 4.5f));
                Assert.That(_bodies.Count(other => other != orc && HerdCalculator.FlatDistance(other.Home, orc.Home) < 1f), Is.Zero);
            }
        });
        #endregion

        #region NightScoutsAreMore - 밤에는 경비도 정찰조를 따라 나가고, 채집조는 굴에 남음. 낮에는 경비가 굴에 남음
        [Test]
        public void NightScoutsAreMore() => OnPlain(() =>
        {
            foreach ((DayPart part, int home) in new[] { (DayPart.Day, 3), (DayPart.Night, 3), (DayPart.Dawn, 9) })
            {
                _part = part;
                _homes["here"] = new HabitatSpec(HerdKind.Goblin, 9, 0);
                HerdService herds = Create(new[] { Point("here", Vector3.zero) });
                _bodies.Clear();
                herds.Open(Vector3.zero);
                Assert.That(_bodies.Count(body => HerdCalculator.FlatDistance(body.Home, Vector3.zero) < 29f), Is.EqualTo(home), part.ToString());
                if (part == DayPart.Night)
                {
                    // 밖에 나온 둘은 같은 데에 모여 있음
                    Vector3[] outside = _bodies.Where(body => HerdCalculator.FlatDistance(body.Home, Vector3.zero) >= 29f).Select(body => body.Home).ToArray();
                    Assert.That(outside.Max(at => HerdCalculator.FlatDistance(at, outside[0])), Is.LessThan(20f));
                }
                herds.Clear("here");
            }
        });
        #endregion

        #region WantedOnesStayNear - 받은 의뢰가 잡으라는 무리는 멀리 안 나감
        [Test]
        public void WantedOnesStayNear() => OnPlain(() =>
        {
            _part = DayPart.Evening;
            _homes["here"] = new HabitatSpec(HerdKind.Goblin, 9, 1);
            _herds = Create(new[] { Point("here", Vector3.zero) });
            _herds.IsWanted = id => id == "here";
            _herds.Open(Vector3.zero);
            Assert.That(_bodies.Max(body => HerdCalculator.FlatDistance(body.Home, Vector3.zero)), Is.LessThan(75f));
        });
        #endregion

        #region AwayOnesAreCountedAgain - 자리에서 떨어져 있는 사이 날이 바뀌면 그때 사는 수로 다시 나뉘고, 가까이 있었으면 그대로
        [Test]
        public void AwayOnesAreCountedAgain() => OnPlain(() =>
        {
            _homes["here"] = new HabitatSpec(HerdKind.Goblin, 9, 0);
            _herds = Create(new[] { Point("here", Vector3.zero) });
            _herds.Open(Vector3.forward * 400f);
            Assert.That(_herds.IsOut("here"), Is.False);
            _homes["here"] = new HabitatSpec(HerdKind.Goblin, 6, 0);
            _day = 2;
            for (int i = 0; i < 8; i++) _herds.Step(Vector3.forward * 400f, 0.25f);
            _herds.Open(Vector3.zero);
            Assert.That(Alive(), Is.EqualTo(6));
            Assert.That(_herds.IsOut("here"), Is.True);
            _homes["here"] = new HabitatSpec(HerdKind.Goblin, 12, 0);
            _day = 3;
            for (int i = 0; i < 40; i++) _herds.Step(Vector3.zero, 0.25f);
            Assert.That(Alive(), Is.EqualTo(6));
        });
        #endregion

        #region Watch - 무리를 한 번 돌리고, 새로 놓인 몬스터가 있으면 그 몬스터가 나타나는 거리의 끝에서 놓였는지 봄
        /// <param name="herds">무리 캡슐</param>
        /// <param name="party">파티 자리</param>
        /// <param name="seen">지금까지 놓인 수</param>
        /// <param name="dt">시간 (초)</param>
        void Watch(HerdService herds, Vector3 party, ref int seen, float dt = Frame)
        {
            herds.Step(party, dt);
            for (; seen < _bodies.Count; seen++)
                Assert.That(HerdCalculator.FlatDistance(_bodies[seen].transform.position, party), Is.GreaterThan(260f), $"{_part} {_bodies[seen].name}");
        }
        #endregion

        #region Middle - 여럿의 가운데 (있을 곳)
        /// <param name="pack">몬스터</param>
        static Vector3 Middle(IEnumerable<EnemyController> pack) => pack.Aggregate(Vector3.zero, (sum, body) => sum + body.Home) / pack.Count();
        #endregion

        #region OnPlain - 넓은 평지의 길찾기 바닥을 깐 채로 돌리고 걷어 냄
        /// <param name="test">돌릴 것</param>
        static void OnPlain(Action test) => OnGround(_plain = _plain != null ? _plain : Ground(), test);
        #endregion

        #region Ground - 넓은 평지의 길찾기 자료를 만듦 (성기게: 평지라 넉넉함). 못 걷는 네모를 파낼 수 있음
        /// <param name="gaps">못 걷는 네모의 가운데와 크기 (m)</param>
        static NavMeshData Ground(params (Vector3 at, Vector3 size)[] gaps)
        {
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            settings.overrideVoxelSize = true;
            settings.voxelSize = 1f;
            // 바닥 하나와 못 걷는 데
            var sources = new List<NavMeshBuildSource> { new() { shape = NavMeshBuildSourceShape.Box, size = new Vector3(PlainSize, 1f, PlainSize), transform = Matrix4x4.Translate(Vector3.down * 0.5f) } };
            foreach ((Vector3 at, Vector3 size) in gaps) sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, size = size, transform = Matrix4x4.Translate(at), area = 1 });
            return NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Vector3.zero, new Vector3(PlainSize, 20f, PlainSize)), Vector3.zero, Quaternion.identity);
        }
        #endregion

        #region OnGround - 길찾기 바닥을 깐 채로 돌리고 걷어 냄
        /// <param name="data">길찾기 자료</param>
        /// <param name="test">돌릴 것</param>
        static void OnGround(NavMeshData data, Action test)
        {
            LogAssert.ignoreFailingMessages = true;
            // 깐 길찾기 자료
            NavMeshDataInstance ground = NavMesh.AddNavMeshData(data);
            try
            {
                test();
            }
            finally
            {
                ground.Remove();
            }
        }
        #endregion
    }
}
