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
        TMP_Text killText, threatText;
        RectTransform killCard, threatCard;
        CanvasGroup killFade;
        Camera weaponView;
        float killUntil;
        int lastThreatValue;
        const float KillSeconds = .85f;
        float hintUntil, nextDropCheck;
        // Live drops can survive the results screen and the next wave.
        readonly List<Transform> drops = new List<Transform>();
        bool mentionedLoot, ended;
        bool aligning;
        Camera openingView;
        Transform openingTarget;
        float chestHeight, nextAimCheck;
        string aimPrompt;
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

        readonly PortraitLayout layout = new();
        void FitScreen()
        {
            Vector2 size = new Vector2(Screen.width, Screen.height);
            Rect area = PortraitLayout.Safe;
            if (size.x < 1 || size.y < 1 || (lastArea == area && lastSize == size)) return;
            lastSize = size;
            lastArea = area;
            safe.anchorMin = area.min / size;
            safe.anchorMax = area.max / size;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            bool portrait = PortraitLayout.Active;
            var scaler = GetComponent<CanvasScaler>();
            scaler.referenceResolution = portrait ? new Vector2(800,960) : new Vector2(1280,720);
            layout.Restore();
            if (!portrait || !start || !menu || !menu.Camp) return;
            var root = start.transform;
            layout.Place(root.Find("Dead Wave"),Vector2.up,175,-74);
            layout.Place(root.Find("Wallet"),Vector2.one,-239,-74,1.12f);
            layout.Place(root.Find("Settings"),Vector2.one,-68,-74,1.12f);
            if (root.Find("Weekly")) layout.Place(root.Find("Weekly"),Vector2.up,150,-192,1.04f,240,78);
            var bottom = new Vector2(.5f,0);
            layout.Place(root.Find("Mission"),bottom,0,228,1.34f);
            layout.Place(root.Find("Selfie"),bottom,-258,82,1.12f,205,92);
            layout.Place(root.Find("Armory"),bottom,0,82,1.12f,222,92);
            layout.Place(root.Find("Shop"),bottom,251,82,1.12f,191,92);
            layout.Place(recenter.transform,new Vector2(.5f,1),WeeklySurvival.Enabled ? 160 : 0,-197,1.1f);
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
            GameText.Set(label, text);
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
#if UNITY_ANDROID
            menu.Camp.BindSigns(root);
#endif
            var middle = MenuTypography.Middle;
            var paper = MenuTypography.Paper;
            font.Logo(Box(root, "Dead Wave", Vector2.up, 191, -67, 292, 104), 73);
            if (WeeklySurvival.Enabled)
            {
                var weekly = Box(root, "Weekly", Vector2.up, 160, -175, 230, 74);
                MenuTypography.Control(weekly, () => WeeklyPanel.Open(font));
                MenuTypography.Write(MenuTypography.Fill(weekly,"Label"),font.caption,"WEEKLY",29,Gold);
            }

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
            MenuTypography.Write(Box(brief, "Day", middle, -181, 0, 147, 80), font.headline, GameText.Format("DAY {0}", day.ToString("00")), 52, paper);
            Box(brief, "Divider", middle, -100, 0, 2, 53, new Color(1,1,1,.36f));
            MenuTypography.Write(Box(brief, "Type", middle, 91, 19, 340, 34), font.caption,
                GameText.Pair("CAMPAIGN", DayRules.Objective(day).ToString().ToUpperInvariant()), 21, Gold, TextAnchor.MiddleLeft);
            MenuTypography.Write(Box(brief, "Goal", middle, 91, -16, 340, 40), font.body, objective, 23, paper, TextAnchor.MiddleLeft);

            var selfie = Box(root, "Selfie", Vector2.right, -519, 84, 183, 84);
            MenuTypography.Control(selfie, () => ZombieSelfie.Open(font));
            MenuTypography.Write(Box(selfie,"Title",middle,0,0,173,60),font.caption,"SELFIE",30,Gold);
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
                Mission.Hold => GameText.Format("Survive {0} seconds", DayRules.HoldSeconds(day)),
                Mission.Rush => GameText.Format("Rush  /  {0} zombies", DayRules.Target(day)),
                _ => GameText.Format("Eliminate {0} zombies", DayRules.Target(day))
            };
            if (day == 2 && DualPistolTrial.Eligible) objective = "Dual Pistols trial";
            if (DayRules.SideMission(day) != Threat.None) objective = DayRules.Brief(day);
            if (menu.Camp)
                ui.BuildCamp(day, resume, objective);
            else
            {
                var panel = Box(ui.safe, "Campaign shortcut", new Vector2(.5f, 0), 0, 83, 406, 124, Ink);
                ui.start = panel.gameObject;
                Label(Box(panel, "Objective", Vector2.one * .5f, 0, 38, 398, 44),
                    GameText.Pair(GameText.Format("DAY {0}", day), objective), 23, Color.white);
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
            // One neutral choice on returning to camp after a win. Never override a decision.
            if (resume && menu.Camp && PlayMetrics.MayAsk && !SaveRecovery.Blocked)
                ui.ShowPrivacy(true);
            ui.lastSize = Vector2.zero;
            ui.FitScreen();
        }

        bool firstChoice;
        TMP_Text privacyCancel;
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
            privacyCancel = Action(Box(panel,"Cancel", Vector2.one * .5f,-171,-123,312,72,Color.white), "CANCEL", 24, Ink,
                () => {
                    if (firstChoice && PlayMetrics.MayAsk) PlayMetrics.SetSharing(false);
                    privacyDialog.SetActive(false);
                });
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

        void UpdateSharingText() => GameText.Set(privacyLabel, PlayMetrics.Sharing ? "Share play stats  /  ON" : "Share play stats  /  OFF");

        void ShowPrivacy() => ShowPrivacy(false);

        void ShowPrivacy(bool first)
        {
            firstChoice = first;
            GameText.Set(privacyCancel, first ? "KEEP OFF" : "CANCEL");
            bool on = PlayMetrics.Sharing;
            GameText.Set(privacyInfo, on
                ? "Stop sharing gameplay stats with Unity Analytics? This clears the local event log and requests deletion of previously shared data."
                : "Share play, shop, purchase and ad activity, timing, language, platform and app version with Unity Analytics using a random install ID. No images or room coordinates. Optional. Change in Settings.");
            GameText.Set(privacyAction, on ? "STOP & REQUEST DELETION" : "SHARE STATS");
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
            ui.BuildCombatFeedback();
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

        void BuildCombatFeedback()
        {
            // Both cards are visual only. Never intercept fire, look or reload touches.
            killCard = Box(safe, "Kill confirmation", Vector2.one * .5f, 0, -72, 326, 35, Ink);
            killFade = killCard.gameObject.AddComponent<CanvasGroup>();
            killFade.blocksRaycasts = false;
            killText = Label(killCard, "", 21, Gold);
            threatCard = Box(safe, "Priority target", Vector2.one * .5f, 0, 0, 176, 34, Ink);
            threatText = Label(threatCard, "", 20, Gold);
            Box(threatCard, "Line", new Vector2(.5f, 0), 0, 1, 54, 3, Gold);
            ClearFeedback();
        }

        void ClearFeedback()
        {
            killCard.gameObject.SetActive(false);
            threatCard.gameObject.SetActive(false);
            killUntil = 0;
            lastThreatValue = -1;
        }

        internal void ConfirmKill(int points, int chain, int mastery, string weapon = null)
        {
            if (ended || skip.activeSelf) return;
            StopGuidance();
            string caption = chain == 0 ? "KILL" : chain == 1 ? "HEADSHOT" : GameText.Pair("HEADSHOT", GameText.Format("STREAK {0}", chain));
            killText.color = chain == 0 ? Color.white : Gold;
            GameText.Set(killText, GameText.Arabic ? $"+{points}    {GameText.Get(caption)}" : $"{GameText.Get(caption)}    +{points}");
            killUntil = Time.time + KillSeconds;
            killFade.alpha = 1;
            killCard.gameObject.SetActive(true);
            if (WeaponMastery.IsUnlock(mastery))
                FieldMessage(GameText.Pair(WeaponMastery.Rank(mastery), WeaponMastery.Unlocked(mastery, weapon)));
        }

        internal void FieldMessage(string message) => Tip(message, 2.4f);

        void UpdateFeedback(bool active)
        {
            if (!active) { if (killUntil > 0 || threatCard.gameObject.activeSelf) ClearFeedback(); return; }
            if (killCard.gameObject.activeSelf)
            {
                float left = killUntil - Time.time;
                if (left <= 0) { killUntil = 0; killCard.gameObject.SetActive(false); }
                else
                {
                    killFade.alpha = Mathf.Clamp01(left * 4f);
                    killCard.anchoredPosition = new Vector2(0, -58 - 18 * left / KillSeconds);
                    killCard.localScale = Vector3.one * (1f + .12f * Mathf.Clamp01(1f - (KillSeconds-left) * 8f));
                }
            }
            var target = level.PriorityTarget;
            if (target && !weaponView) weaponView = SwarmSpawner.PlayerCamera();
            if (!target || !weaponView || !target.ArmorReady)
            {
                if (threatCard.gameObject.activeSelf) threatCard.gameObject.SetActive(false);
                return;
            }
            bool rescue = level.RescueTime > 0;
            int value = rescue ? Mathf.CeilToInt(level.RescueTime) : target.Plates;
            if (value != lastThreatValue)
            {
                lastThreatValue = value;
                GameText.Set(threatText, rescue ? (target.Plates > 0 ? GameText.Format("ARMOR  {0}s", value) : GameText.Format("TARGET   {0}s", value)) : value > 0 ? GameText.Format("ARMOR   {0}/3", value) : "EXPOSED");
                threatText.color = rescue && value <= 3 ? new Color32(255,132,96,255) : Gold;
            }
            var p = weaponView.WorldToScreenPoint(target.transform.position + Vector3.up * 2.1f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, p, null, out var point);
            float x = safe.rect.width * .5f - 96;
            float y = safe.rect.height * .5f - (PortraitLayout.Active ? 205 : 90);
            if (p.z <= 0) point = new Vector2(-Mathf.Sign(point.x) * x, 0);
            // Keep the center clear even while aiming directly at the marker.
            if (Mathf.Abs(point.x) < 110) point.y = Mathf.Max(point.y, 68);
            float tipY = safe.rect.height * .22f;
            if (hint && hint.activeSelf && Mathf.Abs(point.x) < 384 && Mathf.Abs(point.y - tipY) < 52)
                point.y = tipY + 52 <= y ? tipY + 52 : tipY - 52;
            threatCard.anchoredPosition = new Vector2(Mathf.Clamp(point.x,-x,x), Mathf.Clamp(point.y,-y,y));
            if (!threatCard.gameObject.activeSelf) threatCard.gameObject.SetActive(true);
        }

        internal void ResetAttempt()
        {
            StopGuidance();
            ClearFeedback();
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
            if (WeeklySurvival.Playing) { Tip(WeeklySurvival.Brief, 4); return; }
            if (GameManager.PlayMode != GamePlayMode.Story) return;
            int day = level.CurrentLevel;
            if (DayRules.SideMission(day) == Threat.Intercept) Tip(GameText.Format("Intercept  /  Armored target in {0}s", DayRules.Deadline(day)), 4f);
            else if (DayRules.SideMission(day) == Threat.Rescue) Tip("Radio SOS  /  Watch for a marked zombie", 4f);
            else if (DayRules.SideMission(day) == Threat.Brute) Tip("Brute  /  Aim for the head to bypass armor", 4f);
            else if (day == 1) Tip("Center the zombie, then tap fire", 3.4f);
            else if (level.FastRetry)
                Tip(GameText.Pair(GameText.Format("DAY {0}", day), level.Holding
                    ? GameText.Format("Survive {0} seconds", DayRules.HoldSeconds(day))
                    : GameText.Format("Clear {0} zombies", DayRules.Target(day))), 1.4f);
            else if (DualPistolTrial.Active) Tip(GameText.Format("Dual Pistols   /   {0} free rounds this stage", DualPistolTrial.Rounds), 3.5f);
            else if (level.CurrentLevel == 3 && GameManager.PlayerHandler.Inventory.grenade > 0)
            {
                Tip("Tap the grenade when the pair closes in", 5f);
            }
        }

        void Tip(string message, float seconds)
        {
            aimPrompt = null;
            hintUntil = Time.time + seconds;
            GameText.Set(hintText, message);
            hint.SetActive(true);
        }

        // Only the first duel uses this hint. No analytics consent or tracking data required.
        internal void GuideFirstTarget(Camera view, Transform target, float height)
        {
            openingView = view;
            openingTarget = target;
            chestHeight = height;
            nextAimCheck = 0;
            // The adjustment hint might still be showing when the spawn finishes.
            hint.SetActive(false);
            aimPrompt = null;
        }

        internal static string AimPrompt(Vector3 chest)
        {
            if (chest.z <= 0 || chest.x < 0 || chest.x > 1)
                return "Turn slowly to find the zombie";
            if (chest.y < 0 || chest.y > 1)
                return "Hold your phone level to see the zombie";
            return Mathf.Abs(chest.x - .5f) < .09f && Mathf.Abs(chest.y - .5f) < .12f
                ? "Tap fire to shoot" : "Center the zombie, then tap fire";
        }

        void StopGuidance()
        {
            openingView = null;
            openingTarget = null;
            if (aimPrompt != null) hint.SetActive(false);
            aimPrompt = null;
        }

        void UpdateGuidance()
        {
            if (!openingTarget || !openingView || !openingTarget.gameObject.activeInHierarchy ||
                level.LevelKilled > 0)
            {
                StopGuidance();
                return;
            }
            if (Time.time < nextAimCheck || (hint.activeSelf && aimPrompt == null)) return;
            nextAimCheck = Time.time + .25f;
            string message = AimPrompt(openingView.WorldToViewportPoint(openingTarget.position + Vector3.up * chestHeight));
            if (message == aimPrompt && hint.activeSelf) return;
            Tip(message, float.PositiveInfinity);
            aimPrompt = message;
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
            ClearFeedback();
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
            GameText.Set(helpLabel, level.CurrentLevel switch
            {
                2 when DualPistolTrial.Active => "Aim for the head. Fire in short bursts.",
                3 when GameManager.PlayerHandler.Inventory.grenade > 0 => "Wait for the pair, then tap the grenade.",
                _ => "Line up the crosshair, then tap fire."
            });
        }

        internal void EndAttempt(bool won)
        {
            StopGuidance();
            ClearFeedback();
            losses = won ? 0 : losses + 1;
            GameText.Set(helpLabel, "SHOW TIP");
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
                    GameText.Set(rewardLabel, GameText.Format("+{0} BONUS COINS ADDED", SIS.DBManager.RewardCoins));
                }
                if (button.activeSelf != victory) button.SetActive(victory);
                return;
            }
            if (Time.unscaledTime < nextRewardCheck) return;
            nextRewardCheck = Time.unscaledTime + .25f;
            RewardedAdManager.Prepare(reward.source);
            bool visible = reward.Eligible && RewardedAdManager.ReadyFor(reward.source);
            if (visible && !rewardSeen)
            {
                rewardButton.interactable = true;
                GameText.Set(rewardLabel, victory ? GameText.Format("WATCH AD   /   +{0} COINS", SIS.DBManager.RewardCoins)
                    : "WATCH AD   /   CONTINUE FREE");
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
                if (!options && !(home && firstChoice) && privacyDialog.activeSelf) privacyDialog.SetActive(false);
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
            UpdateFeedback(active);
            if (hint.activeSelf && (!active || Time.time >= hintUntil)) hint.SetActive(false);
            if (active && (openingTarget || aimPrompt != null)) UpdateGuidance();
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
