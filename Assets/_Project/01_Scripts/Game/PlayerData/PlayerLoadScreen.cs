using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.PlayerData
{
    /// <summary>
    /// 기획 데이터와 유저 데이터를 불러오는 동안 게임 화면을 가리고 상태를 알린다. 씬에는 켜진 채로 둔다 (PlayerData ADR-001).
    /// </summary>
    public sealed class PlayerLoadScreen : MonoBehaviour
    {
        // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
        private const string LoadingText = "게임 데이터를 불러오는 중";
        private const string DesignUnavailableText = "게임 데이터를 불러오지 못했습니다.";
        private const string DesignUnreadableText = "게임 데이터를 읽을 수 없습니다.";
        private const string UnavailableText = "저장 데이터를 불러오지 못했습니다.";
        private const string UnreadableText = "저장 데이터를 읽을 수 없습니다.";

        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private GameObject _failureButtons;
        [SerializeField] private Button _retryButton;

        /// <summary>유저가 「다시 시도」를 눌렀다.</summary>
        public event Action RetryRequested;

        private void ShowFailure(string message)
        {
            _statusText.text = message;
            _failureButtons.SetActive(true);
        }

        public void ShowLoading()
        {
            _statusText.text = LoadingText;
            _failureButtons.SetActive(false);
        }

        /// <summary>기획 데이터를 받지 못했다. 저장 데이터의 문제로 오해하지 않게 문구를 나눈다 (DesignData FR-007).</summary>
        public void ShowDesignUnavailable()
        {
            ShowFailure(DesignUnavailableText);
        }

        /// <summary>받은 기획 데이터를 쓸 수 없다.</summary>
        public void ShowDesignUnreadable()
        {
            ShowFailure(DesignUnreadableText);
        }

        /// <summary>저장 데이터를 서버에서 받지 못했다. 다시 시도하면 성공할 수 있다.</summary>
        public void ShowUnavailable()
        {
            ShowFailure(UnavailableText);
        }

        /// <summary>받은 저장 데이터로 게임을 복원할 수 없다 (PlayerData FR-004).</summary>
        public void ShowUnreadable()
        {
            ShowFailure(UnreadableText);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void Awake()
        {
            _retryButton.onClick.AddListener(() => RetryRequested?.Invoke());
        }
    }
}
