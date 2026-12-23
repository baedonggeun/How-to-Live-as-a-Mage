using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>날아가는 주문·화살 하나: 매 프레임 구 모양으로 앞을 훑어 처음 닿은 것에서 터짐. 중력을 받으면 아래로 꺾이며 포물선 (던진 주문), 따라갈 몸이 있으면 그쪽으로 꺾음 (유도), 아니면 곧게. 노리는 편의 살아 있는 몸이면 피해(+물이면 밀쳐냄, 상태 이상이 있으면 검), 몸이 아닌 것(땅·나무·바위)이면 그냥 터짐. 같은 편·죽은 몸·쏜 몸은 지나감. 폭발 범위가 있으면 둘레 몸에 절반 피해(+상태 이상). 주문이면 맞은 몸에 원소를, 현장 규칙에 떨어진 자리를 알림. 시간이 다 되면 터지지 않고 사라짐 (v1). 날지 않고 바로 맞거나(특정 물체에 바로 생기는 주문) 터짐만 보이기도 함 (범위 주문·입히는 주문)</summary>
    public sealed class SpellProjectileController : MonoBehaviour
    {
        /// <summary>터짐이 보이는 시간 (초, v1)</summary>
        const float BurstSeconds = 0.22f;

        /// <summary>폭발 범위 피해 배율 (v1 절반)</summary>
        const float SplashScale = 0.5f;

        /// <summary>폭발 범위가 없을 때 터짐 구 반지름 (m)</summary>
        const float MinBurstRadius = 0.9f;

        /// <summary>한 번에 훑는 콜라이더 최대 수</summary>
        const int MaxHits = 8;

        /// <summary>색 셰이더 속성 (URP)</summary>
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>맞음 판정 반지름 (m)</summary>
        [SerializeField, Min(0.01f)] float _radius = 0.25f;

        /// <summary>날아가는 모습 (인스펙터에서만 연결)</summary>
        [SerializeField] Renderer _visual;

        /// <summary>터질 때 켜는 구 (꺼 둔 자식. 인스펙터에서만 연결)</summary>
        [SerializeField] Renderer _burst;

        /// <summary>훑은 결과 (매 프레임 다시 씀)</summary>
        readonly RaycastHit[] _hits = new RaycastHit[MaxHits];

        /// <summary>폭발 범위 안 몸 (터질 때 채움. 주문이면 닿은 몸도 넣어 맞은 몸 모두)</summary>
        readonly List<FieldUnitController> _splashUnits = new();

        /// <summary>날아가는 방향 (단위 벡터)</summary>
        Vector3 _direction;

        /// <summary>속도 (m/s)</summary>
        float _speed;

        /// <summary>아래로 끄는 중력 가속도 (m/s², 0이면 곧게)</summary>
        float _gravity;

        /// <summary>남은 비행 시간 (초)</summary>
        float _life;

        /// <summary>맞은 몸 피해</summary>
        float _damage;

        /// <summary>폭발 반지름 (m, 0이면 없음)</summary>
        float _splashRadius;

        /// <summary>밀쳐내는 거리 (m, 0이면 없음)</summary>
        float _push;

        /// <summary>노리는 편</summary>
        FieldTeam _targetTeam;

        /// <summary>맞은 몸에 거는 상태 이상 (없으면 None)</summary>
        FieldStatus _status;

        /// <summary>주문 원소 (원소 룬이 없는 주문은 None, 주문이 아니면(화살·보스 불탄) null). 맞은 몸·떨어진 자리 알림에 씀</summary>
        SpellElement? _element;

        /// <summary>따라가는 몸 (유도. 없으면 null)</summary>
        FieldUnitController _follow;

        /// <summary>쏜 몸 (안 맞음, 피해 출처)</summary>
        FieldUnitController _source;

        /// <summary>현장 규칙 (폭발 범위 찾기)</summary>
        FieldService _service;

        /// <summary>터졌거나 사라지는 중인지</summary>
        bool _done;

        /// <summary>터짐이 보일 남은 시간 (초)</summary>
        float _burstLeft;

        /// <summary>날아가는 모습으로 입힌 효과 프리팹 (없으면 null)</summary>
        GameObject _custom;

        /// <summary>맞음 판정 반지름 (m)</summary>
        public float Radius => _radius;

        #region Launch - 쏨: 방향·속도·비행 시간·피해·폭발·밀쳐내기·노리는 편·쏜 몸·현장 규칙·색·상태 이상·중력·주문 원소를 받음
        /// <param name="direction">방향 (0이면 지금 앞)</param>
        /// <param name="speed">속도 (m/s)</param>
        /// <param name="lifeSeconds">최대 비행 시간 (초)</param>
        /// <param name="damage">맞은 몸 피해</param>
        /// <param name="splashRadius">폭발 반지름 (m, 0이면 없음)</param>
        /// <param name="push">밀쳐내는 거리 (m, 0이면 없음)</param>
        /// <param name="targetTeam">노리는 편</param>
        /// <param name="source">쏜 몸</param>
        /// <param name="service">현장 규칙</param>
        /// <param name="color">색</param>
        /// <param name="visualPrefab">날아가는 모습으로 입힐 효과 프리팹 (없으면 임시 도형)</param>
        /// <param name="status">맞은 몸에 거는 상태 이상 (없으면 None)</param>
        /// <param name="gravity">중력 가속도 (m/s², 0이면 곧게. 던진 주문)</param>
        /// <param name="element">주문 원소 (원소 룬이 없는 주문은 None, 주문이 아니면 null)</param>
        public void Launch(Vector3 direction, float speed, float lifeSeconds, float damage, float splashRadius, float push,
            FieldTeam targetTeam, FieldUnitController source, FieldService service, Color color, GameObject visualPrefab = null, FieldStatus status = FieldStatus.None, float gravity = 0f, SpellElement? element = null)
        {
            _service = service ?? throw new System.ArgumentNullException(nameof(service));
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            _speed = Mathf.Max(0f, speed);
            _gravity = Mathf.Max(0f, gravity);
            _life = Mathf.Max(0f, lifeSeconds);
            _damage = damage;
            _splashRadius = Mathf.Max(0f, splashRadius);
            _push = Mathf.Max(0f, push);
            _targetTeam = targetTeam;
            _source = source;
            _status = status;
            _element = element;
            _follow = null;
            _done = false;
            transform.rotation = Quaternion.LookRotation(_direction);
            // 색 칠하기
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            if (_burst != null)
            {
                _burst.SetPropertyBlock(block);
                _burst.gameObject.SetActive(false);
            }
            if (visualPrefab != null) AttachVisual(visualPrefab);
            else if (_visual != null) _visual.SetPropertyBlock(block);
        }
        #endregion

        #region Follow - 쏜 뒤 그 몸을 따라가게 함 (유도. 그 몸이 죽으면 가던 방향으로 곧게)
        /// <param name="target">따라갈 몸 (없으면 null: 곧게)</param>
        public void Follow(FieldUnitController target) => _follow = target;
        #endregion

        #region HitNow - 쏜 뒤 날지 않고 지금 자리에서 그 몸에 바로 맞음 (특정 물체에 바로 생기는 주문)
        /// <param name="unit">맞을 몸</param>
        public void HitNow(FieldUnitController unit) => Explode(transform.position, unit);
        #endregion

        #region Flash - 날지 않고 그 자리에서 터짐만 잠깐 보임 (범위 주문·입히는 주문. 피해는 부른 쪽이 줌)
        /// <param name="point">터질 곳</param>
        /// <param name="radius">터짐 반지름 (m, 0이면 기본 크기)</param>
        /// <param name="color">색</param>
        public void Flash(Vector3 point, float radius, Color color)
        {
            transform.position = point;
            _splashRadius = Mathf.Max(0f, radius);
            // 색 칠하기
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            if (_burst != null) _burst.SetPropertyBlock(block);
            Finish(true);
        }
        #endregion

        #region AttachVisual - 날아가는 모습을 받은 효과 프리팹으로 바꿈 (임시 도형은 끔, 콜라이더는 꺼서 스스로 안 맞게)
        /// <param name="prefab">효과 프리팹</param>
        void AttachVisual(GameObject prefab)
        {
            _custom = Instantiate(prefab, transform);
            _custom.transform.localPosition = Vector3.zero;
            _custom.transform.localRotation = Quaternion.identity;
            foreach (Collider collider in _custom.GetComponentsInChildren<Collider>()) collider.enabled = false;
            if (_visual != null) _visual.enabled = false;
        }
        #endregion

        #region Update - 이번 프레임 시간만큼 나아감
        void Update() => Step(Time.deltaTime);
        #endregion

        #region Step - 멈췄으면 안 함. 터진 뒤엔 터짐을 잠깐 보이고 지움. 날아가는 중엔 (중력이 있으면 먼저 아래로, 따라갈 몸이 있으면 그쪽으로 꺾고) 이번 거리만큼 훑어 닿으면 터지고, 아니면 나아가다 시간이 다 되면 사라짐
        /// <param name="dt">나아갈 시간 (초)</param>
        void Step(float dt)
        {
            if (dt <= 0f) return;
            if (_done)
            {
                _burstLeft -= dt;
                if (_burstLeft <= 0f) Destroy(gameObject);
                return;
            }
            if (_service == null) return;
            if (_gravity > 0f) Fall(dt);
            Chase();
            // 이번 프레임 날아갈 거리
            float step = _speed * dt;
            if (TryHit(step, out Vector3 point, out FieldUnitController unit))
            {
                Explode(point, unit);
                return;
            }
            transform.position += _direction * step;
            _life -= dt;
            if (_life <= 0f) Finish(false);
        }
        #endregion

        #region Chase - 따라가는 몸이 살아 있으면 그 겨눌 점 쪽으로 방향·모습 방향을 꺾음 (유도)
        void Chase()
        {
            if (_follow == null || !_follow.IsAlive) return;
            // 겨눌 점까지
            Vector3 to = _follow.AimPoint - transform.position;
            if (to.sqrMagnitude <= 0.0001f) return;
            _direction = to.normalized;
            transform.rotation = Quaternion.LookRotation(_direction);
        }
        #endregion

        #region Fall - 중력만큼 속도를 아래로 꺾고 방향·속력·모습 방향을 맞춤 (던진 주문)
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void Fall(float dt)
        {
            // 꺾은 속도 (m/s)
            Vector3 velocity = _direction * _speed + Vector3.down * (_gravity * dt);
            _speed = velocity.magnitude;
            if (_speed <= 0.0001f) return;
            _direction = velocity / _speed;
            transform.rotation = Quaternion.LookRotation(_direction);
        }
        #endregion

        #region TryHit - 이번 거리만큼 구로 훑어 가장 가까운 '닿을 것'을 찾음: 노리는 편의 산 몸이거나 몸이 아닌 콜라이더. 트리거·같은 편·죽은 몸·쏜 몸은 건너뜀
        /// <param name="step">훑을 거리 (m)</param>
        /// <param name="point">닿은 곳</param>
        /// <param name="unit">닿은 몸 (몸이 아니면 null)</param>
        bool TryHit(float step, out Vector3 point, out FieldUnitController unit)
        {
            point = transform.position;
            unit = null;
            // 훑은 콜라이더 수
            int count = Physics.SphereCastNonAlloc(transform.position, _radius, _direction, _hits, step, ~0, QueryTriggerInteraction.Ignore);
            // 가장 가까운 닿은 거리
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                // 이번 콜라이더
                RaycastHit hit = _hits[i];
                if (hit.collider == null || hit.distance >= best) continue;
                // 콜라이더의 몸 (몸이 아니면 null)
                FieldUnitController other = hit.collider.GetComponentInParent<FieldUnitController>();
                if (other != null && (other == _source || other.Team != _targetTeam || !other.IsAlive)) continue;
                best = hit.distance;
                unit = other;
                // 처음부터 겹쳐 있으면 hit.point가 0이라 지금 자리
                point = hit.distance > 0f ? hit.point : transform.position;
            }
            return best < float.MaxValue;
        }
        #endregion

        #region Explode - 닿은 몸 피해(+밀쳐내기·상태 이상), 폭발 범위 둘레 몸 절반 피해(+상태 이상), 주문이면 비 오는 날 전기 번짐과 떨어진 자리 알림, 터짐을 보임
        /// <param name="point">터진 곳</param>
        /// <param name="unit">닿은 몸 (없으면 null)</param>
        void Explode(Vector3 point, FieldUnitController unit)
        {
            transform.position = point;
            if (unit != null)
            {
                Hit(unit, _damage);
                if (_push > 0f && unit.TryGetComponent(out EnemyController enemy))
                    enemy.Push(Vector3.ProjectOnPlane(_direction, Vector3.up).normalized * _push);
            }
            if (_splashRadius > 0f)
            {
                _service.FindInRadius(_targetTeam, point, _splashRadius, _splashUnits);
                foreach (FieldUnitController other in _splashUnits)
                {
                    if (other == unit) continue;
                    Hit(other, _damage * SplashScale);
                }
            }
            if (_element is SpellElement element)
            {
                if (unit != null && !_splashUnits.Contains(unit)) _splashUnits.Add(unit);
                _service.SpreadShock(_splashUnits, _damage, element, _source);
                _service.ReportSpellLanded(point, element);
            }
            Finish(true);
        }
        #endregion

        #region Hit - 몸 하나에 피해와 상태 이상을 줌 (주문이면 몸이 맞은 원소를 알림)
        /// <param name="unit">맞은 몸</param>
        /// <param name="damage">피해</param>
        void Hit(FieldUnitController unit, float damage)
        {
            if (_element is SpellElement element)
            {
                unit.TakeSpell(damage, _status, element, _source);
                return;
            }
            unit.TakeDamage(damage, _source);
            unit.ApplyStatus(_status, _source);
        }
        #endregion

        #region Finish - 날아가는 모습(입힌 효과 포함)을 끄고, 터졌으면 터짐 구를 폭발 크기로 잠깐 켬
        /// <param name="burst">터짐을 보일지</param>
        void Finish(bool burst)
        {
            _done = true;
            if (_visual != null) _visual.enabled = false;
            if (_custom != null)
            {
                Destroy(_custom);
                _custom = null;
            }
            _burstLeft = 0f;
            if (!burst || _burst == null) return;
            _burst.transform.localScale = Vector3.one * (Mathf.Max(MinBurstRadius, _splashRadius) * 2f);
            _burst.gameObject.SetActive(true);
            _burstLeft = BurstSeconds;
        }
        #endregion
    }
}
