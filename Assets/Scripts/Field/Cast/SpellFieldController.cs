using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>땅에 남은 주문 필드 하나 (필드 룬, 기획 '필드'): 가운데가 세고 멀어질수록 거리의 제곱에 반비례해 약해짐 (경계 없음). 0.5초마다 안에 있는 몸(만든 몸의 상대 편)에게 그 자리 세기만큼 피해(+주문 상태 이상)를 줌. 나가면 안 닿고, 만든 쪽은 안 받음. 지속 시간이 끝나면 사라짐. 불 필드는 보이는 자리 안에 물 주문이 떨어지면 꺼짐</summary>
    public sealed class SpellFieldController : MonoBehaviour
    {
        /// <summary>피해 간격 (초)</summary>
        const float TickSeconds = 0.5f;

        /// <summary>닿는 거리 (세기가 절반인 거리의 배수). 여기서 세기가 1/10이고, 더 먼 곳은 너무 약해 안 닿는 것으로 침</summary>
        const float ReachScale = 3f;

        /// <summary>임시 도형 높이 (m)</summary>
        const float VisualHeight = 0.6f;

        /// <summary>임시 도형 불투명도 (안에 있는 몸이 비쳐 보이게)</summary>
        const float VisualAlpha = 0.45f;

        /// <summary>색 셰이더 속성 (URP)</summary>
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>필드 도형 (Cylinder, 세기가 절반인 거리까지 보임. 인스펙터에서만 연결)</summary>
        [SerializeField] Renderer _visual;

        /// <summary>피해 줄 몸 (틱마다 다시 씀)</summary>
        readonly List<FieldUnitController> _found = new();

        /// <summary>현장 규칙</summary>
        FieldService _service;

        /// <summary>필드를 만든 몸 (피해 출처)</summary>
        FieldUnitController _source;

        /// <summary>맞힐 편 (만든 몸의 상대 편)</summary>
        FieldTeam _foes;

        /// <summary>세기가 절반이 되는 거리 (m)</summary>
        float _half;

        /// <summary>가운데의 틱마다 피해</summary>
        float _damagePerTick;

        /// <summary>안에 있는 몸에 거는 상태 이상 (없으면 None)</summary>
        FieldStatus _status;

        /// <summary>주문 원소 (맞은 몸 알림)</summary>
        SpellElement _element;

        /// <summary>남은 시간 (초)</summary>
        float _left;

        /// <summary>다음 틱까지 (초)</summary>
        float _tick;

        #region Launch - 지금 자리에 필드를 폄: 세기가 절반이 되는 거리·지속·가운데의 초당 피해·상태 이상·원소·만든 몸·현장 규칙·색
        /// <param name="half">세기가 절반이 되는 거리 (m, 0보다 큼)</param>
        /// <param name="seconds">지속 (초)</param>
        /// <param name="damagePerSecond">가운데의 초당 피해</param>
        /// <param name="status">안에 있는 몸에 거는 상태 이상 (없으면 None)</param>
        /// <param name="element">주문 원소</param>
        /// <param name="source">만든 몸</param>
        /// <param name="service">현장 규칙</param>
        /// <param name="color">색</param>
        /// <param name="visualPrefab">필드 모습으로 입힐 효과 프리팹 (없으면 임시 도형)</param>
        public void Launch(float half, float seconds, float damagePerSecond, FieldStatus status, SpellElement element, FieldUnitController source, FieldService service, Color color,
            GameObject visualPrefab = null)
        {
            if (half <= 0f) throw new System.ArgumentOutOfRangeException(nameof(half), half, "세기가 절반이 되는 거리는 0보다 커야 함");
            _service = service ?? throw new System.ArgumentNullException(nameof(service));
            _source = source != null ? source : throw new System.ArgumentNullException(nameof(source));
            _foes = source.Team == FieldTeam.Party ? FieldTeam.Enemy : FieldTeam.Party;
            _half = half;
            _damagePerTick = damagePerSecond * TickSeconds;
            _status = status;
            _element = element;
            _left = seconds;
            _tick = 0f;
            if ((element & SpellElement.Fire) != 0) service.SpellLanded += OnSpellLanded;
            if (visualPrefab != null) AttachVisual(visualPrefab);
            else ShowVisual(color);
        }
        #endregion

        #region ShowVisual - 임시 도형을 세기가 절반인 거리까지의 낮은 원기둥으로 펴고 색을 칠함 (Cylinder는 지름 1·높이 2)
        /// <param name="color">색</param>
        void ShowVisual(Color color)
        {
            if (_visual == null) return;
            _visual.transform.localScale = new Vector3(_half * 2f, VisualHeight * 0.5f, _half * 2f);
            _visual.transform.localPosition = Vector3.up * (VisualHeight * 0.5f);
            color.a = VisualAlpha;
            // 색 칠하기
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            _visual.SetPropertyBlock(block);
        }
        #endregion

        #region AttachVisual - 필드 모습을 받은 효과 프리팹으로 바꿈 (임시 도형은 끔, 콜라이더는 꺼서 탄이 필드에 안 맞게)
        /// <param name="prefab">효과 프리팹</param>
        void AttachVisual(GameObject prefab)
        {
            // 입힌 효과
            GameObject custom = Instantiate(prefab, transform);
            custom.transform.localPosition = Vector3.zero;
            custom.transform.localRotation = Quaternion.identity;
            foreach (Collider collider in custom.GetComponentsInChildren<Collider>()) collider.enabled = false;
            if (_visual != null) _visual.enabled = false;
        }
        #endregion

        #region OnSpellLanded - 불 필드의 보이는 자리(세기가 절반인 거리) 안에 물 주문이 떨어지면 꺼짐
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문 원소</param>
        void OnSpellLanded(Vector3 position, SpellElement element)
        {
            if ((element & SpellElement.Water) == 0 || !FieldService.SameLevel(position, transform.position)) return;
            if (Vector3.ProjectOnPlane(position - transform.position, Vector3.up).magnitude <= _half) Destroy(gameObject);
        }
        #endregion

        #region OnDestroy - 주문이 떨어지는지 듣기를 그만둠
        void OnDestroy()
        {
            if (_service != null) _service.SpellLanded -= OnSpellLanded;
        }
        #endregion

        #region Update - 이번 프레임 시간만큼 흐름
        void Update() => Step(Time.deltaTime);
        #endregion

        #region Step - 멈췄으면 안 함. 틱마다 안에 있는 몸에게 피해, 시간이 다 되면 지움
        /// <param name="dt">흐를 시간 (초)</param>
        void Step(float dt)
        {
            if (dt <= 0f || _service == null) return;
            _left -= dt;
            _tick -= dt;
            if (_tick <= 0f)
            {
                _tick += TickSeconds;
                HitInside();
            }
            if (_left <= 0f) Destroy(gameObject);
        }
        #endregion

        #region HitInside - 닿는 거리 안 상대 편 몸마다 그 자리 세기만큼 피해(+상태 이상). 비 오는 날 전기면 필드 밖 가까운 몸에게 가장자리 세기에서 번짐
        void HitInside()
        {
            _service.FindInRadius(_foes, transform.position, _half * ReachScale, _found);
            foreach (FieldUnitController unit in _found)
            {
                // 가운데에서 평면 거리 (m)
                float distance = Vector3.ProjectOnPlane(unit.transform.position - transform.position, Vector3.up).magnitude;
                unit.TakeSpell(_damagePerTick * Strength(distance), _status, _element, _source);
            }
            _service.SpreadShock(_found, _damagePerTick * Strength(_half * ReachScale), _element, _source);
        }
        #endregion

        #region Strength - 그 거리에서 필드 세기 (가운데 1, 정한 거리에서 절반, 멀어지면 거리의 제곱에 반비례)
        /// <param name="distance">가운데에서 거리 (m)</param>
        float Strength(float distance) => 1f / (1f + distance * distance / (_half * _half));
        #endregion
    }
}
