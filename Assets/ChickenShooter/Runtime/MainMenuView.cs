using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ChickenShooter
{
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private Slider music;
        [SerializeField] private Slider effects;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Text status;
        [SerializeField] private GameObject mainActions;
        [SerializeField] private GameObject optionsActions;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button optionsBack;
        GameManager manager;

        void Start()
        {
            manager = GameManager.Instance;
            continueButton.interactable = manager.HasSave;
            music.SetValueWithoutNotify(StageFeedback.MusicVolume);
            effects.SetValueWithoutNotify(StageFeedback.EffectsVolume);
            audioSource.volume = music.value;
            manager.SaveFailed += ShowError;
        }

        void OnDestroy() { if (manager) manager.SaveFailed -= ShowError; }
        void ShowError(string message) => status.text = message;
        public void NewGame() => manager.NewGame();
        public void Continue() => manager.Continue();
        public void OpenOptions()
        {
            if (!mainActions || !optionsActions) return;
            optionsActions.SetActive(true);
            mainActions.SetActive(false);
            if (EventSystem.current && optionsBack) EventSystem.current.SetSelectedGameObject(optionsBack.gameObject);
        }

        public void CloseOptions()
        {
            if (!mainActions || !optionsActions) return;
            mainActions.SetActive(true);
            optionsActions.SetActive(false);
            if (EventSystem.current && optionsButton) EventSystem.current.SetSelectedGameObject(optionsButton.gameObject);
        }

        public void Quit() => Application.Quit();
        public void Music(float value) { StageFeedback.MusicVolume = value; audioSource.volume = value; }
        public void Effects(float value) => StageFeedback.EffectsVolume = value;
    }
}
