using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>입력 액션 파일 확인: 방향키는 이동이 아니라 시점 회전에 있고, UI 이동에는 그대로 있음</summary>
    public sealed class InputActionsTests
    {
        /// <summary>입력 액션 파일 (프로젝트 폴더에서 본 경로)</summary>
        const string FilePath = "Assets/InputSystem_Actions.inputactions";

        /// <summary>방향키 경로에만 있는 글자</summary>
        const string ArrowMark = "Arrow";

        #region ArrowKeysTurnTheView - 액션마다 묶인 방향키 (방향=키 차례대로, 없으면 빈 글자)
        /// <param name="map">입력 묶음</param>
        /// <param name="action">액션</param>
        /// <param name="expected">묶인 방향키</param>
        [TestCase("Player", "Move", "")]
        [TestCase("Player", "Look", "")]
        [TestCase("Player", "LookKeys", "up=<Keyboard>/upArrow down=<Keyboard>/downArrow left=<Keyboard>/leftArrow right=<Keyboard>/rightArrow")]
        [TestCase("UI", "Navigate", "up=<Keyboard>/upArrow down=<Keyboard>/downArrow left=<Keyboard>/leftArrow right=<Keyboard>/rightArrow")]
        public void ArrowKeysTurnTheView(string map, string action, string expected)
        {
            // 그 묶음 (파일의 JSON 그대로 읽음)
            InputMapData data = JsonUtility.FromJson<InputFileData>(File.ReadAllText(FilePath)).maps.Single(m => m.name == map);
            Assert.That(data.actions.Count(a => a.name == action), Is.EqualTo(1));
            // 그 액션에 묶인 방향키
            var arrows = data.bindings.Where(b => b.action == action && b.path.Contains(ArrowMark, StringComparison.Ordinal)).Select(b => $"{b.name}={b.path}");
            Assert.That(string.Join(" ", arrows), Is.EqualTo(expected));
        }
        #endregion

        /// <summary>입력 액션 파일에서 볼 값 (이름은 파일의 JSON 필드 이름)</summary>
        [Serializable]
        sealed class InputFileData
        {
            /// <summary>입력 묶음 목록</summary>
            public InputMapData[] maps;
        }

        /// <summary>입력 묶음</summary>
        [Serializable]
        sealed class InputMapData
        {
            /// <summary>묶음 이름</summary>
            public string name;

            /// <summary>액션 목록</summary>
            public InputActionData[] actions;

            /// <summary>키 연결 목록</summary>
            public InputBindingData[] bindings;
        }

        /// <summary>액션</summary>
        [Serializable]
        sealed class InputActionData
        {
            /// <summary>액션 이름</summary>
            public string name;
        }

        /// <summary>키 연결</summary>
        [Serializable]
        sealed class InputBindingData
        {
            /// <summary>연결 이름 (방향 묶음이면 방향)</summary>
            public string name;

            /// <summary>키 경로</summary>
            public string path;

            /// <summary>액션 이름</summary>
            public string action;
        }
    }
}
