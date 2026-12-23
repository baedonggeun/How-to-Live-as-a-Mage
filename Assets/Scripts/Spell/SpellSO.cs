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

    /// <summary>주문 하나 (도감에 실린 다중 룬 마법). 룬 목록으로 정함: 그림은 그 룬을 마법진 규칙(MagicCircleLayoutCalculator)대로 놓은 것, 현장 효과는 그 룬을 조합 규칙(SpellEffectCalculator)대로 이은 것이고 세기만 여기서 정함</summary>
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

        /// <summary>현장 마나 (임시)</summary>
        [SerializeField, Min(0)] int _manaCost;

        /// <summary>현장 위력 (뜻은 SpellWork)</summary>
        [SerializeField, Min(0f)] float _power;

        /// <summary>현장 범위 (m, 뜻은 SpellWork)</summary>
        [SerializeField, Min(0f)] float _area;

        /// <summary>현장 지속 시간 (초. 필드·방호막·무기 강화·돌 피부·지속 마나 회복)</summary>
        [SerializeField, Min(0f)] float _duration;

        /// <summary>맞은 적에 거는 상태 이상 (없으면 None)</summary>
        [SerializeField] FieldStatus _status;

        /// <summary>임시 도형 색 (탄·터짐·필드. 투명이면 원소 기본색)</summary>
        [SerializeField] Color _color = Color.clear;

        /// <summary>성공 사운드 (시전이 받아들여진 순간 2D로 남. 비면 무음)</summary>
        [SerializeField] SoundDataSO _successSound;

        /// <summary>효과 프리팹 (투사체·필드·방호막에 입힘. 비면 임시 도형)</summary>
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

        /// <summary>임시 도형 색 (투명이면 원소 기본색)</summary>
        public Color Color => _color;

        /// <summary>성공 사운드 (없으면 null)</summary>
        public SoundDataSO SuccessSound => _successSound;

        /// <summary>효과 프리팹 (없으면 null)</summary>
        public GameObject EffectPrefab => _effectPrefab;
    }
}