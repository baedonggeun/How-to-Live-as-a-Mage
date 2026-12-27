using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>거미굴 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 거미굴과 그 자리의 지금 모습, 비가 오는지, 지금 때를 묻는 함수를 받아, 거미굴을 현장 규칙에 잇고 날마다 세는 만큼 거미줄을 안에서 바깥 차례로 보임. 비가 오면 바깥 거미줄이 끊기고, 밤이 되면 탄 것까지 다시 침. 눈앞에서 생기거나 없어지지 않게 파티가 멀 때만 바꿈. 거미가 나오고 들어가는 것은 무리 캡슐이 함</summary>
    public sealed partial class DenService
    {
        /// <summary>굴 가운데가 파티에서 이보다 멀어야 거미줄을 바꿈 (m. 가장 바깥 거미줄도 안 보이는 거리)</summary>
        const float ChangeDistance = 90f;

        /// <summary>비가 오는 동안 남는 거미줄 (0~1. 생태계가 비 온 날 남기는 만큼과 같음)</summary>
        const float WetWeb = 0.4f;

        /// <summary>지금 모습에 맞추는 간격 (초)</summary>
        const float CheckSeconds = 0.5f;

        /// <summary>거미굴</summary>
        readonly IReadOnlyList<DenView> _dens;

        /// <summary>자리 id로 지금 모습을 묻는 함수</summary>
        readonly Func<string, HabitatSpec> _look;

        /// <summary>하늘에서 비가 오는지 묻는 함수</summary>
        readonly Func<bool> _isRaining;

        /// <summary>지금 때를 묻는 함수</summary>
        readonly Func<DayPart> _part;

        /// <summary>타서 없어진 거미줄 (밤이 되면 다시 침)</summary>
        readonly HashSet<WebController> _burnt = new();

        /// <summary>다음에 맞출 때까지 (초)</summary>
        float _wait;

        /// <summary>지난번에 봤을 때 밤이었는지</summary>
        bool _night;

        #region DenService - 거미굴, 현장 규칙, 자리의 지금 모습과 비가 오는지와 지금 때를 묻는 함수를 받고, 거미굴과 거미줄을 현장 규칙에 이음
        /// <param name="dens">거미굴</param>
        /// <param name="field">현장 규칙</param>
        /// <param name="look">자리 id로 지금 모습을 묻는 함수</param>
        /// <param name="isRaining">하늘에서 비가 오는지 묻는 함수</param>
        /// <param name="part">지금 때를 묻는 함수</param>
        public DenService(IReadOnlyList<DenView> dens, FieldService field, Func<string, HabitatSpec> look, Func<bool> isRaining, Func<DayPart> part)
        {
            _dens = dens ?? throw new ArgumentNullException(nameof(dens));
            if (field == null) throw new ArgumentNullException(nameof(field));
            _look = look ?? throw new ArgumentNullException(nameof(look));
            _isRaining = isRaining ?? throw new ArgumentNullException(nameof(isRaining));
            _part = part ?? throw new ArgumentNullException(nameof(part));
            foreach (DenView den in _dens)
            {
                field.RegisterDen(den);
                foreach (WebController web in den.Webs)
                {
                    web.Init(field);
                    web.Burnt += OnWebBurnt;
                }
            }
        }
        #endregion

        #region Step - 매 프레임: 0.5초마다 밤이 됐는지 보고, 파티에서 먼 굴의 거미줄을 지금 모습으로 (들어온 다음 처음 부를 때 다 맞춰짐)
        /// <param name="party">파티 자리</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public void Step(Vector3 party, float dt)
        {
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = CheckSeconds;
            CheckNight();
            foreach (DenView den in _dens)
                if (HerdCalculator.FlatDistance(den.transform.position, party) > ChangeDistance) Show(den);
        }
        #endregion

        #region CheckNight - 막 밤이 됐으면 거미가 사는 굴은 탄 거미줄도 다시 침
        void CheckNight()
        {
            // 지금 밤인지
            bool night = _part() == DayPart.Night;
            if (night && !_night)
                foreach (DenView den in _dens)
                    if (_look(den.Point.Id).Count > 0) _burnt.ExceptWith(den.Webs);
            _night = night;
        }
        #endregion

        #region Show - 굴 하나의 거미줄을 지금 모습으로: 친 만큼 안에서부터. 비가 오면 바깥 것이 끊겨 있고, 거미가 살면 밤에 다시 침. 탄 것은 뺌
        /// <param name="den">거미굴</param>
        void Show(DenView den)
        {
            // 그 자리의 지금 모습, 비에 끊긴 것을 아직 다시 안 쳤는지, 보일 거미줄 수
            HabitatSpec habitat = _look(den.Point.Id);
            bool torn = _isRaining() && (habitat.Count == 0 || _part() is DayPart.Day or DayPart.Evening);
            int shown = Mathf.RoundToInt((torn ? Mathf.Min(habitat.Web, WetWeb) : habitat.Web) * den.Webs.Count);
            for (int i = 0; i < den.Webs.Count; i++)
                if (i < shown && !_burnt.Contains(den.Webs[i])) den.Webs[i].Weave();
                else den.Webs[i].Cut();
        }
        #endregion

        #region OnWebBurnt - 거미줄이 탐 (거미줄 알림): 밤이 될 때까지 다시 안 침
        /// <param name="web">탄 거미줄</param>
        void OnWebBurnt(WebController web) => _burnt.Add(web);
        #endregion
    }
}
