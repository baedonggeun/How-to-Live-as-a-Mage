using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>거미굴 안팎에 친 거미줄 하나: 안에 든 사람이 느려지고, 들어설 때마다 굴의 거미가 알아채고 가끔 발이 묶임. 바닥에 둥글게 친 것은 밟고 지나가고, 나무에 세로로 건 것은 길을 막음 (콜라이더와 길찾기 장애물이 막음). 불 주문이나 횃불에 타면 없어지고 매단 나무도 같이 탐 (태우는 것은 건드린 것이 아니라서 거미가 모름)</summary>
    public sealed class WebController : MonoBehaviour
    {
        /// <summary>안에 든 사람을 보는 간격 (초)</summary>
        const float CheckSeconds = 0.2f;

        /// <summary>거미줄 위 이동 빠르기 배율 (임시)</summary>
        const float SlowScale = 0.6f;

        /// <summary>느려지는 것이 남는 시간 (초, 보는 간격보다 조금 김)</summary>
        const float SlowSeconds = 0.3f;

        /// <summary>불 주문이 거미줄에서 이 안에 떨어지면 탐 (m. 던진 주문은 겨눈 자리에 조금 못 미쳐 떨어짐. 거미줄이 더 넓으면 그만큼)</summary>
        const float FireDistance = 2f;

        /// <summary>거미줄이 덮은 반지름 (m. 세로로 건 것이면 앞뒤로 이만큼 다가가면 건드린 것)</summary>
        [SerializeField, Min(0.1f)] float _radius = 2f;

        /// <summary>세로로 건 거미줄의 절반 길이 (m, 자기 x축을 따라. 바닥에 친 것이면 0)</summary>
        [SerializeField, Min(0f)] float _halfLength;

        /// <summary>거미줄을 매단 나무 (어느 쪽이 타든 같이 탐. 없으면 비움)</summary>
        [SerializeField] GroveTreeController _tree;

        /// <summary>건드렸을 때 발이 묶이는 확률 (0~1, 임시)</summary>
        [SerializeField, Range(0f, 1f)] float _rootChance = 0.2f;

        /// <summary>지금 안에 든 사람과 지난번에 안에 있던 사람 (다시 씀)</summary>
        List<FieldUnitController> _inside = new();
        List<FieldUnitController> _before = new();

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>다음에 볼 때까지 (초)</summary>
        float _checkLeft;

        /// <summary>거미줄이 덮은 반지름 (m)</summary>
        public float Radius => _radius;

        /// <summary>쳐져 있는지 (탔거나, 비에 끊겼거나, 아직 안 쳤으면 아님)</summary>
        public bool IsWoven => gameObject.activeSelf;

        /// <summary>탐 (이 거미줄. 비에 끊긴 것은 안 알림)</summary>
        public event System.Action<WebController> Burnt;

        #region Init - 현장 규칙을 받고 불 주문이 떨어지는지, 매단 나무가 타는지 듣기 시작
        /// <param name="field">현장 규칙</param>
        public void Init(FieldService field)
        {
            _field = field ?? throw new System.ArgumentNullException(nameof(field));
            _field.SpellLanded += OnSpellLanded;
            if (_tree != null) _tree.Burnt += OnTreeBurnt;
        }
        #endregion

        #region Weave - 거미줄을 침 (벌써 쳐져 있으면 그대로)
        public void Weave() => gameObject.SetActive(true);
        #endregion

        #region Cut - 끊겨 없어짐 (비가 왔거나, 아직 여기까지 안 넓어짐)
        public void Cut()
        {
            _before.Clear();
            gameObject.SetActive(false);
        }
        #endregion

        #region Burn - 타서 없어지고, 매단 나무도 탐 (거미는 모름). 안 쳐져 있으면 아무 일 없음
        public void Burn()
        {
            if (!IsWoven) return;
            Cut();
            if (_tree != null) _tree.Burn();
            Burnt?.Invoke(this);
        }
        #endregion

        #region ClosestPoint - 거미줄에서 그 자리와 가장 가까운 곳 (바닥에 친 것이면 가운데)
        /// <param name="point">볼 자리</param>
        public Vector3 ClosestPoint(Vector3 point) => transform.position + transform.right * Mathf.Clamp(Vector3.Dot(point - transform.position, transform.right), -_halfLength, _halfLength);
        #endregion

        #region Update - 이번 프레임 시간만큼 흐름
        void Update() => Step(Time.deltaTime);
        #endregion

        #region Step - 0.2초마다 안에 든 사람을 느려지게 하고, 새로 들어선 사람은 건드린 것으로 침
        /// <param name="dt">흐른 시간 (초)</param>
        void Step(float dt)
        {
            if (_field == null || dt <= 0f) return;
            _checkLeft -= dt;
            if (_checkLeft > 0f) return;
            _checkLeft = CheckSeconds;
            _field.FindInRadius(FieldTeam.Party, transform.position, _halfLength + _radius, _inside);
            for (int i = _inside.Count - 1; i >= 0; i--)
                if (DistanceTo(_inside[i].transform.position) > _radius + _inside[i].Radius) _inside.RemoveAt(i);
            foreach (FieldUnitController unit in _inside)
            {
                if (unit.IsHeld) continue;
                unit.Snag(SlowScale, SlowSeconds);
                if (!_before.Contains(unit)) Touch(unit);
            }
            (_inside, _before) = (_before, _inside);
        }
        #endregion

        #region DistanceTo - 거미줄에서 그 자리까지 거리 (m)
        /// <param name="point">볼 자리</param>
        float DistanceTo(Vector3 point) => FieldService.Distance(ClosestPoint(point), point);
        #endregion

        #region Touch - 건드림: 거미줄이 흔들려 굴의 거미가 알아채고, 가끔 발이 묶임
        /// <param name="unit">건드린 사람</param>
        void Touch(FieldUnitController unit)
        {
            _field.ReportWebShaken(unit.transform.position);
            if (Random.value < _rootChance) unit.ApplyStatus(FieldStatus.Root, null);
        }
        #endregion

        #region OnSpellLanded - 불 주문이 이 거미줄에 떨어지면 탐
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문의 원소</param>
        void OnSpellLanded(Vector3 position, SpellElement element)
        {
            if ((element & SpellElement.Fire) != 0 && FieldService.SameLevel(position, transform.position) && DistanceTo(position) <= Mathf.Max(_radius, FireDistance)) Burn();
        }
        #endregion

        #region OnTreeBurnt - 매단 나무가 탐 (나무 알림): 같이 탐
        /// <param name="tree">탄 나무</param>
        void OnTreeBurnt(GroveTreeController tree) => Burn();
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy()
        {
            if (_field != null) _field.SpellLanded -= OnSpellLanded;
            if (_tree != null) _tree.Burnt -= OnTreeBurnt;
        }
        #endregion

#if UNITY_EDITOR
        #region DebugStep - 시험에서 시간을 흘림 (에디터 전용)
        /// <param name="dt">흐른 시간 (초)</param>
        public void DebugStep(float dt) => Step(dt);
        #endregion
#endif
    }
}
