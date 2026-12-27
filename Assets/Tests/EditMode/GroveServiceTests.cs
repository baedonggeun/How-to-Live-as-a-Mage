using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>드라이어드 숲의 나무가 다시 서는지 확인 (시험용 평지에 놓인 그 숲으로): 탄 나무는 하루가 지나고, 싸움이 끝나고, 파티가 멀리서 등지고 있어야 다시 섬</summary>
    public sealed class GroveServiceTests
    {
        /// <summary>한 프레임으로 치는 시간 (초). 보는 간격보다 김</summary>
        const float Frame = 1f;

        /// <summary>숲 (가운데가 원점)</summary>
        GroveController _grove;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>숲 캡슐</summary>
        GroveService _groves;

        /// <summary>파티의 눈</summary>
        Transform _eye;

        /// <summary>시험이 만든 것</summary>
        readonly List<GameObject> _made = new();

        #region SetUp - 원점에 숲, 파티는 남쪽 200m에서 숲을 등지고 섬
        [SetUp]
        public void SetUp()
        {
            var person = Make("Person").AddComponent<FieldUnitController>();
            person.Init(1f);
            _field = new FieldService(person);
            GameObject grove = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/TestGround.prefab").transform.Find("Grove").gameObject, Vector3.zero, Quaternion.identity);
            _made.Add(grove);
            _grove = grove.GetComponent<GroveController>();
            _groves = new GroveService(new[] { _grove }, _field);
            _eye = Make("Eye").transform;
            _eye.SetPositionAndRotation(Vector3.back * 200f, Quaternion.LookRotation(Vector3.back));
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

        #region TreesShadeTheSky - 숲의 나무가 현장 규칙에 이어져서 그 밑에는 하늘에서 못 내려오고, 탄 나무 밑은 트임
        [Test]
        public void TreesShadeTheSky()
        {
            // 나무 하나
            GroveTreeController tree = _grove.Trees.Single(tree => tree.name == "Edge 1");
            Assert.That(_field.IsUnderTree(tree.transform.position), Is.True);
            tree.Burn();
            Assert.That(_field.IsUnderTree(tree.transform.position), Is.False);
        }
        #endregion

        #region StandsAgainTheNextDay - 탄 나무는 하루가 지난 다음, 파티가 멀리서 등지고 있을 때 다시 섬
        [Test]
        public void StandsAgainTheNextDay()
        {
            BurnAndCalm();
            _groves.Step(_eye, Frame);
            Assert.That(_grove.IsDamaged, Is.True);
            _groves.PassDay();
            _eye.forward = Vector3.forward;
            _groves.Step(_eye, Frame);
            Assert.That(_grove.IsDamaged, Is.True, "보고 있음");
            _eye.SetPositionAndRotation(Vector3.back * 60f, Quaternion.LookRotation(Vector3.back));
            _groves.Step(_eye, Frame);
            Assert.That(_grove.IsDamaged, Is.True, "가까움");
            _eye.position = Vector3.back * 200f;
            _groves.Step(_eye, Frame);
            Assert.That(_grove.IsDamaged, Is.False);
        }
        #endregion

        #region WaitsForTheFightToEnd - 싸우는 동안에는 하루가 지나도 안 서고, 끝나면 섬
        [Test]
        public void WaitsForTheFightToEnd()
        {
            _grove.Trees[0].Burn();
            _groves.PassDay();
            Assert.That(_grove.IsHarmed, Is.True);
            _groves.Step(_eye, Frame);
            Assert.That(_grove.IsDamaged, Is.True);
            _grove.DebugStep(Frame);
            Assert.That(_grove.IsHarmed, Is.False);
            _groves.Step(_eye, Frame);
            Assert.That(_grove.IsDamaged, Is.False);
        }
        #endregion

        #region BurnAndCalm - 나무 하나를 태우고 싸움을 끝냄 (지키는 몬스터가 없어서 바로 끝남)
        void BurnAndCalm()
        {
            _grove.Trees[0].Burn();
            _grove.DebugStep(Frame);
            Assert.That(_grove.IsHarmed, Is.False);
        }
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
