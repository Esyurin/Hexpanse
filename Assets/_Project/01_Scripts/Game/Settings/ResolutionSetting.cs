using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Hexpanse.Game.Settings
{
    /// <summary>
    /// 지도를 그리는 해상도를 바꾸고 이 기기에 기억한다. 글자와 버튼은 언제나 화면 크기대로 그린다.
    /// Web에서는 창의 크기를 페이지가 정하므로 창은 바꾸지 않는다.
    /// </summary>
    public sealed class ResolutionSetting : MonoBehaviour
    {
        private const string HeightKey = "Hexpanse.ResolutionHeight";

        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _valueText;

        private UniversalRenderPipelineAsset _pipelineAsset;
        private float _originalScale;
        private int _height;
        private int _appliedScreenHeight;

        private void Awake()
        {
            _pipelineAsset = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            _originalScale = _pipelineAsset.renderScale;
            _height = PlayerPrefs.GetInt(HeightKey, RenderResolution.Automatic);
            _button.onClick.AddListener(OnClicked);
            Apply();
        }

        private void Update()
        {
            // 전체 화면으로 바꾸거나 창 크기가 달라져도 고른 해상도를 유지한다.
            if (Screen.height != _appliedScreenHeight)
            {
                Apply();
            }
        }

        private void OnDestroy()
        {
            // 에디터에서는 Play를 끝내도 에셋에 바꾼 값이 남으므로 되돌린다.
            _pipelineAsset.renderScale = _originalScale;
        }

        private void OnClicked()
        {
            _height = RenderResolution.GetNext(_height);
            Apply();
            PlayerPrefs.SetInt(HeightKey, _height);
            PlayerPrefs.Save();
        }

        private void Apply()
        {
            _appliedScreenHeight = Screen.height;
            _pipelineAsset.renderScale = RenderResolution.GetScale(_height, _appliedScreenHeight);
            _valueText.text = RenderResolution.Format(_height);
        }
    }
}
