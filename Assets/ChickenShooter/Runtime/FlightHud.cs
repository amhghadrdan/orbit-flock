using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static OrbitFlock.FlightUi;

namespace OrbitFlock
{
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    public sealed class FlightHud : MonoBehaviour
    {
        [SerializeField] private StageController stage;
        [SerializeField] private Sprite ship;

        private GameManager game;
        private Color sectorColor;
        private Text round, score, bombs, powerTier, bossPercentage, announcement, defeatScore, finalScore;
        private Image[] rounds, lives, power, food;
        private Image bossFillImage, foodBadge;
        private RectTransform bossFill, scoreRect;
        private GameObject bossPanel, announcementPanel;
        private CanvasGroup announcementGroup;
        private Button pauseButton;
        private GameObject pausePanel, defeatPanel, victoryPanel;
        private Button resumeButton, retryButton, victoryButton;
        private float scorePunch = 1f;
        private int lastScore = -1;
        private float lastBossFraction = 1f;
        private float announcementAlpha;

        private void Awake()
        {
            sectorColor = stage.Level.Number == 1 ? Mint : stage.Level.Number == 2 ? Amber : Rose;
            RectTransform page = Page(GetComponent<Canvas>());
            BuildTopHud(page);
            BuildBottomHud(page);
            BuildCombatPanels(page);

            pausePanel = Overlay(page, "Flight paused", "PAUSED",
                "Returning to the menu keeps your last checkpoint.",
                "Resume", stage.TogglePause, out resumeButton, true, sectorColor);

            defeatPanel = Overlay(page, "Game Over", "GAME OVER",
                $"Restart from Round 1 of {stage.Level.Theme} with 3 lives.",
                "Retry", stage.Retry, out retryButton, true, Rose);
            defeatScore = Label(defeatPanel.transform.GetChild(0), "", 24, 154, 442, 28, 17, Amber, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleCenter);

            victoryPanel = Overlay(page, "Victory", "VICTORY!",
                "All three sectors cleared. The galaxy is safe.",
                "Main Menu", stage.ReturnToMenu, out victoryButton, false, Mint);
            finalScore = Label(victoryPanel.transform.GetChild(0), "", 24, 154, 442, 32, 21, Amber, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleCenter);

            if (EventSystem.current == null)
                new GameObject("Flight EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private void OnEnable()
        {
            game = GameManager.Instance;
            game.RoundChanged += SetRound;
            game.Progress.LivesChanged += SetLives;
            game.Progress.ScoreChanged += SetScore;
            game.Progress.MissilesChanged += SetBombs;
            game.Progress.PowerChanged += SetPower;
            game.Progress.FoodChanged += SetFood;
            stage.AnnouncementChanged += SetAnnouncement;
            stage.BossHealthChanged += SetBossHealth;
            stage.ScreenChanged += SetScreen;

            lastScore = game.Score;
            SetRound(game.Round);
            SetLives(game.Lives);
            SetScore(game.Score);
            SetBombs(game.Bombs);
            SetPower(game.PowerLevel);
            SetFood(game.Food);
        }

        private void OnDisable()
        {
            if (game != null)
            {
                game.RoundChanged -= SetRound;
                game.Progress.LivesChanged -= SetLives;
                game.Progress.ScoreChanged -= SetScore;
                game.Progress.MissilesChanged -= SetBombs;
                game.Progress.PowerChanged -= SetPower;
                game.Progress.FoodChanged -= SetFood;
            }
            if (stage != null)
            {
                stage.AnnouncementChanged -= SetAnnouncement;
                stage.BossHealthChanged -= SetBossHealth;
                stage.ScreenChanged -= SetScreen;
            }
        }

        private void Update()
        {
            if (scoreRect != null && scorePunch > 1.001f)
            {
                scorePunch = Mathf.MoveTowards(scorePunch, 1f, Time.unscaledDeltaTime * 1.4f);
                scoreRect.localScale = Vector3.one * scorePunch;
            }

            if (bossPanel != null && bossPanel.activeSelf && bossFillImage != null)
            {
                if (lastBossFraction <= 0.30f)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
                    bossFillImage.color = Color.Lerp(Rose, Amber, pulse * 0.65f);
                }
                else
                    bossFillImage.color = Rose;
            }

            if (announcementPanel != null && announcementPanel.activeSelf && announcementAlpha < 1f)
            {
                announcementAlpha = Mathf.Min(1f, announcementAlpha + Time.unscaledDeltaTime * 5.5f);
                announcementGroup.alpha = announcementAlpha;
                announcementPanel.transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, announcementAlpha);
            }
        }

        private void BuildTopHud(RectTransform page)
        {
            // Top-left pod: Sector & Round
            Transform leftPod = GlassPanel(page, "Sector pod", 16, 12, 368, 58, PodGlass, Line).transform;
            Image badge = Pill(leftPod, "Level badge", 10, 12, 50, 34, sectorColor);
            Label(badge.transform, $"L{stage.Level.Number}", 0, 0, 50, 34, 16, DeepSpace, DisplayFont,
                FontStyle.Normal, TextAnchor.MiddleCenter, false);
            Label(leftPod, stage.Level.Theme.ToUpperInvariant(), 70, 5, 286, 20, 13, Paper, DisplayFont);
            round = Label(leftPod, "", 70, 23, 286, 20, 12, sectorColor, MonoFont);
            rounds = Segments(leftPod, "Round marker", stage.Level.Rounds.Length, 70, 46, 284, 5, 4);

            // Top-right pod: Score & Pause
            Transform rightPod = GlassPanel(page, "Score pod", 924, 12, 340, 58, PodGlass, Line).transform;
            Label(rightPod, "SCORE", 16, 6, 174, 16, 10, Muted, MonoFont);
            score = Label(rightPod, "", 16, 22, 178, 30, 24, Paper, MonoFont);
            scoreRect = score.rectTransform;
            scoreRect.pivot = new Vector2(0f, 0.5f);
            scoreRect.anchoredPosition = new Vector2(16f, -37f);

            pauseButton = Button(rightPod, "Pause", 204, 11, 124, 36, CardSurface, Paper, BorderGlow, stage.TogglePause, 14);
            if (Theme?.PauseIcon != null)
            {
                Icon(pauseButton.transform, "Pause icon", Theme.PauseIcon, 14, 10, 14, 16, Cyan);
                Text pauseLabel = pauseButton.GetComponentInChildren<Text>();
                pauseLabel.text = "Pause";
                pauseLabel.rectTransform.offsetMin = new Vector2(20, 0);
            }
        }

        private void BuildBottomHud(RectTransform page)
        {
            // Bottom-left pod: Lives & Laser Power
            Transform leftPod = GlassPanel(page, "Ship status pod", 16, 656, 388, 52, PodGlass, Line).transform;
            Label(leftPod, "LIVES", 14, 5, 52, 16, 10, Muted, MonoFont);
            lives = new Image[3];
            for (int i = 0; i < lives.Length; ++i)
                lives[i] = Icon(leftPod, "Life " + (i + 1), ship, 14 + i * 32, 21, 24, 24, Paper);

            Block(leftPod, "Status divider", 120, 11, 1, 30, Line);
            if (Theme?.BoltIcon != null)
                Icon(leftPod, "Power icon", Theme.BoltIcon, 132, 15, 20, 22, sectorColor);

            Label(leftPod, "POWER", 156, 6, 90, 16, 10, Muted, MonoFont);
            powerTier = Label(leftPod, "SINGLE", 248, 6, 126, 16, 10, sectorColor, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleRight);
            power = Segments(leftPod, "Power marker", 3, 156, 28, 218, 9, 5);

            // Bottom-right pod: Super Missiles & Food Meter
            Transform rightPod = GlassPanel(page, "Ordnance pod", 834, 656, 430, 52, PodGlass, Line).transform;
            if (Theme?.MissileIcon != null)
                Icon(rightPod, "Missile icon", Theme.MissileIcon, 14, 12, 26, 28, Color.white);
            bombs = Label(rightPod, "", 44, 8, 48, 36, 21, Paper, MonoFont);
            Image keyPill = Pill(rightPod, "Missile key", 92, 15, 30, 22, CardSurface);
            Label(keyPill.transform, "X", 0, 0, 30, 22, 12, Cyan, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleCenter, false);

            Block(rightPod, "Ordnance divider", 136, 11, 1, 30, Line);

            if (Theme?.FoodSprite != null)
                Icon(rightPod, "Food icon", Theme.FoodSprite, 148, 12, 28, 28, Color.white);
            Label(rightPod, "FOOD", 182, 6, 150, 16, 10, Muted, MonoFont);
            foodBadge = Pill(rightPod, "Next missile tag", 346, 6, 70, 16, new Color32(255, 192, 82, 38));
            Label(foodBadge.transform, "+1 MISSILE", 0, 0, 70, 16, 9, Amber, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleCenter, false);
            food = Segments(rightPod, "Food marker", GameManager.FoodPerMissile, 182, 28, 234, 9, 5);
        }

        private void BuildCombatPanels(RectTransform page)
        {
            // Boss health bar (exact name "Boss health" expected by FlightTests)
            Image bossCard = GlassPanel(page, "Boss health", 406, 12, 468, 54, PodGlass, Rose);
            bossPanel = bossCard.gameObject;
            if (Theme?.BossIcon != null)
                Icon(bossPanel.transform, "Boss emblem", Theme.BossIcon, 14, 10, 24, 24, Rose);

            string bossName = stage.Level.Boss?.Name ?? "Boss";
            Label(bossPanel.transform, bossName, 44, 6, 336, 22, 14, Paper, DisplayFont);
            bossPercentage = Label(bossPanel.transform, "", 382, 6, 72, 22, 14, Rose, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleRight);

            SpriteBox(bossPanel.transform, "Boss health track", 14, 33, 440, 10, Theme?.Pill, TrackBg, true);
            bossFillImage = SpriteBox(bossPanel.transform, "Boss health fill", 14, 33, 440, 10, Theme?.BarFill, Rose, true);
            bossFill = bossFillImage.rectTransform;
            bossPanel.SetActive(false);

            // Frameless stage-cleared announcement text
            RectTransform banner = Rect(page, "Announcement banner", 340, 310, 600, 64);
            announcementPanel = banner.gameObject;
            announcementGroup = announcementPanel.AddComponent<CanvasGroup>();
            announcement = Label(announcementPanel.transform, "", 0, 0, 600, 64, 34, Paper, DisplayFont,
                FontStyle.Normal, TextAnchor.MiddleCenter);
            Outline outline = announcement.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.90f);
            outline.effectDistance = new Vector2(2f, -2f);
            announcementPanel.SetActive(false);
        }

        private GameObject Overlay(Transform page, string screenPrefix, string heading, string detail,
            string action, System.Action callback, out Button firstButton, bool menuButton, Color accent)
        {
            Image shade = Block(page, screenPrefix + " screen", 0, 0, Width, Height, new Color32(5, 9, 20, 212));
            shade.raycastTarget = true;
            CanvasGroup group = shade.gameObject.AddComponent<CanvasGroup>();

            Image card = GlassPanel(shade.transform, "Modal card", 395, 205, 490, 310, PanelGlass, accent);
            SpriteBox(card.transform, "Top glow strip", 36, 0, 418, 5, Theme?.BarFill, accent, true);

            Label(card.transform, heading, 24, 34, 442, 64, 44, Paper, DisplayFont, FontStyle.Normal, TextAnchor.MiddleCenter);
            Label(card.transform, detail, 26, 106, 438, 38, 16, Muted, BodyFont, FontStyle.Normal, TextAnchor.MiddleCenter);

            if (menuButton)
            {
                firstButton = Button(card.transform, action, 32, 224, 206, 52, CyanDeep, Paper, Cyan, callback, 18);
                Button(card.transform, "Main Menu", 252, 224, 206, 52, CardSurface, Paper, BorderGlow, stage.ReturnToMenu, 18);
            }
            else
                firstButton = Button(card.transform, action, 118, 224, 254, 52, CyanDeep, Paper, Cyan, callback, 18);

            shade.gameObject.AddComponent<ModalReveal>().Bind(group, card.transform);
            shade.gameObject.SetActive(false);
            return shade.gameObject;
        }

        private static Image[] Segments(Transform parent, string name, int count, float x, float y,
            float width, float height, float gap)
        {
            var result = new Image[count];
            float segmentWidth = (width - (count - 1) * gap) / count;
            Sprite fill = Theme?.BarFill;
            for (int i = 0; i < count; ++i)
                result[i] = SpriteBox(parent, name + " " + (i + 1), x + i * (segmentWidth + gap), y,
                    segmentWidth, height, fill, TrackBg, true);
            return result;
        }

        private static void SetSegments(Image[] segments, int count, Color lit, Color unlit)
        {
            for (int i = 0; i < segments.Length; ++i)
                segments[i].color = i < count ? lit : unlit;
        }

        private void SetRound(int number)
        {
            round.text = $"Level {stage.Level.Number} - Round {number} / {stage.Level.Rounds.Length}";
            SetSegments(rounds, number, sectorColor, TrackBg);
        }

        private void SetLives(int number) => SetSegments(lives, number, Paper, new Color32(48, 66, 98, 95));

        private void SetScore(int number)
        {
            score.text = number.ToString("000000");
            if (lastScore >= 0 && number > lastScore)
                scorePunch = 1.15f;
            lastScore = number;
        }

        private void SetBombs(int number) => bombs.text = $"x{number:00}";

        private void SetPower(int number)
        {
            SetSegments(power, number, sectorColor, TrackBg);
            powerTier.text = number switch
            {
                1 => "SINGLE",
                2 => "TWIN",
                _ => "SPREAD"
            };
        }

        private void SetFood(int number)
        {
            SetSegments(food, number, Amber, TrackBg);
            if (foodBadge != null)
                foodBadge.color = number >= GameManager.FoodPerMissile - 1
                    ? new Color32(255, 192, 82, 95)
                    : new Color32(255, 192, 82, 36);
        }

        private void SetAnnouncement(string message)
        {
            announcement.text = message;
            bool show = message.Length != 0;
            announcementPanel.SetActive(show);
            if (show)
            {
                announcementAlpha = 0f;
                announcementGroup.alpha = 0f;
            }
        }

        private void SetBossHealth(float? fraction)
        {
            bossPanel.SetActive(fraction.HasValue);
            if (fraction.HasValue)
            {
                lastBossFraction = fraction.Value;
                SetFill(bossFill, fraction.Value, 440f);
                bossPercentage.text = $"{Mathf.CeilToInt(fraction.Value * 100f)}%";
            }
        }

        private void SetScreen(FlightScreen screen)
        {
            pausePanel.SetActive(screen == FlightScreen.Paused);
            defeatPanel.SetActive(screen == FlightScreen.Defeat);
            victoryPanel.SetActive(screen == FlightScreen.Victory);
            pauseButton.interactable = screen == FlightScreen.Playing;

            if (screen == FlightScreen.Defeat)
                defeatScore.text = $"CURRENT SCORE  {game.Score:000000}";
            else if (screen == FlightScreen.Victory)
                finalScore.text = $"FINAL SCORE  {game.Score:000000}";

            GameObject selected = screen switch
            {
                FlightScreen.Paused => resumeButton.gameObject,
                FlightScreen.Defeat => retryButton.gameObject,
                FlightScreen.Victory => victoryButton.gameObject,
                _ => null
            };
            EventSystem.current?.SetSelectedGameObject(selected);
        }
    }
}
