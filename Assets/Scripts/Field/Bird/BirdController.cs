using System;
using UnityEngine;

namespace Mage
{
    /// <summary>새 한 마리의 몸 (체력 1, 모험가는 상대하지 않음). 스스로 정하는 것은 없고, 새 캡슐이 매 프레임 할 일을 부름: 앉기, 놀라 날아가기, 하늘의 그 자리로 따라가기, 떨어져 고기로 눕기</summary>
    public sealed class BirdController : MonoBehaviour
    {
        /// <summary>날개를 치는 빠르기 (라디안/초)</summary>
        const float FlapSpeed = 18f;

        /// <summary>날개를 치는 폭 (도)</summary>
        const float FlapAngle = 45f;

        /// <summary>앉아서 접은 날개: 뒤로 젖힌 각도와 몸 옆에 세운 각도 (도), 줄어든 길이 (비율)</summary>
        const float FoldAngle = 80f;
        const float FoldTurn = 80f;
        const float FoldLength = 0.55f;

        /// <summary>떨어지며 빨라지는 정도 (m/s², 마법사가 떨어지는 것과 같음)</summary>
        const float DropGravity = 20f;

        /// <summary>떨어지며 도는 속도 (도/초)</summary>
        const float TumbleSpeed = 540f;

        /// <summary>가는 쪽으로 돌아보는 속도 (도/초)</summary>
        const float TurnSpeed = 240f;

        /// <summary>하늘에서 땅을 넘을 때 띄우는 높이 (m)</summary>
        public const float Clearance = 10f;

        /// <summary>앞길을 내다보는 거리 (m), 그 사이에서 땅을 보는 곳 수, 다 와서 그대로 내려가는 거리 (m. 동굴 어귀)</summary>
        const float AheadDistance = 60f;
        const int AheadPoints = 7;
        const float NearDistance = 8f;

        /// <summary>앞길을 다시 내다보는 간격 (초. 새마다 때가 달라서 한 프레임에 안 몰림)</summary>
        const float LookSeconds = 0.25f;

        /// <summary>하늘에서 오르내리는 속도 (m/s)</summary>
        const float ClimbSpeed = 18f;

        /// <summary>날아오를 때 비탈에서 띄우는 높이 (m)</summary>
        const float LeaveClearance = 2f;

        /// <summary>체력·편 (같은 오브젝트)</summary>
        [SerializeField] FieldUnitController _unit;

        /// <summary>맞는 콜라이더 (같은 오브젝트. 떨어지면 끔)</summary>
        [SerializeField] Collider _collider;

        /// <summary>도형 묶음</summary>
        [SerializeField] Transform _visual;

        /// <summary>왼 날개, 오른 날개 (어깨에서 돎)</summary>
        [SerializeField] Transform _left;
        [SerializeField] Transform _right;

        /// <summary>땅에 누우면 켜지는 고기 지점</summary>
        [SerializeField] InteractPointView _meat;

        /// <summary>날아오른 자리, 날아가는 쪽 (평면)</summary>
        Vector3 _from;
        Vector3 _way;

        /// <summary>날아가는 빠르기 배율, 날아오른 지 지난 시간 (초. 아직이면 0보다 작음)</summary>
        float _pace;
        float _time;

        /// <summary>날아갈 쪽이 오르막이라 더 가파르게 오르는 속도 (m/s. 평지면 0)</summary>
        float _lift;

        /// <summary>앞길을 다시 내다볼 때까지 (초), 앞길의 땅을 넘으려면 있어야 하는 높이 (m)</summary>
        float _look;
        float _floor = float.NegativeInfinity;

        /// <summary>멀리서도 보이게 부풀린 크기 (배)</summary>
        float _size = 1f;

        /// <summary>날갯짓이 시작한 때 (라디안. 새마다 달라서 같이 안 침)</summary>
        float _beat;

        /// <summary>하늘에 떠 있는지</summary>
        bool _aloft;

        /// <summary>떨어지는 속도 (m/s), 떨어질 땅</summary>
        float _dropSpeed;
        Vector3 _ground;

        /// <summary>어떤 새인지</summary>
        public BirdSO Bird { get; private set; }

        /// <summary>앉아 있던 자리 (떠돌아다니는 새면 null)</summary>
        public BirdSpotView Spot { get; private set; }

        /// <summary>체력·편</summary>
        public FieldUnitController Unit => _unit;

        /// <summary>고기 지점</summary>
        public InteractPointView Meat => _meat;

        /// <summary>맞아서 떨어지기 시작함 (이 새)</summary>
        public event Action<BirdController> Downed;

        #region Init - 체력 1로 시작하고 현장 규칙에 등록
        /// <param name="bird">어떤 새인지</param>
        /// <param name="spot">앉는 자리 (떠돌아다니는 새면 null)</param>
        /// <param name="field">현장 규칙</param>
        public void Init(BirdSO bird, BirdSpotView spot, FieldService field)
        {
            if (field == null) throw new ArgumentNullException(nameof(field));
            Bird = bird != null ? bird : throw new ArgumentNullException(nameof(bird));
            Spot = spot;
            _beat = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            _look = UnityEngine.Random.Range(0f, LookSeconds);
            _meat.gameObject.SetActive(false);
            _unit.Init(1f);
            _unit.Cover = FieldCover.Unnoticed;
            _unit.SpellHit += OnSpellHit;
            _unit.Died += OnDied;
            field.Register(_unit);
            Fold();
        }
        #endregion

        #region TakeOff - 놀라서 그쪽으로 날아오름 (움직이기는 Leave가 함). 갈 길을 1초마다 미리 봐서, 오르막이면 그만큼 가파르게 오름
        /// <param name="way">날아가는 쪽 (평면, 길이 1)</param>
        /// <param name="pace">빠르기 배율</param>
        /// <param name="delay">늦게 날아오르는 시간 (초)</param>
        public void TakeOff(Vector3 way, float pace, float delay)
        {
            _from = transform.position;
            _way = way;
            _pace = pace;
            _time = -delay;
            _lift = 0f;
            for (float time = 1f; time < BirdCalculator.LeaveSeconds; time++)
            {
                // 그때 있을 자리
                Vector3 at = _from + BirdCalculator.LeavePoint(way, pace, time);
                _lift = Mathf.Max(_lift, (FieldService.GroundAt(at).y + LeaveClearance - at.y) / time);
            }
        }
        #endregion

        #region Leave - 날아감. 다 날아가서 없앨 때면 false
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public bool Leave(float dt)
        {
            _time += dt;
            if (_time <= 0f) return true;
            transform.SetPositionAndRotation(_from + BirdCalculator.LeavePoint(_way, _pace, _time) + Vector3.up * (_lift * _time), Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(_way), TurnSpeed * dt));
            transform.localScale = Vector3.one * (_size * Mathf.Clamp01((BirdCalculator.LeaveSeconds - _time) / BirdCalculator.FadeSeconds));
            Flap(dt);
            return _time < BirdCalculator.LeaveSeconds;
        }
        #endregion

        #region Enlarge - 멀리 있는 만큼 부풀림 (맞아서 떨어지면 제 크기로 돌아옴)
        /// <param name="size">크기 (배)</param>
        public void Enlarge(float size)
        {
            _size = size;
            transform.localScale = Vector3.one * size;
        }
        #endregion

        #region LookAhead - 곧 지나갈 길의 땅을 미리 봐서 넘을 높이를 정함. 그 자리에 다 왔으면 그대로 내려감
        /// <param name="ahead">곧 지나갈 자리</param>
        void LookAhead(Vector3 ahead)
        {
            // 그 자리까지의 길 (평면)
            Vector3 way = Vector3.ProjectOnPlane(ahead - transform.position, Vector3.up);
            _floor = float.NegativeInfinity;
            if (way.magnitude < NearDistance) return;
            way = Vector3.ClampMagnitude(way, AheadDistance);
            for (int i = 0; i < AheadPoints; i++) _floor = Mathf.Max(_floor, FieldService.GroundAt(transform.position + way * (i / (AheadPoints - 1f))).y + Clearance);
        }
        #endregion

        #region Follow - 하늘의 그 자리로 날아감 (앞길에 높은 땅이 있으면 그 위로 넘어감). 가는 쪽을 봄. 닿았으면 true
        /// <param name="goal">갈 자리</param>
        /// <param name="ahead">곧 지나갈 자리 (맴도는 새면 몇 초 뒤의 자리, 거기서 멈추면 갈 자리)</param>
        /// <param name="speed">속도 (m/s)</param>
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public bool Follow(Vector3 goal, Vector3 ahead, float speed, float dt)
        {
            _look -= dt;
            if (_look <= 0f)
            {
                _look = LookSeconds;
                LookAhead(ahead);
            }
            // 가는 길 (평면으로 봄)
            Vector3 way = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
            if (way != Vector3.zero) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), TurnSpeed * dt);
            // 나아간 자리
            Vector3 next = transform.position + Vector3.ClampMagnitude(way, speed * dt);
            next.y = Mathf.MoveTowards(next.y, Mathf.Max(goal.y, _floor), ClimbSpeed * dt);
            transform.position = next;
            Flap(dt);
            return next == goal;
        }
        #endregion

        #region Fall - 바로 아래 땅까지 돌면서 떨어짐. 땅에 닿으면 (물이면 가까운 물가에) 뒤집혀 눕고 고기 지점이 켜지고 true
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public bool Fall(float dt)
        {
            _dropSpeed += DropGravity * dt;
            transform.position += Vector3.down * (_dropSpeed * dt);
            _visual.Rotate(Vector3.right, TumbleSpeed * dt);
            if (transform.position.y > _ground.y) return false;
            transform.position = FieldService.Landing(_ground);
            _visual.localRotation = Quaternion.Euler(0f, 0f, 180f);
            _visual.localPosition = Vector3.up * _unit.Radius;
            _meat.gameObject.SetActive(true);
            return true;
        }
        #endregion

        #region Flap - 날개를 침
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void Flap(float dt)
        {
            if (!_aloft) _left.localScale = _right.localScale = Vector3.one;
            _aloft = true;
            _beat += FlapSpeed * dt;
            // 날개를 친 각도 (도)
            float flap = Mathf.Sin(_beat) * FlapAngle;
            _left.localRotation = Quaternion.Euler(0f, 0f, -flap);
            _right.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
        #endregion

        #region Fold - 날개를 몸 옆에 붙여 접음 (앉아 있는 모습)
        void Fold()
        {
            _left.localRotation = Quaternion.Euler(FoldTurn, -FoldAngle, 0f);
            _right.localRotation = Quaternion.Euler(FoldTurn, FoldAngle, 0f);
            _left.localScale = _right.localScale = new Vector3(FoldLength, 1f, 1f);
        }
        #endregion

        #region OnSpellHit - 피해가 없는 주문에 맞고 살아 있음 (몸 알림): 새는 무엇에 맞든 떨어짐
        /// <param name="unit">이 새의 몸</param>
        /// <param name="element">주문 원소</param>
        /// <param name="source">쓴 몸</param>
        void OnSpellHit(FieldUnitController unit, SpellElement element, FieldUnitController source) => unit.TakeDamage(unit.Hp, source);
        #endregion

        #region OnDied - 맞아서 죽음 (몸 알림): 떨어질 땅을 찾고 알림
        /// <param name="unit">이 새의 몸</param>
        void OnDied(FieldUnitController unit)
        {
            _collider.enabled = false;
            transform.localScale = Vector3.one;
            _ground = FieldService.Below(transform.position);
            // 높이 떠서 80m 안에 땅이 없으면 하늘에서 내려다봐서 찾음
            if (_aloft && _ground == transform.position) _ground = FieldService.GroundAt(transform.position);
            Downed?.Invoke(this);
        }
        #endregion
    }
}
