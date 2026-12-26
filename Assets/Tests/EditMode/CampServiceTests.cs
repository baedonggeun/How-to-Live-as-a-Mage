using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>무리의 건물 확인: 누가 살면 단계만큼 서고, 부수면 불탄 모습이 되고, 파티가 보고 있거나 가까이 있으면 안 바뀌는지</summary>
    public sealed class CampServiceTests
    {
        /// <summary>한 프레임으로 치는 시간 (초). 맞추는 간격보다 김</summary>
        const float Frame = 1f;

        /// <summary>자리의 지금 모습</summary>
        HabitatSpec _home;

        /// <summary>1단계와 2단계 묶음, 불탄 묶음, 모닥불 (0단계에 새로 서는 것은 없음)</summary>
        GameObject _palisade, _tower, _ruin, _hearth;

        /// <summary>파티의 눈</summary>
        Transform _eye;

        /// <summary>건물 캡슐</summary>
        CampService _camps;

        /// <summary>시험이 만든 것</summary>
        readonly List<GameObject> _made = new();

        #region SetUp - 원점에 건물 하나, 파티는 남쪽 300m에서 건물을 봄
        [SetUp]
        public void SetUp()
        {
            _home = new HabitatSpec(HerdKind.Goblin, 0);
            GameObject root = Make("Camp");
            (_palisade, _tower, _ruin, _hearth) = (Make("Palisade"), Make("Tower"), Make("Ruin"), Make("Hearth"));
            var camp = root.AddComponent<CampView>();
            // 인스펙터 칸
            var fields = new SerializedObject(camp);
            fields.FindProperty("_point").objectReferenceValue = root.AddComponent<SpawnPointView>();
            SerializedProperty stages = fields.FindProperty("_stages");
            stages.arraySize = 3;
            stages.GetArrayElementAtIndex(1).objectReferenceValue = _palisade;
            stages.GetArrayElementAtIndex(2).objectReferenceValue = _tower;
            fields.FindProperty("_ruin").objectReferenceValue = _ruin;
            fields.FindProperty("_hearth").objectReferenceValue = _hearth;
            fields.ApplyModifiedPropertiesWithoutUndo();
            _eye = Make("Eye").transform;
            _eye.position = Vector3.back * 300f;
            _camps = new CampService(new[] { camp }, _ => _home);
            _camps.Open(_eye.position);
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

        #region StandsAsTheHerdGrows - 아무도 산 적이 없으면 아무것도 없고, 단계가 오를수록 더 서고, 비면 없어지고, 불탄 자리면 불탄 것만 남음
        [Test]
        public void StandsAsTheHerdGrows()
        {
            Assert.That(Shown(), Is.EqualTo("----"));
            Assert.That(Look(new HabitatSpec(HerdKind.Goblin, 8)), Is.EqualTo("---불"));
            Assert.That(Look(new HabitatSpec(HerdKind.Goblin, 12, 1)), Is.EqualTo("목--불"));
            Assert.That(Look(new HabitatSpec(HerdKind.Goblin, 30, 3, true)), Is.EqualTo("목망-불"));
            Assert.That(Look(new HabitatSpec(HerdKind.Goblin, 0, 0, false, true)), Is.EqualTo("--탄불"));
            Assert.That(Look(new HabitatSpec(HerdKind.Goblin, 5, 0)), Is.EqualTo("---불"));
        }
        #endregion

        #region ChangesOnlyBehindTheirBacks - 보고 있으면 안 바뀌고, 등지면 바뀌고, 등져도 가까우면 안 바뀌고, 한 번에 멀리 옮겨지면 보고 있어도 바뀜
        [Test]
        public void ChangesOnlyBehindTheirBacks()
        {
            _home = new HabitatSpec(HerdKind.Goblin, 12, 1);
            _camps.Step(_eye, Frame);
            Assert.That(Shown(), Is.EqualTo("----"));
            _eye.forward = Vector3.back;
            _camps.Step(_eye, Frame);
            Assert.That(Shown(), Is.EqualTo("목--불"));
            for (int i = 0; i < 11; i++)
            {
                _eye.position += Vector3.forward * 20f;
                _camps.Step(_eye, Frame);
            }
            _home = new HabitatSpec(HerdKind.Goblin, 20, 2, true);
            _camps.Step(_eye, Frame);
            Assert.That(Shown(), Is.EqualTo("목--불"));
            _eye.SetPositionAndRotation(Vector3.back * 40f, Quaternion.identity);
            _camps.Step(_eye, Frame);
            Assert.That(Shown(), Is.EqualTo("목망-불"));
        }
        #endregion

        #region Look - 자리가 그 모습일 때 (다 바꾼 뒤) 보이는 것
        /// <param name="home">자리의 모습</param>
        string Look(HabitatSpec home)
        {
            _home = home;
            _camps.Open(_eye.position);
            return Shown();
        }
        #endregion

        #region Shown - 보이는 것 (목책, 망루, 불탄 것, 모닥불 차례. 안 보이면 '-')
        string Shown() => string.Concat(_palisade.activeSelf ? "목" : "-", _tower.activeSelf ? "망" : "-", _ruin.activeSelf ? "탄" : "-", _hearth.activeSelf ? "불" : "-");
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
