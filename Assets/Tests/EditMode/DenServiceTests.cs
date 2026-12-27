using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>거미굴의 거미줄 확인: 친 만큼 안에서 바깥 차례로 보이고, 파티가 가까우면 안 바뀌고, 비가 오면 바깥 것이 끊겼다가 밤에 다시 쳐지고, 탄 것도 밤에 다시 쳐지는지</summary>
    public sealed class DenServiceTests
    {
        /// <summary>한 프레임으로 치는 시간 (초). 맞추는 간격보다 김</summary>
        const float Frame = 1f;

        /// <summary>거미줄 수</summary>
        const int WebCount = 10;

        /// <summary>파티가 선 곳: 굴에서 멀거나 가까움</summary>
        static readonly Vector3 Far = Vector3.back * 300f;
        static readonly Vector3 Near = Vector3.back * 60f;

        /// <summary>거미줄 (안에서 바깥 차례)</summary>
        WebController[] _webs;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>거미굴 캡슐</summary>
        DenService _dens;

        /// <summary>자리의 지금 모습</summary>
        HabitatSpec _home;

        /// <summary>비가 오는지</summary>
        bool _raining;

        /// <summary>지금 때</summary>
        DayPart _part;

        /// <summary>시험이 만든 것</summary>
        readonly List<GameObject> _made = new();

        #region SetUp - 원점에 거미 셋이 사는 굴 하나와 거미줄 열
        [SetUp]
        public void SetUp()
        {
            (_raining, _part) = (false, DayPart.Day);
            _home = Home(3, 1f);
            var person = Make("Person").AddComponent<FieldUnitController>();
            person.Init(1f);
            _field = new FieldService(person);
            GameObject root = Make("Den");
            _webs = Enumerable.Range(0, WebCount).Select(i => Make("Web " + i).AddComponent<WebController>()).ToArray();
            for (int i = 0; i < WebCount; i++)
            {
                _webs[i].transform.position = Vector3.right * (10f * i);
                _webs[i].gameObject.SetActive(false);
            }
            var den = root.AddComponent<DenView>();
            // 인스펙터 칸
            var fields = new SerializedObject(den);
            fields.FindProperty("_point").objectReferenceValue = root.AddComponent<SpawnPointView>();
            SerializedProperty webs = fields.FindProperty("_webs");
            webs.arraySize = WebCount;
            for (int i = 0; i < WebCount; i++) webs.GetArrayElementAtIndex(i).objectReferenceValue = _webs[i];
            fields.ApplyModifiedPropertiesWithoutUndo();
            _dens = new DenService(new[] { den }, _field, _ => _home, () => _raining, () => _part);
        }
        #endregion

        #region TearDown - 만든 것을 지움
        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }
        #endregion

        #region SpreadsFromTheInside - 친 만큼 안쪽 것부터 보이고, 줄면 바깥 것부터 없어짐
        /// <param name="web">거미줄을 친 만큼 (0~1)</param>
        /// <param name="shown">보이는 수</param>
        [TestCase(0f, 0)]
        [TestCase(0.2f, 2)]
        [TestCase(0.65f, 6)]
        [TestCase(1f, 10)]
        public void SpreadsFromTheInside(float web, int shown)
        {
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(10));
            _home = Home(3, web);
            _dens.Step(Far, Frame);
            Assert.That(_webs.TakeWhile(one => one.IsWoven).Count(), Is.EqualTo(shown));
            Assert.That(Shown(), Is.EqualTo(shown));
        }
        #endregion

        #region NothingChangesBeforeTheirEyes - 파티가 가까우면 늘지도 줄지도 않고, 멀어지면 바뀜
        [Test]
        public void NothingChangesBeforeTheirEyes()
        {
            _dens.Step(Near, Frame);
            Assert.That(Shown(), Is.Zero);
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(10));
            _home = Home(0, 0f);
            _dens.Step(Near, Frame);
            Assert.That(Shown(), Is.EqualTo(10));
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.Zero);
        }
        #endregion

        #region RainCutsAndNightWeaves - 비 오는 낮에는 안쪽 0.4만 남고, 밤이 되면 비가 와도 다시 다 쳐짐. 거미가 없으면 밤에도 끊긴 채. 이미 적게 친 굴은 그대로
        [Test]
        public void RainCutsAndNightWeaves()
        {
            _raining = true;
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(4));
            _part = DayPart.Evening;
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(4));
            _part = DayPart.Night;
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(10));
            _part = DayPart.Dawn;
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(10));
            _home = Home(0, 1f);
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(4));
            (_home, _part) = (Home(3, 0.2f), DayPart.Day);
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(2));
        }
        #endregion

        #region BurntOneComesBackAtNight - 탄 거미줄은 그날 낮에는 안 돌아오고, 밤이 되면 돌아옴. 거미가 없는 굴이면 안 돌아옴
        /// <param name="spiders">사는 거미 수</param>
        /// <param name="back">밤에 돌아오는지</param>
        [TestCase(3, true)]
        [TestCase(0, false)]
        public void BurntOneComesBackAtNight(int spiders, bool back)
        {
            _home = Home(spiders, 1f);
            _dens.Step(Far, Frame);
            _field.ReportSpellLanded(_webs[3].transform.position, SpellElement.Fire);
            Assert.That(_webs[3].IsWoven, Is.False);
            _dens.Step(Far, Frame);
            _part = DayPart.Evening;
            _dens.Step(Far, Frame);
            Assert.That(Shown(), Is.EqualTo(9));
            _part = DayPart.Night;
            _dens.Step(Far, Frame);
            Assert.That(_webs[3].IsWoven, Is.EqualTo(back));
            // 밤에 태운 것은 그날 밤에는 안 돌아옴
            _webs[5].Burn();
            _dens.Step(Far, Frame);
            Assert.That(_webs[5].IsWoven, Is.False);
        }
        #endregion

        #region Home - 거미굴의 지금 모습
        /// <param name="count">사는 거미 수</param>
        /// <param name="web">거미줄을 친 만큼 (0~1)</param>
        static HabitatSpec Home(int count, float web) => new(HerdKind.Spider, count, web: web);
        #endregion

        #region Shown - 쳐진 거미줄 수
        int Shown() => _webs.Count(web => web.IsWoven);
        #endregion

        #region Make - 시험 끝에 지울 오브젝트
        /// <param name="name">이름</param>
        GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }
        #endregion
    }
}
