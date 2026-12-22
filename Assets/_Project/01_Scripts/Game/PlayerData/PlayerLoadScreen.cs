using TMPro;
using UnityEngine;

namespace Hexpanse.Game.PlayerData
{
    /// <summary>
    /// 유저 데이터를 불러오는 동안 게임 화면을 가리고 상태를 알린다. 씬에는 켜진 채로 둔다 (PlayerData ADR-001).
    /// </summary>
    public sealed class PlayerLoadScreen : MonoBehaviour
    {
        // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
        private const string LoadingText = "저장 데이터를 불러오는 중";
        private const string FailureText = "저장 데이터를 불러오지 못했습니다.";

        [SerializeField] private TMP_Text _statusText;

        public void ShowLoading()
        {
            _statusText.text = LoadingText;
        }

        public void ShowFailure()
        {
            _statusText.text = FailureText;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
