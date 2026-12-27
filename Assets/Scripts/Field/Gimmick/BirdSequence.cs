using UnityEngine;

namespace Mage
{
    /// <summary>새 떼가 놀라 날아오르는 연출 (고블린이 길목에 숨을 때): 새마다 다른 쪽으로 파닥이며 떠올라 흩어지다가, 작아지며 없어지면 스스로 지워짐</summary>
    public sealed class BirdSequence : MonoBehaviour
    {
        /// <summary>날아가는 시간 (초)</summary>
        const float FlySeconds = 5f;

        /// <summary>마지막에 작아지는 시간 (초)</summary>
        const float FadeSeconds = 1f;

        /// <summary>새마다 늦게 날아오르는 시간 (초)</summary>
        const float DelayStep = 0.09f;

        /// <summary>처음에 앉아 있는 둘레의 반지름 (m)</summary>
        const float PerchRadius = 1.6f;

        /// <summary>떠오르는 속도 (m/s)</summary>
        const float RiseSpeed = 4.2f;

        /// <summary>흩어지는 속도 (m/s)</summary>
        const float SpreadSpeed = 5.5f;

        /// <summary>새마다 속도가 다른 폭 (비율)</summary>
        const float SpeedSpread = 0.35f;

        /// <summary>날개를 치는 빠르기 (라디안/초)</summary>
        const float FlapSpeed = 28f;

        /// <summary>날개를 치는 폭 (도)</summary>
        const float FlapAngle = 55f;

        /// <summary>새마다 날아가는 쪽이 벌어진 각도 (도)</summary>
        const float TurnStep = 137.5f;

        /// <summary>새 (인스펙터에서만 연결)</summary>
        [SerializeField] Transform[] _birds;

        /// <summary>새마다 왼 날개 (어깨에서 돎. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform[] _lefts;

        /// <summary>새마다 오른 날개 (어깨에서 돎. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform[] _rights;

        /// <summary>날아오른 시간 (초)</summary>
        float _time;

        #region Update - 새마다 자리·날개·크기를 맞추고, 다 날아갔으면 지움
        void Update()
        {
            _time += Time.deltaTime;
            for (int i = 0; i < _birds.Length; i++)
            {
                // 이 새가 날아간 시간 (초), 이 새의 빠르기 배율 (번호마다 다르게)
                float time = Mathf.Max(0f, _time - i * DelayStep);
                float pace = 1f + SpeedSpread * Mathf.Sin(i * 2.4f);
                // 이 새가 날아가는 쪽
                Quaternion turn = Quaternion.AngleAxis(i * TurnStep, Vector3.up);
                _birds[i].localPosition = turn * Vector3.forward * (PerchRadius + SpreadSpeed * pace * time) + Vector3.up * (RiseSpeed * (2f - pace) * time);
                _birds[i].localRotation = turn;
                _birds[i].localScale = Vector3.one * Mathf.Clamp01((FlySeconds - _time) / FadeSeconds);
                // 날개를 친 각도 (도)
                float flap = Mathf.Sin(_time * FlapSpeed + i) * FlapAngle;
                _lefts[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
                _rights[i].localRotation = Quaternion.Euler(0f, 0f, flap);
            }
            if (_time >= FlySeconds) Destroy(gameObject);
        }
        #endregion
    }
}
