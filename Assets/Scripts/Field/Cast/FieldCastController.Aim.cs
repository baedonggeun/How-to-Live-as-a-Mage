using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    // 조준: 좌클릭으로 단계 고르기·우클릭 취소, 조준 원·땅 표시·조준 글, 발사
    public sealed partial class FieldCastController
    {
        /// <summary>좌표 조준 표시 지름 (m, 임시)</summary>
        const float PointMarkerSize = 1f;

        /// <summary>범위 조준 표시 지름 (m, 임시. 범위 크기는 주문 기획 때)</summary>
        const float AreaMarkerSize = 3f;

        /// <summary>조준 글 키: 방향 ({0} 이름)</summary>
        const string AimDirectionKey = "field.aim.direction";

        /// <summary>조준 글 키: 목표를 겨눔, 좌클릭 발사 ({0} 이름, {1} 목표 이름)</summary>
        const string AimTargetKey = "field.aim.target";

        /// <summary>조준 글 키: 목표를 겨눔, 좌클릭으로 고르고 다음 자리 ({0} 이름, {1} 목표 이름)</summary>
        const string AimTargetPickKey = "field.aim.target_pick";

        /// <summary>조준 글 키: 겨눈 목표 없음 ({0} 이름)</summary>
        const string AimTargetNoneKey = "field.aim.target_none";

        /// <summary>조준 글 키: 땅 자리 ({0} 이름)</summary>
        const string AimPointKey = "field.aim.point";

        /// <summary>조준 글 키: 범위 자리 ({0} 이름)</summary>
        const string AimAreaKey = "field.aim.area";

        /// <summary>알림: 목표 없이 좌클릭</summary>
        const string NoTargetKey = "field.note.no_target";

        /// <summary>지금 조준 단계 번호</summary>
        int _step;

        /// <summary>고른 목표 (목표 단계를 지났을 때. 없으면 null)</summary>
        FieldUnitController _aimTarget;

        /// <summary>고른 땅 자리 (자리 단계를 지났을 때. 없으면 null)</summary>
        Vector3? _aimPoint;

        /// <summary>땅 조준 표시 (처음 쓸 때 만듦. 숲 씬과 같이 지워짐)</summary>
        GameObject _aimMarker;

        #region OnFirePressed - 좌클릭: 조준 중이면 지금 단계를 고름 (목표 단계는 겨눈 목표가 있어야 함, 자리 단계는 시선이 닿은 땅). 마지막 단계면 발사
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnFirePressed(InputAction.CallbackContext context)
        {
            if (_state != CastState.Aiming) return;
            // 지금 단계
            SpellAimStep step = _steps[_step];
            if (step == SpellAimStep.Target)
            {
                // 겨눈 목표 (주문이 겨눌 수 있는 몸, 없으면 null)
                FieldUnitController target = _effects.AssistTarget(SpellAimCalculator.TargetKind(_cast.Effect));
                if (target == null)
                {
                    Note(NoTargetKey);
                    return;
                }
                _aimTarget = target;
            }
            else if (step != SpellAimStep.Direction) _aimPoint = _effects.GroundPoint();
            _step++;
            if (_step < _steps.Count) return;
            Fire();
        }
        #endregion

        #region OnCancelPressed - 우클릭: 조준 중이면 조준을 취소 (완성했으니 마나를 쓰고) 그 마법의 룬 수 × 1초 갈무리
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCancelPressed(InputAction.CallbackContext context)
        {
            if (_state != CastState.Aiming) return;
            // 취소한 주문
            FieldCastSpec cast = _cast;
            HideAim();
            _state = CastState.Idle;
            _mana.Spend(cast.ManaCost);
            _draw.Recover(cast.Tier);
            EndFlow();
        }
        #endregion

        #region StartAim - 조준 시작 (시간 제한 없음): 첫 단계부터, 이동·상호작용만 잠그고 시점은 풂, 조준 표시를 켬
        void StartAim()
        {
            _step = 0;
            _aimTarget = null;
            _aimPoint = null;
            _state = CastState.Aiming;
            RefreshCrosshair();
            RefreshLocks();
            UpdateAim();
        }
        #endregion

        #region UpdateAim - 지금 단계 조준 표시: 방향은 가운데 조준 원, 목표는 겨눈 목표에 조준 원 (없으면 가운데), 자리·범위는 시선이 닿은 땅에 표시. 조준 글
        void UpdateAim()
        {
            // 지금 단계
            SpellAimStep step = _steps[_step];
            if (step == SpellAimStep.Point || step == SpellAimStep.Area)
            {
                _hud.AimRing.SetActive(false);
                ShowMarker(step == SpellAimStep.Area ? AreaSize() : PointMarkerSize);
                ShowAimText(step == SpellAimStep.Area ? AimAreaKey : AimPointKey, null);
                return;
            }
            HideMarker();
            // 겨눈 목표 (방향 단계는 안 봄. 주문이 겨눌 수 있는 몸)
            FieldUnitController target = step == SpellAimStep.Target ? _effects.AssistTarget(SpellAimCalculator.TargetKind(_cast.Effect)) : null;
            PlaceRing(target);
            if (step == SpellAimStep.Direction) ShowAimText(AimDirectionKey, null);
            else if (target == null) ShowAimText(AimTargetNoneKey, null);
            else ShowAimText(_step == _steps.Count - 1 ? AimTargetKey : AimTargetPickKey, target);
        }
        #endregion

        #region PlaceRing - 조준 원을 켜고 목표가 있으면 그 겨눌 점이 비친 화면 자리로, 없으면 (또는 뒤에 있으면) 가운데로
        /// <param name="target">겨눈 목표 (없으면 null)</param>
        void PlaceRing(FieldUnitController target)
        {
            _hud.AimRing.SetActive(true);
            // 조준 원 (HUD 가운데 앵커)
            var ring = (RectTransform)_hud.AimRing.transform;
            // 목표가 비친 화면 자리 (z는 앞 거리)
            Vector3 screen = target != null && _camera != null ? _camera.WorldToScreenPoint(target.AimPoint) : Vector3.zero;
            if (screen.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)ring.parent, screen, null, out Vector2 local))
            {
                ring.anchoredPosition = Vector2.zero;
                return;
            }
            ring.anchoredPosition = local;
        }
        #endregion

        #region AreaSize - 범위 조준 표시 지름 (m): 범위에 바로 내는 주문이면 그 범위 지름, 아니면 기본
        float AreaSize() => _cast.Effect == SpellFieldEffect.Burst && _cast.Area > 0f ? _cast.Area * 2f : AreaMarkerSize;
        #endregion

        #region ShowMarker - 땅 조준 표시를 시선이 닿은 땅에 그 지름으로 (처음이면 만듦)
        /// <param name="size">지름 (m)</param>
        void ShowMarker(float size)
        {
            if (_aimMarker == null && _aimMarkerPrefab != null) _aimMarker = Instantiate(_aimMarkerPrefab);
            if (_aimMarker == null) return;
            _aimMarker.transform.position = _effects.GroundPoint();
            _aimMarker.transform.localScale = new Vector3(size, 1f, size);
            _aimMarker.SetActive(true);
        }
        #endregion

        #region HideMarker - 땅 조준 표시를 끔
        void HideMarker()
        {
            if (_aimMarker != null) _aimMarker.SetActive(false);
        }
        #endregion

        #region ShowAimText - 조준·유지 글 (키·목표가 바뀔 때만 다시 씀): {0} 주문 이름, 목표가 있으면 {1} 목표 이름
        /// <param name="key">문구 키</param>
        /// <param name="target">겨눈 목표 (없으면 null)</param>
        void ShowAimText(string key, FieldUnitController target)
        {
            if (key == _aimShownKey && target == _aimShownTarget) return;
            _aimShownKey = key;
            _aimShownTarget = target;
            // 조준 글의 String Reference (자리 값 먼저: 키를 바꾸는 순간 바로 다시 쓰므로, 앞 글의 자리 값이 모자라면 에러)
            var text = _hud.AimText.StringReference;
            text.Arguments = target != null ? new object[] { _cast.Name, TargetName(target) } : new object[] { _cast.Name };
            text.SetReference(Table, key);
            _hud.AimText.gameObject.SetActive(true);
            _hud.AimText.RefreshString();
        }
        #endregion

        #region TargetName - 목표 이름 (지금 언어. 몬스터 이름, 용병이면 용병 이름, 아니면 빈 글)
        /// <param name="target">목표</param>
        static string TargetName(FieldUnitController target)
        {
            if (target.TryGetComponent(out EnemyController enemy) && enemy.Monster != null) return enemy.Monster.Name.GetLocalizedString();
            return target.TryGetComponent(out MercenaryController mercenary) && mercenary.Entry != null ? mercenary.Entry.Name.GetLocalizedString() : string.Empty;
        }
        #endregion

        #region Fire - 조준을 끝내고, 마나를 다시 보고 되면 고른 목표·자리로 시전
        void Fire()
        {
            // 쏠 주문
            FieldCastSpec cast = _cast;
            // 고른 것 (HideAim이 비우기 전에 꺼냄)
            var aim = new FieldAimSpec(_aimTarget, _aimPoint);
            HideAim();
            _state = CastState.Idle;
            if (CanAfford(cast)) Cast(cast, aim);
            EndFlow();
        }
        #endregion

        #region HideAim - 조준 표시를 끔: 조준 원(가운데로)·땅 표시·조준 글, 고른 것을 비움
        void HideAim()
        {
            _aimTarget = null;
            _aimPoint = null;
            _aimShownKey = null;
            _aimShownTarget = null;
            HideMarker();
            if (_hud == null) return;
            ((RectTransform)_hud.AimRing.transform).anchoredPosition = Vector2.zero;
            _hud.AimRing.SetActive(false);
            _hud.AimText.gameObject.SetActive(false);
        }
        #endregion
    }
}
