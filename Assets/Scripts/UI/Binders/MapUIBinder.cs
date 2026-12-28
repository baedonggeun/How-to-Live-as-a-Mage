using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>지도 칸 ← 안개 지도·지도 그림·플레이어·현재 목표·정문·발견한 차원문 (출처는 상태가 Bind로 넘김). 새로 밝힌 칸이 있으면 그림에 칠하게 하고 매 프레임 표시를 옮김. 보는 범위가 0이면 섬 전체(메뉴 지도 탭), 아니면 플레이어를 가운데 둔 그 범위(미니맵, 목표와 정문은 범위 밖이면 가장자리에 붙여 방향을 알림). 출처가 없으면 자리 글만</summary>
    public sealed partial class MapUIBinder : MonoBehaviour
    {
        /// <summary>같은 칸의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] MapView _view;

        /// <summary>보는 범위 한 변 (m). 0이면 섬 전체</summary>
        [SerializeField, Min(0f)] float _windowMeters;

        /// <summary>안개 지도 (없으면 자리 글만)</summary>
        FogMapService _fog;

        /// <summary>지도 그림 (메뉴 지도와 미니맵이 같이 씀)</summary>
        MapPictureService _picture;

        /// <summary>플레이어</summary>
        Transform _player;

        /// <summary>현재 목표 위치 (없으면 null을 돌려줌)</summary>
        Func<Vector3?> _objective;

        /// <summary>정문 위치</summary>
        Vector3 _exit;

        /// <summary>발견한 차원문 자리를 채우는 함수 (없으면 차원문 표시 안 함)</summary>
        Action<List<Vector3>> _portals;

        /// <summary>차원문 자리 (매 프레임 채워 씀)</summary>
        readonly List<Vector3> _portalPositions = new();

        /// <summary>만든 차원문 표시 (틀을 복제, 늘기만 함)</summary>
        readonly List<RectTransform> _portalMarkers = new();

        /// <summary>마지막으로 보인 진행도 %</summary>
        int _shownPercent = -1;

        #region Awake - 연결 확인, 출처가 없을 때 모습 (자리 글). 꺼진 채 시작하는 메뉴 창 지도는 첫 열 때 Awake가 돌아 이미 Bind된 뒤일 수 있어서, 출처가 있으면 그대로 둠
        void Awake()
        {
            if (_view == null)
            {
                Debug.LogError("[Map] MapView 연결 안 됨", this);
                return;
            }
            if (_fog == null) ShowBound(false);
        }
        #endregion

        #region Bind - 안개 지도·지도 그림·플레이어·목표·정문·발견한 차원문을 받아 지도를 보임. 섬 전체를 보는 칸은 지도 비율에 맞춰 넓힘
        /// <param name="fog">안개 지도</param>
        /// <param name="picture">지도 그림</param>
        /// <param name="player">플레이어</param>
        /// <param name="objective">현재 목표 위치 (없으면 null을 돌려주는 함수, 함수가 null이면 표시 안 함)</param>
        /// <param name="exit">정문 위치</param>
        /// <param name="portals">발견한 차원문 자리를 채우는 함수 (null이면 표시 안 함)</param>
        public void Bind(FogMapService fog, MapPictureService picture, Transform player, Func<Vector3?> objective, Vector3 exit, Action<List<Vector3>> portals)
        {
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
            _picture = picture ?? throw new ArgumentNullException(nameof(picture));
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));
            _objective = objective;
            _exit = exit;
            _portals = portals;
            _shownPercent = -1;
            if (_view == null) return;
            _view.Image.texture = picture.Texture;
            ShowBound(true);
            if (_windowMeters > 0f) return;
            // 섬 전체를 볼 때는 그림 칸의 너비를 지도 비율에 맞춤 (높이는 그대로)
            RectTransform rect = _view.Image.rectTransform;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rect.rect.height * fog.Area.width / fog.Area.height);
        }
        #endregion

        #region Unbind - 출처를 놓고 자리 글로
        public void Unbind()
        {
            _fog = null;
            _picture = null;
            _player = null;
            _objective = null;
            _portals = null;
            ShowBound(false);
        }
        #endregion

        #region ShowBound - 지도(그림·진행도)와 자리 글 중 하나를 보임
        /// <param name="bound">출처가 있는지</param>
        void ShowBound(bool bound)
        {
            if (_view == null) return;
            if (!bound) _view.Image.texture = null;
            _view.Image.gameObject.SetActive(bound);
            if (_view.Placeholder != null) _view.Placeholder.SetActive(!bound);
            if (_view.Progress != null) _view.Progress.gameObject.SetActive(bound);
        }
        #endregion

        #region LateUpdate - 출처가 있으면 새로 밝힌 칸을 그림에 칠하게 하고, 표시를 옮기고, 진행도 글을 갱신
        void LateUpdate()
        {
            if (_fog == null || _player == null || _view == null) return;
            _picture.Refresh();
            PlaceMarkers();
            RefreshProgress();
        }
        #endregion

        #region PlaceMarkers - 보는 범위(전체 또는 플레이어 가운데)를 그림 uv로 정하고 플레이어(방향 포함)·목표·정문·발견한 차원문 표시를 옮김. 범위 밖이면 목표와 정문은 가장자리에, 차원문은 끔
        void PlaceMarkers()
        {
            // 플레이어 위치 (지역 비율)
            Vector2 player = _fog.ToNormalized(_player.position);
            // 보는 범위 크기 (지역 비율)
            Vector2 window = _windowMeters > 0f ? new Vector2(_windowMeters / _fog.Area.width, _windowMeters / _fog.Area.height) : Vector2.one;
            // 보는 범위 왼쪽 아래 (지역 비율)
            Vector2 origin = _windowMeters > 0f ? player - window * 0.5f : Vector2.zero;
            _view.Image.uvRect = new Rect(origin, window);
            Place(_view.Player, player, origin, window);
            if (_view.Player != null) _view.Player.localRotation = Quaternion.Euler(0f, 0f, -_player.eulerAngles.y);
            PlaceOptional(_view.Objective, _objective?.Invoke(), origin, window);
            PlaceOptional(_view.Exit, _exit, origin, window);
            PlacePortals(origin, window);
        }
        #endregion

        #region Place - 지역 비율 위치를 그림 안 자리로 옮김 (범위 밖이면 끄거나 가장자리에 붙임)
        /// <param name="marker">표시</param>
        /// <param name="normalized">지역 비율 위치</param>
        /// <param name="origin">보는 범위 왼쪽 아래</param>
        /// <param name="window">보는 범위 크기</param>
        /// <param name="keep">범위 밖이면 가장자리에 붙일지 (아니면 끔)</param>
        void Place(RectTransform marker, Vector2 normalized, Vector2 origin, Vector2 window, bool keep = false)
        {
            if (marker == null) return;
            // 보는 범위 가운데에서 잰 비율 (-0.5~0.5면 범위 안), 더 먼 쪽 비율
            Vector2 local = (normalized - origin) / window - Vector2.one * 0.5f;
            float reach = Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.y));
            marker.gameObject.SetActive(keep || reach <= 0.5f);
            if (!marker.gameObject.activeSelf) return;
            if (reach > 0.5f) local *= 0.5f / reach;
            // 그림 칸 크기
            Rect rect = _view.Image.rectTransform.rect;
            marker.anchoredPosition = new Vector2(local.x * rect.width, local.y * rect.height);
        }
        #endregion

        #region PlaceOptional - 위치가 있으면 옮기고(범위 밖이면 가장자리) 없으면 끔
        /// <param name="marker">표시</param>
        /// <param name="world">월드 위치 (없으면 null)</param>
        /// <param name="origin">보는 범위 왼쪽 아래</param>
        /// <param name="window">보는 범위 크기</param>
        void PlaceOptional(RectTransform marker, Vector3? world, Vector2 origin, Vector2 window)
        {
            if (marker == null) return;
            if (world == null)
            {
                marker.gameObject.SetActive(false);
                return;
            }
            Place(marker, _fog.ToNormalized(world.Value), origin, window, true);
        }
        #endregion

        #region PlacePortals - 발견한 차원문 자리마다 표시를 옮김 (모자라면 틀을 복제해 늘리고, 남는 표시는 끔. 틀이 없으면 안 함)
        /// <param name="origin">보는 범위 왼쪽 아래</param>
        /// <param name="window">보는 범위 크기</param>
        void PlacePortals(Vector2 origin, Vector2 window)
        {
            // 표시 틀 (꺼 둔 채로 둠)
            RectTransform template = _view.Portal;
            if (template == null) return;
            _portalPositions.Clear();
            _portals?.Invoke(_portalPositions);
            while (_portalMarkers.Count < _portalPositions.Count) _portalMarkers.Add(Instantiate(template, template.parent));
            for (int i = 0; i < _portalMarkers.Count; i++)
            {
                if (i < _portalPositions.Count) Place(_portalMarkers[i], _fog.ToNormalized(_portalPositions[i]), origin, window);
                else _portalMarkers[i].gameObject.SetActive(false);
            }
        }
        #endregion

        #region RefreshProgress - 진행도 %가 바뀌었을 때만 글을 다시 씀 (글이 없으면 안 함)
        void RefreshProgress()
        {
            if (_view.Progress == null) return;
            // 지금 진행도 %
            int percent = Mathf.RoundToInt(_fog.Progress * 100f);
            if (percent == _shownPercent) return;
            _shownPercent = percent;
            _view.Progress.StringReference.Arguments = new object[] { percent };
            _view.Progress.RefreshString();
        }
        #endregion
    }
}
