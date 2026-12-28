using System;
using UnityEngine;

namespace Mage
{
    /// <summary>현장 편</summary>
    public enum FieldTeam
    {
        /// <summary>마법사와 용병</summary>
        Party,

        /// <summary>적</summary>
        Enemy,
    }

    /// <summary>현장 상태 이상 (주문이 맞은 몸에 검. 값은 FieldUnitController가 정함, 임시)</summary>
    public enum FieldStatus
    {
        /// <summary>없음</summary>
        None,

        /// <summary>화상: 4초 동안 초당 4 피해</summary>
        Burn,

        /// <summary>감전: 3초 동안 초당 2 피해, 이동·공격 30% 느려짐</summary>
        Shock,

        /// <summary>진흙: 5초 동안 이동·공격 50% 느려짐</summary>
        Mud,

        /// <summary>빙결: 2초 동안 못 움직이고 못 때림</summary>
        Freeze,

        /// <summary>구속: 3초 동안 못 움직임 (때리기는 됨)</summary>
        Root,

        /// <summary>식음: 5초 동안 이동·공격 40% 느려짐 (불의 몸이 물에 맞거나 변이한 지역 밖에 있을 때만 걸림)</summary>
        Chill,
    }

    /// <summary>몸이 숨은 정도 (적의 기믹이 정함)</summary>
    public enum FieldCover
    {
        /// <summary>드러나 있음</summary>
        Open,

        /// <summary>모험가가 상대하지 않음: 숨어서 다가오는 표범은 못 알아채고, 절벽에 오른 산양은 못 닿음. 플레이어는 겨누고 맞힐 수 있음</summary>
        Unnoticed,

        /// <summary>굴이나 물속에 들어감: 아무도 못 겨누고 못 맞힘</summary>
        Inside,
    }

    /// <summary>현장에서 맞고 죽는 몸 하나 (마법사·용병·적 공통): 편, 체력, 받는 피해 배율, 무기를 들었는지, 숨은 정도, 상태 이상(지속 피해·이동·공격 빠르기), 무기 강화(때리는 피해 배율)·돌 피부(받는 피해 배율) 남은 시간, 맞음·주문에 맞음(원소)·밀려남·죽음·상태 이상 바뀜 알림. 북의 효과(이동·공격 빠르기)는 FieldUnitController.Drum.cs, 몬스터에게 잡히는 것은 Hold.cs, 발소리는 Footstep.cs, 불의 몸은 Fiery.cs. 움직임은 같은 오브젝트의 다른 Controller가 함</summary>
    public sealed partial class FieldUnitController : MonoBehaviour
    {
        /// <summary>사람이 밀려날 때 미끄러지는 속도 (m/s, 임시). 적은 안 미끄러지고 바로 옮겨짐</summary>
        public const float PushSpeed = 15f;

        /// <summary>몸 반지름 최솟값 (m)</summary>
        const float MinRadius = 0.05f;

        /// <summary>지속 피해 간격 (초)</summary>
        const float TickSeconds = 1f;

        /// <summary>지속 피해 간격 끝을 같은 프레임으로 치는 여유 (초. 마지막 피해가 안 빠지게)</summary>
        const float TickSlack = 0.001f;

        /// <summary>상태 이상 수 (None 포함)</summary>
        static readonly int StatusCount = Enum.GetValues(typeof(FieldStatus)).Length;

        /// <summary>편 (인스펙터에서만 정함)</summary>
        [SerializeField] FieldTeam _team;

        /// <summary>몸 반지름 (m). 공격 거리·범위 피해에 더함. 적은 크기에 맞춰 코드가 바꿈</summary>
        [SerializeField, Min(MinRadius)] float _radius = 0.4f;

        /// <summary>겨눌 높이 (m, 발밑 기준)</summary>
        [SerializeField, Min(0f)] float _aimHeight = 1f;

        /// <summary>상태 이상마다 남은 시간 (초, 0이면 안 걸림)</summary>
        readonly float[] _statusLeft = new float[StatusCount];

        /// <summary>상태 이상마다 다음 지속 피해까지 (초)</summary>
        readonly float[] _tickLeft = new float[StatusCount];

        /// <summary>상태 이상을 건 몸 (지속 피해 출처. 없으면 null)</summary>
        FieldUnitController _statusSource;

        /// <summary>무기 강화 남은 시간 (초)</summary>
        float _enhanceLeft;

        /// <summary>무기 강화 때리는 피해 배율</summary>
        float _enhanceScale = 1f;

        /// <summary>돌 피부 남은 시간 (초)</summary>
        float _guardLeft;

        /// <summary>돌 피부 받는 피해 배율</summary>
        float _guardScale = 1f;

        /// <summary>편</summary>
        public FieldTeam Team => _team;

        /// <summary>몸 반지름 (m)</summary>
        public float Radius => _radius;

        /// <summary>최대 체력</summary>
        public float MaxHp { get; private set; }

        /// <summary>지금 체력</summary>
        public float Hp { get; private set; }

        /// <summary>살아 있는지</summary>
        public bool IsAlive => Hp > 0f;

        /// <summary>여기까지만 체력을 되찾음 (전체 체력 대비, 0~1. 보통 1. 슬라임 퀸은 떨어져 나올 때마다 낮아짐)</summary>
        public float HealCap { get; set; } = 1f;

        /// <summary>받는 피해 배율 (방호막이면 1보다 작음)</summary>
        public float DamageScale { get; set; } = 1f;

        /// <summary>무기를 들었는지 (무기 강화를 받을 수 있음. 용병·무기 든 적은 그 Controller가 켬)</summary>
        public bool Armed { get; private set; }

        /// <summary>숨은 정도 (보통은 드러나 있음. 체력을 되돌려도 안 바뀜)</summary>
        public FieldCover Cover { get; set; }

        /// <summary>때리는 피해 배율 (무기 강화 중이면 1보다 큼)</summary>
        public float AttackScale => _enhanceLeft > 0f ? _enhanceScale : 1f;

        /// <summary>땅에 따른 이동 빠르기 배율 (산 오르막이면 1보다 작음. 밟은 땅 캡슐이 정함)</summary>
        public float GroundScale { get; set; } = 1f;

        /// <summary>이동 빠르기 배율 (상태 이상 중 가장 느린 것에 북의 효과와 땅 배율을 곱함. 0이면 못 움직임)</summary>
        public float MoveScale
        {
            get
            {
                // 가장 느린 배율
                float scale = 1f;
                for (int i = 1; i < StatusCount; i++)
                    if (_statusLeft[i] > 0f) scale = Mathf.Min(scale, StatusMoveScale((FieldStatus)i));
                return scale * DrumScale * GroundScale * SnagScale;
            }
        }

        /// <summary>공격 빠르기 배율 (상태 이상 중 가장 느린 것에 북의 효과를 곱함. 0이면 못 때림. 공격 간격·준비가 이 배율로 흐름)</summary>
        public float AttackRate
        {
            get
            {
                // 가장 느린 배율
                float rate = 1f;
                for (int i = 1; i < StatusCount; i++)
                    if (_statusLeft[i] > 0f) rate = Mathf.Min(rate, StatusAttackRate((FieldStatus)i));
                return rate * DrumScale;
            }
        }

        /// <summary>몸이 납작해지거나 부푼 배율 (겨눌 높이에 곱함. 보통 1)</summary>
        public float Height { get; set; } = 1f;

        /// <summary>겨눌 점 (월드)</summary>
        public Vector3 AimPoint => transform.position + Vector3.up * (_aimHeight * Height);

        /// <summary>맞음 (맞은 몸, 실제 피해, 때린 몸. 때린 몸이 없으면 null)</summary>
        public event Action<FieldUnitController, float, FieldUnitController> Damaged;

        /// <summary>주문에 맞음 (맞은 몸, 주문 원소, 쓴 몸). 피해가 없는 주문·터짐 둘레·필드 안(0.5초마다)도 알림. 원소가 여럿이면 다 켜짐, 원소 룬이 없는 주문(구속·서리)은 None. 이 주문으로 죽었으면 안 알림 (죽음 알림만)</summary>
        public event Action<FieldUnitController, SpellElement, FieldUnitController> SpellHit;

        /// <summary>칼에 베임 (이 몸). 벤 피해로 죽었으면 안 알림</summary>
        public event Action<FieldUnitController> Cut;

        /// <summary>밀려남 (밀 거리·방향, 월드). 움직임을 맡은 Controller가 그만큼 옮김</summary>
        public event Action<Vector3> Pushed;

        /// <summary>죽음 (죽은 몸)</summary>
        public event Action<FieldUnitController> Died;

        /// <summary>상태 이상이나 북의 효과가 걸리거나 풀림 (이 몸). 움직임을 맡은 Controller가 속도·색을 맞춤</summary>
        public event Action<FieldUnitController> StatusChanged;

        #region Init - 체력을 다 채우고 되찾는 한도·피해 배율·상태 이상·무기 강화·돌 피부·북의 효과를 되돌림
        /// <param name="maxHp">최대 체력 (0보다 큼)</param>
        public void Init(float maxHp)
        {
            if (maxHp <= 0f) throw new ArgumentOutOfRangeException(nameof(maxHp), maxHp, "최대 체력은 0보다 커야 함");
            MaxHp = maxHp;
            Hp = maxHp;
            HealCap = 1f;
            DamageScale = 1f;
            ClearTimed();
        }
        #endregion

        #region InitDead - 이미 죽은 몸으로 둠 (다시 들어갈 때 시체. 알림 없음)
        /// <param name="maxHp">최대 체력 (0보다 큼)</param>
        public void InitDead(float maxHp)
        {
            Init(maxHp);
            Hp = 0f;
        }
        #endregion

        #region SetRadius - 몸 반지름을 바꿈 (적 크기)
        /// <param name="radius">새 반지름 (m)</param>
        public void SetRadius(float radius) => _radius = Mathf.Max(MinRadius, radius);
        #endregion

        #region SetArmed - 무기를 들었는지 정함 (용병·적 Controller가 Init에서)
        /// <param name="armed">무기를 들었는지</param>
        public void SetArmed(bool armed) => Armed = armed;
        #endregion

        #region HasStatus - 그 상태 이상이 걸려 있는지
        /// <param name="status">상태 이상</param>
        public bool HasStatus(FieldStatus status) => status != FieldStatus.None && _statusLeft[(int)status] > 0f;
        #endregion

        #region ApplyStatus - 살아 있으면 상태 이상을 검 (걸려 있으면 시간만 처음부터, 지속 피해 간격은 그대로). 새로 걸렸으면 알림. 빙결이면 북의 효과도 풀림
        /// <param name="status">상태 이상 (None이면 무시)</param>
        /// <param name="source">건 몸 (지속 피해 출처, 없으면 null)</param>
        public void ApplyStatus(FieldStatus status, FieldUnitController source)
        {
            if (status == FieldStatus.None || !IsAlive) return;
            // 상태 이상 칸
            int index = (int)status;
            // 이미 걸려 있었는지
            bool had = _statusLeft[index] > 0f;
            _statusLeft[index] = StatusSeconds(status);
            if (!had) _tickLeft[index] = TickSeconds;
            _statusSource = source;
            if (status == FieldStatus.Freeze) _drumLeft = 0f;
            if (!had) StatusChanged?.Invoke(this);
        }
        #endregion

        #region Enhance - 살아 있으면 무기 강화 (때리는 피해 배율, 시간은 처음부터)
        /// <param name="scale">때리는 피해 배율</param>
        /// <param name="seconds">지속 (초)</param>
        public void Enhance(float scale, float seconds)
        {
            if (!IsAlive || seconds <= 0f) return;
            _enhanceScale = Mathf.Max(0f, scale);
            _enhanceLeft = seconds;
        }
        #endregion

        #region Guard - 살아 있으면 돌 피부 (받는 피해 배율, 시간은 처음부터. 방호막 배율과 곱함)
        /// <param name="scale">받는 피해 배율</param>
        /// <param name="seconds">지속 (초)</param>
        public void Guard(float scale, float seconds)
        {
            if (!IsAlive || seconds <= 0f) return;
            _guardScale = Mathf.Max(0f, scale);
            _guardLeft = seconds;
        }
        #endregion

        #region TakeDamage - 살아 있으면 때린 몸의 무기 강화·받는 피해 배율·돌 피부를 곱해 체력을 깎고 맞음 알림. 0이 되면 상태 이상을 풀고, 잡혀 있었으면 풀려나고, 죽음 알림
        /// <param name="amount">피해 (0 이하면 무시)</param>
        /// <param name="source">때린 몸 (없으면 null)</param>
        public void TakeDamage(float amount, FieldUnitController source)
        {
            if (!IsAlive || amount <= 0f) return;
#if UNITY_EDITOR
            // 디버그 패널 무적 (에디터 전용)
            if (DebugInvincible) return;
#endif
            // 받는 피해 배율 (돌 피부 중이면 곱함)
            float guard = _guardLeft > 0f ? _guardScale : 1f;
            // 실제로 깎는 피해 (배율 적용, 남은 체력까지만)
            float dealt = Mathf.Min(Hp, amount * (source != null ? source.AttackScale : 1f) * DamageScale * guard);
            Hp -= dealt;
            Damaged?.Invoke(this, dealt, source);
            if (Hp > 0f) return;
            Hp = 0f;
            ClearTimed();
            if (IsWebbed) _cocoon.Unwrap();
            // 잡힌 채 쓰러지면 발밑 땅에 놓임
            Free(IsHeld ? FieldService.Sample(FieldService.Below(transform.position)) : transform.position);
            Died?.Invoke(this);
        }
        #endregion

        #region Heal - 살아 있으면 체력이 참 (되찾는 한도까지. 벌써 그보다 많으면 그대로. 나무에 숨은 드라이어드, 슬라임을 합친 퀸)
        /// <param name="amount">차는 체력</param>
        public void Heal(float amount)
        {
            if (IsAlive) Hp = Mathf.Max(Hp, Mathf.Min(MaxHp * HealCap, Hp + amount));
        }
        #endregion

        #region TakeCut - 칼에 베임: 피해를 받고, 아직 살아 있으면 베임 알림 (모험가가 붙어서 때릴 때)
        /// <param name="amount">피해</param>
        /// <param name="source">벤 몸</param>
        public void TakeCut(float amount, FieldUnitController source)
        {
            if (!IsAlive) return;
            TakeDamage(amount, source);
            if (IsAlive) Cut?.Invoke(this);
        }
        #endregion

        #region TakeSpell - 살아 있으면 주문에 맞음: 피해 → 상태 이상 → (아직 살아 있으면) 맞은 원소 알림. 불의 몸이면 피해와 상태 이상이 달라짐
        /// <param name="damage">피해 (0이면 상태 이상만)</param>
        /// <param name="status">거는 상태 이상 (없으면 None)</param>
        /// <param name="element">주문 원소 (원소 룬이 없으면 None)</param>
        /// <param name="source">쓴 몸 (없으면 null)</param>
        public void TakeSpell(float damage, FieldStatus status, SpellElement element, FieldUnitController source)
        {
            if (!IsAlive) return;
            Temper(element, ref damage, ref status);
            TakeDamage(damage, source);
            ApplyStatus(status, source);
            if (IsAlive) SpellHit?.Invoke(this, element, source);
        }
        #endregion

        #region Push - 살아 있으면 밀려남 알림 (물 주문, 홉고블린의 몽둥이)
        /// <param name="offset">밀 거리·방향 (월드)</param>
        public void Push(Vector3 offset)
        {
            if (IsAlive) Pushed?.Invoke(offset);
        }
        #endregion

        #region Update - 이번 프레임 시간만큼 흐름
        void Update() => Step(Time.deltaTime);
        #endregion

        #region Step - 멈췄으면 안 함. 발소리를 재고, 무기 강화·돌 피부·북의 효과 시간을 줄이고, 상태 이상마다 지속 피해(1초마다)·남은 시간. 풀린 상태 이상이나 북의 효과가 있으면 알림
        /// <param name="dt">흐를 시간 (초)</param>
        void Step(float dt)
        {
            if (dt <= 0f || !IsAlive) return;
            if (_team == FieldTeam.Party) UpdateFootstep(dt);
            if (_enhanceLeft > 0f) _enhanceLeft -= dt;
            if (_guardLeft > 0f) _guardLeft -= dt;
            if (_snagLeft > 0f) _snagLeft -= dt;
            // 이번 프레임에 풀린 것이 있는지
            bool ended = HearsDrum && _drumLeft <= dt;
            _drumLeft = Mathf.Max(0f, _drumLeft - dt);
            for (int i = 1; i < StatusCount; i++)
            {
                if (_statusLeft[i] <= 0f) continue;
                // 초당 지속 피해
                float damagePerSecond = StatusDamagePerSecond((FieldStatus)i);
                if (damagePerSecond > 0f)
                {
                    _tickLeft[i] -= dt;
                    if (_tickLeft[i] <= TickSlack)
                    {
                        _tickLeft[i] += TickSeconds;
                        TakeDamage(damagePerSecond * TickSeconds, _statusSource);
                        if (!IsAlive) return;
                    }
                }
                _statusLeft[i] -= dt;
                if (_statusLeft[i] > 0f) continue;
                _statusLeft[i] = 0f;
                ended = true;
            }
            if (ended) StatusChanged?.Invoke(this);
        }
        #endregion

        #region ClearTimed - 상태 이상·무기 강화·돌 피부·북의 효과를 다 풂 (걸린 상태 이상이나 북의 효과가 있었으면 알림)
        void ClearTimed()
        {
            // 걸린 것이 있었는지
            bool had = HearsDrum;
            for (int i = 0; i < StatusCount; i++)
            {
                if (_statusLeft[i] > 0f) had = true;
                _statusLeft[i] = 0f;
                _tickLeft[i] = 0f;
            }
            _statusSource = null;
            _enhanceLeft = 0f;
            _enhanceScale = 1f;
            _guardLeft = 0f;
            _guardScale = 1f;
            _drumLeft = 0f;
            if (had) StatusChanged?.Invoke(this);
        }
        #endregion

        #region StatusSeconds - 상태 이상 지속 (초, 임시)
        /// <param name="status">상태 이상</param>
        static float StatusSeconds(FieldStatus status) => status switch
        {
            FieldStatus.Burn => 4f,
            FieldStatus.Shock => 3f,
            FieldStatus.Mud => 5f,
            FieldStatus.Freeze => 2f,
            FieldStatus.Root => 3f,
            FieldStatus.Chill => 5f,
            _ => 0f,
        };
        #endregion

        #region StatusDamagePerSecond - 상태 이상 초당 지속 피해 (임시. 화상 4, 감전 2)
        /// <param name="status">상태 이상</param>
        static float StatusDamagePerSecond(FieldStatus status) => status switch
        {
            FieldStatus.Burn => 4f,
            FieldStatus.Shock => 2f,
            _ => 0f,
        };
        #endregion

        #region StatusMoveScale - 상태 이상 이동 빠르기 배율 (임시. 감전 0.7, 진흙 0.5, 식음 0.6, 빙결·구속 0)
        /// <param name="status">상태 이상</param>
        static float StatusMoveScale(FieldStatus status) => status switch
        {
            FieldStatus.Shock => 0.7f,
            FieldStatus.Mud => 0.5f,
            FieldStatus.Freeze => 0f,
            FieldStatus.Root => 0f,
            FieldStatus.Chill => 0.6f,
            _ => 1f,
        };
        #endregion

        #region StatusAttackRate - 상태 이상 공격 빠르기 배율 (임시. 감전 0.7, 진흙 0.5, 식음 0.6, 빙결 0, 구속은 그대로)
        /// <param name="status">상태 이상</param>
        static float StatusAttackRate(FieldStatus status) => status switch
        {
            FieldStatus.Shock => 0.7f,
            FieldStatus.Mud => 0.5f,
            FieldStatus.Freeze => 0f,
            FieldStatus.Chill => 0.6f,
            _ => 1f,
        };
        #endregion
    }
}
