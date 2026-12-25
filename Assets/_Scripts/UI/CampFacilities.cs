using System.Collections.Generic;
using ARZombieShooter;
using SIS;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static DeadWave.MenuTypography;

namespace DeadWave
{
    // The camp and the results screen share the store, but return to different scenes of play.
    internal sealed class CampFacilities : MonoBehaviour
    {
        internal enum Page { Armory, Coins, Items, Badges, Settings }
        static readonly Color Mint = new Color32(143, 243, 209, 255);
        static readonly Color Dark = new Color32(10, 21, 20, 255);
        static readonly Color Edge = new Color32(185, 184, 163, 190);
        static readonly Color Muted = new Color32(200, 207, 202, 255);

        MainMenuManager menu;
        MenuTypography fonts;
        Texture2D backgrounds, icons, shades;
        UnityAction back, privacy;
        RectTransform screen, content, frame, listBody, viewport;
        bool portrait;
        const float PortraitWidth = 840;
        float headerHeight, listHeight;
        ScrollRect scroll;
        float scrollOffset;
        Text balance, status;
        RectTransform notice;
        Page page;
        Page? returnPage;
        string selected;
        bool offerSeen, refresh, dirtyAudio, sharing, extraBadges, confirmPulse;
        int displayedPulseDays;
        float nextPulseCheck;
        SettingAudioManager mixer;
        float nextAdCheck, statusUntil;
        Button watch;
        Text adLabel, remaining;

#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
        bool testBusy, signedIn;
        string accountMessage;
#endif
        internal bool InSettings => isActiveAndEnabled && page == Page.Settings;
        static int Funds => DBManager.GetFunds("coins");
        static List<IAPObject> Products(string group) =>
            IAPManager.GetInstance().IAPs.Find(g => g.name == group).items;

        internal void Setup(MainMenuManager owner, UnityAction showPrivacy)
        {
            menu = owner;
            privacy = showPrivacy;
            mixer = owner.uiCanvas.GetComponentInChildren<SettingAudioManager>(true);
            SetupStore(owner.typography, owner.facilities, owner.facilityIcons, owner.facilityShade, owner.OnClick_Back);
        }

        internal void SetupStore(MenuTypography typography, Texture2D art, Texture2D atlas, Texture2D shade, UnityAction onBack)
        {
            fonts = typography;
            backgrounds = art;
            icons = atlas;
            shades = shade;
            back = onBack;
            CustomShopManager.GetInstance().facilities = this;
            gameObject.SetActive(false);
        }

        internal void Open(Page next, string weapon = null)
        {
            if (menu)
            {
                menu.Camp.gameObject.SetActive(false);
                menu.mainCamera.SetActive(false);
                menu.mainCanvas.SetActive(false);
                menu.uiCamera.SetActive(true);
            }
            gameObject.SetActive(true);
            selected = weapon ?? GameManager.PlayerData.primaryWeapon;
            offerSeen = false;
            Switch(next);
        }

        void OnEnable()
        {
            DBManager.updatedDataEvent += DataChanged;
            IAPManager.purchaseSucceededEvent += Paid;
            RewardedAdManager.AvailabilityChanged += RefreshAd;
        }

        void OnDisable()
        {
            DBManager.updatedDataEvent -= DataChanged;
            IAPManager.purchaseSucceededEvent -= Paid;
            RewardedAdManager.AvailabilityChanged -= RefreshAd;
        }

        internal void Close()
        {
            SaveVolume();
            gameObject.SetActive(false);
            Clear();
        }

        void Clear()
        {
            if (screen)
            {
                screen.gameObject.SetActive(false);
                Destroy(screen.gameObject);
            }
            watch = null;
            status = null;
        }

        void Switch(Page next, bool returnOnPayment = false)
        {
            SaveVolume();
            if (next == Page.Coins && page == next && screen && screen.gameObject.activeSelf) return;
            returnPage = returnOnPayment ? page : (Page?)null;
            if (next == Page.Coins) PlayMetrics.Event("coin_shop", (int)page);
            if (next != Page.Settings && (!screen || !screen.gameObject.activeSelf || page == Page.Settings))
                PlayMetrics.Event("shop_open");
            scrollOffset = 0;
            page = next;
            if (next != Page.Badges) extraBadges = false;
            confirmPulse = false;
            Build();
        }

        void Build()
        {
            Clear();
            portrait = PortraitLayout.Active;
            refresh = false;
            screen = Fill(transform, "Facility");
            int strip = page == Page.Armory ? 0 : page == Page.Settings ? 2 : 1;
            var art = Fill(screen, "Backdrop");
            var background = Paint(art, backgrounds, Color.white);
            background.raycastTarget = true;
            background.uvRect = new Rect(0,(2-strip)/3f+.003f,1,1f/3-.006f);
            Paint(Fill(art,"Shade"),shades,Color.white).uvRect =
                new Rect(0,(2-strip)/3f+.002f,1,1f/3-.004f);
            frame = content = RectAt(screen, page.ToString(), Middle,0,0,1600,736);
            origin = new Vector2(800,368);
            if (portrait) PortraitHeader();
            else Header();
            Fit();
            switch (page)
            {
                case Page.Armory: Armory(); break;
                case Page.Coins: Coins(); break;
                case Page.Items: Items(); break;
                case Page.Badges: Badges(); break;
                case Page.Settings: Settings(); break;
            }
        }

        void Fit()
        {
            var area = ((RectTransform)transform).rect;
            if (area.width <= 0 || area.height <= 0) return;
            if (portrait)
            {
                float height = area.height * PortraitWidth / area.width;
                frame.sizeDelta = new Vector2(PortraitWidth,height);
                frame.localScale = Vector3.one * (area.width / PortraitWidth);
                viewport.sizeDelta = new Vector2(PortraitWidth,Mathf.Max(1,height-headerHeight));
                listBody.anchoredPosition = new Vector2(0,Mathf.Clamp(listBody.anchoredPosition.y,0,
                    Mathf.Max(0,listHeight-viewport.rect.height)));
            }
            else frame.localScale = Vector3.one * Mathf.Min(area.width / 1600, area.height / 736);
            // Full bleed to the display edges, while actions stay inside the safe area.
            var art = (RectTransform)screen.GetChild(0);
            var root = (RectTransform)transform.parent.parent;
            art.sizeDelta = root.rect.size - area.size;
            art.position = root.TransformPoint(root.rect.center);
            if (!portrait) return;
            int strip = page == Page.Armory ? 0 : page == Page.Settings ? 2 : 1;
            art.GetComponent<RawImage>().uvRect = PortraitLayout.Cover(backgrounds,
                new Rect(0,(2-strip)/3f+.003f,1,1f/3-.006f),root.rect.width/root.rect.height);
        }

        void OnRectTransformDimensionsChange()
        {
            if (frame && screen && isActiveAndEnabled && (!portrait || viewport)) Fit();
        }

        RectTransform Box(string name, float x, float y, float width, float height) =>
            RectAt(content, name, Middle, x + width/2 - origin.x, origin.y - y - height/2, width, height);

        Text Label(string text, float x, float y, float w, float h, int size, Color color,
            Font font = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = Write(Box("Label",x,y,w,h),font ? font : fonts.caption,text,size,color,align);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = size;
            t.resizeTextMinSize = Mathf.Max(12,size/2);
            t.supportRichText = false;
            return t;
        }

        Text Center(string text, float x, float y, float w, float h, int size, Color color) =>
            Label(text,x,y,w,h,size,color,null,TextAnchor.MiddleCenter);

        void Tag(string text, int y, int x = 86)
        {
            for (int i=0;i<3;i++)
                Paint(Box("Stripe",x+i*14,y+7,8,21),null,Gold).rectTransform.localRotation = Quaternion.Euler(0,0,-24);
            Label(text,x+53,y,450,35,25,Gold);
        }

        Button ButtonAt(string name, float x,float y,float w,float h,UnityAction action, bool gold = false)
        {
            var frame = Box(name,x,y,w,h);
            var b = Control(frame,action);
            frame.GetComponent<RawImage>().color = gold ? Paper : Edge;
            b.targetGraphic.color = gold ? Gold : Dark;
            var colors = b.colors;
            colors.pressedColor = new Color(.78f,.68f,.51f);
            colors.selectedColor = Color.white;
            b.colors = colors;
            return b;
        }

        void SpriteAt(int index,float x,float y,float height,Color? color = null)
        {
            var icon = Paint(Box("Icon",x-height,y-height/2,2*height,height),icons,color ?? Color.white);
            icon.uvRect = new Rect(index%5*.2f+.001f,.8f-index/5*.2f+.001f,.198f,.198f);
        }

        void GlyphAt(Glyph glyph,float x,float y,float size,Color color) =>
            fonts.Icon(content,glyph,x-origin.x,origin.y-y,size,color);

        void Coin(float x,float y,float size) => GlyphAt(Glyph.Coin,x,y,size,Color.white);

        // Each section uses the original local coordinates for its labels, art and hit targets.
        // Moving them together preserves localized prices, button callbacks and icon alignment.
        void Section(string name, float x, float y, float width, float height,
            float left, float top, float scale = 1, bool fixedHeader = false)
        {
            if (!portrait) return;
            var parent = fixedHeader ? frame : listBody;
            content = RectAt(parent,name,Vector2.up,left + width*scale/2,-top-height*scale/2,width,height);
            content.localScale = Vector3.one * scale;
            origin = new Vector2(x+width/2,y+height/2);
        }

        Vector2 origin;
        void PortraitHeader()
        {
            bool store = page != Page.Armory && page != Page.Settings;
            headerHeight = store ? 242 : 132;
            listHeight = page switch {
                Page.Armory => 1510, Page.Settings => 1080, Page.Badges => 1510,
                Page.Coins => returnPage == Page.Armory ? 1640 : 1390,
                _ => 1350
            };
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            if (page == Page.Settings) listHeight = 1480;
#endif
            viewport = RectAt(frame,"Viewport",Vector2.up,0,-headerHeight,PortraitWidth,1);
            viewport.pivot = Vector2.up;
            viewport.gameObject.AddComponent<RectMask2D>();
            Paint(viewport,null,Color.clear).raycastTarget = true;
            listBody = RectAt(viewport,"Inventory",Vector2.up,0,scrollOffset,PortraitWidth,listHeight);
            listBody.pivot = Vector2.up;
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = listBody;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            Section("Navigation",0,0,840,headerHeight,0,0,1,true);
            Paint(Box("Header",0,0,840,headerHeight),null,Ink);
            ButtonAt("Back",20,14,96,96,back);
            SpriteAt(0,68,62,56);
            Label(store?"SHOP":page.ToString().ToUpperInvariant(),138,4,320,110,72,Paper,fonts.headline);
            bool settings = menu && !InSettings;
            int wallet = settings ? 474 : 588;
            ButtonAt("Open coins",wallet,14,232,96,()=>Switch(Page.Coins,page==Page.Armory));
            Coin(wallet+39,62,46);
            balance = Center(Funds.ToString(),wallet+65,14,117,96,40,Paper);
            Center("+",wallet+182,14,50,96,40,Gold);
            if (settings)
            {
                ButtonAt("Open settings",724,14,96,96,()=>Switch(Page.Settings));
                GlyphAt(Glyph.Settings,772,62,48,Paper);
            }
            if (!store) return;
            foreach (Page tab in new[]{Page.Coins,Page.Items,Page.Badges,Page.Armory})
            {
                int x = 20+(tab==Page.Armory?3:(int)tab-1)*202;
                ButtonAt("Tab "+tab,x,130,194,94,()=>Switch(tab),page==tab);
                Center(tab.ToString().ToUpperInvariant(),x,130,194,94,32,page==tab?Dark:Paper);
            }
        }

        void Header()
        {
            ButtonAt("Back",54,29,76,76,back);
            SpriteAt(0,92,67,50);
            bool store = page != Page.Armory && page != Page.Settings;
            Label(store ? "SHOP" : page.ToString().ToUpperInvariant(),156,12,410,105,76,Paper,fonts.headline);
            bool showSettings = menu && !InSettings;
            int wallet = showSettings ? 1260 : 1360;
            ButtonAt("Open coins",wallet,29,186,76,()=>Switch(Page.Coins,page==Page.Armory));
            Coin(wallet+32,67,40);
            balance = Center(Funds.ToString(),wallet+54,38,92,56,34,Paper);
            Center("+",wallet+146,38,36,56,33,Gold);
            if (showSettings)
            {
                ButtonAt("Open settings",1470,29,76,76,()=>Switch(Page.Settings));
                fonts.Icon(content,Glyph.Settings,708,301,40,Paper);
            }
            if (!store) return;
            Paint(Box("Divider",316,36,2,60),null,Edge);
            foreach (Page tab in new[]{Page.Coins,Page.Items,Page.Badges})
            {
                int x = 350+((int)tab-1)*172;
                var hit = Box("Tab "+tab,x,29,162,77);
                var bg = Paint(hit,null,new Color(1,.74f,.2f,page==tab?.1f:0));
                bg.raycastTarget = true;
                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                button.onClick.AddListener(()=>Switch(tab));
                Center(tab.ToString().ToUpperInvariant(),x,31,162,66,29,page==tab?Gold:Paper);
                if (page==tab) Paint(Box("Active",x,99,162,5),null,Gold);
            }
            ButtonAt("Open armory",1021,29,213,76,()=>Switch(Page.Armory));
            fonts.Icon(content,Glyph.Gun,259,301,40,Paper);
            Center("ARMORY",1086,29,137,76,28,Paper);
        }

        void Armory()
        {
            var list = Products("Armory");
            var item = list.Find(w=>w.id==selected) ?? list[0];
            selected = item.id;
            for (int i=0;i<list.Count;i++)
            {
                var weapon = list[i];
                int x=55+i*301;
                Section("Weapon",x,530,285,170,42+390*(i%2),836+224*(i/2),1.27f);
                bool active = weapon == item;
                var slot = ButtonAt("Select "+weapon.id,x,530,285,170,()=>{
                    if (selected == weapon.id) return;
                    selected = weapon.id;
                    Build();
                });
                if (active)
                {
                    slot.GetComponent<RawImage>().color = Gold;
                    slot.targetGraphic.color = new Color32(66,51,25,248);
                    Paint(Box("Selected",x,530,285,5),null,Gold);
                }
                bool owned = DBManager.GetPurchase(weapon.id)>0;
                SpriteAt(20+i,x+138,582,i==2?125:105);
                Center(weapon.title.ToUpperInvariant(),x+5,622,275,40,28,active?Gold:Paper);
                if (owned)
                    Center(weapon.id==GameManager.PlayerData.primaryWeapon?"PRIMARY":"OWNED",x,660,285,33,23,Mint);
                else
                {
                    SpriteAt(1,x+259,553,27,active?Gold:Paper);
                    Coin(x+100,677,26);
                    Center(weapon.virtualPrice[0].amount.ToString("N0"),x+112,660,85,33,23,Gold);
                }
            }
            int kills = GameManager.PlayerData.Headshots(item.id);
            int tier = WeaponMastery.Tier(kills);
            Section("Preview",105,139,853,340,28,18,.92f);
            var hero = Box("Inspect",105,139,853,340);
            Paint(hero,null,Color.clear).raycastTarget = true;
            foreach (int x in new[]{105,955})
                foreach (int y in new[]{139,476})
                {
                    Paint(Box("Corner",x==105?x:x-21,y,24,3),null,Edge);
                    Paint(Box("Corner",x,y==139?y:y-21,3,24),null,Edge);
                }
            if (GameManager.GameConfig.items.TryGetValue(item.id,out var weaponData) && weaponData.Model)
                hero.gameObject.AddComponent<ArmoryPreview>().Show(weaponData.Model,tier);
            else SpriteAt(20+list.IndexOf(item),530,304,335);

            Section("Details",1036,155,484,200,34,400,1.35f);
            Tag(item.id switch { "scar"=>"ASSAULT RIFLE","shotgun2"=>"PUMP ACTION","minigun"=>"HEAVY WEAPON",_=>"SIDEARM" },155,1037);
            Label(item.title.ToUpperInvariant(),1036,189,478,119,101,Paper,fonts.headline);
            string desc = item.id switch {
                "pistol"=>"A battle-tested sidearm.", "pistol3"=>"Two pistols for rapid fire.",
                "shotgun2"=>"A pump-action shotgun.", "scar"=>"A precise assault rifle.",
                "minigun"=>"A powerful machine gun.", _=>item.description };
            Label(desc,1038,286,480,37,22,Paper,fonts.body);
            int goal = WeaponMastery.Goal(kills);
            string progress = tier == 3 ? kills.ToString() : $"{kills}/{goal}";
            Label(GameText.Pair(WeaponMastery.Rank(kills), GameText.Format("{0} HEADSHOTS", progress)),1038,321,480,32,20,Gold);
            string reward = tier == 3 ? GameText.Pair("GOLD", WeaponMastery.Title(item.id))
                : GameText.Pair("NEXT", WeaponMastery.Unlocked(goal,item.id));
            Section("Mastery",105,482,853,36,28,348,.92f);
            if (tier > 0)
            {
                var sight = Box("Precision sight",109,485,31,31).gameObject.AddComponent<PrecisionSight>();
                sight.raycastTarget = false;
                sight.color = tier == 3 ? Gold : Mint;
                Label(tier == 1 ? "PRECISION SIGHT" : tier == 2 ? "COBALT  +  SIGHT" : "MASTER",147,482,265,36,20,sight.color);
            }
            Label(reward,415,482,542,36,21,tier == 3 ? Gold : Paper,null,TextAnchor.MiddleRight);
            Section("Weapon action",1038,360,482,118,58,670,1.50f);
            if (DBManager.GetPurchase(item.id)>0)
            {
                bool primary = item.id==GameManager.PlayerData.primaryWeapon;
                var equip = ButtonAt("Equip",1038,360,482,78,()=>{
                    GameManager.instance.SetPrimaryWeapon(item.id);
                    GameManager.SavePlayerData();
                    if (!menu && GameManager.PlayerHandler)
                        GameManager.PlayerHandler.EquipPrimaryOnResume = true;
                    Build();
                },!primary);
                equip.interactable = !primary;
                Center(primary?"PRIMARY WEAPON":"SET PRIMARY",1038,360,482,78,31,primary?Mint:Dark);
                return;
            }
            int cost = item.virtualPrice[0].amount;
            ButtonAt("Unlock",1038,360,482,78,()=>Buy(item),true);
            SpriteAt(1,1077,399,38,Dark);
            Label(cost>Funds?"GET COINS":"UNLOCK",1110,360,218,78,32,Dark);
            Coin(1379,399,39);
            Center(cost.ToString("N0"),1403,360,109,78,32,Dark);
            if (cost>Funds) Center(GameText.Format("{0} more coins needed", (cost-Funds).ToString("N0")),1038,443,482,45,24,Paper);
        }

        // Keep the choice stable as localized prices arrive. A missing price never
        // silently switches a player to a more expensive pack.
        static IAPObject FeaturedPack(List<IAPObject> packs, int needed)
        {
            IAPObject match = null;
            foreach (var pack in packs)
            {
                int amount = DBManager.PackCoins(pack);
                if (amount >= needed && (match == null || amount < DBManager.PackCoins(match)))
                    match = pack;
            }
            return match ?? packs[0];
        }

        void Coins()
        {
            var list = Products("IAP");
            bool starter = DBManager.StarterAvailable;
            var goal = returnPage == Page.Armory ? Products("Armory").Find(p => p.id == selected) : null;
            if (goal != null && DBManager.GetPurchase(goal.id) > 0) goal = null;
            int needed = goal == null ? 0 : goal.virtualPrice[0].amount - Funds;
            var first = FeaturedPack(list, needed);
            int total = DBManager.PackCoins(first);
            // Keep the amount, coin artwork and store price together, even when the
            // armory selects a different pack to cover the missing balance.
            Section("Featured coin pack",55,148,784,330,28,20);
            Paint(Box("Pack rim",55,148,784,330),null,Gold);
            Paint(Box("Pack panel",58,151,778,324),null,Dark);
            Paint(Box("Coin backdrop",76,169,220,191),null,new Color32(25,39,33,255));
            SpriteAt(15+Mathf.Clamp(list.IndexOf(first)-1,0,3),186,264,234);
            Tag(starter ? "FIRST COIN PACK" : "COIN PACK",starter ? 166 : 185,324);
            Label(GameText.Format("{0} COINS", total.ToString("N0")),320,starter ? 199 : 219,500,106,80,Paper);
            if (starter)
            {
                WaveBadge.Create(Box("Aurora",320,304,52,52),"Aurora",50);
                Label(GameText.Format("{0} + {1} bonus  /  Aurora badge", (total-DBManager.FirstPackBonus).ToString("N0"), DBManager.FirstPackBonus),
                    382,301,438,58,24,Mint);
            }
            Price(first,76,true,0);
            int offset = goal != null ? 270 : 0;
            if (goal != null)
            {
                Section("Goal",899,163,647,222,32,371,1.20f);
                Paint(Box("Unlock goal",899,163,647,222),null,Dark);
                Label(goal.title.Trim().ToUpperInvariant(),931,177,580,68,56,Paper,fonts.headline);
                int cost = goal.virtualPrice[0].amount;
                Label(GameText.Format("Unlock cost   /   {0} coins", cost.ToString("N0")),933,247,568,42,27,Gold);
                if (needed > 0)
                {
                    Label(GameText.Format("{0} more needed", needed.ToString("N0")),933,287,575,39,26,Paper);
                    if (total >= needed)
                        Label(GameText.Format("After this pack   /   {0} coins", (Funds+total).ToString("N0")),933,329,575,41,26,Mint);
                }
                else
                {
                    ButtonAt("Return to weapon",931,299,578,65,()=>Switch(Page.Armory),true);
                    Center("READY   /   VIEW IN ARMORY",931,299,578,65,26,Dark);
                }
            }
            int slot = 0;
            for (int i=0;i<list.Count;i++)
            {
                if (list[i] == first) continue;
                Section("Pack",460+275*slot,502,260,198,28+400*(slot%2),615+312*(slot/2)+offset,1.48f);
                Price(list[i],460+275*slot,false,Mathf.Max(0,i-1));
                slot++;
            }
#if UNITY_PURCHASING
            Section("Purchases",1274,424,272,64,202,1232+offset,1.6f);
            var sync = ButtonAt("Sync",1274,424,272,64,()=>{
                Notice("Checking purchases...");
                IAPManager.SyncPending();
            });
            sync.interactable = !IAPManager.Busy;
            SpriteAt(4,1308,456,29);
            Center("SYNC PURCHASES",1328,424,207,64,22,Paper);
#endif
            Section("Ad",55,502,389,198,28,371+offset,1.13f);
            if (portrait)
            {
                Paint(Box("Reward panel",55,502,694,198),null,new Color32(19,47,44,255));
                Coin(103,564,44);
                Label("+"+DBManager.RewardCoins,138,526,185,74,44,Paper);
                remaining = Center("",72,604,275,66,27,Mint);
                watch = ButtonAt("Watch ad",360,542,360,118,RewardedAdManager.Show);
                SpriteAt(3,409,601,41,Mint);
                adLabel = Center("",439,542,270,118,31,Mint);
            }
            else
            {
                Paint(Box("Reward",55,502,389,198),null,new Color32(19,47,44,255));
                Coin(105,552,40);
                Label("+"+DBManager.RewardCoins,136,519,109,66,38,Paper);
                remaining = Center("",236,522,202,61,22,Mint);
                watch = ButtonAt("Watch ad",80,613,339,66,RewardedAdManager.Show);
                SpriteAt(3,129,646,41,Mint);
                adLabel = Center("",153,613,259,66,28,Mint);
            }
            nextAdCheck = 0;
            RefreshAd();
        }

        void Price(IAPObject item,int x,bool featured,int index)
        {
            string price = null;
            bool busy = false;
#if UNITY_PURCHASING
            price = IAPManager.StorePrice(item.id);
            busy = IAPManager.Busy;
#endif
            bool enabled = !busy && !string.IsNullOrEmpty(price);
            string value = enabled ? price : busy ? "PENDING" : "UNAVAILABLE";
            if (featured)
            {
                var get = ButtonAt(item.id,x,377,742,80,()=>Buy(item),enabled);
                get.interactable = enabled;
                var ink = enabled ? Dark : Muted;
                GlyphAt(Glyph.Bag,x+52,417,39,ink);
                Center(GameText.Format("BUY {0} COINS", DBManager.PackCoins(item).ToString("N0")),x+82,377,342,80,34,ink);
                Paint(Box("Divider",x+443,396,2,42),null,enabled?Dark:Edge);
                Center(value,x+455,377,277,80,34,ink);
            }
            else
            {
                var pack = ButtonAt(item.id,x,502,260,198,()=>Buy(item));
                pack.interactable = enabled;
                SpriteAt(15+index,x+130,556,103);
                Center(GameText.Format("{0} COINS", DBManager.PackCoins(item).ToString("N0")),x+5,591,250,44,32,Paper);
                Paint(Box("Divider",x+25,644,210,1),null,Edge);
                Center(value,x+10,648,240,49,26,enabled?Gold:Muted);
            }
        }

        void RefreshAd()
        {
            if (!watch || page != Page.Coins) return;
            int left = DBManager.AdsRemaining;
            bool ready = RewardedAdManager.Available;
            watch.interactable = ready;
            GameText.Set(remaining, GameText.Format("{0} LEFT TODAY", left));
            GameText.Set(adLabel, ready ? "WATCH AD" : left==0 ? "DAILY LIMIT" : "NOT READY");
            adLabel.color = ready ? Mint : Muted;
        }

        void Items()
        {
            Section("Supplies",83,165,750,154,30,20);
            Tag("SUPPLIES",165);
            Label("AMMO & GEAR",83,209,750,110,88,Paper,fonts.headline);
            var list = Products("Items");
            for (int i=0;i<list.Count;i++)
            {
                int x = 55+i*301;
                var item = list[i];
                Section("Item",x,384,285,316,52+386*(i%2),187+381*(i/2),1.16f);
                ButtonAt("Supply "+item.id,x,384,285,316,()=>Buy(item));
                SpriteAt(10+i,x+143,480,150);
                var title = item.id switch {
                    "ammo_pistol"=>"PISTOL AMMO","ammo_shotgun"=>"SHOTGUN AMMO",
                    "ammo_rifle"=>"RIFLE AMMO","ammo_minigun"=>"MINIGUN AMMO",
                    "ammo_grenade"=>"GRENADE",_=>item.title };
                Center(title,x+6,551,273,45,28,Paper);
                Center("x"+item.usageCount,x,596,285,32,24,Muted);
                Coin(x+111,659,30);
                Center(item.virtualPrice[0].amount.ToString(),x+130,638,60,42,28,Gold);
            }
        }

        void Badges()
        {
            Section("Profile",83,165,750,154,30,20);
            Tag("PROFILE & RESULTS",165);
            Label("WAVE BADGES",83,209,750,110,88,Paper,fonts.headline);
            Section("Collections", 923,214,610,84,30,177,1.25f);
            ButtonAt("Core badges",923,214,294,84,()=>Collection(false),!extraBadges);
            Center("ORIGINAL",923,214,294,84,29,extraBadges?Paper:Dark);
            ButtonAt("Signal badges",1233,214,300,84,()=>Collection(true),extraBadges);
            Center("SIGNAL",1233,214,300,84,29,extraBadges?Dark:Paper);
            displayedPulseDays = DBManager.PulseDays;
            int index=0;
            foreach (var pair in WaveBadge.Styles)
            {
                string id = pair.Key;
                if (id == "Laurel" || id == "Comet") continue; // Equipped from weekly rewards.
                if ((id is "Nova" or "Tide" or "Viper") != extraBadges) continue;
                bool owned = DBManager.OwnsBadge(id);
                bool active = id==DBManager.ActiveBadge || (id=="Classic" && string.IsNullOrEmpty(DBManager.ActiveBadge));
                bool bonus = !owned && id=="Aurora";
                if (bonus && !DBManager.StarterAvailable) continue;
                int x=55+index++*251;
                Section("Badge",x,384,235,316,84+396*((index-1)%2),310+381*((index-1)/2),1.16f);
                var button = ButtonAt("Badge "+id,x,384,235,316,()=>{
                    if (bonus) { Switch(Page.Coins); return; }
                    if (DBManager.EquipBadge(id)) Build();
                    else if (DBManager.Ready && !SaveRecovery.Blocked) Switch(Page.Coins,true);
                    else Notice("Restore your save before purchasing.");
                });
                button.interactable = !active;
                WaveBadge.Create(Box("Emblem",x+48,425,139,139),id,139).raycastTarget=false;
                Center(id.ToUpperInvariant(),x,575,235,47,29,Paper);
                if (owned || bonus) Center(bonus?"FIRST PACK":active?"EQUIPPED":"EQUIP",x,630,235,48,25,active?Mint:Gold);
                else
                {
                    Coin(x+71,653,30);
                    Center(pair.Value.cost.ToString("N0"),x+85,630,98,47,26,Gold);
                }
            }
            if (!extraBadges) return;
            // A non-renewing cosmetic effect. Show the duration and cost before spending.
            Section("Pulse pass",824,384,702,316,34,1074,1.09f);
            Paint(Box("Glow",824,384,702,316),null,Dark);
            WaveBadge.Create(Box("Preview",851,413,116,116),
                string.IsNullOrEmpty(DBManager.ActiveBadge) ? "Classic" : DBManager.ActiveBadge,116).previewPulse=true;
            Label("BADGE PULSE",995,402,510,63,40,Paper);
            Label("Animate your badge for 7 days. No auto-renewal.",995,464,494,78,24,Muted,fonts.body);
            if (displayedPulseDays>0)
            {
                Center(GameText.Format("ACTIVE  /  {0}D LEFT", displayedPulseDays),858,566,630,96,30,Mint);
                return;
            }
            if (confirmPulse)
            {
                ButtonAt("Keep coins",850,566,210,96,()=>{ confirmPulse=false; Build(); });
                Center("CANCEL",850,566,210,96,26,Paper);
                ButtonAt("Apply pulse",1072,566,425,96,BuyPulse,true);
                Center(GameText.Format("SPEND {0} COINS", DBManager.PulsePrice),1072,566,425,96,29,Dark);
            }
            else
            {
                ButtonAt("Preview pulse",850,566,647,96,()=>{ confirmPulse=true; Build(); });
                Center(GameText.Format("7 DAYS  /  {0} COINS", DBManager.PulsePrice),850,566,647,96,30,Gold);
            }
        }

        void Collection(bool signal)
        {
            extraBadges=signal;
            confirmPulse=false;
            scrollOffset=0;
            Build();
        }

        void BuyPulse()
        {
            confirmPulse=false;
            if (!DBManager.Ready || SaveRecovery.Blocked) { Notice("Restore your save before purchasing."); return; }
            if (Funds < DBManager.PulsePrice) { Switch(Page.Coins,true); return; }
            if (!DBManager.BuyPulse()) { Notice("Check your balance and try again."); return; }
            Build();
            Notice("Badge pulse active for 7 days");
        }

        void Buy(IAPObject item)
        {
            if (item.editorType == IAPType.Virtual && item.virtualPrice[0].amount > Funds)
            {
                Switch(Page.Coins,true);
                return;
            }
            IAPManager.PurchaseProduct(item.id);
        }

        void Paid(string id)
        {
            var product = IAPManager.GetIAPObject(id);
            if (product == null) return;
            if (page == Page.Coins && returnPage.HasValue && product.editorType == IAPType.Currency)
                Switch(returnPage.Value);
            else Build();
            if (product.editorType == IAPType.Currency && page == Page.Armory)
            {
                var target = Products("Armory").Find(p => p.id == selected);
                if (target != null && DBManager.GetPurchase(selected) == 0)
                {
                    int missing = target.virtualPrice[0].amount - Funds;
                    Notice(missing > 0 ? GameText.Format("Wallet updated. {0} more coins needed.", missing.ToString("N0"))
                        : GameText.Format("Wallet updated. Tap Unlock to spend {0} coins.", target.virtualPrice[0].amount.ToString("N0")));
                    return;
                }
            }
            Notice(product.editorType == IAPType.Currency ? "Wallet updated" : GameText.Format("{0} acquired", GameText.Get(product.title.Trim().ToUpperInvariant())));
        }

        internal void PurchaseFailed(string reason)
        {
            if (reason=="UserCancelled") return;
            if (reason=="Insufficient funds.") { Switch(Page.Coins,true); return; }
            Notice(reason switch {
                "Product already owned."=>"You already own this item.",
                "Purchase pending"=>"Purchase pending. Check your balance before buying again.",
                "Product unavailable."=>"This item is unavailable right now.",
                "Storage unavailable"=>"Restore your save before purchasing.",
                _=>"Purchase failed. Check your connection and try again."
            });
        }

        void Notice(string message)
        {
            if (!status)
            {
                Section("Notification",412,105,776,48,32,headerHeight+4,1,true);
                notice = Box("Message",412,105,776,48);
                Paint(notice,null,Dark);
                status = Center("",412,105,776,48,24,Paper);
                status.transform.SetParent(notice, true);
            }
            GameText.Set(status, message);
            statusUntil = Time.unscaledTime+3;
        }

        internal void SyncStatus(int count)
        {
            if (isActiveAndEnabled && page==Page.Coins) Notice(count==0?"No pending purchases":"Checking orders");
        }

        internal void RefreshStore()
        {
            if (isActiveAndEnabled && page==Page.Coins) refresh=true;
        }

        void DataChanged(string id)
        {
            if (balance) balance.text = Funds.ToString();
            if (!InSettings) refresh=true;
        }

        void Settings()
        {
            Section("Audio",86,150,705,35,38,48,1.08f);
            Tag("AUDIO",150);
            Paint(Box("Rule",246,168,545,1),null,Edge);
            AudioSlider(0,"MASTER VOLUME",mixer.masterSlider);
            AudioSlider(1,"SOUND EFFECTS",mixer.sfxSlider);
            AudioSlider(2,"MUSIC",mixer.musicSlider);
            Section("Privacy",86,497,744,158,38,765,1.02f);
            Tag("PRIVACY",497);
            Paint(Box("Rule",277,515,514,1),null,Edge);
            SpriteAt(5,104,578,43);
            Label("SHARE GAMEPLAY STATS",142,545,490,63,29,Paper);
            sharing = PlayMetrics.Sharing;
            ButtonAt("Sharing",650,544,142,69,privacy,sharing);
            Paint(Box("Switch",sharing?733:661,556,46,45),null,sharing?Dark:Paper);
            Center(sharing?"ON":"OFF",sharing?652:711,544,76,69,24,sharing?Dark:Paper);
            Label("Unity Analytics · No images or room coordinates.",86,606,744,44,20,Muted,fonts.body);
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            AccountPanel();
#endif
        }

#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
        void AccountPanel()
        {
            testBusy = TestCoinAccount.Busy;
            signedIn = TestCoinAccount.Connected;
            accountMessage = TestCoinAccount.Status;
            Section("Test account",870,166,655,436,38,978,1.15f);
            Paint(Box("Test account panel",870,166,655,412),null,Dark);
            Tag("TEST WALLET",191,900);
            Label(accountMessage,900,239,595,90,25,Paper,fonts.body);
            ButtonAt("Unity account",900,348,595,78,TestCoinAccount.Toggle,true).interactable=!testBusy;
            Center(testBusy?"PLEASE WAIT":signedIn?"SIGN OUT":"SIGN IN WITH UNITY",900,348,595,78,30,Dark);
            ButtonAt("Backup",900,456,287,79,()=>TestCoinAccount.Transfer(false)).interactable=signedIn&&!testBusy;
            ButtonAt("Restore",1208,456,287,79,()=>TestCoinAccount.Transfer(true)).interactable=signedIn&&!testBusy;
            Center("BACK UP",900,456,287,79,27,signedIn?Gold:Muted);
            Center("RESTORE",1208,456,287,79,27,signedIn?Gold:Muted);
        }
#endif

        void AudioSlider(int i,string title,Slider source)
        {
            int y=200+94*i;
            Section("Volume",86,y,714,155,38,138+204*i,1.07f);
            SpriteAt(6+i,104,y+24,41);
            Label(title,142,y,495,48,29,Paper);
            var percent = Center(Mathf.RoundToInt(source.value*100)+"%",710,y,90,48,27,Gold);
            var hit = Box(title,86,y+(portrait?52:38),705,portrait?106:54);
            Paint(hit,null,Color.clear).raycastTarget=true;
            var track = RectAt(hit,"Track",Middle,0,0,681,10);
            Paint(track,null,new Color32(82,90,85,255));
            var fill = Fill(track,"Level");
            Paint(fill,null,Gold);
            var handle = RectAt(track,"Thumb",Middle,0,0,portrait?40:22,portrait?42:24);
            var thumb = Paint(handle,null,Paper);
            var core = Fill(handle,"Inset");
            core.sizeDelta = new Vector2(-6,-6);
            Paint(core,null,Gold);
            var slider = hit.gameObject.AddComponent<Slider>();
            slider.targetGraphic=thumb;
            slider.fillRect=fill;
            slider.handleRect=handle;
            slider.minValue=source.minValue;
            slider.maxValue=source.maxValue;
            slider.SetValueWithoutNotify(source.value);
            slider.onValueChanged.AddListener(v=>{
                source.SetValueWithoutNotify(v);
                mixer.UpdateVolumes(false);
                dirtyAudio=true;
                percent.text=Mathf.RoundToInt(v*100)+"%";
            });
        }

        void SaveVolume()
        {
            if (!dirtyAudio) return;
            mixer.UpdateVolumes(true);
            dirtyAudio=false;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveVolume();
        }

        void Update()
        {
            if (portrait != PortraitLayout.Active) refresh = true;
            if (InSettings && sharing!=PlayMetrics.Sharing) refresh=true;
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            if (InSettings && (testBusy!=TestCoinAccount.Busy || signedIn!=TestCoinAccount.Connected ||
                accountMessage!=TestCoinAccount.Status)) refresh=true;
#endif
            if (page==Page.Badges && extraBadges && Time.unscaledTime>=nextPulseCheck)
            {
                nextPulseCheck=Time.unscaledTime+1;
                if (DBManager.PulseDays!=displayedPulseDays) refresh=true;
            }
            if (refresh)
            {
                scrollOffset = portrait && scroll ? listBody.anchoredPosition.y : 0;
                string message = status ? status.text : null;
                float until = statusUntil;
                Build();
                if (message!=null) { Notice(message); statusUntil=until; }
            }
            if (status && Time.unscaledTime>statusUntil)
            {
                Destroy(notice.gameObject);
                status=null;
            }
            if (!watch) return;
            if (Time.unscaledTime>=nextAdCheck)
            {
                nextAdCheck = Time.unscaledTime+1;
                RewardedAdManager.Prepare();
                RefreshAd();
            }
            if (!offerSeen && watch.interactable && RewardedAdManager.Available)
            {
                offerSeen = true;
                RewardedAdManager.ObserveShopOffer();
            }
        }
    }
}
