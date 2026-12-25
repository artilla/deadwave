using ARFPS;
using ARZombieShooter;
using com.ootii.Messages;
using Core;
using DeadWave;
using SIS;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static DeadWave.MenuTypography;

public class CompleteViewModel : ViewModel
{
    [SerializeField] MenuTypography fonts;
    [SerializeField] Texture2D facilities, facilityIcons, facilityShade, police, shade;
    internal MenuTypography Typography => fonts;
    internal Texture2D PauseBackdrop => police;

    static readonly Color Dark = new Color32(10, 21, 20, 255);
    static readonly Color Edge = new Color32(185, 184, 163, 190);
    static readonly Color Red = new Color32(255, 89, 66, 255);
    const float Width = 1440, Height = 700;
    RectTransform content, safe;
    RawImage art, shadow, contrast;
    Text mission, title, score, time, killed, coins, balance, restartLabel, nextLabel, price, precision;
    UnityEngine.UI.Button next, restart, revive, trial;
    UnityEngine.UI.Button weekly;
    UnityEngine.UI.Button selfie;
    Text weeklyLabel;
    WaveBadge badge;
    Animator animator;
    Rect lastArea;
    Vector2 lastSize, lastBounds;
    readonly PortraitLayout layout = new();
    Rect backdropUV;

    internal UnityEngine.UI.Button Reward { get; private set; }
    internal UnityEngine.UI.Button RetryTip { get; private set; }

    internal CampFacilities CreateShop(RectTransform parent)
    {
        var shop = Fill(parent, "Result shop").gameObject.AddComponent<CampFacilities>();
        shop.SetupStore(fonts, facilities, facilityIcons, facilityShade, GameUIManager.instance.OnShopReturnButton);
        return shop;
    }

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponent<Animator>();
        var ui = GetComponentInParent<GameUIManager>();
        art = Paint(Fill(view.transform, "Backdrop"), null, Color.white);
        art.raycastTarget = true;
        shadow = Paint(Fill(art.transform, "Shade"), null, Color.white);
        contrast = Paint(Fill(art.transform, "Portrait contrast"),null,new Color32(4,13,12,112));
        contrast.enabled = PortraitLayout.Active;
        safe = Fill(view.transform, "Safe area");
        content = RectAt(safe, "After action", Middle, 0, 0, Width, Height);

        for (int i = 0; i < 3; i++)
            Paint(Box("Stripe", 44 + i * 15, 59, 9, 24), null, Gold).rectTransform.localRotation = Quaternion.Euler(0,0,-24);
        mission = Label("Mission", 103, 45, 600, 52, 30, Gold);
        title = Label("Result", 38, 94, 670, 151, 120, Paper, fonts.headline);
        Paint(Box("Rule", 42, 252, 686, 2), null, Edge);
        Paint(Box("Rule", 42, 252, 80, 4), null, Gold);
        score = Stat("SCORE", 42, 280);
        killed = Stat("KILLED", 398, 280);
        time = Stat("TIME", 42, 410);
        coins = Stat("COINS EARNED", 398, 410);
        coins.color = Gold;
        precision = FitText(Label("Precision",42,525,770,32,22,Gold));

        var wallet = ButtonAt("Funds", 1202, 37, 196, 76, ui.OnCoinsClicked);
        fonts.Icon(wallet.transform, Glyph.Coin, -68, 0, 36, Color.white);
        balance = Caption(wallet, "", 32, Paper, 104);
        Write(RectAt(wallet.transform, "Add", Middle, 72, 0, 36, 50), fonts.body, "+", 32, Gold);

        Caption(ButtonAt("ButtonHome", 42, 565, 220, 94, ui.OnHomeButton), "MAIN MENU");
        restart = ButtonAt("ButtonRestart", 280, 565, 210, 94, () =>
        {
            if (WeeklySurvival.Playing) WeeklyPanel.Open(fonts);
            else ui.OnRestartButton();
        });
        restartLabel = Caption(restart, "RESTART");
        next = ButtonAt("ButtonNext", 508, 565, 310, 94, ui.OnNextButton);
        nextLabel = Caption(next, "NEXT DAY");
        revive = ButtonAt("ButtonContinue", 508, 565, 310, 94, ui.OnContinueButton);
        Write(RectAt(revive.transform, "Continue", Middle, -51, 0, 172, 64), fonts.caption, "CONTINUE", 29, Paper);
        fonts.Icon(revive.transform, Glyph.Coin, 52, 0, 33, Color.white);
        price = Write(RectAt(revive.transform, "Cost", Middle, 104, 0, 66, 64), fonts.caption, "", 29, Gold);

        trial = ButtonAt("Trial armory", 880, 430, 518, 105, () =>
        {
            if (!DualPistolTrial.Active || !DualPistolTrial.Eligible) return;
            PlayMetrics.Event("trial_armory");
            ui.OpenShop(DualPistolTrial.WeaponId);
        });
        fonts.Icon(trial.transform, Glyph.Gun, -209, 0, 52, Gold);
        Caption(trial, "DUAL PISTOLS  /  ARMORY", 29, Paper, 408).rectTransform.anchoredPosition = new Vector2(30, 0);
        trial.gameObject.SetActive(false);
        selfie = ButtonAt("ZED selfie", 880, 307, 518, 94, () => ZombieSelfie.OpenResult(fonts));
        var selfieLabel = Caption(selfie, "SELFIE", 31, Gold);
        selfieLabel.rectTransform.anchorMin = Vector2.zero;
        selfieLabel.rectTransform.anchorMax = Vector2.one;
        selfieLabel.rectTransform.sizeDelta = new Vector2(-12,-8);

        // Campaign tips and survival revives share the secondary action slot.
        RetryTip = ButtonAt("Retry tip", 880, 565, 518, 94, null);
        Caption(RetryTip, "SHOW TIP", 24);
        Reward = ButtonAt("Result reward", 880, 565, 518, 94, null);
        weekly = ButtonAt("Weekly standings", 880, 400, 518, 134, () => WeeklyPanel.Open(fonts));
        weeklyLabel = Caption(weekly, "", 26, Gold);
        weekly.gameObject.SetActive(false);
        fonts.Icon(Reward.transform, Glyph.Play, -214, 0, 36, Gold);
        Caption(Reward, "", 28, Gold, 414).rectTransform.anchoredPosition = new Vector2(19, 0);
    }

    RectTransform Box(string name, float x, float y, float w, float h) =>
        RectAt(content, name, Middle, x + (w - Width)/2, (Height - h)/2 - y, w, h);

    Text Label(string name, float x, float y, float w, float h, int size, Color color, Font font = null) =>
        Write(Box(name, x, y, w, h), font ? font : fonts.caption, "", size, color, TextAnchor.MiddleLeft);

    Text Stat(string label, int x, int y)
    {
        GameText.Set(Label(label, x, y, 330, 38, 25, new Color32(200,207,202,255)), label);
        return FitText(Label(label + " value", x, y + 30, 326, 82, 61, Paper));
    }

    static Text FitText(Text text)
    {
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextMaxSize = text.fontSize;
        text.resizeTextMinSize = text.fontSize / 2;
        text.resizeTextForBestFit = true;
        return text;
    }

    Text Caption(UnityEngine.UI.Button button, string text, int size = 30, Color? color = null, float width = 0)
    {
        var r = (RectTransform)button.transform;
        return FitText(Write(RectAt(r, "Caption", Middle, 0, 0, width > 0 ? width : r.sizeDelta.x - 24,
            r.sizeDelta.y - 8), fonts.caption, text, size, color ?? Paper));
    }

    UnityEngine.UI.Button ButtonAt(string name, int x, int y, int w, int h, UnityAction action)
    {
        var rect = Box(name, x, y, w, h);
        var button = Control(rect, action);
        rect.GetComponent<RawImage>().color = Edge;
        button.targetGraphic.color = Dark;
        var colors = button.colors;
        colors.pressedColor = new Color(.74f, .62f, .45f);
        button.colors = colors;
        return button;
    }

    static void Highlight(UnityEngine.UI.Button button, Text label, bool primary)
    {
        button.GetComponent<RawImage>().color = primary ? Paper : Edge;
        button.targetGraphic.color = primary ? Gold : Dark;
        label.color = primary ? Dark : Paper;
    }

    void LateUpdate()
    {
        if (!view.activeInHierarchy) return;
        Fit();
    }

    void Fit()
    {
        var size = new Vector2(Screen.width, Screen.height);
        Rect area = PortraitLayout.Safe;
        if (area.width <= 0 || area.height <= 0 || (lastArea == area && lastSize == size && lastBounds == safe.rect.size)) return;
        lastSize = size;
        lastArea = area;
        safe.anchorMin = area.min / size;
        safe.anchorMax = area.max / size;
        var bounds = safe.rect;
        lastBounds = bounds.size;
        layout.Restore();
        bool portrait = PortraitLayout.Active;
        contrast.enabled = portrait;
        float width = portrait ? 840 : Width, height = portrait ? 1320 : Height;
        content.localScale = Vector3.one * Mathf.Min(bounds.width / width, bounds.height / height);
        art.uvRect = PortraitLayout.Cover(art.texture,backdropUV,size.x / size.y);
        if (portrait)
        {
            // Stats retain their two columns. Keep paid continue and free rewards on separate rows.
            foreach (RectTransform child in content)
            {
                if (badge && child == badge.rectTransform) continue;
                var p = child.anchoredPosition;
                switch (child.name)
                {
                    case "Funds": layout.Place(child,Middle,259,588,1.15f); break;
                    case "Stripe": layout.Place(child,Middle,p.x+326,588); break;
                    case "Mission": layout.Place(child,Middle,-92,588,1,412,56); break;
                    case "ButtonHome": layout.Place(child,Middle,-196,-564,1.12f,330,102); break;
                    case "ButtonRestart": layout.Place(child,Middle,196,-564,1.12f,330,102); break;
                    case "ButtonNext":
                    case "ButtonContinue": layout.Place(child,Middle,0,-428,1.2f,635,96); break;
                    case "Trial armory": layout.Place(child,Middle,124,-167,.89f,552,110); break;
                    case "ZED selfie":
                        if (trial.gameObject.activeSelf) layout.Place(child,Middle,-265,-167,1,226,99);
                        else layout.Place(child,Middle,0,-167,1.1f,665,99);
                        break;
                    case "Weekly standings": layout.Place(child,Middle,0,-167,1,730,118); break;
                    case "Retry tip":
                    case "Result reward": layout.Place(child,Middle,0,-298,1.14f,666,96); break;
                    case "Precision": layout.Place(child,Middle,0,-48,1,760,84); break;
                    default: layout.Place(child,Middle,p.x+324,p.y+286); break;
                }
            }
        }
        PositionBadge();
    }

    void OnEnable()
    {
        DBManager.updatedDataEvent += UpdateFunds;
        WeeklySurvival.Changed += UpdateWeekly;
    }
    void OnDisable()
    {
        DBManager.updatedDataEvent -= UpdateFunds;
        WeeklySurvival.Changed -= UpdateWeekly;
    }
    void UpdateWeekly()
    {
        if (!weekly) return;
        weekly.gameObject.SetActive(WeeklySurvival.Playing);
        if (!WeeklySurvival.Playing) return;
        var b = WeeklySurvival.Current;
        GameText.Set(weeklyLabel, GameText.Get(WeeklySurvival.NewBest ? "NEW BEST" : "ONE LIFE") + "   " + WeeklySurvival.LastScore +
            "\n" + (!string.IsNullOrEmpty(WeeklySurvival.Notice) ? GameText.Get(WeeklySurvival.Notice) :
                WeeklySurvival.Unlocked != 0 ? WeeklyPanel.UnlockMessage(WeeklySurvival.Unlocked) :
                b?.Rank > 0 ? WeeklyPanel.Summary(b) : GameText.Get("WEEKLY STANDINGS  >")));
    }
    void UpdateFunds(string _) => balance.text = DBManager.GetFunds("coins").ToString();

    protected override void OnGameStateChanged(IMessage message)
    {
        var state = (GameState)message.Data;
        if (state.Current == GameState.State.GameOver)
        {
            if (state.Old == GameState.State.Paused)
            {
                animator.enabled = false;
                FadeIn();
                UpdateFunds(null);
                UpdateBadge();
                trial.gameObject.SetActive(trial.gameObject.activeSelf && DualPistolTrial.Eligible);
                UpdateNextLabel(Store.Get<LevelManager>(Store.LevelManager));
                return;
            }
            view.SetActive(true);
            Fit();
            animator.enabled = true;
            animator.Play("CanvasFadeIn");
            ShowResult(state.Sub == GameState.SubState.Complete);
        }
        else if (state.Current == GameState.State.Paused && state.Sub == GameState.SubState.Shop)
        {
            animator.enabled = false;
            FadeOut();
        }
        else if (view.activeSelf)
        {
            view.SetActive(false);
            animator.enabled = true;
            animator.Play("CanvasFadeOut");
        }
    }

    void UpdateBadge()
    {
        if (badge) Destroy(badge.gameObject);
        badge = null;
        string style = DBManager.ActiveBadge;
        bool show = !string.IsNullOrEmpty(style) && style != "Classic" && WaveBadge.Styles.ContainsKey(style);
        if (show)
        {
            badge = WaveBadge.Create(content, style, 102);
        }
        PositionBadge();
    }

    void PositionBadge()
    {
        bool show = badge;
        if (PortraitLayout.Active)
        {
            if (show) badge.rectTransform.anchoredPosition = new Vector2(-320,464);
            layout.Place(title.rectTransform,Middle,show ? 64 : 0,464,1,show ? 624 : 752,151);
            FitText(title);
            return;
        }
        title.resizeTextForBestFit = GameText.Localized;
        title.horizontalOverflow = HorizontalWrapMode.Overflow;
        title.verticalOverflow = VerticalWrapMode.Overflow;
        title.rectTransform.anchoredPosition = new Vector2((show ? 162 : 38) + (title.rectTransform.sizeDelta.x - Width)/2,
            title.rectTransform.anchoredPosition.y);
    }

    void UpdateNextLabel(LevelManager level)
    {
        int day = level.CurrentLevel + 1;
        GameText.Set(nextLabel, NextObjective(day, day == 2 && DualPistolTrial.Eligible));
    }

    internal static string NextObjective(int day, bool dualTrial)
    {
        return dualTrial
            ? GameText.Get("TRY DUAL PISTOLS") + "\n" + GameText.Format("{0} FREE ROUNDS", DualPistolTrial.Rounds)
            : GameText.Format("START DAY {0}", day.ToString("00")) + "\n" + DayRules.Brief(day);
    }

    void ShowResult(bool won)
    {
        var level = Store.Get<LevelManager>(Store.LevelManager);
        bool campaign = GameManager.PlayMode == GamePlayMode.Story;
        selfie.gameObject.SetActive(!WeeklySurvival.Playing);
        if (!WeeklySurvival.Playing)
            ZombieSelfie.Remember(campaign ? level.CurrentLevel : LevelManager.TimeController.currentDay,
                level.LevelKilled, level.Headshots, won);
        bool showTarget = !won && campaign && !level.Holding;
        int target = showTarget ? DayRules.Target(level.CurrentLevel) : 0;
        bool hasNext = won && GameManager.instance.HasNextLevel;
        art.texture = won ? facilities : police;
        shadow.texture = won ? facilityShade : shade;
        backdropUV = shadow.uvRect = won ? new Rect(0, 1f/3 + .003f, 1, 1f/3 - .006f) : new Rect(0,0,1,1);
        art.uvRect = PortraitLayout.Cover(art.texture,backdropUV,(float)Screen.width / Screen.height);
        GameText.Set(mission, WeeklySurvival.Playing ? "WEEKLY SURVIVAL" :
            GameText.Pair(campaign ? "CAMPAIGN" : "SURVIVAL", GameText.Format("DAY {0}", LevelManager.TimeController.currentDay.ToString("00"))));
        GameText.Set(title, won ? "SURVIVED!" : showTarget && level.LevelKilled == target - 1 ? "SO CLOSE!" : "DEFEAT");
        title.color = won ? Paper : Red;
        UpdateBadge();
        score.text = (WeeklySurvival.Playing ? WeeklySurvival.LastScore : level.LevelScore).ToString();
        string stats = GameText.Pair(GameText.Format("HEADSHOTS  {0}", level.Headshots),
            GameText.Format("BEST CHAIN  {0}", level.BestChain));
        GameText.Set(precision, level.FieldResult == null ? stats : GameText.Pair(stats, level.FieldResult));
        killed.text = showTarget ? $"{level.LevelKilled} / {target}" : level.LevelKilled.ToString();
        int seconds = (int)level.LevelTime;
        time.text = $"{seconds / 60:00}:{seconds % 60:00}";
        coins.text = won || !campaign ? level.LevelCoins.ToString() : "0";
        price.text = level.ContinueFunds.ToString();
        UpdateFunds(null);
        UpdateWeekly();
        GameText.Set(restartLabel, WeeklySurvival.Playing ? "WEEKLY  >" : campaign && !won ? "TRY AGAIN" : "RESTART");
        UpdateNextLabel(level);
        bool trialOffer = campaign && level.CurrentLevel == 2 && DualPistolTrial.Active && DualPistolTrial.Eligible;
        trial.gameObject.SetActive(trialOffer);
        lastSize = Vector2.zero;
        Fit();
        if (trialOffer) PlayMetrics.Event("trial_offer");
        next.gameObject.SetActive(hasNext);
        revive.gameObject.SetActive(!won && !WeeklySurvival.Playing);
        Highlight(next, nextLabel, true);
        Highlight(restart, restartLabel, !hasNext);
    }
}
