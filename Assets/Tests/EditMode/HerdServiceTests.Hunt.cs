using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Mage.Tests
{
    // 사냥·다툼·겁: 평지에 두 무리를 놓고 봄. 시험에서는 몸이 안 걸어서, 다가가고 잡는 것은 손으로 옮기고 때림
    public sealed partial class HerdServiceTests
    {
        /// <summary>무리 셈을 한 번 하는 시간 (초)</summary>
        const float Beat = 0.25f;

        /// <summary>사냥감이 사는 데, 파티가 서 있는 데 (사냥하는 쪽은 원점에 삶)</summary>
        static readonly Vector3 GameSite = Vector3.forward * 400f;
        static readonly Vector3 Watcher = Vector3.forward * 330f;

        /// <summary>다른 종에게 잡혔다는 알림 (잡힌 자리, 잡은 자리)</summary>
        readonly List<(string prey, string hunter)> _slain = new();

        /// <summary>파티나 저절로 하나가 줄었다는 알림의 수</summary>
        int _killed;

        #region HuntersGoWhereTheGameLives - 사냥하는 때면 자기 자리 둘레 대신 사냥감이 사는 데 옆까지 가 있음. 잡을 수 없거나, 의뢰가 잡으라는 무리면 안 감
        /// <param name="hunter">사냥하는 종</param>
        /// <param name="count">그 수</param>
        /// <param name="part">때</param>
        [TestCase(HerdKind.Wolf, 6, DayPart.Evening)]
        [TestCase(HerdKind.Wolf, 6, DayPart.Night)]
        [TestCase(HerdKind.Owlbear, 2, DayPart.Night)]
        [TestCase(HerdKind.Orc, 8, DayPart.Day)]
        [TestCase(HerdKind.Goblin, 9, DayPart.Day)]
        public void HuntersGoWhereTheGameLives(HerdKind hunter, int count, DayPart part) => OnPlain(() =>
        {
            foreach ((bool canHunt, bool isWanted) in new[] { (true, false), (false, false), (true, true) })
            {
                Meet(hunter, count, HerdKind.Deer, 8, part, canHunt, isWanted);
                // 사냥감이 사는 데까지 와 있는 것
                int near = Of("hunter").Count(body => HerdCalculator.FlatDistance(body.Home, GameSite) < 130f);
                Assert.That(near > 0, Is.EqualTo(canHunt && !isWanted), $"잡을 수 있음 {canHunt}, 의뢰 {isWanted}: {near}");
                _herds.Clear("hunter");
                _herds.Clear("prey");
            }
        });
        #endregion

        #region OneIsTakenAndEaten - 하나를 찍어 다 같이 쫓고, 다가가면 떼가 다 놀라고, 잡으면 잡은 쪽만 알리고 둘러서서 먹은 다음, 그날은 더 안 잡고 자기 자리로 돌아감. 다음 날에는 다시 나감
        [Test]
        public void OneIsTakenAndEaten() => OnPlain(() =>
        {
            Meet(HerdKind.Wolf, 6, HerdKind.Deer, 8, DayPart.Night);
            Bring("hunter", GameSite + Vector3.right * 40f);
            Wait(Beat);
            // 찍힌 사슴
            EnemyController quarry = Of("prey").Single(deer => deer.IsQuarry);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Catch && wolf.Quarry == quarry), Is.True);
            Assert.That(Of("prey").All(deer => deer.Threat == null), Is.True);
            Bring("hunter", quarry.transform.position + Vector3.right * 10f);
            Wait(Beat);
            Assert.That(Of("prey").All(deer => deer.Threat != null), Is.True);
            Assert.That(Of("prey").Count(deer => deer.Spotted), Is.EqualTo(1));
            quarry.Unit.TakeDamage(float.MaxValue, Of("hunter")[0].Unit);
            Assert.That(_slain, Is.EqualTo(new[] { ("prey", "hunter") }));
            Assert.That(_killed, Is.Zero);
            Assert.That(_homes["prey"].Count, Is.EqualTo(7));
            Wait(Beat);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Eat && wolf.Meal == _data.Corpses[0].At), Is.True);
            Wait(41f);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.None), Is.True);
            Assert.That(Of("hunter").All(wolf => HerdCalculator.FlatDistance(wolf.Home, Vector3.zero) < 145f), Is.True);
            Wait(120f);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.None), Is.True);
            _day = 2;
            Wait(61f);
            Assert.That(Of("hunter").All(wolf => HerdCalculator.FlatDistance(wolf.Home, GameSite) < 130f), Is.True);
        });
        #endregion

        #region MissedGameGetsAway - 오래 쫓아도 못 잡으면 놓아주고, 조금 쉬었다가 다시 노림
        [Test]
        public void MissedGameGetsAway() => OnPlain(() =>
        {
            Meet(HerdKind.Wolf, 6, HerdKind.Deer, 8, DayPart.Evening);
            Bring("hunter", GameSite + Vector3.right * 40f);
            Wait(29f);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Catch), Is.True);
            Wait(2f);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.None), Is.True);
            Assert.That(Of("prey").Any(deer => deer.IsQuarry), Is.False);
            Wait(30f);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.None), Is.True);
            Wait(12f);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Catch), Is.True);
        });
        #endregion

        #region PartyComesFirst - 쫓던 것 가운데 하나라도 파티를 알아채면 사냥을 그만두고, 찍은 사냥감을 풂
        [Test]
        public void PartyComesFirst() => OnPlain(() =>
        {
            Meet(HerdKind.Wolf, 6, HerdKind.Deer, 8, DayPart.Evening);
            Bring("hunter", GameSite + Vector3.right * 40f);
            Wait(Beat);
            Of("hunter")[2].Wake(_field.Player);
            Wait(Beat);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.None), Is.True);
            Assert.That(Of("prey").Any(deer => deer.IsQuarry), Is.False);
        });
        #endregion

        #region LeavingEndsTheHunt - 파티가 멀리 가 버리면 쫓던 것도 쫓기던 것도 치워지고, 돌아오면 남은 수만큼 다시 있음
        [Test]
        public void LeavingEndsTheHunt() => OnPlain(() =>
        {
            Meet(HerdKind.Wolf, 6, HerdKind.Deer, 8, DayPart.Evening);
            Bring("hunter", GameSite + Vector3.right * 40f);
            Wait(Beat);
            Assert.That(Of("prey").Count(deer => deer.IsQuarry), Is.EqualTo(1));
            _herds.Open(Vector3.back * 5000f);
            Assert.That(Registered(), Is.Zero);
            _herds.Open(Watcher);
            Assert.That(Of("prey").Count, Is.EqualTo(8));
            Assert.That(Of("prey").Any(deer => deer.IsQuarry), Is.False);
            Assert.That(_slain, Is.Empty);
        });
        #endregion

        #region OwlbearTakesTheMeal - 밤에 시체가 생기면 아울베어가 그리로 가고 (가는 길에 사냥감이 있어도 시체부터), 가까이 오면 먹던 늑대는 물러나 기다렸다가, 다 먹으면 돌아감. 먹은 시체에는 다시 안 옴. 제 종의 시체는 안 먹음
        [Test]
        public void OwlbearTakesTheMeal() => OnPlain(() =>
        {
            _homes["bear"] = new HabitatSpec(HerdKind.Owlbear, 2);
            Meet(HerdKind.Wolf, 6, HerdKind.Deer, 8, DayPart.Night, true, false, default, Point("bear", GameSite + Vector3.right * 250f));
            Assert.That(Of("bear").Count, Is.EqualTo(2));
            Bring("hunter", GameSite + Vector3.right * 40f);
            Wait(Beat);
            Of("prey").Single(deer => deer.IsQuarry).Unit.TakeDamage(float.MaxValue, Of("hunter")[0].Unit);
            // 사슴의 시체
            CorpseEntry meal = _data.Corpses.Single();
            Wait(1f);
            Assert.That(Of("bear").All(bear => HerdCalculator.FlatDistance(bear.Home, meal.At) < 6f), Is.True);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Eat), Is.True);
            _herds.CanHunt = (_, victim) => victim == "prey";
            Bring("bear", meal.At + Vector3.right * 40f);
            Wait(Beat);
            Assert.That(Of("bear").All(bear => bear.Errand == WildErrand.None), Is.True);
            Bring("bear", meal.At + Vector3.right * 15f);
            Wait(Beat);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Yield), Is.True);
            Bring("bear", meal.At + Vector3.right * 3f);
            Wait(Beat);
            Assert.That(Of("bear").All(bear => bear.Errand == WildErrand.Eat), Is.True);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Yield), Is.True);
            Wait(42f);
            Assert.That(meal.IsEaten, Is.True);
            Assert.That(Of("bear").Concat(Of("hunter")).All(body => body.Errand == WildErrand.None), Is.True);
            Assert.That(Of("bear").All(bear => HerdCalculator.FlatDistance(bear.Home, meal.At) > 10f), Is.True);
            _day = 2;
            Of("bear")[0].Unit.TakeDamage(float.MaxValue, null);
            Bring("bear", _data.Corpses[1].At);
            Wait(2f);
            Assert.That(Of("bear").Single().Errand, Is.Not.EqualTo(WildErrand.Eat));
        });
        #endregion

        #region HarpyStoresTheCorpse - 하피는 살아 있는 것은 안 잡고, 떠 있는 하나가 가까운 시체를 둥지로 가져감. 내려놓으면 모아 둔 것이라 아무도 안 건드리고, 그날은 더 안 가져감. 오래 못 가져가면 놓았다가 조금 뒤에 다시 함
        [Test]
        public void HarpyStoresTheCorpse() => OnPlain(() =>
        {
            Vector3 nest = GameSite + Vector3.right * 200f;
            Meet(HerdKind.Harpy, 3, HerdKind.Rabbit, 6, DayPart.Day, true, false, nest);
            Fly("hunter", GameSite + Vector3.right * 30f);
            Wait(2f);
            Assert.That(Of("hunter").All(harpy => harpy.Errand == WildErrand.None), Is.True);
            EnemyController first = Of("prey")[0];
            Kill("prey", 1);
            CorpseEntry corpse = _data.Corpses.Single();
            Wait(Beat);
            // 시체를 맡은 하피
            EnemyController carrier = Of("hunter").Single(harpy => harpy.Errand == WildErrand.Haul);
            Assert.That(carrier.Quarry, Is.EqualTo(first));
            first.transform.position = nest + Vector3.left * 60f;
            Wait(Beat);
            Assert.That(corpse.IsEaten, Is.False);
            first.transform.position = nest + Vector3.left * 3f;
            Wait(Beat);
            Assert.That(corpse.IsEaten, Is.True);
            Assert.That(HerdCalculator.FlatDistance(corpse.At, nest), Is.LessThan(4f));
            Assert.That(carrier.Errand, Is.EqualTo(WildErrand.None));
            Kill("prey", 1);
            Wait(10f);
            Assert.That(Of("hunter").All(harpy => harpy.Errand == WildErrand.None), Is.True);
            _day = 2;
            Wait(Beat);
            Assert.That(Of("hunter").Count(harpy => harpy.Errand == WildErrand.Haul), Is.EqualTo(1));
            Wait(61f);
            Assert.That(Of("hunter").All(harpy => harpy.Errand == WildErrand.None), Is.True);
            Wait(41f);
            Assert.That(Of("hunter").Count(harpy => harpy.Errand == WildErrand.Haul), Is.EqualTo(1));
        });
        #endregion

        #region HarpySearchesForCorpses - 둥지에서 150m 안에 놓인 시체가 있으면 그 위로 돌러 감 (제 몸보다 큰 시체나 더 먼 시체는 안 찾아감)
        /// <param name="prey">시체가 될 종</param>
        /// <param name="distance">둥지에서 시체까지 (m)</param>
        /// <param name="goes">가는지</param>
        [TestCase(HerdKind.Rabbit, 130f, true)]
        [TestCase(HerdKind.Rabbit, 260f, false)]
        [TestCase(HerdKind.Owlbear, 130f, false)]
        public void HarpySearchesForCorpses(HerdKind prey, float distance, bool goes) => OnPlain(() =>
        {
            Meet(HerdKind.Harpy, 3, prey, 2, DayPart.Dawn, false, false, GameSite + Vector3.right * distance);
            Kill("prey", 1);
            _part = DayPart.Day;
            Wait(Beat);
            Assert.That(Of("hunter").All(harpy => HerdCalculator.FlatDistance(harpy.Home, _data.Corpses.Single().At) < 15f), Is.EqualTo(goes));
        });
        #endregion

        #region HarpyWaitsForTheLeftovers - 늑대가 먹는 동안은 안 건드리고, 다 먹고 가면 가져감
        [Test]
        public void HarpyWaitsForTheLeftovers() => OnPlain(() =>
        {
            _homes["nest"] = new HabitatSpec(HerdKind.Harpy, 1);
            Meet(HerdKind.Wolf, 6, HerdKind.Deer, 8, DayPart.Evening, true, false, default, Point("nest", GameSite + Vector3.right * 200f));
            Bring("hunter", GameSite + Vector3.right * 40f);
            Wait(Beat);
            Of("prey").Single(deer => deer.IsQuarry).Unit.TakeDamage(float.MaxValue, Of("hunter")[0].Unit);
            Wait(Beat);
            Fly("nest", _data.Corpses.Single().At + Vector3.right * 20f);
            Wait(30f);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Eat), Is.True);
            Assert.That(Of("nest").Single().Errand, Is.EqualTo(WildErrand.None));
            Wait(11f);
            Assert.That(Of("nest").Single().Errand, Is.EqualTo(WildErrand.Haul));
        });
        #endregion

        #region HarpyLeavesTheBigOnes - 제 몸보다 큰 시체는 안 가져가고, 내려앉아 있는 하피는 아무것도 안 가져감
        /// <param name="prey">시체가 될 종</param>
        /// <param name="flies">하피가 떠 있는지</param>
        /// <param name="takes">가져가는지</param>
        [TestCase(HerdKind.Deer, true, true)]
        [TestCase(HerdKind.Owlbear, true, false)]
        [TestCase(HerdKind.Deer, false, false)]
        public void HarpyLeavesTheBigOnes(HerdKind prey, bool flies, bool takes) => OnPlain(() =>
        {
            Meet(HerdKind.Harpy, 2, prey, 2, DayPart.Day, false, false, GameSite + Vector3.right * 200f);
            Bring("hunter", GameSite + Vector3.right * 20f);
            if (flies) Fly("hunter", GameSite + Vector3.right * 20f);
            Kill("prey", 1);
            Wait(2f);
            Assert.That(Of("hunter").Any(harpy => harpy.Errand == WildErrand.Haul), Is.EqualTo(takes));
        });
        #endregion

        #region SmallPackAvoidsWolves - 적은 고블린은 늑대를 보면 조가 다 달아나고, 늑대도 안 덤빔. 많이 모인 고블린과 늑대는 싸움이 붙어서 한쪽이 한둘 쓰러지면 달아나고, 그날은 더 안 싸움. 의뢰가 잡으라는 무리면 안 싸움
        /// <param name="goblins">고블린의 수</param>
        /// <param name="isWanted">의뢰가 잡으라는 무리인지</param>
        /// <param name="fights">싸우는지</param>
        [TestCase(8, false, false)]
        [TestCase(9, false, true)]
        [TestCase(9, true, false)]
        public void SmallPackAvoidsWolves(int goblins, bool isWanted, bool fights) => OnPlain(() =>
        {
            Meet(HerdKind.Wolf, 6, HerdKind.Goblin, goblins, DayPart.Night, false, isWanted, Watcher + Vector3.right * 60f);
            Assert.That(Of("hunter").Count, Is.EqualTo(6));
            // 늑대가 다가간 고블린 조
            int pack = Of("prey")[0].Pack;
            EnemyController[] squad = Of("prey").Where(goblin => goblin.Pack == pack).ToArray();
            Bring("hunter", squad[0].transform.position + Vector3.right * 10f);
            Wait(Beat);
            Assert.That(squad.All(goblin => goblin.Threat != null), Is.EqualTo(goblins < 9));
            Wait(Beat);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.Catch), Is.EqualTo(fights));
            Assert.That(squad.All(goblin => goblin.Errand == WildErrand.Catch), Is.EqualTo(fights));
            if (!fights) return;
            // 진 쪽이 달아날 때까지 앞에서부터 쓰러뜨림
            foreach (EnemyController goblin in squad)
            {
                if (goblin.Threat != null) break;
                goblin.Unit.TakeDamage(float.MaxValue, Of("hunter")[0].Unit);
                Wait(Beat);
            }
            Assert.That(_slain.Count, Is.InRange(1, 2));
            Assert.That(_homes["prey"].Count, Is.EqualTo(goblins - _slain.Count));
            Assert.That(squad.Where(goblin => goblin.Unit.IsAlive).All(goblin => goblin.Threat != null && goblin.Errand == WildErrand.None), Is.True);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.None), Is.True);
            Wait(5f);
            Assert.That(Of("hunter").All(wolf => wolf.Errand == WildErrand.None), Is.True);
        });
        #endregion

        #region UnseenHuntersFollowTheRoad - 안 보이는 조는 막힌 데를 뚫지 않고 길을 돌아서 걸어감
        [Test]
        public void UnseenHuntersFollowTheRoad()
        {
            // 바닥 하나와, 북쪽 200m를 가로막아 동쪽 끝으로만 돌아갈 수 있는 못 걷는 띠
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            settings.overrideVoxelSize = true;
            settings.voxelSize = 1f;
            var floor = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(PlainSize, 1f, PlainSize), transform = Matrix4x4.Translate(Vector3.down * 0.5f) };
            var wall = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, size = new Vector3(850f, 20f, 40f), transform = Matrix4x4.Translate(new Vector3(-275f, 0f, 200f)), area = 1 };
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> { floor, wall }, new Bounds(Vector3.zero, new Vector3(PlainSize, 20f, PlainSize)), Vector3.zero, Quaternion.identity);
            NavMeshDataInstance ground = NavMesh.AddNavMeshData(data);
            try
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
                // 늑대가 안 보이는 데에 선 파티
                Vector3 party = Vector3.forward * 640f;
                _part = DayPart.Day;
                _homes["hunter"] = new HabitatSpec(HerdKind.Wolf, 6);
                _homes["prey"] = new HabitatSpec(HerdKind.Deer, 8);
                _herds = Create(new[] { Point("hunter", Vector3.zero), Point("prey", GameSite) });
                _herds.CanHunt = (hunter, prey) => hunter == "hunter";
                _herds.Open(party);
                _part = DayPart.Evening;
                // 띠의 동쪽 끝을 돌았는지, 가장 멀리 간 곳
                bool rounded = false;
                float farthest = 0f;
                for (float time = 0f; time < 200f; time += Beat)
                {
                    _herds.Step(party, Beat);
                    Vector3 at = _herds.DebugPlace("hunter").Value;
                    Assert.That(at.z > 181f && at.z < 219f && at.x < 149f, Is.False, at.ToString());
                    rounded |= at.x > 145f;
                    farthest = Mathf.Max(farthest, at.z);
                }
                Assert.That(rounded, Is.True);
                Assert.That(farthest, Is.GreaterThan(330f));
            }
            finally
            {
                ground.Remove();
            }
        }
        #endregion

        #region Meet - 원점(이나 정한 데)에 사냥하는 무리, 북쪽 400m에 사냥감 무리를 놓고 파티가 사냥감 가까이 섬
        /// <param name="hunter">사냥하는 종</param>
        /// <param name="hunters">그 수</param>
        /// <param name="prey">사냥감 종</param>
        /// <param name="count">그 수</param>
        /// <param name="part">때</param>
        /// <param name="canHunt">잡을 수 있는지</param>
        /// <param name="isWanted">사냥하는 무리가 의뢰 대상인지</param>
        /// <param name="den">사냥하는 무리가 사는 데</param>
        /// <param name="others">더 놓을 자리</param>
        void Meet(HerdKind hunter, int hunters, HerdKind prey, int count, DayPart part, bool canHunt = true, bool isWanted = false, Vector3 den = default, params SpawnPointView[] others)
        {
            _part = part;
            _homes["hunter"] = new HabitatSpec(hunter, hunters);
            _homes["prey"] = new HabitatSpec(prey, count, count >= 9 ? 1 : 0);
            _slain.Clear();
            _killed = 0;
            _herds = Create(new[] { Point("hunter", den), Point("prey", GameSite) }.Concat(others).ToArray());
            _herds.CanHunt = (a, b) => canHunt && a == "hunter" && b == "prey";
            _herds.IsWanted = id => isWanted && id == "hunter";
            _herds.Killed += _ => _killed++;
            _herds.Slain += (victim, killer) => _slain.Add((victim, killer));
            _herds.Open(Watcher);
        }
        #endregion

        #region Of - 그 자리에서 나온 산 것
        /// <param name="id">자리 id</param>
        List<EnemyController> Of(string id) => _bodies.Where(body => body != null && body.SpawnKey == id && body.Unit.IsAlive && _field.PackOf(body).Total > 0).ToList();
        #endregion

        #region Bring - 그 자리에서 나온 것을 다 그 둘레로 옮김
        /// <param name="id">자리 id</param>
        /// <param name="at">옮길 데</param>
        void Bring(string id, Vector3 at)
        {
            List<EnemyController> pack = Of(id);
            for (int i = 0; i < pack.Count; i++) pack[i].transform.position = at + HerdCalculator.Spot(i, 1f, 0f);
        }
        #endregion

        #region Fly - 그 자리에서 나온 나는 종을 다 그 둘레 하늘에 띄움
        /// <param name="id">자리 id</param>
        /// <param name="at">띄울 데 (땅)</param>
        void Fly(string id, Vector3 at)
        {
            List<EnemyController> pack = Of(id);
            for (int i = 0; i < pack.Count; i++) pack[i].Hang(at + Vector3.up * 10f + HerdCalculator.Spot(i, 3f, 0f));
        }
        #endregion

        #region Wait - 파티는 가만히 있고 무리 셈만 그만큼 돌림
        /// <param name="seconds">시간 (초)</param>
        void Wait(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Beat); i > 0; i--) _herds.Step(Watcher, Beat);
        }
        #endregion
    }
}
