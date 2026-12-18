using System.Collections.Generic;
using ARFPS;
using ARZombieShooter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RewardOffer = RewardedAdManager.Offer;
using Placement = RewardedAdManager.Placement;

namespace DeadWave
{
    // Screen-space controls complement the world-space menu, which can leave the camera's view.
    internal sealed class HuntOverlay : MonoBehaviour
    {
        static readonly Color Ink = new Color32(16, 19, 21, 247);
        static readonly Color Gold = new Color32(255, 195, 67, 255);
        TMP_FontAsset typeface;
        RectTransform safe;
        Rect lastArea;
        Vector2 lastSize;
        MainMenuManager menu;
        GameObject start, privacy, privacyDialog;
        TMP_Text privacyLabel, privacyInfo, privacyAction;
        LevelManager level;
        GameObject skip, hint, help;
        Text helpLabel, rewardLabel;
        Button rewardButton;
        RewardOffer reward;
        bool rewardSeen;
        float nextRewardCheck;
        int losses;
        TMP_Text hintText;
        float hintUntil, nextDropCheck;
        // Live drops can survive the results screen and the next wave.
        readonly List<Transform> drops = new List<Transform>();
        bool mentionedLoot, ended;
        bool aligning;
        internal bool SkipRequested { get; private set; }
        internal CampFacilities ResultShop { get; private set; }

        static HuntOverlay Create(string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(HuntOverlay));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var ui = root.GetComponent<HuntOverlay>();
            // Reuse the results / menu typeface and its material in both scenes.
            foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (font.name == "Roboto-Regular SDF") { ui.typeface = font; break; }
            ui.safe = Box(root.transform, "Safe area", Vector2.zero, 0, 0, 0, 0);
            ui.FitScreen();
            return ui;
        }

        void FitScreen()
        {
            Vector2 size = new Vector2(Screen.width, Screen.height);
            Rect area = Screen.safeArea;
            if (size.x < 1 || size.y < 1 || (lastArea == area && lastSize == size)) return;
            lastSize = size;
            lastArea = area;
            safe.anchorMin = area.min / size;
            safe.anchorMax = area.max / size;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        static RectTransform Box(Transform parent, string name, Vector2 anchor, float x, float y,
            float width, float height, Color? color = null)
        {
            var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = anchor;
            box.anchoredPosition = new Vector2(x, y);
            box.sizeDelta = new Vector2(width, height);
            if (color.HasValue)
            {
                var bg = box.gameObject.AddComponent<Image>();
                bg.color = color.Value;
                bg.raycastTarget = false;
            }
            return box;
        }

        static TMP_Text Label(RectTransform parent, string text, float size, Color color)
        {
            var rect = Box(parent, "Caption", Vector2.zero, 0, 0, 0, 0);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8, 1);
            rect.offsetMax = new Vector2(-8, -1);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            var typeface = parent.GetComponentInParent<HuntOverlay>().typeface;
            if (typeface) label.font = typeface;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.78f;
            label.fontSizeMax = size;
            label.color = color;
            label.text = text;
            return label;
        }

        static TMP_Text Action(RectTransform rect, string text, float size, Color color, UnityEngine.Events.UnityAction click)
        {
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.pressedColor = new Color32(175, 160, 132, 255);
            colors.highlightedColor = new Color32(255, 240, 210, 255);
            button.colors = colors;
            button.onClick.AddListener(click);
            return Label(rect, text, size, color);
        }

        Text balance;
        GameObject recenter;
        int lastBalance = -1;

        void BuildCamp(int day, bool resume, string objective)
        {
            var font = menu.typography;
            menu.Camp.SetDay(day, resume);
            var root = MenuTypography.Fill(safe, "Outpost");
            start = root.gameObject;
            var middle = MenuTypography.Middle;
            var paper = MenuTypography.Paper;
            font.Logo(Box(root, "Dead Wave", Vector2.up, 191, -67, 292, 104), 73);

            var wallet = Box(root, "Wallet", Vector2.one, -235, -69, 184, 79);
            MenuTypography.Control(wallet, () => menu.OpenStore(false));
            font.Icon(wallet, MenuTypography.Glyph.Coin, -64, 0, 37, Color.white);
            balance = MenuTypography.Write(Box(wallet, "Balance", middle, 0, 0, 94, 52), font.caption, "", 33, paper);
            balance.horizontalOverflow = HorizontalWrapMode.Wrap;
            balance.resizeTextForBestFit = true;
            balance.resizeTextMinSize = 15;
            balance.resizeTextMaxSize = 33;
            MenuTypography.Write(Box(wallet, "Add", middle, 65, 0, 40, 48), font.body, "+", 30, Gold);
            var settings = Box(root, "Settings", Vector2.one, -86, -69, 82, 79);
            MenuTypography.Control(settings, menu.OnClick_SettingsMenu);
            font.Icon(settings, MenuTypography.Glyph.Settings, 0, 0, 39, paper);

            var brief = Box(root, "Mission", Vector2.zero, 312, 84, 534, 96, MenuTypography.Ink);
            Box(brief, "Accent", new Vector2(0,.5f), 3, 0, 6, 96, Gold);
            MenuTypography.Write(Box(brief, "Day", middle, -181, 0, 147, 80), font.headline, $"DAY {day:00}", 52, paper);
            Box(brief, "Divider", middle, -100, 0, 2, 53, new Color(1,1,1,.36f));
            MenuTypography.Write(Box(brief, "Type", middle, 91, 19, 340, 34), font.caption,
                "CAMPAIGN   /   " + DayRules.Objective(day).ToString().ToUpperInvariant(), 21, Gold, TextAnchor.MiddleLeft);
            MenuTypography.Write(Box(brief, "Goal", middle, 91, -16, 340, 40), font.body, objective, 23, paper, TextAnchor.MiddleLeft);

            var armory = Box(root, "Armory", Vector2.right, -311, 84, 200, 84);
            MenuTypography.Control(armory, () => menu.OpenStore(true));
            font.Icon(armory, MenuTypography.Glyph.Gun, -65, 0, 40, paper);
            MenuTypography.Write(Box(armory, "Title", middle, 22, 0, 136, 50), font.caption, "ARMORY", 28, paper);
            var shop = Box(root, "Shop", Vector2.right, -120, 84, 150, 84);
            MenuTypography.Control(shop, () => menu.OpenStore(false));
            font.Icon(shop, MenuTypography.Glyph.Bag, -44, 0, 36, paper);
            MenuTypography.Write(Box(shop, "Title", middle, 21, 0, 99, 50), font.caption, "SHOP", 28, paper);

            var center = Box(root, "Center AR", new Vector2(.5f,.5f), 0, -135, 270, 77, Gold);
            Action(center, "CENTER MENU", 27, Ink, menu.Camp.Recenter);
            recenter = center.gameObject;
            recenter.SetActive(false);
        }

        internal static void QuickStart(MainMenuManager menu, int day, bool resume)
        {
            var ui = Create("Hunt / Main menu");
            ui.menu = menu;
            var objective = DayRules.Objective(day) switch
            {
                Mission.Hold => $"Survive {DayRules.HoldSeconds(day)} seconds",
                Mission.Rush => $"Rush  /  {DayRules.Target(day)} zombies",
                _ => $"Eliminate {DayRules.Target(day)} zombies"
            };
            if (day == 2 && DualPistolTrial.Eligible) objective = "Dual Pistols trial";
            if (menu.Camp)
                ui.BuildCamp(day, resume, objective);
            else
            {
                var panel = Box(ui.safe, "Campaign shortcut", new Vector2(.5f, 0), 0, 83, 406, 124, Ink);
                ui.start = panel.gameObject;
                Label(Box(panel, "Objective", Vector2.one * .5f, 0, 38, 398, 44),
                    $"DAY {day}   /   {objective}", 23, Color.white);
                var launch = Box(panel, "Start campaign", Vector2.one * .5f, 0, -21, 390, 67, Gold);
                Action(launch, resume ? "RESUME HUNT   >" : "START HUNT   >", 30, Ink, () =>
                {
                    if (!GameManager.instance.CanPlay) return;
                    ui.start.SetActive(false);
                    ui.menu.OnPlayGameClicked((int)GamePlayMode.Story);
                });
            }
            if (menu.Camp && menu.facilities)
            {
                var facilities = MenuTypography.Fill(ui.safe, "Facilities").gameObject.AddComponent<CampFacilities>();
                facilities.Setup(menu, ui.ShowPrivacy);
                menu.Facilities = facilities;
            }
            ui.BuildPrivacy();
        }

        void BuildPrivacy()
        {
            var open = Box(safe, "Gameplay analytics", new Vector2(1, 0), -146, 52, 264, 64, Ink);
            privacy = open.gameObject;
            if (menu.Camp) privacy.SetActive(false);
            privacyLabel = Action(open, "", 20, Color.white, ShowPrivacy);
            var shade = Box(safe.parent, "Analytics options", Vector2.zero, 0, 0, 0, 0, new Color(0,0,0,.82f));
            shade.anchorMax = Vector2.one;
            shade.GetComponent<Image>().raycastTarget = true;
            privacyDialog = shade.gameObject;
            var panel = Box(shade, "Permission", Vector2.one * .5f, 0, 0, 720, 380, Ink);
            Label(Box(panel,"Title", Vector2.one * .5f,0,132,660,60), "GAMEPLAY ANALYTICS", 32, Gold);
            privacyInfo = Label(Box(panel,"Details",Vector2.one * .5f,0,18,648,164), "", 23, Color.white);
            Action(Box(panel,"Cancel", Vector2.one * .5f,-171,-123,312,72,Color.white), "CANCEL", 24, Ink,
                () => privacyDialog.SetActive(false));
            privacyAction = Action(Box(panel,"Change sharing", Vector2.one * .5f,161,-123,339,72,Gold),
                "", 23, Ink, () =>
                {
                    PlayMetrics.SetSharing(!PlayMetrics.Sharing);
                    privacyDialog.SetActive(false);
                    UpdateSharingText();
                });
            UpdateSharingText();
            privacyDialog.SetActive(false);
        }

        void UpdateSharingText() => privacyLabel.text = PlayMetrics.Sharing ? "Share play stats  /  ON" : "Share play stats  /  OFF";

        void ShowPrivacy()
        {
            bool on = PlayMetrics.Sharing;
            privacyInfo.text = on
                ? "Stop sharing gameplay stats with Unity Analytics? This clears the local event log and requests deletion of previously shared data."
                : "Share play, shop, purchase and ad activity, timing, language, platform and app version with Unity Analytics using a random install ID. No images or room coordinates. Turn off here anytime.";
            privacyAction.text = on ? "STOP & REQUEST DELETION" : "SHARE STATS";
            privacyDialog.SetActive(true);
        }

        internal static HuntOverlay ForCombat(LevelManager level)
        {
            var ui = Create("Hunt / Guidance");
            ui.level = level;
            var strip = Box(ui.safe, "Field tip", new Vector2(.5f,.72f),0,0,580,55, Ink);
            ui.hint = strip.gameObject;
            Box(strip, "Accent", new Vector2(0,.5f), 3, 0, 6, 55, Gold);
            ui.hintText = Label(strip, "", 24, Color.white);
            var button = Box(ui.safe, "Skip defeat", new Vector2(.5f,0), 0, 88, 275, 76, Ink);
            ui.skip = button.gameObject;
            Action(button, "SKIP   >", 26, Gold, () => ui.SkipRequested = true);
            var results = GameUIManager.instance.GetComponentInChildren<CompleteViewModel>(true);
            ui.ResultShop = results.CreateShop(ui.safe);
            ui.help = results.RetryTip.gameObject;
            ui.helpLabel = ui.help.GetComponentInChildren<Text>(true);
            results.RetryTip.onClick.AddListener(ui.ShowRetryTip);
            ui.rewardButton = results.Reward;
            ui.rewardLabel = results.Reward.GetComponentInChildren<Text>(true);
            ui.rewardButton.onClick.AddListener(ui.WatchAd);
            ui.ResetAttempt();
            return ui;
        }

        internal void ResetAttempt()
        {
            help.SetActive(false);
            rewardButton.gameObject.SetActive(false);
            reward = null;
            rewardSeen = false;
            nextRewardCheck = 0;
            ended = mentionedLoot = aligning = false;
            if (level.CurrentLevel > 3) drops.Clear();
            else drops.RemoveAll(item => !item);
            hint.SetActive(false);
            HideSkip();
        }

        internal void ShowMission()
        {
            if (GameManager.PlayMode != GamePlayMode.Story) return;
            if (level.FastRetry)
                Tip($"DAY {level.CurrentLevel}   /   " + (level.Holding
                    ? $"Survive {DayRules.HoldSeconds(level.CurrentLevel)} seconds"
                    : $"Clear {DayRules.Target(level.CurrentLevel)} zombies"), 1.4f);
            else if (level.CurrentLevel == 1) Tip("Aim at the zombie and fire", 3.4f);
            else if (DualPistolTrial.Active) Tip($"Dual Pistols   /   {DualPistolTrial.Rounds} free rounds this stage", 3.5f);
            else if (level.CurrentLevel == 3 && GameManager.PlayerHandler.Inventory.grenade > 0)
            {
                Tip("Tap the grenade when the pair closes in", 5f);
            }
        }

        void Tip(string message, float seconds)
        {
            hintUntil = Time.time + seconds;
            hintText.text = message;
            hint.SetActive(true);
        }

        internal void AimLevel()
        {
            if (aligning || ended) return;
            aligning = true;
            Tip("Hold your phone level to see the zombie", 2.5f);
        }

        internal void ShowLoot(Transform item)
        {
            if (GameManager.PlayMode == GamePlayMode.Story && level.CurrentLevel <= 3)
                drops.Add(item);
        }

        internal void Collected()
        {
            PlayMetrics.Event("loot_collected");
            if (mentionedLoot) hint.SetActive(false);
            mentionedLoot = true;
        }

        internal void OfferSkip()
        {
            SkipRequested = false;
            hint.SetActive(false);
            skip.SetActive(true);
        }

        internal void HideSkip()
        {
            SkipRequested = false;
            skip.SetActive(false);
        }

        void ShowRetryTip()
        {
            helpLabel.text = level.CurrentLevel switch
            {
                2 when DualPistolTrial.Active => "Aim for the head. Fire in short bursts.",
                3 when GameManager.PlayerHandler.Inventory.grenade > 0 => "Wait for the pair, then tap the grenade.",
                _ => "Line up the crosshair, then tap fire."
            };
        }

        internal void EndAttempt(bool won)
        {
            losses = won ? 0 : losses + 1;
            helpLabel.text = "SHOW TIP";
            ended = true;
            if (won && GameManager.PlayMode == GamePlayMode.Story)
                reward = new RewardOffer(Placement.Victory);
            else if (level.CanContinueWithAd)
            {
                // Bind late SDK callbacks to this exact defeat, including across paid retries.
                RewardOffer defeat = null;
                defeat = new RewardOffer(Placement.Revive, () => this && level && reward == defeat &&
                    level.CanContinueWithAd && AtResults, level.ContinueWithAd);
                reward = defeat;
            }
            HideSkip();
            hint.SetActive(false);
        }

        static bool AtResults => GameUIManager.instance &&
            GameUIManager.instance.stateMain == Core.GameState.State.GameOver;

        void WatchAd()
        {
            if (reward != null && AtResults && reward.Eligible)
                RewardedAdManager.Show(reward);
        }

        void RefreshReward()
        {
            var button = rewardButton.gameObject;
            if (reward == null || !AtResults)
            {
                if (button.activeSelf) button.SetActive(false);
                return;
            }
            bool victory = reward.source == Placement.Victory;
            if (reward.claimed)
            {
                if (victory && rewardButton.interactable)
                {
                    rewardButton.interactable = false;
                    rewardLabel.text = $"+{SIS.DBManager.RewardCoins} BONUS COINS ADDED";
                }
                if (button.activeSelf != victory) button.SetActive(victory);
                return;
            }
            if (Time.unscaledTime < nextRewardCheck) return;
            nextRewardCheck = Time.unscaledTime + .25f;
            RewardedAdManager.Prepare();
            bool visible = reward.Eligible && RewardedAdManager.Available;
            if (visible && !rewardSeen)
            {
                rewardButton.interactable = true;
                rewardLabel.text = victory ? $"WATCH AD   /   +{SIS.DBManager.RewardCoins} COINS"
                    : "WATCH AD   /   CONTINUE FREE";
                rewardSeen = true;
                reward.Track("ad_offer");
            }
            if (button.activeSelf != visible) button.SetActive(visible);
        }

        void LateUpdate()
        {
            FitScreen();
            if (menu)
            {
                bool home = menu.mainCanvas.activeSelf && !menu.uiCamera.activeSelf && GameManager.instance.CanPlay;
                if (start.activeSelf != home) start.SetActive(home);
                if (home && menu.Camp)
                {
                    int funds = SIS.DBManager.GetFunds("coins");
                    if (lastBalance != funds) { balance.text = funds.ToString(); lastBalance = funds; }
                    bool center = menu.Camp.NeedsCenter;
                    if (center != recenter.activeSelf) recenter.SetActive(center);
                }
                bool options = !menu.Facilities && ((home && !menu.Camp) ||
                    (menu.uiCamera.activeSelf && menu.topPanleHandler.currentPanelIndex == 1));
                if (privacy.activeSelf != options) privacy.SetActive(options);
                if (menu.Facilities && menu.Facilities.InSettings) return;
                if (!options && privacyDialog.activeSelf) privacyDialog.SetActive(false);
                return;
            }
            if (!level) return;
            if (ended)
            {
                RefreshReward();
                bool offer = losses >= 2 && GameManager.PlayMode == GamePlayMode.Story &&
                    level.CurrentLevel <= 3 && GameUIManager.instance &&
                    GameUIManager.instance.stateMain == Core.GameState.State.GameOver;
                if (help.activeSelf != offer) help.SetActive(offer);
                return;
            }
            if (skip.activeSelf) return;
            bool active = Time.timeScale > 0 && GameUIManager.instance && GameUIManager.instance.stateMain == Core.GameState.State.Normal;
            if (hint.activeSelf && (!active || Time.time >= hintUntil)) hint.SetActive(false);
            if (!active || hint.activeSelf || mentionedLoot || drops.Count == 0 || Time.time < nextDropCheck) return;
            nextDropCheck = Time.time + .2f;
            Camera view = SwarmSpawner.PlayerCamera();
            if (!view || !view.TryGetComponent<raycastfire>(out var gun)) return;
            LevelManager.SyncBeforeQuery();
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var item = drops[i];
                if (!item) { drops.RemoveAt(i); continue; }
                if (!item.gameObject.activeInHierarchy) continue;
                var p = view.WorldToViewportPoint(item.position);
                if (p.z <= 0 || p.x <= 0 || p.x >= 1 || p.y <= 0 || p.y >= 1) continue;
                // Use the weapon's hit mask. An enemy can be in front of a visible drop.
                Vector3 origin = view.transform.position;
                if (!Physics.Raycast(origin, item.position - origin, out var hit, gun.range, gun.mask) ||
                    !hit.collider.transform.IsChildOf(item)) continue;
                mentionedLoot = true;
                Tip("Shoot the supply drop to collect it", 3f);
                break;
            }
        }
    }
}
