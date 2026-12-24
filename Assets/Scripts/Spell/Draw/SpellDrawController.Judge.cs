using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 판정·결과: 획을 가장 가까운 칸에 넣고 판정, 다 켜지면 완성, 칸 선·켜진 룬·바탕 그리기, 결과 글
    public sealed partial class SpellDrawController
    {
        /// <summary>룬이 켜짐 ({0} 룬 이름, {1} 켜진 칸 수, {2} 칸 수)</summary>
        const string LitKey = "cast.slot.lit";

        /// <summary>틀을 넘어 그 칸 선을 지움 ({0} 룬 이름)</summary>
        const string CrossKey = "cast.slot.cross";

        /// <summary>선이 너무 많아 그 칸 선을 지움 ({0} 룬 이름)</summary>
        const string ExtraKey = "cast.slot.extra";

        /// <summary>완성 ({0} 주문 이름)</summary>
        const string CompleteKey = "cast.result.complete";

        /// <summary>칸마다 쌓인 선 (마법진 단위, 켜진 칸은 비움)</summary>
        readonly List<List<Vector2[]>> _slotStrokes = new();

        /// <summary>칸마다 켜졌는지</summary>
        bool[] _lit = Array.Empty<bool>();

        /// <summary>켜진 칸 수</summary>
        int _litCount;

        #region UpdateResult - 결과 글을 보인 지 정한 시간이 지났으면 지움 (정한 시간이 0이면 안 지움)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateResult(float dt)
        {
            if (_resultLeft <= 0f) return;
            _resultLeft -= dt;
            if (_resultLeft > 0f) return;
            _resultLeft = 0f;
            HideResult();
        }
        #endregion

        #region Complete - 모든 칸이 켜짐: 그리기를 끝내고(켜진 룬·양피지는 닫을 때까지 남김) "{이름} 완성"을 보인 뒤 할 일
        void Complete()
        {
            // 완성 뒤 할 일 (그 안에서 다시 받아도 되게 먼저 꺼냄)
            Action done = _onCompleted;
            EndCasting();
            ShowResult(CompleteKey, _name);
            done?.Invoke();
        }
        #endregion

        #region JudgeStroke - 획을 가장 가까운 칸에 넣고 그 칸을 판정 (켜진 칸이면 버림): 켜지면 룬 그림을 남기고 다 켜졌으면 완성, 틀을 넘었거나 선이 너무 많으면 그 칸 선을 지움
        /// <param name="stroke">끝난 획 (마법진 단위)</param>
        void JudgeStroke(Vector2[] stroke)
        {
            // 넣을 칸
            int index = SpellSlotJudgeCalculator.Nearest(_spec, stroke);
            if (index < 0 || _lit[index]) return;
            _slotStrokes[index].Add(stroke);
            // 그 칸
            MagicCircleSlotSpec slot = _spec.Slots[index];
            // 판정
            SpellSlotJudge judge = SpellSlotJudgeCalculator.Judge(slot, _slotStrokes[index]);
            if (judge == SpellSlotJudge.Pending) return;
            _slotStrokes[index].Clear();
            // 룬 이름 (지금 언어)
            string rune = slot.Rune.Name.GetLocalizedString();
            if (judge != SpellSlotJudge.Lit)
            {
                ShowResult(judge == SpellSlotJudge.Crossed ? CrossKey : ExtraKey, rune);
                return;
            }
            _lit[index] = true;
            _litCount++;
            RefreshGlyphs();
            if (_litCount == _lit.Length) Complete();
            else ShowResult(LitKey, rune, _litCount, _lit.Length);
        }
        #endregion

        #region ResetSlots - 칸마다 선·켜짐을 지금 배치에 맞춰 비우고 선·켜진 룬 그림을 지움
        void ResetSlots()
        {
            // 칸 수
            int count = _spec.Slots.Count;
            _slotStrokes.Clear();
            for (int i = 0; i < count; i++) _slotStrokes.Add(new List<Vector2[]>());
            _lit = new bool[count];
            _litCount = 0;
            _stroke = null;
            RefreshGlyphs();
            RefreshInk();
        }
        #endregion

        #region Templates - 칸 룬 그림 획을 모음 (켜진 칸만 또는 전부)
        /// <param name="litOnly">켜진 칸만 모을지</param>
        List<Vector2[]> Templates(bool litOnly)
        {
            // 모은 획
            var strokes = new List<Vector2[]>();
            for (int i = 0; i < _spec.Slots.Count; i++)
                if (!litOnly || (i < _lit.Length && _lit[i])) strokes.AddRange(_spec.Slots[i].Template);
            return strokes;
        }
        #endregion

        #region RefreshFrame - 주문을 받았으면 장식 + 그 주문 바탕을 그림, 아니면 지움
        void RefreshFrame()
        {
            if (_view == null || _view.Frame == null) return;
            if (!IsActive)
            {
                _view.Frame.Clear();
                return;
            }
            // 그릴 획 (장식 + 바탕)
            var strokes = new List<Vector2[]>(_decoration);
            strokes.AddRange(_spec.Frame);
            _view.Frame.SetCircleStrokes(strokes, MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region RefreshGlyphs - 켜진 칸의 룬 그림을 진하게 그림
        void RefreshGlyphs()
        {
            if (_view == null || _view.Glyphs == null) return;
            _view.Glyphs.SetCircleStrokes(Templates(true), MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region RefreshInk - 칸마다 쌓인 선과 그리는 중인 획을 다시 그림
        void RefreshInk()
        {
            if (_view == null || _view.Ink == null) return;
            // 그릴 획 전부
            var all = new List<IReadOnlyList<Vector2>>();
            foreach (List<Vector2[]> strokes in _slotStrokes) all.AddRange(strokes);
            if (_stroke != null) all.Add(_stroke);
            _view.Ink.SetCircleStrokes(all, MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region HideResult - 결과 글을 지움
        void HideResult()
        {
            if (_view == null) return;
            _view.Result.gameObject.SetActive(false);
        }
        #endregion

        #region ShowResult - 결과 글을 보임 (정한 시간 뒤 지움)
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        void ShowResult(string key, params object[] args)
        {
            if (_view == null) return;
            SetText(_view.Result, key, args);
            _resultLeft = _resultSeconds;
        }
        #endregion
    }
}
