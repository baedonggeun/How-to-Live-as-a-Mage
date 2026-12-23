using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace PaulowniaSky.LocalizationKit.Tests
{
    /// <summary>LocalizationSetupDirector가 미리 읽을 언어를 넓히기만 하는지 테스트. 메모리에만 있는 설정을 써서 프로젝트 파일은 안 바뀜</summary>
    public class LocalizationSetupDirectorTests
    {
        /// <summary>테스트할 Localization 설정 (에셋으로 저장 안 함)</summary>
        LocalizationSettings m_Settings;

        #region SetUp - 메모리에만 있는 설정 만들기
        [SetUp]
        public void SetUp()
        {
            // 프로젝트의 진짜 설정을 먼저 전역 인스턴스로 잡아 둠 (비어 있으면 아래에서 만드는 설정이 그 자리를 차지함)
            Assert.IsNotNull(LocalizationSettings.Instance);
            m_Settings = ScriptableObject.CreateInstance<LocalizationSettings>();
        }
        #endregion

        #region TearDown - 만든 오브젝트 지우기
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Settings);
        }
        #endregion

        #region EnsurePreloadBehavior_Default_WidensOnce - 기본값(고른 언어만)이면 폴백까지 넓히고, 다시 돌리면 바뀐 것 없음
        [Test]
        public void EnsurePreloadBehavior_Default_WidensOnce()
        {
            // 첫 번째 실행 기록
            var first = new StringBuilder();
            // 두 번째 실행 기록
            var second = new StringBuilder();

            LocalizationSetupDirector.EnsurePreloadBehavior(m_Settings, first);
            LocalizationSetupDirector.EnsurePreloadBehavior(m_Settings, second);

            Assert.AreEqual(PreloadBehavior.PreloadSelectedLocaleAndFallbacks, GetPreloadBehavior());
            Assert.Greater(first.Length, 0);
            Assert.AreEqual(0, second.Length);
        }
        #endregion

        #region EnsurePreloadBehavior_AllLocales_StaysAsIs - 이미 모든 언어면 좁히지 않음
        [Test]
        public void EnsurePreloadBehavior_AllLocales_StaysAsIs()
        {
            // 설정 편집용
            var serialized = new SerializedObject(m_Settings);
            serialized.FindProperty("m_PreloadBehavior").intValue = (int)PreloadBehavior.PreloadAllLocales;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // 실행 기록
            var log = new StringBuilder();

            LocalizationSetupDirector.EnsurePreloadBehavior(m_Settings, log);

            Assert.AreEqual(PreloadBehavior.PreloadAllLocales, GetPreloadBehavior());
            Assert.AreEqual(0, log.Length);
        }
        #endregion

        #region GetPreloadBehavior - 테스트할 설정에 들어 있는 미리 읽을 언어 범위 (정적 속성은 프로젝트의 진짜 설정을 봄)
        PreloadBehavior GetPreloadBehavior()
        {
            return (PreloadBehavior)new SerializedObject(m_Settings).FindProperty("m_PreloadBehavior").intValue;
        }
        #endregion
    }
}
