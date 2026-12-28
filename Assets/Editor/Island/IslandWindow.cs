using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>섬 만들기 창 (에디터 전용 도구 창, Tools > Mage > 섬 만들기): 섬 도면에서 뽑은 파일을 읽어 지형·나무·물·길찾기를 깔고, 한 장만 깔아 재 보고, 다 깐 섬을 검사함. 하는 일마다 partial 파일 (Measure·Island·Ground·Tree·Forest·Water·Mesh·Path·MutatedArea·Check)</summary>
    public sealed partial class IslandWindow : EditorWindow
    {
        /// <summary>도면에서 뽑은 파일 폴더를 기억하는 EditorPrefs 키</summary>
        const string FolderKey = "Mage.Island.Folder";

        /// <summary>도면 파일 전체 (island.json에서 쓰는 칸만. 칸 이름은 파일과 같아야 읽힘)</summary>
        [Serializable]
        sealed class PlanEntry
        {
            /// <summary>지형 한 장의 너비 (m)</summary>
            public float tile;

            /// <summary>한 장의 높이 점 수 (한 줄)</summary>
            public int res;

            /// <summary>한 장의 바닥 칠 칸 수 (한 줄)</summary>
            public int paint;

            /// <summary>첫 장의 서쪽 끝 (m)</summary>
            public float originX;

            /// <summary>첫 장의 남쪽 끝 (m)</summary>
            public float originZ;

            /// <summary>가로 장 수</summary>
            public int cols;

            /// <summary>세로 장 수</summary>
            public int rows;

            /// <summary>높이 파일의 0이 뜻하는 높이 (m)</summary>
            public float minY;

            /// <summary>높이 파일의 가장 큰 값까지의 폭 (m)</summary>
            public float rangeY;

            /// <summary>땅이 있는 장 (바다뿐인 장은 빠짐)</summary>
            public TileEntry[] tiles;

            /// <summary>땅 열두 곳 (땅 지도의 번호 차례)</summary>
            public LandEntry[] lands;

            /// <summary>정문 자리</summary>
            public PointEntry gate;

            /// <summary>자리 표지</summary>
            public SiteEntry[] sites;
        }

        /// <summary>지형 장 하나의 번호</summary>
        [Serializable]
        struct TileEntry
        {
            /// <summary>서쪽부터 센 번호</summary>
            public int x;

            /// <summary>남쪽부터 센 번호</summary>
            public int z;
        }

        /// <summary>땅 하나</summary>
        [Serializable]
        struct LandEntry
        {
            /// <summary>땅 이름 (도면)</summary>
            public string name;

            /// <summary>지역 (1~3)</summary>
            public int region;
        }

        /// <summary>점 하나 (m)</summary>
        [Serializable]
        struct PointEntry
        {
            /// <summary>동쪽</summary>
            public float x;

            /// <summary>북쪽</summary>
            public float z;
        }

        /// <summary>자리 표지 하나</summary>
        [Serializable]
        struct SiteEntry
        {
            /// <summary>자리 id (예: lair_001)</summary>
            public string id;

            /// <summary>갈래 (lair 사는 자리, camp 빈자리, portal 차원문 후보, resource 자원, sight 자연물, rest 쉴 자리, ford 여울, crust 굳은 건널목)</summary>
            public string k;

            /// <summary>종류 이름 (도면)</summary>
            public string t;

            /// <summary>동쪽 (m)</summary>
            public float x;

            /// <summary>북쪽 (m)</summary>
            public float z;

            /// <summary>땅 번호</summary>
            public int land;
        }

        /// <summary>도면에서 뽑은 파일 폴더</summary>
        string _folder;

        /// <summary>읽어 둔 도면 (Unity가 창을 되살릴 때 빈 도면으로 채우지 않게 저장에서 뺌)</summary>
        [NonSerialized] PlanEntry _plan;

        /// <summary>창에 보이는 기록 (Play를 켜도 남음)</summary>
        string _log = "";

        /// <summary>기록 스크롤 자리</summary>
        Vector2 _scroll;

        #region Open - 창 열기
        [MenuItem("Tools/Mage/섬 만들기")]
        static void Open() => GetWindow<IslandWindow>("섬 만들기");
        #endregion

        #region OnEnable - 기억해 둔 폴더 불러오기
        void OnEnable() => _folder = EditorPrefs.GetString(FolderKey, "");
        #endregion

        #region OnGUI - 폴더 칸, 재 보기 버튼, 섬 전체 버튼과 기록
        void OnGUI()
        {
            EditorGUILayout.LabelField("도면 파일 폴더", _folder);
            if (GUILayout.Button("도면 파일 폴더 고르기 (island.json이 든 곳)"))
                PickFolder();

            DrawMeasure();
            EditorGUILayout.Space();
            DrawIsland();
            if (_bake != null)
                EditorGUILayout.LabelField("길찾기 굽는 중", $"{_bake.progress * 100f:0}%");

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.TextArea(_log, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }
        #endregion

        #region PickFolder - 도면에서 뽑은 파일 폴더를 고르고 기억함
        void PickFolder()
        {
            // 고른 폴더 (취소하면 빈 글)
            string folder = EditorUtility.OpenFolderPanel("도면 파일 폴더", _folder, "");
            if (folder.Length == 0)
                return;

            _folder = folder;
            _plan = null;
            EditorPrefs.SetString(FolderKey, folder);
        }
        #endregion

        /// <summary>도면 (처음 쓸 때 읽음)</summary>
        PlanEntry Plan => _plan ??= JsonUtility.FromJson<PlanEntry>(File.ReadAllText(Path.Combine(_folder, "island.json")));

        #region Run - 일 하나를 돌리고 걸린 시간과 에러를 기록에 적음
        /// <param name="title">기록에 적을 이름</param>
        /// <param name="work">할 일</param>
        void Run(string title, Action work)
        {
            // 걸린 시간
            Stopwatch watch = Stopwatch.StartNew();
            try
            {
                work();
                Note($"{title}: {watch.Elapsed.TotalSeconds:0.0}초");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                Note($"{title} 멈춤: {e.Message}");
                throw;
            }
        }
        #endregion

        #region Note - 기록 한 줄
        /// <param name="line">적을 글</param>
        void Note(string line)
        {
            _log += line + "\n";
            Repaint();
        }
        #endregion

        #region CheckSaved - 열린 씬에 저장 안 한 것이 있으면 멈춤 (씬을 바꾸기 전에 부름)
        static void CheckSaved()
        {
            if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("열린 씬에 저장 안 한 것이 있음");
        }
        #endregion

        #region BlankScene - 카메라와 조명만 든 새 씬 (재 보려고 둠)
        static Scene BlankScene()
        {
            CheckSaved();
            return EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        }
        #endregion

        #region LayTiles - 장마다 지형과 나무를 깔고, 걸린 시간과 파일 크기를 적음
        /// <param name="tiles">깔 장</param>
        /// <param name="root">에셋을 둘 곳</param>
        void LayTiles(IReadOnlyList<TileEntry> tiles, string root)
        {
            // 걸린 시간
            Stopwatch watch = Stopwatch.StartNew();
            // 바닥 여덟 가지
            TerrainLayer[] layers = EnsureLayers(root);
            // 나무 다섯 가지
            TreePrototype[] kinds = EnsureTrees(root);
            // 장마다의 나무
            ILookup<TileEntry, TreeInstance> trees = ReadTrees();
            for (int i = 0; i < tiles.Count; i++)
            {
                EditorUtility.DisplayProgressBar("섬 만들기", $"지형 {i + 1}/{tiles.Count}", (float)i / tiles.Count);
                LayTile(tiles[i], root, layers, kinds, trees[tiles[i]].ToArray());
            }

            EditorUtility.ClearProgressBar();
            Terrain.SetConnectivityDirty();
            Note($"지형 {tiles.Count}장 깔기 {watch.Elapsed.TotalSeconds:0.0}초, 나무 {CountTrees()}그루, 지형 파일 {tiles.Sum(t => Megabytes($"{root}/{TileName(t.x, t.z)}.asset")):0.0}MB");
        }
        #endregion

        #region ReadFloats - 실수만 줄지어 든 파일 읽기
        /// <param name="name">파일 이름</param>
        float[] ReadFloats(string name)
        {
            // 파일 내용
            byte[] raw = File.ReadAllBytes(Path.Combine(_folder, name));
            // 실수로 바꾼 값
            var values = new float[raw.Length / sizeof(float)];
            Buffer.BlockCopy(raw, 0, values, 0, raw.Length);
            return values;
        }
        #endregion

        #region EnsureFolder - 에셋 폴더가 없으면 만듦
        /// <param name="path">Assets로 시작하는 폴더</param>
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            // 윗 폴더
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        #endregion

        #region Replace - 같은 이름의 에셋을 지우고 새로 저장
        /// <param name="asset">저장할 것</param>
        /// <param name="path">저장할 자리</param>
        static T Replace<T>(T asset, string path) where T : UnityEngine.Object
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
        #endregion

        #region Megabytes - 파일 크기 (MB)
        /// <param name="path">Assets로 시작하는 파일</param>
        static double Megabytes(string path) => new FileInfo(path).Length / 1048576.0;
        #endregion
    }
}
