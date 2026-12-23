namespace Mage
{
    // 하루 지남: 새 날씨를 뽑고, 원정 식량을 인원만큼 먹음 (모자라면 굶음)
    public sealed partial class FieldState
    {
        /// <summary>하루가 지나 식량을 먹었을 때 토스트 키 ({0} 날짜, {1} 먹은 인분, {2} 남은 인분)</summary>
        const string MealKey = "field.meal";

        /// <summary>식량이 모자라 굶었을 때 토스트 키 ({0} 날짜, {1} 먹은 인분, {2} 인원)</summary>
        const string StarveKey = "field.starve";

        #region OnDayPassed - 숲에서 하루가 지남 (시계 알림): 그날 날씨를 뽑고, 원정 캡슐이 마법사 + 살아 있는 용병만큼 먹음. 다 먹었으면 남은 식량, 모자라면 굶었다 토스트 (굶주림 벌칙은 아직 없음). 죽어서 가는 중엔 안 먹음
        /// <param name="day">새 날짜</param>
        void OnDayPassed(int day)
        {
            _weather.Refresh(day);
            if (_dying || _view == null) return;
            // 먹을 인원
            int people = 1 + _party.MemberCount;
            // 먹은 인분
            int eaten = _expedition.Eat(people);
            if (eaten < people) UIManager.Instance.ShowToast(Table, StarveKey, day, eaten, people);
            else UIManager.Instance.ShowToast(Table, MealKey, day, eaten, _expedition.Rations);
        }
        #endregion
    }
}
