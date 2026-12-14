using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>주문 종류</summary>
    public enum SpellKind
    {
        /// <summary>현장에서 그려서 쓰는 전투 주문</summary>
        Combat,

        /// <summary>두루마리 (주문 그림 + 차단)</summary>
        Scroll,
    }

    /// <summary>현장에서 주문이 내는 효과 (프로토타입 field-spells.html). 위력·범위·시간 값의 뜻이 효과마다 다름</summary>
    public enum SpellFieldEffect
    {
        /// <summary>현장 효과 없음 (두루마리, 혼자서는 효과가 없는 룬)</summary>
        None,

        /// <summary>화염탄 한 발. 위력 = 피해</summary>
        Bolt,

        /// <summary>화염탄 + 폭발. 위력 = 피해, 범위 = 폭발 반지름 (m, 맞은 적 둘레는 절반 피해)</summary>
        Ball,

        /// <summary>물탄. 위력 = 피해, 범위 = 맞은 적을 밀쳐내는 거리 (m)</summary>
        Water,

        /// <summary>앞쪽 부채꼴 세 발. 위력 = 한 발 피해, 범위 = 가운데 발과 양쪽 발 사이 각도 (도)</summary>
        Fan,

        /// <summary>조준점 불벽. 위력 = 초당 피해, 범위 = 벽 길이 (m), 시간 = 지속 (초)</summary>
        Wall,

        /// <summary>방호막 (조준 없이 바로). 위력 = 받는 피해 배율, 시간 = 지속 (초)</summary>
        Shield,

        /// <summary>마나 회복 (조준 없이 바로, 붙잡는 동안 참. 움직이거나 다른 입력을 하면 풀림). 위력 = 초당 마나</summary>
        ManaRecovery,

        /// <summary>조준한 목표 적에 바로 (날아가지 않음). 위력 = 피해 (0이면 상태 이상만)</summary>
        Strike,

        /// <summary>조준한 자리 둘레 적 모두에 바로. 위력 = 피해 (0이면 상태 이상만), 범위 = 반지름 (m)</summary>
        Burst,

        /// <summary>무기 강화: 조준한 무기 든 몸(편 상관없음, 무기 든 적도)이 때리는 피해를 키움. 위력 = 때리는 피해 배율, 시간 = 지속 (초)</summary>
        Enhance,

        /// <summary>돌 피부: 조준한 아군(마법사 빼고)이 받는 피해를 줄임. 위력 = 받는 피해 배율, 시간 = 지속 (초)</summary>
        Guard,
    }

    /// <summary>주문 하나 (도감에 실린 다중 룬 마법). 룬 목록으로 정하고, 그림은 그 룬을 마법진 규칙(MagicCircleLayoutCalculator)대로 놓은 것</summary>
    [CreateAssetMenu(fileName = "Spell", menuName = "Mage/Spell")]
    public sealed class SpellSO : ScriptableObject
    {
        /// <summary>바뀌지 않는 id (flame_bolt, fireball …)</summary>
        [SerializeField] string _id;

        /// <summary>주문 이름 (Spell 테이블 spell.{id}.name)</summary>
        [SerializeField] LocalizedString _name;

        /// <summary>주문 설명 (Spell 테이블 spell.{id}.desc)</summary>
        [SerializeField] LocalizedString _description;

        /// <summary>연구 글 (Spell 테이블 spell.{id}.research. 남의 코덱스에서 이 마법을 공부할 때 문장 끝에서 나눠 읽음)</summary>
        [SerializeField] LocalizedString _research;

        /// <summary>전투 주문인지 두루마리인지</summary>
        [SerializeField] SpellKind _kind;

        /// <summary>주문을 이루는 룬 (순서는 상관없음. 마법진에선 카테고리·단계 차례로 놓임)</summary>
        [SerializeField] List<RuneSO> _runes = new();

        /// <summary>현장 효과 (두루마리·현장 값이 없는 주문은 None)</summary>
        [SerializeField] SpellFieldEffect _fieldEffect;

        /// <summary>현장 마나 (임시)</summary>
        [SerializeField, Min(0)] int _manaCost;

        /// <summary>현장 위력 (뜻은 SpellFieldEffect)</summary>
        [SerializeField, Min(0f)] float _power;

        /// <summary>현장 범위 (뜻은 SpellFieldEffect)</summary>
        [SerializeField, Min(0f)] float _area;

        /// <summary>현장 지속 시간 (초. 벽·방호막·무기 강화·돌 피부)</summary>
        [SerializeField, Min(0f)] float _duration;

        /// <summary>맞은 적에 거는 상태 이상 (없으면 None. 탄·부채꼴·바로·범위)</summary>
        [SerializeField] FieldStatus _status;

        /// <summary>임시 도형 색 (탄·터짐. 투명이면 효과 기본색: 물탄 파랑, 나머지 불색)</summary>
        [SerializeField] Color _color = Color.clear;

        /// <summary>성공 사운드 (시전이 받아들여진 순간 2D로 남. 비면 무음)</summary>
        [SerializeField] SoundDataSO _successSound;

        /// <summary>효과 프리팹 (투사체·불벽·방호막에 입힘. 비면 임시 도형)</summary>
        [SerializeField] GameObject _effectPrefab;

        /// <summary>바뀌지 않는 id</summary>
        public string Id => _id;

        /// <summary>주문 이름</summary>
        public LocalizedString Name => _name;

        /// <summary>주문 설명</summary>
        public LocalizedString Description => _description;

        /// <summary>연구 글 (비었으면 IsEmpty)</summary>
        public LocalizedString Research => _research;

        /// <summary>전투 주문인지 두루마리인지</summary>
        public SpellKind Kind => _kind;

        /// <summary>주문을 이루는 룬</summary>
        public IReadOnlyList<RuneSO> Runes => _runes;

        /// <summary>현장 효과</summary>
        public SpellFieldEffect FieldEffect => _fieldEffect;

        /// <summary>현장 마나</summary>
        public int ManaCost => _manaCost;

        /// <summary>현장 위력</summary>
        public float Power => _power;

        /// <summary>현장 범위</summary>
        public float Area => _area;

        /// <summary>현장 지속 시간 (초)</summary>
        public float Duration => _duration;

        /// <summary>맞은 적에 거는 상태 이상</summary>
        public FieldStatus Status => _status;

        /// <summary>임시 도형 색 (투명이면 효과 기본색)</summary>
        public Color Color => _color;

        /// <summary>성공 사운드 (없으면 null)</summary>
        public SoundDataSO SuccessSound => _successSound;

        /// <summary>효과 프리팹 (없으면 null)</summary>
        public GameObject EffectPrefab => _effectPrefab;
    }
}