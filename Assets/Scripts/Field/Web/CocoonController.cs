using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>사람 몸에 감긴 거미줄: 5초 동안 스스로 풀거나, 다른 사람이 풀어 주거나, 불에 타면 없어짐. 가만히 있으면 아무도 안 노리고, 스스로 풀거나 주문으로 몬스터를 때리면 드러나서 물림. 물리면 스스로 풀던 것이 끊김. 굴에 묶였으면 1분마다 체력의 10%를 잃음 (감은 몬스터가 프리팹을 넘기고 몸이 붙여 줌)</summary>
    public sealed class CocoonController : MonoBehaviour
    {
        /// <summary>푸는 시간 (초. 스스로 풀 때와 다른 사람이 풀어 줄 때가 같음)</summary>
        public const float UnwrapSeconds = 5f;

        /// <summary>풀어 줄 수 있는 거리 (m)</summary>
        const float HelpDistance = 2.5f;

        /// <summary>풀어 주는 사람이 이만큼 움직이면 끊김 (m)</summary>
        const float HelpSlack = 0.5f;

        /// <summary>불 주문이 떨어진 자리에서 이 안이면 탐 (m, 임시)</summary>
        const float FireDistance = 2f;

        /// <summary>주문으로 몬스터를 때린 다음 드러나 있는 시간 (초, 임시)</summary>
        const float ExposedSeconds = 4f;

        /// <summary>스스로 푸는 동안 거미줄이 흔들리는 간격 (초)</summary>
        const float ShakeSeconds = 1f;

        /// <summary>굴에 묶인 동안 체력을 잃는 간격 (초)</summary>
        const float DrainSeconds = 5f;

        /// <summary>굴에 묶인 동안 1분에 잃는 체력 (최대 체력 대비)</summary>
        const float DrainPerMinute = 0.1f;

        /// <summary>1분 (초)</summary>
        const float MinuteSeconds = 60f;

        /// <summary>다 풀렸을 때 거미줄 도형의 높이 배율 (푸는 만큼 내려감)</summary>
        const float LowScale = 0.2f;

        /// <summary>안내 글 테이블</summary>
        static readonly TableReference Table = "Field";

        /// <summary>안내 글 키 (풀기, 푸는 중 남은 초)</summary>
        const string FreeKey = "field.web_free";
        const string FreeingKey = "field.web_freeing";

        /// <summary>바라보고 F를 누를 지점 (안내 글도 여기)</summary>
        [SerializeField] InteractPointView _point;

        /// <summary>거미줄 도형</summary>
        [SerializeField] Transform _visual;

        /// <summary>감긴 몸</summary>
        FieldUnitController _owner;

        /// <summary>현장 규칙</summary>
        FieldService _field;

        /// <summary>풀어 주는 사람 (없으면 null)과 풀기 시작한 자리</summary>
        FieldUnitController _helper;
        Vector3 _helpFrom;

        /// <summary>푼 시간 (초)</summary>
        float _progress;

        /// <summary>드러나 있는 남은 시간 (초, 주문으로 때린 다음)</summary>
        float _exposedLeft;

        /// <summary>다음에 거미줄이 흔들릴 때까지 (초)</summary>
        float _shakeLeft;

        /// <summary>굴에 묶였는지</summary>
        bool _tied;

        /// <summary>다음에 체력을 잃을 때까지 (초)</summary>
        float _drainLeft;

        /// <summary>감겨 있는지</summary>
        public bool IsWrapped { get; private set; }

        /// <summary>스스로 푸는 중인지</summary>
        public bool IsStruggling { get; private set; }

        /// <summary>가만히 안 있는지 (스스로 풀거나, 방금 주문으로 몬스터를 때림). 그러면 물림</summary>
        public bool IsRestless => IsStruggling || _exposedLeft > 0f;

        /// <summary>다 풀릴 때까지 남은 시간 (초, 올림)</summary>
        public int SecondsLeft => Mathf.CeilToInt(UnwrapSeconds - _progress);

        /// <summary>바라보고 F를 누를 지점</summary>
        public InteractPointView Point => _point;

        /// <summary>다른 사람이 풀어 주는 중인지: 살아서 처음 자리에 가만히 있고 손이 닿음 (맞아도 안 끊김)</summary>
        bool IsHelped => _helper != null && _helper.IsAlive && !_helper.IsHeld && (_helper.transform.position - _helpFrom).sqrMagnitude <= HelpSlack * HelpSlack
            && FieldService.Distance(_helper.transform.position, _owner.transform.position) <= HelpDistance;

        #region Wrap - 그 몸에 감김: 처음부터 다시 셈. 불 주문이 떨어지는지와 물리는지 듣기 시작
        /// <param name="owner">감긴 몸</param>
        /// <param name="field">현장 규칙</param>
        public void Wrap(FieldUnitController owner, FieldService field)
        {
            Unlisten();
            _owner = owner != null ? owner : throw new System.ArgumentNullException(nameof(owner));
            _field = field ?? throw new System.ArgumentNullException(nameof(field));
            IsWrapped = true;
            IsStruggling = false;
            _helper = null;
            _progress = 0f;
            _exposedLeft = 0f;
            _tied = false;
            gameObject.SetActive(true);
            _field.SpellLanded += OnSpellLanded;
            _owner.Damaged += OnDamaged;
            Show();
        }
        #endregion

        #region Unwrap - 풀림: 몬스터가 잡고 있지 않으면 바로 움직일 수 있음 (잡고 있으면 그 몬스터가 놓을 때). 안 감겨 있으면 아무 일 없음
        public void Unwrap()
        {
            if (!IsWrapped) return;
            IsWrapped = false;
            IsStruggling = false;
            Unlisten();
            gameObject.SetActive(false);
            if (_owner.Holder == null) _owner.Free(_owner.transform.position);
            _owner.ReportWeb();
        }
        #endregion

        #region Burn - 불에 타서 바로 풀림. 감긴 사람은 화상을 입음
        public void Burn()
        {
            if (!IsWrapped) return;
            Unwrap();
            _owner.ApplyStatus(FieldStatus.Burn, null);
        }
        #endregion

        #region Tie - 굴에 묶임: 이제부터 체력을 잃음
        public void Tie()
        {
            _tied = true;
            _drainLeft = DrainSeconds;
        }
        #endregion

        #region Struggle - 스스로 풀기 시작하거나 그만두고 가만히 있음
        /// <param name="on">스스로 푸는지</param>
        public void Struggle(bool on)
        {
            if (!IsWrapped || IsStruggling == on) return;
            IsStruggling = on;
            _shakeLeft = 0f;
            Show();
        }
        #endregion

        #region Help - 다른 사람이 앞에서 풀어 주기 시작함 (몬스터가 잡고 있거나, 벌써 누가 풀어 주고 있으면 아무 일 없음)
        /// <param name="helper">풀어 주는 사람</param>
        public void Help(FieldUnitController helper)
        {
            if (!IsWrapped || helper == null || helper == _owner || _owner.Holder != null || IsHelped) return;
            _helper = helper;
            _helpFrom = helper.transform.position;
            Show();
        }
        #endregion

        #region Expose - 주문으로 몬스터를 때림: 잠깐 드러나서 물림
        public void Expose() => _exposedLeft = ExposedSeconds;
        #endregion

        #region Update - 이번 프레임 시간만큼 흐름
        void Update() => Step(Time.deltaTime);
        #endregion

        #region Step - 묶였으면 체력을 잃고, 누가 푸는 중이면 푼 시간이 쌓임 (아무도 안 풀면 처음부터). 다 풀었으면 풀림. 스스로 풀면 거미줄이 흔들림
        /// <param name="dt">흐른 시간 (초)</param>
        void Step(float dt)
        {
            if (!IsWrapped || dt <= 0f) return;
            if (_tied) Drain(dt);
            if (!IsWrapped) return;
            _exposedLeft -= dt;
            if (!IsHelped) _helper = null;
            _owner.Cover = IsRestless ? FieldCover.Open : FieldCover.Inside;
            if (IsStruggling) Shake(dt);
            // 지금 보이는 남은 초
            int shown = SecondsLeft;
            _progress = IsStruggling || _helper != null ? _progress + dt : 0f;
            if (_progress >= UnwrapSeconds) Unwrap();
            else if (SecondsLeft != shown) Show();
        }
        #endregion

        #region Drain - 묶인 채 5초마다 체력을 잃음 (1분에 10%)
        /// <param name="dt">흐른 시간 (초)</param>
        void Drain(float dt)
        {
            _drainLeft -= dt;
            if (_drainLeft > 0f) return;
            _drainLeft += DrainSeconds;
            _owner.TakeDamage(_owner.MaxHp * DrainPerMinute * DrainSeconds / MinuteSeconds, null);
        }
        #endregion

        #region Shake - 스스로 푸는 동안 1초마다 거미줄이 흔들림을 알림 (둘레 거미가 와서 묾)
        /// <param name="dt">흐른 시간 (초)</param>
        void Shake(float dt)
        {
            _shakeLeft -= dt;
            if (_shakeLeft > 0f) return;
            _shakeLeft += ShakeSeconds;
            _field.ReportWebShaken(_owner.transform.position);
        }
        #endregion

        #region Show - 푼 만큼 도형을 낮추고, 안내 글(풀기 / 푸는 중 남은 초)을 바꾸고, 바뀌었다고 알림 (값을 먼저 넣고 문구를 바꿈)
        void Show()
        {
            if (_visual != null) _visual.localScale = new Vector3(1f, Mathf.Lerp(1f, LowScale, _progress / UnwrapSeconds), 1f);
            if (_point != null)
            {
                // 안내 글
                LocalizedString label = _point.Label;
                label.Arguments = new object[] { SecondsLeft };
                label.SetReference(Table, IsStruggling || _helper != null ? FreeingKey : FreeKey);
            }
            _owner.ReportWeb();
        }
        #endregion

        #region OnSpellLanded - 불 주문이 가까이 떨어지면 탐 (누가 쐈든)
        /// <param name="position">떨어진 자리</param>
        /// <param name="element">주문의 원소</param>
        void OnSpellLanded(Vector3 position, SpellElement element)
        {
            if ((element & SpellElement.Fire) != 0 && FieldService.SameLevel(position, _owner.transform.position) && FieldService.Distance(position, _owner.transform.position) <= FireDistance) Burn();
        }
        #endregion

        #region OnDamaged - 몬스터에게 물림: 스스로 풀던 것이 끊기고 처음부터. 다시 가만히 있는 것이 됨
        /// <param name="unit">맞은 몸 (감긴 사람)</param>
        /// <param name="amount">받은 피해</param>
        /// <param name="source">때린 몸 (없으면 null)</param>
        void OnDamaged(FieldUnitController unit, float amount, FieldUnitController source)
        {
            if (source == null || source.Team == _owner.Team) return;
            _exposedLeft = 0f;
            Struggle(false);
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (_field != null) _field.SpellLanded -= OnSpellLanded;
            if (_owner != null) _owner.Damaged -= OnDamaged;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy() => Unlisten();
        #endregion

#if UNITY_EDITOR
        #region DebugStep - 시험에서 시간을 흘림 (에디터 전용)
        /// <param name="dt">흐른 시간 (초)</param>
        public void DebugStep(float dt) => Step(dt);
        #endregion
#endif
    }
}
