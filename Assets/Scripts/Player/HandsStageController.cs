using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>손에 든 것(두 손, 지팡이, 코덱스)을 섬 끝에서도 안 떨리게 그림 (Player 프리팹 Head/Hands). 자리를 적는 소수는 원점에서 멀수록 눈금이 굵어서, 섬 끝(5km)에서는 모든 것이 0.5mm 칸에 맞춰 놓임. 눈앞 12~24cm의 책에서 한 칸은 2~3화소라, 고개를 돌릴 때마다 글자와 선이 다른 칸으로 튐. 그래서 시작할 때 손에 든 것을 통째로 원점 가까운 무대로 옮기고, 눈 카메라가 그릴 때마다 그 화면에 끼워 그림 (HandsStageController.Pass.cs). 무대에서는 플레이어가 걷거나 고개를 돌려도 아무것도 안 움직여서 떨릴 것이 없음. 눈에서 본 자리는 그대로라 손을 움직이는 쪽(HandsController)과 코덱스는 무대를 몰라도 됨. 빛과 그림자는 섬의 진짜 자리에서 받음 (Hands.shader). Play 중 씬 창에서는 손이 플레이어가 아니라 무대에 보임</summary>
    public sealed partial class HandsStageController : MonoBehaviour
    {
        /// <summary>무대 자리. 던전보다 깊은 땅속이라 둘레에 다른 것이 없고, 원점에서 가까워 눈금이 0.03mm</summary>
        static readonly Vector3 StagePosition = new(0f, -300f, 0f);

        /// <summary>무대에서 보는 거리 (m). 손에 든 것만 들어오고 땅 위의 것은 안 들어옴</summary>
        const float Reach = 3f;

        /// <summary>무대의 것을 두는 층 (유니티의 UI 층). 섬의 지형과 층이 달라서 무대를 추릴 때 지형을 건너뜀 (나무 5만 그루까지 다시 추리면 한 장면에 1.2ms, 이 층만 추리면 0.05ms)</summary>
        const int StageLayer = 5;

        /// <summary>셰이더 값: 무대 → 눈, 무대 → 섬의 진짜 자리</summary>
        static readonly int ViewId = Shader.PropertyToID("_HandsView"), WorldId = Shader.PropertyToID("_HandsWorld");

        /// <summary>플레이어 눈 (같은 프리팹. 인스펙터에서만 연결)</summary>
        [SerializeField] Camera _eye;

        /// <summary>두 손과 든 물건 (HandsController와 같은 것. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _held;

        /// <summary>손에 든 코덱스의 캔버스 (누르기를 무대의 렌즈로 판정함. 인스펙터에서만 연결)</summary>
        [SerializeField] Canvas _book;

        /// <summary>손과 단단한 판을 칠하는 셰이더 (Mage/Hands. 인스펙터에서만 연결)</summary>
        [SerializeField] Shader _shader;

        /// <summary>무대의 뿌리이자 눈과 같은 렌즈. 스스로는 안 그리고, 보이는 것을 추리기와 코덱스 누르기에만 씀 (Start 전엔 null)</summary>
        Camera _lens;

        /// <summary>렌즈가 보는 범위의 여섯 면</summary>
        readonly Plane[] _sides = new Plane[6];

        /// <summary>눈 화면에 끼우는 그리기 단계 셋</summary>
        Pass[] _passes;

        #region Start - 연결 확인, 무대를 만들고 손에 든 것을 눈에서 본 자리 그대로 옮김 (켜지는 중인 물건은 부모를 못 바꿔서 Awake에서 안 함)
        void Start()
        {
            if (_eye == null || _held == null || _book == null || _shader == null)
            {
                Debug.LogError("[HandsStage] 눈·손에 든 것·코덱스 캔버스·셰이더 연결 안 됨", this);
                return;
            }
            _lens = new GameObject("HandsStage").AddComponent<Camera>();
            // 눈의 자리까지 베끼므로 무대로 옮기는 건 그다음
            _lens.CopyFrom(_eye);
            _lens.enabled = false;
            _lens.farClipPlane = Reach;
            _lens.transform.SetPositionAndRotation(StagePosition, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(_lens.gameObject, gameObject.scene);
            foreach (Transform part in _held.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = StageLayer;
            _held.SetParent(_lens.transform, false);
            _book.worldCamera = _lens;
            _passes = new[] { new Pass(Kind.Depth, _lens, _shader), new Pass(Kind.Solid, _lens, _shader), new Pass(Kind.Page, _lens, _shader) };
        }
        #endregion

        #region OnEnable - 무대를 켜고 카메라가 그리기 시작하는 때를 들음
        void OnEnable()
        {
            if (_lens != null) _lens.gameObject.SetActive(true);
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }
        #endregion

        #region OnDisable - 구독 해제, 무대를 끔 (플레이어가 꺼지면 손에 든 것도 같이 꺼짐. 씬이 내려가는 중이면 무대가 먼저 없어졌을 수 있음)
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            if (_lens != null) _lens.gameObject.SetActive(false);
        }
        #endregion

        #region OnBeginCamera - 눈 카메라가 그리기 시작함: 무대에서 보이는 것을 추리고 그리기 단계 셋을 끼움 (여관 방처럼 손이 비었으면 안 함)
        /// <param name="context">URP의 그리기 맥락</param>
        /// <param name="view">그리기 시작한 카메라</param>
        void OnBeginCamera(ScriptableRenderContext context, Camera view)
        {
            if (view != _eye || _lens == null || !_held.gameObject.activeInHierarchy || !_eye.TryGetCullingParameters(out ScriptableCullingParameters sight)) return;
            // 창 크기를 바꾸면 눈의 비율만 바뀌므로 렌즈도 맞춤 (안 맞으면 코덱스 단추가 보이는 데와 눌리는 데가 어긋남)
            _lens.aspect = _eye.aspect;
            _lens.fieldOfView = _eye.fieldOfView;
            // UI는 그릴 카메라마다 따로 들어가서, 눈의 것을 받아 자리·범위·층만 바꿈. 빛은 눈이 추린 것을 쓰므로 뺌
            GeometryUtility.CalculateFrustumPlanes(_lens, _sides);
            for (int i = 0; i < _sides.Length; i++) sight.SetCullingPlane(i, _sides[i]);
            sight.cullingMatrix = _lens.cullingMatrix;
            sight.origin = _lens.transform.position;
            sight.cullingMask = 1u << StageLayer;
            sight.cullingOptions = CullingOptions.None;
            // 무대에서 보이는 것
            CullingResults seen = context.Cull(ref sight);
            Shader.SetGlobalMatrix(ViewId, _lens.worldToCameraMatrix);
            Shader.SetGlobalMatrix(WorldId, _eye.transform.localToWorldMatrix * _lens.transform.worldToLocalMatrix);
            ScriptableRenderer renderer = _eye.GetUniversalAdditionalCameraData().scriptableRenderer;
            foreach (Pass pass in _passes)
            {
                pass.Seen = seen;
                renderer.EnqueuePass(pass);
            }
        }
        #endregion
    }
}
