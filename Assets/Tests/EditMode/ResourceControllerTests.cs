using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>자원 군락 확인: 차원문에 딸린 군락은 이 판에 열린 후보의 것만 보이는지, 해가 지고 뜨면 모습이 바뀌는지, 섬에 놓인 묶음에 스물여덟 종류가 다 들어 있는지</summary>
    public sealed class ResourceControllerTests
    {
        /// <summary>섬의 자원을 다 담은 묶음 프리팹</summary>
        const string Bundle = "Assets/Scenes/Island/ResourceSites.prefab";

        /// <summary>도면의 자원 자리, 그 가운데 차원문에 딸린 자리, 한 판에 보이는 자리</summary>
        const int AllSites = 134, PortalSites = 18, ShownSites = 122;

        /// <summary>밤 불빛에 이미 있어서 자리만 적은 종류</summary>
        const string Glowing = "빛버섯";

        /// <summary>한 프레임 (유니티가 부르는 메서드라 이름으로 찾아 부름)</summary>
        static readonly MethodInfo Step = typeof(ResourceController).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>차원문마다 열린 후보</summary>
        readonly Dictionary<string, int> _opened = new();

        /// <summary>시험이 만든 것</summary>
        readonly List<GameObject> _made = new();

        /// <summary>해가 떠 있는지</summary>
        bool _isSunUp;

        #region SetUp - 낮
        [SetUp]
        public void SetUp()
        {
            _isSunUp = true;
            _opened.Clear();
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

        #region ShowsOnlyTheOpenedCandidate - 차원문에 안 딸린 것은 늘 보이고, 딸린 것은 열린 후보의 것만 보임. 다음 판에 다른 후보가 열리면 바뀜
        [Test]
        public void ShowsOnlyTheOpenedCandidate()
        {
            ResourceController bundle = Make(("", 0), ("volcano", 0), ("volcano", 1), ("volcano", 2), ("sky_island", 1));
            _opened["volcano"] = 1;
            _opened["sky_island"] = 0;
            Assert.That(Shown(bundle), Is.EqualTo("O-O--"));
            _opened["volcano"] = 2;
            _opened["sky_island"] = 1;
            Assert.That(Shown(bundle), Is.EqualTo("O--OO"));
        }
        #endregion

        #region ChangesLookWhenTheSunSetsAndRises - 낮 묶음과 밤 묶음이 해를 따라 바뀜. 한쪽만 있는 것도 됨
        [Test]
        public void ChangesLookWhenTheSunSetsAndRises()
        {
            ResourceController bundle = Make(("", 0));
            Transform site = bundle.transform.GetChild(0);
            GameObject bud = Child(site, "Bud"), bloom = Child(site, "Bloom"), steam = Child(site, "Steam");
            Fill(site.GetComponent<ResourceView>(), "_looks", Look(site, bud, bloom), Look(site, steam, null));
            bundle.Init(_ => 0, () => _isSunUp);
            Assert.That((bud.activeSelf, bloom.activeSelf, steam.activeSelf), Is.EqualTo((true, false, true)));
            _isSunUp = false;
            Step.Invoke(bundle, null);
            Assert.That((bud.activeSelf, bloom.activeSelf, steam.activeSelf), Is.EqualTo((false, true, false)));
            _isSunUp = true;
            Step.Invoke(bundle, null);
            Assert.That((bud.activeSelf, bloom.activeSelf, steam.activeSelf), Is.EqualTo((true, false, true)));
        }
        #endregion

        #region IslandShowsTheOpenedSites - 섬의 묶음: 어느 후보가 열려도 한 판에 122곳이고, 차원문에 딸린 것은 열린 후보의 것뿐
        /// <param name="cave">수정 동굴의 열린 후보</param>
        /// <param name="volcano">화산의 열린 후보</param>
        /// <param name="sky">하늘섬의 열린 후보</param>
        /// <param name="temple">가라앉은 신전의 열린 후보</param>
        [TestCase(0, 0, 0, 0)]
        [TestCase(1, 1, 1, 1)]
        [TestCase(2, 2, 2, 2)]
        [TestCase(2, 0, 1, 2)]
        public void IslandShowsTheOpenedSites(int cave, int volcano, int sky, int temple)
        {
            (_opened["crystal_cave"], _opened["volcano"], _opened["sky_island"], _opened["sunken_temple"]) = (cave, volcano, sky, temple);
            ResourceController bundle = Island();
            bundle.Init(id => _opened[id], () => _isSunUp);
            ResourceView[] sites = bundle.GetComponentsInChildren<ResourceView>(true), shown = sites.Where(site => site.gameObject.activeSelf).ToArray();
            Assert.That(sites.Length, Is.EqualTo(AllSites));
            Assert.That(sites.Count(site => site.Portal.Length > 0), Is.EqualTo(PortalSites));
            Assert.That(shown.Length, Is.EqualTo(ShownSites));
            Assert.That(shown.Where(site => site.Portal.Length > 0).All(site => site.Candidate == _opened[site.Portal]), Is.True);
        }
        #endregion

        #region IslandHasEveryKind - 섬의 묶음: 스물여덟 종류가 다 있고, 밤 불빛에 있는 빛버섯 말고는 군락마다 그릴 모양이 있음
        [Test]
        public void IslandHasEveryKind()
        {
            ResourceView[] sites = Island().GetComponentsInChildren<ResourceView>(true);
            Assert.That(sites.Select(site => site.Kind).Distinct().Count(), Is.EqualTo(28));
            Assert.That(sites.Where(site => site.Kind != Glowing && site.GetComponentsInChildren<MeshFilter>(true).Count(mesh => mesh.sharedMesh != null) == 0).Select(site => site.name), Is.Empty);
        }
        #endregion

        #region Island - 섬의 묶음을 하나 꺼냄
        ResourceController Island()
        {
            GameObject bundle = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Bundle));
            _made.Add(bundle);
            return bundle.GetComponent<ResourceController>();
        }
        #endregion

        #region Make - 군락을 담은 묶음
        /// <param name="sites">군락마다 딸린 차원문과 몇째 후보인지</param>
        ResourceController Make(params (string portal, int candidate)[] sites)
        {
            var root = new GameObject("ResourceSites");
            _made.Add(root);
            var bundle = root.AddComponent<ResourceController>();
            Fill(bundle, "_sites", sites.Select((site, i) =>
            {
                var view = Child(root.transform, $"Site_{i}").AddComponent<ResourceView>();
                var fields = new SerializedObject(view);
                // 바뀐 칸이 하나는 있어야 유니티가 빈 목록 칸까지 채움
                fields.FindProperty("_kind").stringValue = "톱풀";
                fields.FindProperty("_portal").stringValue = site.portal;
                fields.FindProperty("_candidate").intValue = site.candidate;
                fields.ApplyModifiedPropertiesWithoutUndo();
                return (Object)view;
            }).ToArray());
            return bundle;
        }
        #endregion

        #region Look - 낮과 밤에 모습이 다른 것 하나
        /// <param name="site">담을 군락</param>
        /// <param name="day">낮 묶음</param>
        /// <param name="night">밤 묶음</param>
        static ResourceLookView Look(Transform site, GameObject day, GameObject night)
        {
            var look = Child(site, "Look").AddComponent<ResourceLookView>();
            var fields = new SerializedObject(look);
            fields.FindProperty("_day").objectReferenceValue = day;
            fields.FindProperty("_night").objectReferenceValue = night;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return look;
        }
        #endregion

        #region Fill - 인스펙터 목록 칸을 채움
        /// <param name="target">컴포넌트</param>
        /// <param name="field">칸 이름</param>
        /// <param name="items">넣을 것</param>
        static void Fill(Object target, string field, params Object[] items)
        {
            var fields = new SerializedObject(target);
            SerializedProperty list = fields.FindProperty(field);
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion

        #region Child - 자식 하나
        /// <param name="parent">부모</param>
        /// <param name="name">이름</param>
        static GameObject Child(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }
        #endregion

        #region Shown - 지금 열린 후보로 현장에 들어왔을 때 보이는 군락 (O 보임, - 안 보임)
        /// <param name="bundle">묶음</param>
        string Shown(ResourceController bundle)
        {
            bundle.Init(id => _opened[id], () => _isSunUp);
            return string.Concat(bundle.transform.Cast<Transform>().Select(site => site.gameObject.activeSelf ? "O" : "-"));
        }
        #endregion
    }
}
