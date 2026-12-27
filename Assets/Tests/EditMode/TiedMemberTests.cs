using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>거미굴에 묶인 모험가를 두고 전초기지에 다녀오는 것 확인 (진짜 모험가·거미줄 프리팹으로 봄): 다음에 나가면 그 자리에 그 체력으로 묶여 있고, 자고 일어나면 잃고, 내보내면 후보로 안 돌아오는지</summary>
    public sealed class TiedMemberTests
    {
        /// <summary>시험용 땅을 놓는 높이 (m). 열려 있는 씬의 바닥과 안 겹치게</summary>
        const float GroundHeight = 200f;

        /// <summary>자리를 견줄 때 허용 오차 (m, 길찾기 땅을 나누는 칸 크기쯤)</summary>
        const float Tolerance = 0.3f;

        /// <summary>시험이 놓은 것을 담는 곳</summary>
        GameObject _root;

        /// <summary>깐 길찾기 땅</summary>
        NavMeshDataInstance _ground;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>마법사이자 들어오면 서는 곳</summary>
        FieldUnitController _leader;

        /// <summary>거미굴 (남쪽 20m)</summary>
        DenView _den;

        /// <summary>파티 판 데이터 (모험가 둘)</summary>
        PartyEntry _data;

        /// <summary>지금 현장의 파티 캡슐</summary>
        FieldPartyService _party;

        #region SetUp - 80m 평지에 마법사와 거미굴을 놓고, 모험가 둘과 들어옴
        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Tied Ground");
            Transform floor = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            floor.SetParent(_root.transform);
            floor.position = Vector3.up * (GroundHeight - 0.5f);
            floor.localScale = new Vector3(80f, 1f, 80f);
            Bake();
            _leader = Make("Leader", 0f, 10f).gameObject.AddComponent<FieldUnitController>();
            _leader.Init(100f);
            _den = Make("Den", 0f, -20f).gameObject.AddComponent<DenView>();
            // 인스펙터 칸
            var fields = new SerializedObject(_den);
            fields.FindProperty("_mouth").objectReferenceValue = Make("Mouth", 0f, -10f);
            fields.FindProperty("_point").objectReferenceValue = _den.gameObject.AddComponent<SpawnPointView>();
            SerializedProperty ties = fields.FindProperty("_ties");
            ties.arraySize = 2;
            for (int i = 0; i < 2; i++) ties.GetArrayElementAtIndex(i).objectReferenceValue = Make("Tie", i * 3f, -24f);
            fields.ApplyModifiedPropertiesWithoutUndo();
            _data = new PartyEntry();
            _data.Members.Add(MakeMember());
            _data.Members.Add(MakeMember());
            Enter();
        }
        #endregion

        #region TearDown - 놓은 것과 깐 길찾기 땅을 지움
        [TearDown]
        public void TearDown()
        {
            Leave();
            _ground.Remove();
            Object.DestroyImmediate(_root);
        }
        #endregion

        #region StillTiedWhenTheyComeBack - 묶인 채 두고 나갔다 오면 그 자리에 그 체력으로 묶여 있고 체력을 계속 잃음. 다른 모험가는 마법사 곁에 있음. 파티 자리는 그대로
        [Test]
        public void StillTiedWhenTheyComeBack()
        {
            TieUp(_party.Mercenaries[0], _den.Ties[1].position).SetHpRatio(0.6f);
            Return();
            Assert.That(_data.Members.Count, Is.EqualTo(2));
            // 묶인 모험가와 다른 모험가
            FieldUnitController tied = _party.Mercenaries[0].Unit, other = _party.Mercenaries[1].Unit;
            Assert.That(tied.IsWebbed, Is.True);
            Assert.That(tied.HpRatio, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(FieldService.Distance(tied.transform.position, _den.Ties[1].position), Is.LessThan(Tolerance));
            Assert.That(other.IsWebbed, Is.False);
            Assert.That(FieldService.Distance(other.transform.position, _leader.transform.position), Is.LessThan(4f));
            Assert.That(_data.Tied, Is.Empty);
            tied.Cocoon.DebugStep(6f);
            Assert.That(tied.HpRatio, Is.LessThan(0.6f));
        }
        #endregion

        #region WrappedOutsideEndsUpInTheDen - 굴 밖에서 감긴 채(끌려가던 중) 나가면 가까운 굴에 묶여 있음
        [Test]
        public void WrappedOutsideEndsUpInTheDen()
        {
            TieUp(_party.Mercenaries[1], At(5f, 5f));
            Return();
            Assert.That(_party.Mercenaries[1].Unit.IsWebbed, Is.True);
            Assert.That(FieldService.Distance(_party.Mercenaries[1].transform.position, _den.Ties[0].position), Is.LessThan(Tolerance));
        }
        #endregion

        #region FreedOneComesAlong - 풀려난 모험가는 안 적히고 마법사 곁에서 시작함. 무리가 안 사는 굴(시험용 평지)에 묶인 모험가도 그럼
        /// <param name="inTestGround">시험용 평지의 굴인지</param>
        [TestCase(false)]
        [TestCase(true)]
        public void FreedOneComesAlong(bool inTestGround)
        {
            FieldUnitController unit = TieUp(_party.Mercenaries[0], _den.Ties[0].position);
            if (inTestGround)
            {
                // 인스펙터 칸
                var fields = new SerializedObject(_den);
                fields.FindProperty("_point").objectReferenceValue = null;
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
            else unit.Cocoon.Unwrap();
            Return();
            Assert.That(_party.Mercenaries[0].Unit.IsWebbed, Is.False);
            Assert.That(FieldService.Distance(_party.Mercenaries[0].transform.position, _leader.transform.position), Is.LessThan(4f));
        }
        #endregion

        #region NobodyWaitsForTheTiedOne - 마법사가 죽으면 묶인 모험가는 도망을 못 치니 안 기다림. 나머지가 3초 안 쫓기면 끝
        [Test]
        public void NobodyWaitsForTheTiedOne()
        {
            TieUp(_party.Mercenaries[0], _den.Ties[0].position);
            _party.StartFlee(_leader.transform);
            Assert.That(_party.UpdateFlee(1f), Is.True);
            Assert.That(_party.UpdateFlee(2.5f), Is.False);
            Assert.That(_party.Mercenaries[0].IsSafe, Is.False);
            Assert.That(_party.Mercenaries[1].IsSafe, Is.True);
        }
        #endregion

        #region SleepLosesTheTiedOne - 전초기지에서 자고 일어나면 묶인 모험가만 파티에서 빠지고 후보로도 안 돌아옴
        [Test]
        public void SleepLosesTheTiedOne()
        {
            // 묶인 모험가
            MercenaryEntry tied = _data.Members[0];
            TieUp(_party.Mercenaries[0], _den.Ties[0].position);
            _party.KeepTied();
            var recruit = new RecruitService(_data);
            Assert.That(recruit.Tied, Is.EqualTo(new[] { tied }));
            Assert.That(recruit.MemberCount, Is.EqualTo(2));
            Assert.That(recruit.LoseTied(), Is.EqualTo(new[] { tied }));
            Assert.That(recruit.Members, Has.Length.EqualTo(1).And.Not.Contains(tied));
            Assert.That(recruit.Candidates, Is.Empty);
            Assert.That(recruit.Tied, Is.Empty);
            Assert.That(recruit.LoseTied(), Is.Empty);
        }
        #endregion

        #region DismissedTiedOneIsGone - 묶인 모험가를 내보내면 후보로 안 돌아옴 (다시 영입해서 구할 수 없음). 다른 모험가는 돌아옴
        [Test]
        public void DismissedTiedOneIsGone()
        {
            // 묶인 모험가와 다른 모험가
            MercenaryEntry tied = _data.Members[0], other = _data.Members[1];
            TieUp(_party.Mercenaries[0], _den.Ties[0].position);
            _party.KeepTied();
            var recruit = new RecruitService(_data);
            Assert.That(recruit.Dismiss(tied), Is.True);
            Assert.That(recruit.Tied, Is.Empty);
            Assert.That(recruit.Candidates, Is.Empty);
            Assert.That(recruit.Dismiss(other), Is.True);
            Assert.That(recruit.Candidates, Is.EqualTo(new[] { other }));
        }
        #endregion

        #region Enter - 현장에 들어옴: 파티를 마법사 곁에 놓고, 두고 온 모험가를 다시 묶음
        void Enter()
        {
            _field = new FieldService(_leader);
            _field.RegisterDen(_den);
            _party = new FieldPartyService(_data, AssetDatabase.LoadAssetAtPath<MercenaryController>("Assets/Prefabs/World/Mercenary.prefab"), Cocoon(), _field, _leader.transform);
            _party.Spawn(_leader.transform);
            _party.RestoreTied();
        }
        #endregion

        #region Leave - 현장이 내려감: 놓은 모험가를 지움
        void Leave()
        {
            foreach (MercenaryController merc in _party.Mercenaries) Object.DestroyImmediate(merc.gameObject);
        }
        #endregion

        #region Return - 전초기지에 다녀옴 (안 자고)
        void Return()
        {
            _party.KeepTied();
            Leave();
            Enter();
        }
        #endregion

        #region TieUp - 모험가를 그 자리에 거미줄로 묶음. 그 몸
        /// <param name="merc">모험가</param>
        /// <param name="at">자리</param>
        FieldUnitController TieUp(MercenaryController merc, Vector3 at)
        {
            merc.WarpTo(at);
            merc.Unit.Wrap(Cocoon(), _field);
            merc.Unit.Cocoon.Tie();
            return merc.Unit;
        }
        #endregion

        #region Cocoon - 몸에 감을 거미줄 프리팹
        static CocoonController Cocoon() => AssetDatabase.LoadAssetAtPath<CocoonController>("Assets/Prefabs/World/Cocoon.prefab");
        #endregion

        #region MakeMember - 시험용 모험가 (이름은 안 쓰니 빈 것. 시험 쪽에서는 다국어 형식을 바로 못 만듦)
        static MercenaryEntry MakeMember()
        {
            ConstructorInfo make = typeof(MercenaryEntry).GetConstructors()[0];
            object name = Activator.CreateInstance(make.GetParameters()[0].ParameterType);
            return (MercenaryEntry)make.Invoke(new[] { name, AssetDatabase.LoadAssetAtPath<JobSO>("Assets/Data/Jobs/Duelist.asset"), 1 });
        }
        #endregion

        #region At - 시험용 땅의 자리
        /// <param name="x">x</param>
        /// <param name="z">z</param>
        static Vector3 At(float x, float z) => new(x, GroundHeight, z);
        #endregion

        #region Make - 시험 끝에 지울 자리
        /// <param name="name">이름</param>
        /// <param name="x">x</param>
        /// <param name="z">z</param>
        Transform Make(string name, float x, float z)
        {
            Transform made = new GameObject(name).transform;
            made.SetParent(_root.transform);
            made.position = At(x, z);
            return made;
        }
        #endregion

        #region Bake - 놓은 땅으로 길찾기 땅을 만들어 깜
        void Bake()
        {
            Physics.SyncTransforms();
            // 놓은 상자
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(_root.transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            // 만들 범위
            var bounds = new Bounds(Vector3.up * GroundHeight, new Vector3(90f, 40f, 90f));
            _ground = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources, bounds, Vector3.zero, Quaternion.identity));
        }
        #endregion
    }
}
