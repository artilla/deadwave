using System;
using ARZombieShooter;
using DeadWaveWeekly.Cloud;
using SIS;
using UnityEngine;
using UnityEngine.UI;
using static DeadWave.MenuTypography;
using Weekly = DeadWave.WeeklySurvival;

namespace DeadWave
{
    internal sealed class WeeklyPanel : MonoBehaviour
    {
        static WeeklyPanel instance;
        static readonly Color Dark = new Color32(7,16,16,255);
        static readonly Color Slate = new Color32(28,43,41,255);
        static readonly Color Mint = new Color32(110,232,193,255);
        static readonly string[] Tabs = { "RANKS", "ACHIEVEMENTS", "REWARDS", "PROFILE" };
        MenuTypography fonts;
        RectTransform card;
        Rect safe;
        int page, offset, achievements;
        bool near, prizes;
        static readonly string[] Titles = { "FIRST STAND","HORDE HUNTER","SHARPSHOOTER","FIVE IN A ROW","CENTURY",
            "BACK FOR MORE","PERSONAL BEST","VETERAN","RISING STAR","ELITE SURVIVOR","CHAMPION","LEGEND" };

        internal static string UnlockMessage(int mask)
        {
            for (int i=0;i<Titles.Length;i++)
                if ((mask & (1<<i)) != 0) return GameText.Pair("UNLOCKED",Titles[i]);
            return "";
        }
        bool portrait;
        Text clock;
        int ticks = -1;
        float H => portrait ? 1080 : 730;
        float Row => portrait ? 80 : 51;

        internal static string Summary(Board b)
        {
            if (b.Rank == 0 || b.Count == 0) return GameText.Get("UNRANKED   /   GET ONE KILL");
            if (b.Rank == 1) return GameText.Format("#1   /   NEXT BEST {0}",b.Best+b.ToNext);
            long top = (100L * b.Rank + b.Count - 1) / b.Count;
            return GameText.Format("#{0}   /   TOP {1}%   /   TARGET {2}",b.Rank,top,b.Best+b.ToNext);
        }

        internal static void Open(MenuTypography font)
        {
            if (instance) return;
            PlayMetrics.Event("weekly_open");
            var root = new GameObject("Weekly Survival",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210;
            Paint(Fill(root.transform,"Scrim"),null,new Color32(2,9,9,235)).raycastTarget = true;
            var p = instance = root.AddComponent<WeeklyPanel>();
            p.fonts = font;
            p.card = RectAt(root.transform,"Weekly card",Middle,0,0,820,730);
            Weekly.Changed += p.Draw;
            p.Draw();
            if (!Weekly.Busy) _ = Weekly.Refresh();
        }

        void OnDestroy() => Weekly.Changed -= Draw;
        void Close()
        {
            Weekly.Changed -= Draw;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void Update()
        {
            if (safe != PortraitLayout.Safe) Draw();
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) Close();
            int left = Weekly.Remaining;
            if (!clock || ticks == left) return;
            if (page==3 && WeeklyPlatforms.Poll()) Draw();
            ticks = left;
            var span = TimeSpan.FromSeconds(left);
            GameText.Set(clock,left > 0 ? GameText.Format("ENDS IN   {0}D  {1}H  {2}M",span.Days,span.Hours,span.Minutes) : "REFRESH FOR CURRENT WEEK");
        }

        RectTransform Box(string name, float x, float y, float w, float h) =>
            RectAt(card,name,Vector2.up,x+w/2,-y-h/2,w,h);

        Text Label(string text,float x,float y,float w,float h,int size,Color color,bool left=false)
        {
            var label = Write(Box("Text",x,y,w,h),fonts.caption,text,size,color,
                left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = size;
            return label;
        }

        void Button(string text,float x,float y,float w,float h,Action hit,bool primary=false,bool active=true)
        {
            var target = Box(text,x,y,w,h);
            var control = Control(target,()=>hit());
            var colors = control.colors;
            colors.disabledColor = Color.white;
            control.colors = colors;
            control.interactable = active;
            control.targetGraphic.color = primary && active ? Gold : Slate;
            Label(text,x+8,y,w-16,h,portrait ? 29 : 25, !active ? new Color32(186,198,190,255) : primary ? Dark : Paper);
        }

        void Draw()
        {
            if (!this || !card) return;
            foreach (Transform t in card) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
            safe = PortraitLayout.Safe;
            portrait = safe.height > safe.width;
            card.sizeDelta = new Vector2(820,H);
            card.anchoredPosition = safe.center - new Vector2(Screen.width, Screen.height)/2;
            card.localScale = Vector3.one * Mathf.Min(safe.width/840,safe.height/(H+20));
            Paint(Fill(card,"Panel"),null,Dark);
            Paint(Box("Stripe",0,0,820,6),null,Gold);
            Label("WEEKLY SURVIVAL",26,17,475,64,45,Paper,true);
            Button("BACK",647,20,146,60,Close);
            clock = Label("",29,80,462,37,22,Mint,true);
            ticks = -1;
            Button("REFRESH",558,88,235,45,Refresh,false,!Weekly.Busy);
            for(int i=0;i<Tabs.Length;i++)
            {
                int tab=i;
                Button(Tabs[i],26+194*i,148,184,63,()=>{page=tab;Draw();},i==page);
            }
            var b = Weekly.Current;
            if (b != null)
            {
                if (page == 0) Ranks(b);
                else if (page == 1) Achievements(b);
                else if (page == 2) Rewards(b);
                else Profile(b);
            }
            else
            {
                Label(Weekly.Busy ? "LOADING STANDINGS..." : "RANKINGS UNAVAILABLE",26,H/2-58,768,72,37,Paper);
                Label("Campaign and regular Survival remain available offline.",26,H/2+12,768,57,25,Mint);
            }
            string info = !string.IsNullOrEmpty(Weekly.Notice) ? Weekly.Notice :
                Weekly.Unlocked != 0 ? UnlockMessage(Weekly.Unlocked) : Weekly.Brief;
            Label(info,24,H-154,772,52,23,Gold);
            Button(Weekly.Playing ? "PLAY AGAIN" : "PLAY WEEKLY",26,H-97,486,78,Play,true,
                !Weekly.Busy && Weekly.Connected && Weekly.Remaining>0);
            Label(GameText.Format("+10 KILL   /   +{0} HEADSHOT",Weekly.Mode==1?10:5),530,H-97,265,78,23,Paper);
        }

        void Refresh() { PlayMetrics.Event("weekly_retry"); _ = Weekly.Refresh(); }
        void Play() => _ = Weekly.StartMatch(()=>this && isActiveAndEnabled);

        void Ranks(Board b)
        {
            float y = portrait ? 248 : 223;
            Label(GameText.Format("BEST  {0}",b.Best),26,y,216,55,30,Gold,true);
            Label(Summary(b),246,y,543,55,26,Paper);
            Label(GameText.Format("{0} PLAYERS",b.Count),26,y+58,222,39,22,Mint,true);
            if (b.Rank == 0) near=false;
            Button(near ? "TOP 10" : "NEAR ME",260,y+52,247,48,()=>{near=!near;offset=0;Draw();},false,b.Rank>0);
            var rows=near?b.Nearby:b.Top;
            int visible = portrait ? 6 : 4;
            int max = Math.Max(0,(rows.Count-1)/visible);
            offset = Math.Min(offset,max);
            Button((near ? "±3" : GameText.Get("TOP 10"))+"   "+(offset+1)+"/"+(max+1)+"  >",524,y+52,269,48,
                ()=>{ offset=(offset+1)%(max+1);Draw(); },false,max>0);
            if (rows.Count == 0) Label("SET THIS WEEK'S FIRST SCORE",26,y+134,768,95,31,Paper);
            for(int j=0;j<visible && offset*visible+j<rows.Count;j++)
            {
                var row=rows[offset*visible+j];
                float top = y+109+j*Row;
                Paint(Box("Rank",26,top,768,Row-4),null,Slate);
                Label("#"+row.Rank,28,top,100,Row-4,25,row.Rank<=3 ? Gold : Paper);
                if (!string.IsNullOrEmpty(row.Badge)) WaveBadge.Create(Box("Badge",130,top,49,Row-4),row.Badge,38);
                Label(Weekly.Names[row.Alias]+(row.Mine?"  • "+GameText.Get("YOU"):""),180,top,234,Row-4,24,row.Mine?Mint:Paper,true);
                Label(row.Title==3?"CHAMPION":row.Title==2?"VETERAN":"SURVIVOR",416,top,205,Row-4,19,Mint);
                Label(row.Score.ToString("N0"),625,top,154,Row-4,27,Paper);
            }
        }

        void Achievements(Board b)
        {
            string[] goals={"KILL","KILLS","HEADSHOTS","HEADSHOT STREAK","KILLS","DAYS","RECORDS","WEEKS",
                "TOP 30%","TOP 10%","#1","TOTAL KILLS"};
            int[] progress={b.MostKills,b.MostKills,b.MostHeads,b.MostChain,b.MostKills,b.Days,b.Records,b.Streak,0,0,0,b.TotalKills};
            int[] target={1,25,10,5,100,3,5,4,1,1,1,1000};
            Label(GameText.Format("BEST  {0}",b.LifetimeBest),26,222,474,54,25,Gold,true);
            Button((achievements+1)+" / 3  >",540,222,253,52,()=>{achievements=(achievements+1)%3;Draw();});
            for (int j=0;j<4;j++)
            {
                int i=4*achievements+j;
                bool done=(b.Unlocks & (1<<i))!=0;
                float y=289+j*(portrait?138:67);
                Label(Titles[i],26,y,316,47,26,done?Mint:Paper,true);
                Label(goals[i],348,y,236,47,21,Paper,true);
                Label(done?"EARNED":i>=8 && i<=10?"LOCKED":progress[i]+" / "+target[i],596,y,194,47,24,done?Mint:Gold);
                Paint(Box("Track",26,y+47,766,4),null,Slate);
                float fraction = done ? 1 : Mathf.Clamp01((float)progress[i]/target[i]);
                Paint(Box("Progress",26,y+47,766*fraction,4),null,Mint);
            }
        }

        void Profile(Board b)
        {
            float step=portrait?106:68;
            Label("NAME ON YOUR NEXT BEST",26,226,456,60,24,Mint,true);
            Button(Weekly.Names[Weekly.Alias]+"  >",490,226,304,60,()=>{Weekly.CycleName();Draw();});
            float y=226+step;
            Label(Weekly.Linked?"UNITY LINKED":"GUEST",26,y,253,58,25,Paper,true);
            Button(Weekly.Restored?"RETURN":"LINK UNITY",285,y,246,58,()=>_ = Weekly.Account(false),true,
                !Weekly.Playing && !Weekly.Busy && (Weekly.Restored || !Weekly.Linked));
            Button("RESTORE",545,y,248,58,()=>_ = Weekly.Account(true),false,!Weekly.Playing&&!Weekly.Busy&&!Weekly.Restored);
            Label("Restore weekly records. Coins stay on this device.",26,y+step,768,56,24,Mint);
            if (WeeklyPlatforms.Name!=null)
                Button(WeeklyPlatforms.Name,26,y+2*step,768,58,()=>WeeklyPlatforms.Report(b,true),false,!Weekly.Busy&&Weekly.Connected);
            Label(WeeklyPlatforms.Status,26,y+3*step,768,55,24,Paper);
        }

        void Rewards(Board b)
        {
            float y=portrait ? 245:222;
            Button(prizes?"PERSONAL GOALS":"RANK PRIZES",26,y,366,57,()=>{prizes=!prizes;Draw();});
            Button(Weekly.CanCollect?GameText.Format("CLAIM  +{0}",Weekly.Available):"NO REWARD",
                410,y,383,57,()=>_ = Weekly.Collect(),true,!Weekly.Busy && Weekly.CanCollect);
            Label(prizes?"50+ PTS   /   PODIUM: 30 PLAYERS & 200 PTS":"PERSONAL GOALS",26,y+62,768,46,22,Mint);
            string[] names=prizes ? new[]{"#1   /   LAUREL","#2–3   /   COMET","TOP 10%","TOP 30%"} :
                new[]{"FIRST STAND","50","100","200",GameText.Format("{0} / 3 DAYS",b.Days)};
            int[] values=prizes ? new[]{150,100,60,30} : new[]{10,10,15,20,25};
            for(int i=0;i<names.Length;i++)
            {
                float top=y+112+i*(portrait?96:46);
                bool earned=!prizes && (i==4?b.Days>=3:b.Best>=new[]{1,50,100,200}[i]);
                Label(names[i],86,top,306,43,24,Paper,true);
                Label(GameText.Format("+{0} COINS",values[i]),403,top,189,43,23,Gold);
                if (!prizes) { if (earned) Label("EARNED",599,top,191,43,23,Mint); continue; }
                if (i>1) continue;
                string badge=i==0?"Laurel":"Comet";
                WaveBadge.Create(Box("Prize",29,top,44,44),badge,39);
                bool owned=DBManager.OwnsBadge(badge);
                bool active=DBManager.ActiveBadge==badge;
                Button(active?"EQUIPPED":owned?"EQUIP":"LOCKED",605,top,184,42,
                    ()=>{DBManager.EquipBadge(badge); Draw();},false,owned&&!active);
            }
            if (prizes) Label(b.FinalRank>0 ? GameText.Format("LAST WEEK   /   #{0} OF {1}",b.FinalRank,b.FinalCount) : "NO ENTRY",
                26,y+112+4*(portrait?96:46),768,43,22,Paper);
        }
    }
}
