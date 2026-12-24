using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>숲 둘레의 두 나무 사이를 막는 가시덤불 하나: 솟으면 사람과 몬스터가 못 지나감. 해질수록 낮아지다가 다 해지면 뚫림 (불에 타면 한 번에, 칼이나 다른 주문이면 조금씩). 언제 솟고 지는지는 숲이 정함. 길이는 x로 늘려서 맞춤</summary>
    public sealed class BrambleController : MonoBehaviour
    {
        /// <summary>다 솟는 데 걸리는 시간 (초. 그동안은 빠져나갈 수 있음, 임시)</summary>
        const float RiseSeconds = 0.8f;

        /// <summary>지는 데 걸리는 시간 (초. 지기 시작하면 바로 지나갈 수 있음)</summary>
        const float WitherSeconds = 0.5f;

        /// <summary>이만큼 솟았을 때 덤불 자리에 선 사람을 밀어냄 (0~1)</summary>
        const float ShoveGrowth = 0.8f;

        /// <summary>밀어낼 때 덤불에서 더 떼어 놓는 거리 (m)</summary>
        const float ShoveMargin = 0.1f;

        /// <summary>뚫리기 바로 전에 남는 높이 (처음 대비)</summary>
        const float WornHeight = 0.4f;

        /// <summary>길이와 두께 (m, 크기 1 기준)</summary>
        [SerializeField, Min(0.1f)] float _length = 6f;
        [SerializeField, Min(0.1f)] float _width = 1.2f;

        /// <summary>모습 (솟고 질 때 높이가 바뀜)</summary>
        [SerializeField] Transform _visual;

        /// <summary>몸을 막는 콜라이더와 길찾기를 막는 것</summary>
        [SerializeField] Collider _collider;
        [SerializeField] NavMeshObstacle _obstacle;

        /// <summary>덤불 자리에 선 사람을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>솟은 정도 (0~1)</summary>
        float _growth;

        /// <summary>해진 정도 (0~1, 1이면 뚫림)</summary>
        float _worn;

        /// <summary>지는 중인지</summary>
        bool _withering;

        /// <summary>솟아 있는지 (솟는 중도 넣음. 지는 중은 아님)</summary>
        public bool IsUp => gameObject.activeSelf && !_withering;

        /// <summary>길이의 절반 (m)</summary>
        float HalfLength => _length * 0.5f * transform.lossyScale.x;

        #region Init - 현장 규칙을 받음
        /// <param name="field">현장 규칙</param>
        public void Init(FieldService field) => _field = field ?? throw new System.ArgumentNullException(nameof(field));
        #endregion

        #region Rise - 땅에서 솟기 시작함
        public void Rise()
        {
            _growth = 0f;
            _worn = 0f;
            _withering = false;
            Block(false);
            Show();
            gameObject.SetActive(true);
        }
        #endregion

        #region Wither - 지기 시작함 (안 솟아 있으면 아무 일 없음)
        public void Wither()
        {
            if (!IsUp) return;
            _withering = true;
            Block(false);
        }
        #endregion

        #region Wear - 그만큼 해짐. 다 해지면 뚫림 (안 솟아 있으면 아무 일 없음)
        /// <param name="amount">해지는 정도 (1이면 멀쩡한 덤불이 한 번에 뚫림)</param>
        public void Wear(float amount)
        {
            if (!IsUp) return;
            _worn += amount;
            if (_worn >= 1f) Wither();
            else Show();
        }
        #endregion

        #region ClosestPoint - 덤불에서 그 자리와 가장 가까운 곳 (바닥 높이)
        /// <param name="point">볼 자리</param>
        public Vector3 ClosestPoint(Vector3 point)
        {
            // 덤불 가운데에서 본 그 자리 (긴 쪽이 x)
            Vector3 local = Quaternion.Inverse(transform.rotation) * (point - transform.position);
            local = new Vector3(Mathf.Clamp(local.x, -HalfLength, HalfLength), 0f, Mathf.Clamp(local.z, -_width * 0.5f, _width * 0.5f));
            return transform.position + transform.rotation * local;
        }
        #endregion

        #region DistanceTo - 덤불에서 그 자리까지 평면 거리
        /// <param name="point">볼 자리</param>
        public float DistanceTo(Vector3 point) => Vector3.ProjectOnPlane(point - ClosestPoint(point), Vector3.up).magnitude;
        #endregion

        #region Update - 이번 프레임 시간만큼 흐름
        void Update() => Step(Time.deltaTime);
        #endregion

        #region Step - 솟거나 짐. 거의 다 솟으면 그 자리에 선 사람을 밀어내고, 다 솟으면 길을 막음. 다 지면 꺼짐
        /// <param name="dt">흐른 시간 (초)</param>
        void Step(float dt)
        {
            if (dt <= 0f || (!_withering && _growth >= 1f)) return;
            // 지난 높이
            float before = _growth;
            _growth = Mathf.Clamp01(_growth + (_withering ? -dt / WitherSeconds : dt / RiseSeconds));
            Show();
            if (_withering)
            {
                if (_growth <= 0f) gameObject.SetActive(false);
                return;
            }
            if (before < ShoveGrowth && _growth >= ShoveGrowth) Shove();
            if (_growth >= 1f) Block(true);
        }
        #endregion

        #region Shove - 덤불 자리에 선 사람을 서 있는 쪽으로 밀어냄 (갇히지 않게)
        void Shove()
        {
            _field.FindInRadius(FieldTeam.Party, transform.position, HalfLength, _people);
            foreach (FieldUnitController person in _people)
            {
                // 덤불을 가로지르는 쪽으로 본 자리, 덤불에 안 닿는 거리
                float across = Vector3.Dot(person.transform.position - transform.position, transform.forward);
                float clear = _width * 0.5f + person.Radius + ShoveMargin;
                if (Mathf.Abs(across) < clear) person.Push(transform.forward * ((across < 0f ? -clear : clear) - across));
            }
        }
        #endregion

        #region Block - 길을 막거나 틈
        /// <param name="blocked">막을지</param>
        void Block(bool blocked)
        {
            _collider.enabled = blocked;
            _obstacle.enabled = blocked;
        }
        #endregion

        #region Show - 솟은 만큼 높이고, 해진 만큼 낮춤
        void Show() => _visual.localScale = new Vector3(1f, Mathf.Max(0.01f, _growth * Mathf.Lerp(1f, WornHeight, _worn)), 1f);
        #endregion

#if UNITY_EDITOR
        #region DebugStep - 시험에서 시간을 흘림 (꺼져 있으면 Update처럼 안 흐름. 에디터 전용)
        /// <param name="dt">흐른 시간 (초)</param>
        public void DebugStep(float dt)
        {
            if (gameObject.activeSelf) Step(dt);
        }
        #endregion
#endif
    }
}
