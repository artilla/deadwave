/*  This file is part of the "Simple IAP System" project by Rebound Games.
 *  You are only allowed to use these resources if you've bought them from the Unity Asset Store.
 * 	You shall not license, sublicense, sell, resell, transfer, assign, distribute or
 * 	otherwise make available to any third party the Service or the Content. */

#if UNITY_PURCHASING
using UnityEngine.Purchasing;
#endif

using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using SIS.SimpleJSON;

namespace SIS
{
    /// <summary>
    /// Stores IAP related data such as all purchases, selected items and ingame currency.
    /// Makes use of the JSON format and simple encryption. You should only modify below
    /// values once (if necessary at all), thus they aren't public.
    /// </summary>
    public partial class DBManager : MonoBehaviour
    {
        /// <summary>
        /// The name of the playerpref key on the device.
        /// <summary>
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
        public const string prefsKey = "dwtest.data";
#elif UNITY_EDITOR || DEVELOPMENT_BUILD || DEADWAVE_WEEKLY_TEST
        public const string prefsKey = "dwweekly.data";
#else
        public const string prefsKey = "data";
#endif

        /// <summary>
        /// The prefix for storing receipt keys on the device.
        /// <summary>
        public const string idPrefixKey = "SIS_";

        /// <summary>
        /// Should purchase data only be saved in device memory rather than on disk? Warning:
        /// if you do not use some cloud save provider and login system (like PlayFab), your
        /// user's purchases will only exist throughout the current game session.
        /// </summary>
        public bool memoryOnly = false;

        /// <summary>
        /// Whether the data saved on the device should be encrypted.
        /// </summary>
        public bool encrypt = false;

        /// <summary>
        /// 56+8 bit key for encrypting the JSON string: 8 characters, do not use
        /// code characters (=.,? etc) and play-test that your key actually works!
        /// on Windows Phone this key must be exactly 16 characters (128 bit) long.
        /// SAVE THIS KEY SOMEWHERE ON YOUR END, SO IT DOES NOT GET LOST ON UPDATES
        /// </summary>
        public string obfuscKey;

        /// <summary>
        /// fired when a data save/update on the device happens
        /// </summary>
        public static event Action<string> updatedDataEvent;

        //array names for storing specific parts in the JSON string
        public const string currencyKey = "Currency";
        public const string contentKey = "Content";
        public const string selectedKey = "Selected";
        public const string playerKey = "Player";

        //static reference of this script
        private static DBManager instance;

        //whether or not old IAP entries on the user's device should be
        //removed if they don't exist in the IAP Settings editor anymore
        //true: keeps them, false: removes obsolete purchases. Your users
        //won't be too happy about an obsolete purchase though, change with caution
        private bool keepLegacy = true;

        //representation of device's data in memory during the game
        private JSONNode gameData;
        private bool loaded;
        private bool pendingWrite;
        public static bool Ready => instance && instance.loaded && !instance.pendingWrite;
        public static string Inventory => instance.gameData["Inventory"].Value;

        public static void CommitInventory(string snapshot, List<string> delivered)
        {
            if (!Ready) throw new InvalidOperationException("Wallet unavailable");
            instance.gameData["Inventory"] = snapshot;
            if (delivered != null)
                foreach (var id in delivered) instance.gameData[playerKey].Remove(id);
            Save();
        }

        internal const string StarterProduct = "deadwave_coins_100";
        internal const int FirstPackBonus = 200;
        internal static int PackCoins(IAPObject pack) =>
            checked(pack.virtualPrice[0].amount + (StarterAvailable ? FirstPackBonus : 0));
        internal static bool StarterAvailable => Ready &&
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            instance.gameData["TestOrders"].Count == 0 &&
#endif
            instance.gameData["Transactions"].Count == 0;

        internal const int RewardCoins = 20;
        // Keep the original three shop grants. Results have their own smaller
        // budgets, with a total ceiling to avoid promotions after every battle.
        internal const int DailyAdLimit = 5;
        internal static int LimitFor(RewardedAdManager.Placement placement) => placement switch
        {
            RewardedAdManager.Placement.Shop => 3,
            RewardedAdManager.Placement.Victory => 2,
            RewardedAdManager.Placement.Revive => 1,
            _ => 0
        };
        static string RewardDay => DateTime.UtcNow.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);

        internal static int AdsRemaining => Remaining(RewardedAdManager.Placement.Shop);
        internal static int Remaining(RewardedAdManager.Placement source) =>
            Ready ? RemainingFor(instance.gameData["RewardedAds"], RewardDay, source) : 0;

        static int Used(JSONNode record, RewardedAdManager.Placement source)
        {
            // Old builds did not split placements. Charge existing grants to the
            // shop on migration, even if the first new reward is a revive.
            if (source == RewardedAdManager.Placement.Shop && string.IsNullOrEmpty(record["Shop"].Value))
                return record["Count"].AsInt;
            return record[source.ToString()].AsInt;
        }

        internal static int RemainingFor(JSONNode record, string day, RewardedAdManager.Placement source)
        {
            int order = string.CompareOrdinal(record["Day"].Value, day);
            if (order > 0) return 0;
            if (order < 0) return LimitFor(source);
            int left = DailyAdLimit - Mathf.Clamp(record["Count"].AsInt, 0, DailyAdLimit);
            return Mathf.Clamp(LimitFor(source) - Mathf.Clamp(Used(record, source), 0, DailyAdLimit), 0, left);
        }

        internal static bool TryGrantAdReward(RewardedAdManager.Placement source)
        {
            if (!Ready || SaveRecovery.Blocked) return false;
            string day = RewardDay;
            var data = instance.gameData;
            var record = data["RewardedAds"];
            if (RemainingFor(record, day, source) <= 0) return false;
            if (record["Day"].Value != day)
            {
                record = new JSONClass();
                record["Day"] = day;
                data["RewardedAds"] = record;
            }
            if (source != RewardedAdManager.Placement.Revive)
                data[currencyKey]["coins"].AsInt = checked(GetFunds("coins") + RewardCoins);
            record["Shop"].AsInt = Used(record, RewardedAdManager.Placement.Shop);
            record[source.ToString()].AsInt = Used(record, source) + 1;
            record["Count"].AsInt = record["Count"].AsInt + 1;
            Save();
            return true; // A failed disk write is retained by SaveRecovery until retried.
        }

        internal const int PulsePrice = 120;
        internal static long PulseUntil => Ready && long.TryParse(instance.gameData["PulseUntil"].Value, out long until) ? until : 0;
        internal static int PulseDays => (int)Math.Ceiling(Math.Max(0, PulseUntil - DateTimeOffset.UtcNow.ToUnixTimeSeconds()) / 86400d);

        internal static bool BuyPulse()
        {
            if (!Ready || SaveRecovery.Blocked || PulseDays > 0 || GetFunds("coins") < PulsePrice) return false;
            var data = instance.gameData;
            data[currencyKey]["coins"].AsInt = GetFunds("coins") - PulsePrice;
            data["PulseUntil"] = DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeSeconds().ToString();
            if (string.IsNullOrEmpty(ActiveBadge)) data["ActiveBadge"] = "Classic";
            Save();
            if (Ready)
            {
                DeadWave.PlayMetrics.Event("badge_pulse", PulsePrice);
                DeadWave.PlayMetrics.Event("coin_spent", PulsePrice);
            }
            return Ready;
        }

        internal static string ActiveBadge => Ready ? instance.gameData["ActiveBadge"].Value : "";
        internal static bool OwnsBadge(string name) =>
            Ready && (name == "Classic" || instance.gameData["Badges"][name].Value == "1");

        internal static bool EquipBadge(string name)
        {
            if (!Ready || SaveRecovery.Blocked || !WaveBadge.Styles.TryGetValue(name, out var style)) return false;
            bool buying = !OwnsBadge(name);
            if (buying)
            {
                int balance = GetFunds("coins");
                if (style.cost <= 0 || balance < style.cost) return false;
                instance.gameData[currencyKey]["coins"].AsInt = balance - style.cost;
                instance.gameData["Badges"][name].AsInt = 1;
            }
            instance.gameData["ActiveBadge"] = name;
            Save();
            if (Ready && buying)
            {
                DeadWave.PlayMetrics.Event("badge_unlock", style.cost);
                DeadWave.PlayMetrics.Event("coin_spent", style.cost);
            }
            return Ready;
        }

        internal static bool GrantCoins(string transaction, IAPObject offer)
        {
            if (!Ready || string.IsNullOrWhiteSpace(transaction) || offer == null) return false;
            var data = instance.gameData;
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            string digest = OrderKey(transaction);
            var known = data["TestOrders"][digest].Value;
            if (!string.IsNullOrEmpty(known)) return known == offer.id;
#endif
            var previous = data["Transactions"][transaction].Value;
            if (!string.IsNullOrEmpty(previous))
            {
                // Old wallets used 1 for every processed transaction.
                if (previous != "1" && previous != offer.id) return false;
                if (!instance.memoryOnly) Save();
                return Ready;
            }

            if (offer.editorType != IAPType.Currency || offer.virtualPrice.Count != 1 ||
                offer.virtualPrice[0].name != "coins" || offer.virtualPrice[0].amount <= 0) return false;
            bool starter = StarterAvailable;
            int previousBalance = GetFunds("coins");
            int balance = checked(previousBalance + PackCoins(offer));
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            data["TestOrders"][digest] = offer.id;
            data["TestPaid"].AsInt = checked(data["TestPaid"].AsInt + offer.virtualPrice[0].amount);
#endif
            data["Transactions"][transaction] = offer.id;
            data[currencyKey]["coins"].AsInt = balance;
            if (starter)
            {
                data["Badges"]["Aurora"].AsInt = 1;
                data["ActiveBadge"] = "Aurora";
            }
            Save();
            // Replayed orders return above, before any new credit or event.
            if (Ready)
            {
                // All three values are coin counts, never localized prices or proceeds.
                DeadWave.PlayMetrics.Event("iap_success", offer.virtualPrice[0].amount);
                DeadWave.PlayMetrics.Event(starter ? "first_pack" : "repeat_pack", offer.virtualPrice[0].amount);
                DeadWave.PlayMetrics.Event("coin_earned", balance - previousBalance);
            }
            return Ready;
        }



        /// <summary>
        /// Initialization called by IAPManager in Awake().
        /// </summary>
        public void Init()
        {
            //Debug.Log("gameData: Init");
            instance = this;
            try { InitDB(); }
            catch (Exception error)
            {
                loaded = false;
                gameData = new JSONClass();
                SaveRecovery.Report(error, "Wallet unavailable. Unlock the device and retry. Purchases are paused.", Init);
            }
        }


        //reads the saved data from the device and initializes it into memory
        void InitDB()
        {
            //create new JSON data
            gameData = new JSONClass();

            if (!memoryOnly)
            {
                string data = Read();
                if (string.IsNullOrEmpty(data) && PlayerPrefs.HasKey(prefsKey))
                    throw new InvalidOperationException("Empty legacy wallet");
                if (!string.IsNullOrEmpty(data))
                {
                    gameData = JSON.Parse(data);
                    if (!(gameData is JSONClass) || !int.TryParse(gameData[currencyKey]["coins"].Value, out int coins) || coins < 0)
                        throw new InvalidOperationException("Invalid wallet");
                }
            }
            //delete legacy entries which were
            //removed in the IAP Settings editor
            if (!keepLegacy)
            {
                //create new string array for all existing entries
                //on the device and copy paste them to this array
                string[] entries = new string[gameData[contentKey].Count];
                gameData[contentKey].AsObject.Keys.CopyTo(entries, 0);
                //loop over entries
                for (int i = 0; i < entries.Length; i++)
                {
                    //cache entry and find corresponding
                    //IAPObject of the IAP Settings editor
                    string id = entries[i];
                    IAPObject obj = IAPManager.GetIAPObject(id);

                    //if the IAP does not exist in the game anymore,
                    //or a non consumable has been switched to a consumable
                    //(consumable items don't go in the database)
                    if (obj == null || obj.type == ProductType.Consumable)
                    {
                        //remove this item id from contents
                        gameData[contentKey].Remove(id);
                        //in case it was a selected one,
                        //loop over selected groups and delete that one too
                        for (int j = 0; j < gameData[selectedKey].Count; j++)
                        {
                            if (gameData[selectedKey][j].ToString().Contains(id))
                                gameData[selectedKey][j].Remove(id);
                        }
                    }
                }

                //do the same with currency entries
                entries = new string[gameData[currencyKey].Count];
                gameData[currencyKey].AsObject.Keys.CopyTo(entries, 0);
                //get all currencies defined in the IAP Editor
                List<IAPCurrency> currencies = IAPManager.GetCurrencies();
                List<string> curNames = new List<string>();
                for (int i = 0; i < currencies.Count; i++)
                    curNames.Add(currencies[i].name);

                //loop over entries
                for (int i = 0; i < entries.Length; i++)
                {
                    //cache currency name
                    string id = entries[i];
                    //if it does not exist in the game anymore,
                    //remove this currency from the device
                    if (!curNames.Contains(id))
                        gameData[currencyKey].Remove(id);
                }
            }

            //initialize list of currencies and loop through them
            List<IAPCurrency> curs = IAPManager.GetCurrencies();
            for (int i = 0; i < curs.Count; i++)
            {
                //cache currency name
                string cur = curs[i].name;
                //don't create an empty currency name
                if (string.IsNullOrEmpty(cur))
                {
                    Debug.LogError("Found Currency in IAP Settings without a name. "
                                    + "The database will not know how to save it. Cancelling.");
                    return;
                }

                //check if the currency doesn't exist already within currencies,
                //then set the initial amount to the value entered in IAP Settings editor
                if (string.IsNullOrEmpty(gameData[currencyKey][cur]))
                    gameData[currencyKey][cur].AsInt = curs[i].amount;
            }

            //upgrading from version prior to 4.0
            //deleting non-purchased (false) entries and setting purchased (true) to 1
            string[] productEntries = new string[gameData[contentKey].Count];
            gameData[contentKey].AsObject.Keys.CopyTo(productEntries, 0);
            for (int i = 0; i < productEntries.Length; i++)
            {
                string id = productEntries[i];
                bool isPurchased = false;

                //check if its an old boolean value at all
                if(bool.TryParse(gameData[contentKey][id].Value, out isPurchased))
                {
                    if (!isPurchased) gameData[contentKey].Remove(id);
                    else gameData[contentKey][id].Value = "1";
                }
            }

            loaded = true;
            Save();
        }


        /// <summary>
        /// Returns a static reference to this script.
        /// </summary>
        public static DBManager GetInstance()
        {
            return instance;
        }


        /// <summary>
        /// Sets a product id to purchased state. By default, the purchase amount is 1.
        /// </summary>
        public static void SetPurchase(string id, int amount = 1)
        {
            //set id to purchased (true) and save data on device
            instance.gameData[contentKey][id].AsInt = amount;
            Save(id);
        }


        //this is only being used for non-consumable products, now as usage on consumable products is
        //postponed until PlayFab properly supports inventory management including aggregated calls to
        //ConsumeItem, ModifyItemUses and GrantItemToUsers without making one API call per item / action
        /// <summary>
        /// This will increase the purchase amount by product id and return the new value.
        /// Or decrease by passing in a negative value. Should be used for non-consumable purchases only.
        /// </summary>
        public static int IncreasePurchase(string id, int value)
        {
            //increment and save
            int newValue = instance.gameData[contentKey][id].AsInt + value;
            instance.gameData[contentKey][id].AsInt = newValue;
            Save(id);
            return newValue;
        }


        /// <summary>
        /// Returns the purchase amount of a product.
        /// </summary>
        public static int GetPurchase(string id)
        {
            //if the product exists, return purchase amount
            if (instance.gameData[contentKey][id] != null)
                return instance.gameData[contentKey][id].AsInt;
            else
            {
                //check if the product is available for free
                IAPObject obj = IAPManager.GetIAPObject(id);
                if (obj.editorType == IAPType.Virtual && !obj.virtualPrice.Any(x => x.amount > 0))
                    return 1;
            }

            //otherwise return zero as default
            return 0;
        }


        /// <summary>
        /// Removes a product id from purchased state.
        /// Only used for expired subscriptions or fake purchases.
        /// </summary>
        public static void RemovePurchase(string id)
        {
            //set id to not purchased (false) and save data on device
            instance.gameData[contentKey].Remove(id);
            Save(id);
        }


        /// <summary>
        /// Convenience method for checking whether a product is purchased or not.
        /// </summary>
        public static bool isPurchased(string id)
        {
            return GetPurchase(id) > 0;
        }


        /// <summary>
        /// Returns whether a requirement has been met.
        /// </summary>
        public static bool isRequirementMet(IAPRequirement req)
        {
            //if the requirement exists and is met, return true
            //otherwise return false as default
            if (instance.gameData[playerKey][req.entry] != null
                && instance.gameData[playerKey][req.entry].AsInt >= req.target)
                return true;
            if (instance.gameData[contentKey][req.entry] != null
                && instance.gameData[contentKey][req.entry].AsInt >= req.target)
                return true;
            else
                return false;
        }


        /// <summary>
        /// Saves receipt data along with the product id on the device.
        /// Optionally supports encryption.
        /// </summary>
        public static void SaveReceipt(string id, string data)
        {
            string key = idPrefixKey + id;
            if (instance.encrypt)
            {
                key = instance.Encrypt(key);
                data = instance.Encrypt(data);
            }
            PlayerPrefs.SetString(key, data);
            PlayerPrefs.Save();
        }


        /// <summary>
        /// Reads receipt data for a specific product id.
        /// Optional supports decryption.
        /// </summary>
        public static string GetReceipt(string id)
        {
            string key = idPrefixKey + id;
            if (instance.encrypt)
                key = instance.Encrypt(key);
            //read existing data string
            string data = PlayerPrefs.GetString(key, "");
            //read data into memory
            //if encryption is enabled, decrypt before reading
            if (instance.encrypt)
                data = instance.Decrypt(data);
            return data;
        }


        /// <summary>
        /// This method checks user's funds for a virtual purchase. Returns true and
        /// substracts funds if they own enough virtual currency for the product price.
        /// </summary>
        internal static bool DebitForPurchase(IAPObject obj)
        {
            //get a list of all currencies to check against
            Dictionary<string, int> curs = GetCurrencies();
            //loop over currencies and check each amount
            //if the player does not have enough funds, return false
            for (int i = 0; i < obj.virtualPrice.Count; i++)
            {
                IAPCurrency cur = obj.virtualPrice[i];
                if (!curs.ContainsKey(cur.name) || cur.amount < 0 || cur.amount > curs[cur.name])
                    return false;
            }
            
            //the player has enough funds, loop over each currency
            //and substract price for this item
            for (int i = 0; i < obj.virtualPrice.Count; i++)
            {
                IAPCurrency cur = obj.virtualPrice[i];
                if (curs.ContainsKey(cur.name))
                    instance.gameData[currencyKey][cur.name].AsInt -= cur.amount;
            }
			
            // The caller commits debit and grant together.
            return true;
        }


        /// <summary>
        /// Used for storing your own player-related data on the device.
        /// JSONData supports all primitive data types.
        /// </summary>
        public static void SetPlayerData(string id, JSONData data)
        {
            //pass result to node
            instance.gameData[playerKey][id] = data;
            Save(id);
        }


        /// <summary>
        /// This will increment the player-related data value defined by id
        /// and return the new value. Can only increase integer values
        /// (or decrease by passing in a negative value).
        /// </summary>
        public static int IncreasePlayerData(string id, int value)
        {
            //increment and save
            int newValue = instance.gameData[playerKey][id].AsInt + value;
            instance.gameData[playerKey][id].AsInt = newValue;
            Save(id);
            return newValue;
        }


        /// <summary>
        /// Returns a player data node for a specific id.
        /// </summary>
        public static JSONNode GetPlayerData(string id)
        {
            //return node result
            return instance.gameData[playerKey][id];
        }


        /// <summary>
        /// Removes a player data node for a specific id and saves the modified data on the device.
        /// </summary>
        public static void RemovePlayerData(string id)
        {
            //remove node;
            instance.gameData[playerKey].Remove(id);
            Save(id);
        }


        /// <summary>
        /// Overwrites and/or sets the total amount of funds for a specific currency.
        /// </summary>
        public static void SetFunds(string currency, int value)
        {
            int previous = currency == "coins" && Ready ? instance.gameData[currencyKey][currency].AsInt : value;
            //prior checks successfully passed, set currency value
            instance.gameData[currencyKey][currency].AsInt = value;
            //save modified data on the device
            Save();
            if (Ready && previous > value) DeadWave.PlayMetrics.Event("coin_spent", previous - value);
        }


        /// <summary>
        /// Increases the amount of funds for a specific currency and return the new value.
        /// Or decrease by passing in a negative value.
        /// </summary>
        public static int IncreaseFunds(string currency, int value)
        {
            //increase currency value
            JSONNode node = instance.gameData[currencyKey][currency];
            int previous = node.AsInt;
            int newValue = previous + value;

            //don't allow currency below zero
            if (newValue < 0)
                newValue = 0;

            //save modified data on the device
            node.AsInt = newValue;
            Save();
            if (Ready && currency == "coins")
            {
                if (newValue > previous) DeadWave.PlayMetrics.Event("coin_earned", newValue - previous);
                if (newValue < previous) DeadWave.PlayMetrics.Event("coin_spent", previous - newValue);
            }
            return newValue;
        }


        /// <summary>
        /// Returns the amount of funds for a specific currency.
        /// </summary>
        public static int GetFunds(string currency)
        {
            int value = 0;

            //check whether currency actually exists
            if (instance.gameData[currencyKey].Count == 0)
                Debug.LogError("Couldn't get funds, no currency specified.");
            else if (string.IsNullOrEmpty(instance.gameData[currencyKey][currency]))
                Debug.LogError("Couldn't get funds, currency: '" + currency + "' not found.");
            else
                value = instance.gameData[currencyKey][currency].AsInt;

            //return currency value
            return value;
        }


        /// <summary>
        /// Returns list that holds all purchased product ids. By default,
		/// for upgradeable products this only returns the current active one.
        /// </summary>
        public static List<string> GetAllPurchased(bool withUpgrades = false)
        {
            //create temporary string list
            List<string> temp = new List<string>();
            if( instance )
            {
                //find the correct content JSON node
                JSONNode node = instance.gameData[contentKey];
                //merge paid and free products (which are not saved on disk)
                List<string> mergedIDs = new List<string>(node.AsObject.Keys);
                mergedIDs = mergedIDs.Union(IAPManager.GetIAPKeys()).ToList();

                //loop through keys and add product ids
                for (int i = 0; i < mergedIDs.Count; i++)
                {
                    //check for purchase
                    if (GetPurchase(mergedIDs[i]) == 0)
                        continue;

                    //checking base product or upgrade but it is not the current one
                    if (!withUpgrades && mergedIDs[i] != IAPManager.GetCurrentUpgrade(mergedIDs[i]))
                        continue;

                    temp.Add(mergedIDs[i]);
                }
            }

            //convert and return array
            return temp;
        }


        /// <summary>
        /// Returns a dictionary of all currencies (name, currently owned amount).
        /// </summary>
        public static Dictionary<string, int> GetCurrencies()
        {
            //create temporary currency list
            Dictionary<string, int> curs = new Dictionary<string, int>();
            List<IAPCurrency> currencies = IAPManager.GetCurrencies();
            
            for(int i = 0; i < currencies.Count; i++)
            {
                //find the correct currency JSON node
                JSONNode node = instance.gameData[currencyKey];
                if(node != null) node = node[currencies[i].name];

                //add existing currencies with their values to the dictionary
                curs.Add(currencies[i].name, node == null ? 0 : node.AsInt);
            }

            return curs;
        }


        /// <summary>
        /// Returns a dictionary that holds all group names with selected product ids.
        /// </summary>
        public static Dictionary<string, List<string>> GetAllSelected()
        {
            //create temporary string list
            Dictionary<string, List<string>> temp = new Dictionary<string, List<string>>();
            //find the correct selected JSON node
            JSONNode node = instance.gameData[selectedKey];
            //loop over groups and add all ids
            //iterate over product ids
            foreach (string key in node.AsObject.Keys)
            {
                string groupName = key;
                if (!temp.ContainsKey(groupName))
                    temp.Add(groupName, new List<string>());
                for (int j = 0; j < node[key].Count; j++)
                    temp[groupName].Add(node[key][j].Value);
            }
            //convert and return array
            return temp;
        }


        /// <summary>
        /// Sets a product id to selected state. If single is true, other ids in the
        /// same group get deselected. single = false allows for multi selection.
        /// Returns a boolean that indicates whether it was a new selection.
        /// </summary>
        public static bool SetSelected(string id, bool single)
        {
            //get the group name the product was placed in
            string groupName = IAPManager.GetIAPObjectGroupName(id);
            //find the correct selected JSON node with that group name
            JSONNode node = instance.gameData[selectedKey][groupName];
            //if single select has been chosen and the product is already selected,
            //or in case multi selection is allowed and it is one of the selected ones,
            //do nothing
            if(node.ToString().Contains(id))
                return false;
            //cache count of selected items
            int arrayCount = node.Count;
            //if single select is true, we loop through all selected ids
            //and remove them from this group, then just add this id
            if (single)
            {
                for (int i = 0; i < arrayCount; i++)
                    instance.gameData[selectedKey][groupName].Remove(i);
                instance.gameData[selectedKey][groupName][0] = id;
            }
            //if multi select is possible,
            //we just add this id to the selected group
            else
                instance.gameData[selectedKey][groupName][arrayCount] = id;
            
            //save modified data
            Save();
            return true;
        }


        /// <summary>
        /// Sets a product id to deselected state.
        /// </summary>
        public static void SetDeselected(string id)
        {
            //get the group name the product was placed in
            string groupName = IAPManager.GetIAPObjectGroupName(id);
            //sanity check
            if (!instance.gameData[selectedKey].ToString().Contains(id))
                return;
            //remove this id from the group of selected items
            instance.gameData[selectedKey][groupName].Remove(id);
            //if this group now does not contain any ids,
            //remove it too
            if (instance.gameData[selectedKey][groupName].Count == 0)
                instance.gameData[selectedKey].Remove(groupName);
            
            //save modified data
            Save();
        }


        /// <summary>
        /// Returns whether a product has been selected.
        /// </summary>
        public static bool GetSelected(string id)
        {
            //if the product is included, return true
            //otherwise return false as default
            if (instance.gameData[selectedKey].ToString().Contains(id))
                return true;
            else
                return false;
        }


		/// <summary>
		/// Returns all selected products within a specific group.
		/// </summary>
		public static List<string> GetSelectedGroup(string groupName)
		{
            List<string> list = new List<string>();

            if(instance.gameData[selectedKey][groupName] != null)
            {
                JSONNode node = instance.gameData[selectedKey][groupName];
				for (int i = 0; i < node.Count; i++)
					list.Add(node[i].Value);
            }

            return list;
		}


        /// <summary>
        /// Returns the local data in string format.
        /// </summary>
        public static string Read()
        {
            string current = LocalSave.ReadWallet();
            if (current != null) return current;
            if (!PlayerPrefs.HasKey(prefsKey)) return "";
            string str = PlayerPrefs.GetString(prefsKey);
            if (instance.encrypt) str = instance.Decrypt(str);
            return str;
        }


        /// <summary>
        /// Save modified data to the device.
        /// Optionally supports encryption.
        /// </summary>
        public static void Save(string id = "")
        {
            if (!instance.loaded || instance.pendingWrite) return;
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            // Spend free rewards and promotional coins before the sandbox purchase balance.
            if (instance.gameData["TestPaid"].AsInt > GetFunds("coins"))
                instance.gameData["TestPaid"].AsInt = Math.Max(0, GetFunds("coins"));
#endif
            if (!instance.memoryOnly)
            {
                try
                {
                    LocalSave.WriteWallet(instance.gameData.ToString());
                    instance.pendingWrite = false;
                    if (PlayerPrefs.HasKey(prefsKey))
                    {
                        PlayerPrefs.DeleteKey(prefsKey);
                        PlayerPrefs.Save();
                    }
                }
                catch (Exception error)
                {
                    instance.pendingWrite = true;
                    SaveRecovery.Report(error, "Wallet not saved. Check free space and retry before leaving.", () =>
                    {
                        instance.pendingWrite = false;
                        Save(id);
                    });
                    return;
                }
            }

            //notify subscribed scripts of data updates
            if (updatedDataEvent != null)
                updatedDataEvent(id);
        }


        /// <summary>
        /// Overwrite the current storage with another JSON representation.
        /// E.g. after downloading data from a remote server.
        /// </summary>
        public static void Overwrite(string otherData)
        {
            instance.gameData = JSON.Parse(otherData);
            Save();
        }


        /// <summary>
        /// Returns the desired JSON data node as a string.
        /// In case of content, free products are excluded.
        /// </summary>
        public static string GetJSON(string key)
        {
            return instance.gameData[key].ToString();
        }


        /// <summary>
        /// Remove data defined by section key. E.g. content, selected or currency.
        /// Should be used for testing purposes only.
        /// </summary>
        public static void Clear(string data)
        {
            //don't continue if no data was initialized
            if (instance.gameData == null) return;
            //remove full string part from data
            //and save result on the device
            instance.gameData.Remove(data);
            Save();
        }


        /// <summary>
        /// Removes all PlayerPref data set in this project.
        /// Should be used for testing purposes only.
        /// </summary>
        public static void ClearAll()
        {
            PlayerPrefs.DeleteAll();

			if (instance != null)
				instance.gameData = null;
        }

		
        //encrypt string passed in
        //based on obfuscation key
        private string Encrypt(string toEncrypt)
        {
            #pragma warning disable 0219
            //convert obfuscation key and input string to byte array
            byte[] keyArray = UTF8Encoding.UTF8.GetBytes(obfuscKey);
            byte[] toEncryptArray = UTF8Encoding.UTF8.GetBytes(toEncrypt);
            byte[] resultArray = null;
            #pragma warning restore 0219

            #if UNITY_ANDROID || UNITY_IOS
                //create new DES service and set all necessary properties
                DESCryptoServiceProvider des = new DESCryptoServiceProvider();
                des.Key = keyArray;
                des.Mode = CipherMode.ECB;
                des.Padding = PaddingMode.PKCS7;
                //create DES encryptor
                ICryptoTransform cTransform = des.CreateEncryptor();
                //encrypt input array, then convert back to string
                //and return final encrypted (unreadable) string
                resultArray = cTransform.TransformFinalBlock(toEncryptArray, 0, toEncryptArray.Length);
            #else
                keyArray = null;
                resultArray = toEncryptArray;
            #endif

            return Convert.ToBase64String(resultArray, 0, resultArray.Length);
        }


        //decrypt string passed in
        //based on obfuscation key
        private string Decrypt(string toDecrypt)
        {
            #pragma warning disable 0219
            //convert obfuscation key and input string to byte array
            byte[] keyArray = UTF8Encoding.UTF8.GetBytes(obfuscKey);
            byte[] toDecryptArray = Convert.FromBase64String(toDecrypt);
            byte[] resultArray = null;
            #pragma warning restore 0219

            #if UNITY_ANDROID || UNITY_IOS
                //create new DES service and set all necessary properties
                DESCryptoServiceProvider des = new DESCryptoServiceProvider();
                des.Key = keyArray;
                des.Mode = CipherMode.ECB;
                des.Padding = PaddingMode.PKCS7;
                //create DES decryptor
                ICryptoTransform cTransform = des.CreateDecryptor();
                //decrypt input array, then convert back to string
                //and return final decrypted (raw) string
                resultArray = cTransform.TransformFinalBlock(toDecryptArray, 0, toDecryptArray.Length);
            #else
                keyArray = null;
                resultArray = toDecryptArray;
            #endif

            return UTF8Encoding.UTF8.GetString(resultArray, 0, resultArray.Length);
        }


        /// <summary>
        /// 
        /// </summary>
        public static string GetDeviceId()
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
                AndroidJavaClass up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject currentActivity = up.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaObject contentResolver = currentActivity.Call<AndroidJavaObject>("getContentResolver");
                AndroidJavaClass secure = new AndroidJavaClass("android.provider.Settings$Secure");
                return secure.CallStatic<string>("getString", contentResolver, "android_id");
            #else
                return SystemInfo.deviceUniqueIdentifier;
            #endif
        }

        // LHSG
        public static int GetPurchase(IAPObject obj)
        {
            Debug.Log("[GetPurchase] obj: " + obj);
            //if the product exists, return purchase amount
            if (instance.gameData[contentKey][obj.id] != null)
                return instance.gameData[contentKey][obj.id].AsInt;
            else
            {
                if (obj.editorType == IAPType.Virtual && !obj.virtualPrice.Any(x => x.amount > 0))
                    return 1;
            }

            //otherwise return zero as default
            return 0;
        }

        public static List<(string, int)> GetAllPlayerData()
        {
            List<(string, int)> list = new List<(string, int)>();
            JSONNode node = instance.gameData[playerKey];
            var keys = instance.gameData[playerKey].AsObject.Keys.ToList<string>();
            for (int i = 0; i < node.Count; i++)
            {               
                list.Add((keys[i], Int32.Parse(node[i].Value)));
            }
            return list;
        }
    }
}