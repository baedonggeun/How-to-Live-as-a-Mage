using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    // 독수리: 산양 절벽의 둥지에 앉아 있다가 30m 안에 들어온 사람에게 내리꽂음 (몸과 기믹은 다른 나는 몬스터와 같음). 비가 오거나 밤이면 안 덤빔. 밤에는 안 보일 때 없어짐
    public sealed partial class BirdService
    {
        /// <summary>어디서 나온 적인지 적는 글 (사는 자리가 없어서, 가까운 무리에 끼지 않게)</summary>
        const string EagleKey = "eagle";

        /// <summary>독수리 한 마리의 자리와 몸</summary>
        sealed class Eagle
        {
            /// <summary>앉는 자리</summary>
            public Transform Seat;

            /// <summary>무리 번호 (같은 둥지끼리 같이 덤빔)</summary>
            public int Pack;

            /// <summary>놓인 몸 (없으면 null)</summary>
            public EnemyController Body;

            /// <summary>지금 시킨 일</summary>
            public HauntEntry Haunt;
        }

        /// <summary>독수리 (앉는 자리마다 하나)</summary>
        readonly List<Eagle> _eagles = new();

        #region FindEagles - 둥지마다 앉는 자리를 모음
        void FindEagles()
        {
            foreach (EagleNestView nest in _view.Nests)
            {
                // 이 둥지의 무리 번호
                int pack = _field.NewPack();
                foreach (Transform seat in nest.Seats) _eagles.Add(new Eagle { Seat = seat, Pack = pack });
            }
        }
        #endregion

        #region CheckEagles - 둥지마다: 놓을 거리면 앉히고, 한가한데 멀거나 안 보이는 밤이면 치움. 때와 날씨에 맞춰 할 일을 바꾸고, 앉아 있는 동안은 모험가가 안 건드림
        /// <param name="arrived">파티가 막 들어왔거나 옮겨졌는지</param>
        void CheckEagles(bool arrived)
        {
            // 독수리 데이터, 밤인지, 지금 할 일
            EagleSO data = _view.Eagle;
            bool night = _hour == DayPart.Night;
            HauntEntry haunt = night || _isRaining() ? data.Shelter : data.Guard;
            foreach (Eagle eagle in _eagles)
            {
                float distance = HerdCalculator.FlatDistance(eagle.Seat.position, _party);
                if (eagle.Body == null)
                {
                    if (!night && CanPlace(distance, data.Sight, arrived) && CaughtAt(eagle.Seat.position) == 0) Place(eagle, haunt);
                    continue;
                }
                if (!eagle.Body.IsBusy && (IsFar(distance, data.Sight) || (night && distance > data.Sight)))
                {
                    RemoveEagle(eagle.Body);
                    eagle.Body = null;
                    continue;
                }
                if (eagle.Haunt != haunt) Assign(eagle, haunt);
                eagle.Body.Unit.Cover = eagle.Body.IsAloft ? FieldCover.Open : FieldCover.Unnoticed;
            }
        }
        #endregion

        #region Place - 독수리를 둥지에 앉힘
        /// <param name="eagle">독수리</param>
        /// <param name="haunt">할 일</param>
        void Place(Eagle eagle, HauntEntry haunt)
        {
            eagle.Body = Object.Instantiate(_view.Eagle.Prefab, eagle.Seat.position, eagle.Seat.rotation);
            eagle.Body.Init(_view.Eagle.Monster, _field, EagleKey, eagle.Pack);
            eagle.Body.Unit.Cover = FieldCover.Unnoticed;
            eagle.Body.Died += OnEagleDied;
            Assign(eagle, haunt);
        }
        #endregion

        #region Assign - 둥지에서 할 일을 정해 줌 (쉴 때는 둥지에서 내다봄)
        /// <param name="eagle">놓인 독수리</param>
        /// <param name="haunt">할 일</param>
        static void Assign(Eagle eagle, HauntEntry haunt)
        {
            eagle.Haunt = haunt;
            eagle.Body.Settle(eagle.Seat.position, eagle.Seat.position, eagle.Seat.position + eagle.Seat.forward, haunt, haunt.Pace);
        }
        #endregion

        #region RemoveEagle - 독수리 몸을 등록에서 빼고 없앰
        /// <param name="body">없앨 몸</param>
        void RemoveEagle(EnemyController body)
        {
            _field.RemoveEnemy(body);
            Object.Destroy(body.gameObject);
        }
        #endregion

        #region OnEagleDied - 독수리가 맞아 떨어짐 (적 알림): 잡은 것으로 적고, 땅에 닿기를 기다림
        /// <param name="body">쓰러진 독수리</param>
        void OnEagleDied(EnemyController body)
        {
            body.Died -= OnEagleDied;
            foreach (Eagle eagle in _eagles)
            {
                if (eagle.Body != body) continue;
                eagle.Body = null;
                _data.Caught.Add(new CaughtSpec(eagle.Seat.position, _today()));
            }
            _fallingEagles.Add(body);
        }
        #endregion
    }
}
