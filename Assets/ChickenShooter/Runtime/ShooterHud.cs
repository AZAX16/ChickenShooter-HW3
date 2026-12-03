using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ChickenShooter
{
    public sealed class ShooterHud : MonoBehaviour
    {
        [SerializeField] private Text levelRound;
        [SerializeField] private Text score;
        [SerializeField] private Image[] hearts;
        [SerializeField] private Text stock;
        [SerializeField] private Image food;
        [SerializeField] private Text powerText;
        [SerializeField] private Image[] powerPips;
        [Header("Enemy warnings")]
        [SerializeField] private GameObject flankLeft;
        [SerializeField] private GameObject flankRight;
        [SerializeField] private Color callWarningColor = new(1f,.57f,.29f);
        [Header("HUD Colors")]
        [SerializeField] private Color pipOn = new(.98f,.66f,.4f);
        [SerializeField] private Color pipOff = new(.27f,.23f,.34f);
        [SerializeField] private Color activeLife = new(1f,.62f,.45f);
        [SerializeField] private Color inactiveLife = new(.37f,.24f,.28f);
        [SerializeField] private Color salvageBarColor = new(.86f,.68f,.32f);
        [SerializeField] private Color bossBarColor = new(1f,.32f,.48f);
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private Text bossLabel;
        [SerializeField] private Image bossHealth;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject lossPanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private Text banner;
        [SerializeField] private Text notification;
        StageDirector stage;
        GameManager manager;
        StageState previous = (StageState)(-1);

        public void Initialize(StageDirector director)
        {
            stage = director;
            manager = director.Manager;
            manager.StatsChanged += Refresh;
            manager.SaveFailed += ShowSaveError;
            stage.RoundChanged += Refresh;
            stage.StateChanged += Refresh;
            stage.TacticalDisplayChanged += RefreshBoss;
        }

        void OnDestroy()
        {
            if (manager)
            {
                manager.StatsChanged -= Refresh;
                manager.SaveFailed -= ShowSaveError;
            }
            if (stage)
            {
                stage.RoundChanged -= Refresh;
                stage.StateChanged -= Refresh;
                stage.TacticalDisplayChanged -= RefreshBoss;
            }
        }

        public void Refresh()
        {
            var checkpoint = stage.Manager.State;
            var s = checkpoint.stats;
            levelRound.text = $"STAGE {checkpoint.level}   /   WAVE {checkpoint.round:00}";
            score.text = s.score.ToString("0000000");
            stock.text = $"BOMBS {s.missiles:00}";
            if (powerText) powerText.text = $"POWER {s.power}/{PlayerStats.MaxPower}";
            if (powerPips != null)
                for (int i = 0; i < powerPips.Length; i++) powerPips[i].color = i < s.power ? pipOn : pipOff;
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i < s.lives ? activeLife : inactiveLife;
            food.fillAmount = s.food / 100f;
            pausePanel.SetActive(stage.State == StageState.Paused);
            lossPanel.SetActive(stage.State == StageState.GameOver);
            victoryPanel.SetActive(stage.State == StageState.Victory);
            bannerPanel.SetActive(stage.State is StageState.Intro or StageState.Transition);
            banner.text = stage.State == StageState.Transition ? "SECTOR CLEAR" : $"WAVE {checkpoint.round:00}";
            if (stage.State is StageState.Victory or StageState.GameOver)
                stock.text = stage.State == StageState.Victory ? "CAMPAIGN COMPLETE" : "SHIP LOST";
            RefreshBoss();
            if (previous != stage.State)
            {
                var active = stage.State switch
                {
                    StageState.Paused => pausePanel,
                    StageState.GameOver => lossPanel,
                    StageState.Victory => victoryPanel,
                    _ => null
                };
                if (EventSystem.current && active)
                {
                    var button = active.GetComponentInChildren<Button>();
                    if (button) EventSystem.current.SetSelectedGameObject(button.gameObject);
                }
                previous = stage.State;
            }
        }

        public void RefreshBoss()
        {
            var flanks = stage.FlankWarning;
            bool showLeft = (flanks & FlankSides.Left) != 0;
            bool showRight = (flanks & FlankSides.Right) != 0;
            if (flankLeft && flankLeft.activeSelf != showLeft) flankLeft.SetActive(showLeft);
            if (flankRight && flankRight.activeSelf != showRight) flankRight.SetActive(showRight);
            bool call = stage.IsRoosterWarning;
            bool salvage = stage.State == StageState.Salvage;
            bool show = call || salvage || (stage.BossMaxHP > 0 && (stage.State is StageState.Playing or StageState.Paused));
            if (bossPanel.activeSelf != show) bossPanel.SetActive(show);
            if (!show) return;
            if (call)
            {
                bossLabel.text = "STOP THE ROOSTER";
                bossHealth.color = callWarningColor;
                bossHealth.fillAmount = stage.RoosterWarningFraction;
                return;
            }
            if (salvage)
            {
                bossLabel.text = $"COLLECT LOOT   {Mathf.CeilToInt(stage.SalvageTimeLeft)}s";
                bossHealth.color = salvageBarColor;
                bossHealth.fillAmount = stage.SalvageFraction;
                return;
            }
            bossLabel.text = "BOSS  /  " + stage.BossPhaseName.ToUpperInvariant();
            bossHealth.color = bossBarColor;
            bossHealth.fillAmount = stage.BossHP / (float)stage.BossMaxHP;
        }

        public void ShowSaveError(string message) => notification.text = message;
        public void Pause() => stage.Pause();
        public void Resume() => stage.Resume();
        public void Retry() => stage.Retry();
        public void MainMenu() => stage.MainMenu();
    }
}
