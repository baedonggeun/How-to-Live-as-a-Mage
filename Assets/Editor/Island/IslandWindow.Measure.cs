using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>섬 만들기 창 - 재 보기: 고른 장과 둘레만 새 씬에 깔아 파일 크기·까는 시간·여는 시간·길찾기 굽는 시간을 잼. 프레임은 이 씬을 Play해서 Game 창만 크게 띄우고 Stats로 봄 (Scene 창이 같이 보이면 그것까지 그려서 느려짐)</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>한 장 재 보기 에셋을 두는 곳 (git에 안 올림. 다 재면 폴더째 지움)</summary>
        const string TestRoot = "Assets/Scenes/IslandTest";

        /// <summary>재 보는 씬</summary>
        const string TestScene = TestRoot + "/IslandTest.unity";

        /// <summary>카메라를 세우는 자리: 장의 남서쪽 귀에서 안쪽으로 (m)</summary>
        const float EyeInset = 60f;

        /// <summary>플레이어 눈높이 (m)</summary>
        const float EyeHeight = 1.65f;

        /// <summary>카메라가 보는 거리 (m, 섬 끝까지)</summary>
        const float EyeFar = 10000f;

        /// <summary>재 볼 장 (기본값: 나무가 가장 빽빽한 장, 9,489그루)</summary>
        Vector2Int _testTile = new(6, 2);

        /// <summary>둘레 몇 장까지 같이 깔지 (0 = 한 장, 1 = 아홉 장)</summary>
        int _testRing;

        #region DrawMeasure - 재 보기 칸과 버튼
        void DrawMeasure()
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || _bake != null))
            {
                _testTile = EditorGUILayout.Vector2IntField("재 볼 장 (동쪽, 북쪽 번호)", _testTile);
                _testRing = EditorGUILayout.IntSlider("둘레 장", _testRing, 0, 2);
                if (GUILayout.Button("한 장 재 보기 (새 씬)"))
                    Run("재 보기", MeasureTiles);
                if (GUILayout.Button("재 본 것 치우기"))
                    Run("치우기", ClearTest);
            }

            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || Terrain.activeTerrain == null))
                if (GUILayout.Button("나무 충돌 재기 (Play 중)"))
                    MeasureTrunks();
        }
        #endregion

        #region MeasureTiles - 고른 장을 깔고 저장한 뒤 다시 열어 보고, 길찾기를 굽기 시작
        void MeasureTiles()
        {
            if (!Plan.tiles.Any(t => t.x == _testTile.x && t.z == _testTile.y))
                throw new InvalidOperationException($"{_testTile.x}_{_testTile.y} 장은 바다뿐이라 없음");

            // 재 보는 씬
            Scene scene = BlankScene();
            EnsureFolder(TestRoot);
            // 깔 장
            TileEntry[] tiles = Plan.tiles.Where(t => Mathf.Abs(t.x - _testTile.x) <= _testRing && Mathf.Abs(t.z - _testTile.y) <= _testRing).ToArray();
            LayTiles(tiles, TestRoot);
            // 재 보는 장의 남서쪽 귀에서 안쪽을 봄 (장 하나가 다 앞에 들어와 나무가 가장 많이 보임)
            PlaceEye(Plan.originX + _testTile.x * Plan.tile + EyeInset, Plan.originZ + _testTile.y * Plan.tile + EyeInset, 45f);

            // 다시 여는 시간 (쥐고 있던 에셋을 내린 뒤)
            EditorSceneManager.SaveScene(scene, TestScene);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorUtility.UnloadUnusedAssetsImmediate();
            // 걸린 시간
            var watch = System.Diagnostics.Stopwatch.StartNew();
            EditorSceneManager.OpenScene(TestScene);
            Note($"다시 열기 {watch.Elapsed.TotalSeconds:0.00}초");
            BakePath(tiles, TestRoot);
        }
        #endregion

        #region PlaceEye - 게임과 같은 카메라를 땅 위 눈높이에 세움
        /// <param name="x">동쪽 (m)</param>
        /// <param name="z">북쪽 (m)</param>
        /// <param name="turn">보는 쪽 (북쪽에서 시계 방향으로 잰 도)</param>
        void PlaceEye(float x, float z, float turn)
        {
            // 서 있을 지형 장
            Vector2Int tile = TileOf(x, z);
            Terrain ground = Terrain.activeTerrains.First(t => t.name == TileName(tile.x, tile.y));
            // 카메라 자리
            var spot = new Vector3(x, 0f, z);
            spot.y = ground.transform.position.y + ground.SampleHeight(spot) + EyeHeight;
            Camera eye = Camera.main;
            eye.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, turn, 0f));
            eye.fieldOfView = ViewAngle;
            eye.farClipPlane = EyeFar;
        }
        #endregion

        #region MeasureTrunks - 땅과 나무의 충돌을 껐다 켜서 한꺼번에 만드는 시간을 잼 (Unity는 Play 중에만 나무 충돌을 만듦)
        void MeasureTrunks()
        {
            // 깔린 지형의 충돌
            TerrainCollider[] grounds = Array.ConvertAll(Terrain.activeTerrains, t => t.GetComponent<TerrainCollider>());
            Switch(false);
            // 걸린 시간
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Switch(true);
            double time = watch.Elapsed.TotalMilliseconds;
            Note($"충돌: 지형 {grounds.Length}장과 나무 {CountTrees()}그루 {time:0.0}ms (줄기에 {(Touches() ? "부딪힘" : "안 부딪힘: 못 믿는 값")})");

            // 충돌을 한꺼번에 끄거나 켜고 바로 반영
            void Switch(bool on)
            {
                foreach (TerrainCollider ground in grounds)
                    ground.enabled = on;
                Physics.SyncTransforms();
            }

            // 나무가 있는 장에서 첫 나무의 줄기 가운데에 닿는 것이 있는지 (충돌이 정말 생겼는지. 바닷가에는 나무 없는 장도 있음)
            bool Touches()
            {
                TerrainCollider wooded = Array.Find(grounds, g => g.terrainData.treeInstanceCount > 0);
                if (wooded == null) return false;
                TerrainData data = wooded.terrainData;
                return Physics.CheckSphere(wooded.transform.position + Vector3.Scale(data.GetTreeInstance(0).position, data.size) + Vector3.up * 2f, 0.1f);
            }
        }
        #endregion

        #region CountTrees - 깔린 지형의 나무 수
        static int CountTrees() => Terrain.activeTerrains.Sum(t => t.terrainData.treeInstanceCount);
        #endregion

        #region ClearTest - 재 본 씬과 에셋을 폴더째 지움 (그 씬이 열려 있으면 빈 씬으로 바꾼 뒤)
        static void ClearTest()
        {
            if (EditorSceneManager.GetActiveScene().path == TestScene)
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(TestRoot);
        }
        #endregion
    }
}
