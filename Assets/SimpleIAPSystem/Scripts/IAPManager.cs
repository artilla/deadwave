/*  This file is part of the "Simple IAP System" project by Rebound Games.
 *  You are only allowed to use these resources if you've bought them from the Unity Asset Store.
 * 	You shall not license, sublicense, sell, resell, transfer, assign, distribute or
 * 	otherwise make available to any third party the Service or the Content. */

#if PLAYFAB_PAYPAL || PLAYFAB_VALIDATION
#define PLAYFAB
#endif
#if UNITY_PURCHASING
using UnityEngine.Purchasing;
#endif
using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;

#pragma warning disable 0162, 0414
namespace SIS
{
    /// <summary>
    /// Unity IAP cross-platform wrapper for real money purchases, as well as for virtual ingame purchases (for virtual currency).
    /// Initializes the Unity IAP billing system, handles different store interfaces and integrates their callbacks respectively.
    /// </summary>
    public class IAPManager : MonoBehaviour
    {
        /// <summary>
        /// Debug messages are enabled in Development build automatically.
        /// </summary>
        public static bool isDebug = false;

        /// <summary>
        /// Keys required for some store initialization processes.
        /// </summary>
        public StoreKeys storeKeys = new StoreKeys();

        /// <summary>
        /// In app products, set in the IAP Settings editor
        /// </summary>
        [HideInInspector]
        public List<IAPGroup> IAPs = new List<IAPGroup>();

        /// <summary>
        /// list of virtual currency,
        /// set in the IAP Settings editor
        /// </summary>
        [HideInInspector]
        public List<IAPCurrency> currencies = new List<IAPCurrency>();

        /// <summary>
        /// dictionary of product ids,
        /// mapped to the corresponding IAPObject for quick lookup
        /// </summary>
        [System.NonSerialized] public Dictionary<string, IAPObject> IAPObjects = new Dictionary<string, IAPObject>();

        /// <summary>
        /// fired when a purchase succeeds, delivering its product id
        /// </summary>
        public static event Action<string> purchaseSucceededEvent;

        /// <summary>
        /// fired when a purchase fails, delivering its product id
        /// </summary>
        public static event Action<string> purchaseFailedEvent;

        //disable platform specific warnings, because Unity throws them
        //for unused variables however they are used in this context
        #if UNITY_PURCHASING
        public static StoreController controller;
        private bool catalogReady;
        private bool checkoutOpen;
        public static bool Busy => instance && (instance.checkoutOpen || instance.pending.Count > 0);

        private void EndCheckout()
        {
            checkoutOpen = false;
            CustomShopManager.GetInstance()?.RefreshOffers();
        }
        private bool isRestoringTransactions = false;
        #endif

        //static reference to this script
        private static IAPManager instance;

        //object for downloading hosted configs
        private UnityWebRequest request;

        //array of real money IAP ids
        private string[] realIDs = null;

        //client/server IAP receipt verificator
        private ReceiptValidator validator;

        //reference to the PlayFabManager, if attached
        private PlayfabManager playfabManager;


        //initialize IAPs, billing systems and database,
        //as well as shop components in this order
        void Awake()
        {
            //make sure we keep one instance of this script in the game
            if (instance)
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(this);
            isDebug = Debug.isDebugBuild;
            
            //set static reference
            instance = this;
            DBManager dbManager = GetComponent<DBManager>();
            validator = GetComponent<ReceiptValidator>();
            
            #if PLAYFAB
            playfabManager = null;
            GameObject playfabGO = GameObject.Find("PlayfabManager");
            if (!playfabGO)
            {
                Debug.LogWarning("IAPManager: Playfab is enabled, but could not find PlayfabManager prefab. Have you placed it in the first scene "
                               + "of your app and started from there? Instantiating temporary copy...");
                playfabGO = Instantiate(Resources.Load("PlayfabManager", typeof(GameObject))) as GameObject;
                //remove clone tag from its name. not necessary, but nice to have
                playfabGO.name = playfabGO.name.Replace("(Clone)", "");
            }

            playfabManager = playfabGO.GetComponent<PlayfabManager>();
            if(validator == null)
                validator = gameObject.AddComponent<ReceiptValidatorService>();

                #if !PLAYFAB_VALIDATION
                    dbManager.memoryOnly = true;
                    if(isDebug)
                        Debug.Log("PlayFab (online mode) is enabled: IAP data will not be saved on devices.");
                #endif
            #endif

            //populate IAP dictionary and arrays with product ids
            SceneManager.sceneLoaded += OnSceneWasLoaded;
            dbManager.Init();
            InitIds();

            //do not self-initialize when using PlayFab services (full):
            //wait for its login callback for querying store later
            #if PLAYFAB && !PLAYFAB_VALIDATION
                return;
            #endif

            if (DBManager.Ready) Initialize();
            else StartCoroutine(WaitForWallet());
        }

        System.Collections.IEnumerator WaitForWallet()
        {
            while (!DBManager.Ready) yield return null;
            Initialize();
        }


        /// <summary>
        /// Initializes the IAP service with a platform-dependant billing connection.
        /// </summary>
        public void Initialize()
        {
#if UNITY_PURCHASING
            //initialized already
            if (controller != null) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Batch builds can run before the IAP editor's delayed BillingMode creation.
            controller = UnityIAPServices.StoreController(UnityEngine.Purchasing.GooglePlay.Name);
#else
            controller = UnityIAPServices.StoreController();
#endif
            controller.OnProductsFetched += ProductsFetched;
            controller.OnProductsFetchFailed += ProductsFailed;
            controller.OnPurchasePending += ProcessPurchase;
            controller.OnPurchaseFailed += PurchaseFailed;
            controller.OnPurchaseDeferred += PurchaseDeferred;
            controller.OnPurchaseConfirmed += PurchaseConfirmed;
            controller.OnPurchasesFetched += PurchasesFetched;
            controller.OnPurchasesFetchFailed += PurchasesFailed;
            controller.OnStoreDisconnected += Disconnected;
            controller.OnStoreConnected += FetchCatalog;
            controller.ProcessPendingOrdersOnPurchasesFetched(true);
            ConnectStore(controller);
#endif

            //we use PlayFab (full) on a platform that does not utilize the PlayfabStore class,
            //yet we still want to request PlayFab's catalog items for remote overwrites
#if PLAYFAB && !PLAYFAB_PAYPAL && !PLAYFAB_VALIDATION
            new PlayfabStore().RetrieveProducts(null);
#endif
        }


        /// <summary>
        /// Detect and initiate the ShopManager initialization on scene changes.
        /// </summary>
        public void OnSceneWasLoaded(Scene scene, LoadSceneMode m)
        {
            if (instance != this)
                return;

            ShopManager shop = null;
            GameObject shopGO = GameObject.Find("ShopManager");
            if (shopGO) shop = shopGO.GetComponent<ShopManager>();
            if (shop)
            {
                shop.Init();
                #if UNITY_PURCHASING && (!UNITY_EDITOR || PLAYFAB)
                    if (controller != null && catalogReady)
                        ShopManager.OverwriteWithFetch(controller.GetProducts().ToArray());
                #endif
            }
        }


        /// <summary>
        /// Returns a static reference to this script.
        /// </summary>
        public static IAPManager GetInstance()
        {
            return instance;
        }


        //initialize IAP ids:
        //populate IAP dictionary and arrays with product ids
        private void InitIds()
        {
            //create a list only for real money purchases
            List<string> ids = new List<string>();

            if (IAPs.Count == 0)
                Debug.LogError("Initializing IAPManager, but IAP List is empty. Did you set up IAPs in the IAP Settings?");

            //loop over all groups
            for (int i = 0; i < IAPs.Count; i++)
            {
                //cache current group
                IAPGroup group = IAPs[i];
                //loop over items in this group
                for (int j = 0; j < group.items.Count; j++)
                {
                    //cache item
                    IAPObject obj = group.items[j];

                    if (string.IsNullOrEmpty(obj.id) || IAPObjects.ContainsKey(obj.id))
                    {
                        Debug.LogError("Found IAP Object in IAP Settings without an identifier "
                                        + " or " + obj.id + " does exist already. Skipping product.");
                        continue;
                    }

                    //add this IAPObject to the dictionary of id <> IAPObject
                    IAPObjects.Add(obj.id, obj);

                    //if it's an IAP for real money, add it to the id list
                    //on PlayFab we also add virtual products for cloud save, except in validation mode
                    #if PLAYFAB
                    if (obj.editorType == IAPType.Virtual)
                    {
                        #if PLAYFAB_VALIDATION
                            continue;
                        #endif

                        //removing free products because PlayFab does not keep them in their store
                        if (obj.virtualPrice.Where(x => x.amount > 0).FirstOrDefault() == null)
                            continue;
                    }
                    #else
                    if (obj.editorType == IAPType.Virtual) continue;
                    #endif
                    
                    ids.Add(obj.id);
                }
            }

            //don't add the restore button to the list of online purchases
            if (ids.Contains("restore")) ids.Remove("restore");

            //convert and store list of real money IAP ids as string array 
            realIDs = ids.ToArray();
        }


        #if UNITY_PURCHASING
        private async void ConnectStore(StoreController store)
        {
            try { await store.Connect(); }
            catch (Exception error)
            {
                if (this && controller == store)
                {
                    ReleaseStore();
                    OnPurchaseFailed(error.Message);
                }
            }
        }

        private static string StoreProductId(IAPObject item)
        {
#if UNITY_IOS
            const string platform = "AppleAppStore";
#elif UNITY_ANDROID
            const string platform = "GooglePlay";
#elif UNITY_STANDALONE_OSX
            const string platform = "MacAppStore";
#else
            const string platform = "";
#endif
            var alias = item.storeIDs.FirstOrDefault(entry => entry.store == platform && !string.IsNullOrEmpty(entry.id));
            return alias?.id ?? item.id;
        }

        private List<ProductDefinition> Catalog()
        {
            var definitions = new List<ProductDefinition>();
            foreach (var id in realIDs)
            {
                var item = IAPObjects[id];
                definitions.Add(new ProductDefinition(id, StoreProductId(item), item.type));
            }
            return definitions;
        }

        private void FetchCatalog() => controller.FetchProducts(Catalog());

        public static string StorePrice(string id)
        {
            if (!instance || !instance.catalogReady || controller == null) return null;
            var product = controller.GetProductById(id);
            return product != null && product.availableToPurchase ? product.metadata.localizedPriceString : null;
        }

        private void ProductsFetched(List<Product> products)
        {
            catalogReady = products.Count > 0;
            CustomShopManager.GetInstance()?.RefreshOffers();
            if (validator && validator.shouldValidate(VerificationType.onStart)) validator.Validate();
            if (ShopManager.GetInstance()) ShopManager.OverwriteWithFetch(products.ToArray());
            controller.FetchPurchases();
        }

        private void ProductsFailed(ProductFetchFailed failure)
        {
            catalogReady = false;
            CustomShopManager.GetInstance()?.RefreshOffers();
            OnPurchaseFailed("Product catalog unavailable.");
        }

        private void Disconnected(StoreConnectionFailureDescription failure)
        {
            catalogReady = false;
            syncRequested = false;
            EndCheckout();
            OnPurchaseFailed("Billing unavailable");
        }

        // The purchase service forwards outstanding orders to OnPurchasePending.
        private void PurchasesFetched(Orders orders)
        {
            if (syncRequested)
            {
                syncRequested = false;
                var shop = CustomShopManager.GetInstance();
                if (shop) shop.SyncStatus(orders.PendingOrders.Count);
            }
            if (isDebug) Debug.Log("IAP pending orders: " + orders.PendingOrders.Count);
        }

        private void PurchaseDeferred(DeferredOrder order)
        {
            EndCheckout();
            OnPurchaseFailed("Purchase pending");
        }

        private void PurchaseConfirmed(Order order)
        {
            if (order is FailedOrder) OnPurchaseFailed("Purchase pending");
            else if (isDebug) Debug.Log("IAP order confirmed.");
        }

        private void PurchasesFailed(PurchasesFetchFailureDescription failure)
        {
            syncRequested = false;
            OnPurchaseFailed("Purchase history unavailable.");
        }
        private void PurchaseFailed(FailedOrder order)
        {
            EndCheckout();
            DeadWave.PlayMetrics.Event(order.FailureReason == PurchaseFailureReason.UserCancelled
                ? "iap_cancel" : "iap_failed");
            OnPurchaseFailed(order.FailureReason.ToString());
        }

        private void ReleaseStore()
        {
            if (controller == null) return;
            controller.OnProductsFetched -= ProductsFetched;
            controller.OnProductsFetchFailed -= ProductsFailed;
            controller.OnPurchasePending -= ProcessPurchase;
            controller.OnPurchaseFailed -= PurchaseFailed;
            controller.OnPurchaseDeferred -= PurchaseDeferred;
            controller.OnPurchaseConfirmed -= PurchaseConfirmed;
            controller.OnPurchasesFetched -= PurchasesFetched;
            controller.OnPurchasesFetchFailed -= PurchasesFailed;
            controller.OnStoreDisconnected -= Disconnected;
            controller.OnStoreConnected -= FetchCatalog;
            controller = null;
            catalogReady = false;
        }
#endif

        private void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneWasLoaded;
#if UNITY_PURCHASING
            ReleaseStore();
#endif
            instance = null;
        }

        /// <summary>
        /// Purchase product based on its product id. If the productId matches "restore", we restore transactions instead.
        /// Our delegates then fire the appropriate succeeded/fail/restore event.
        /// </summary>
        public static void PurchaseProduct(string productId)
        {
            if (!DBManager.Ready || SaveRecovery.Blocked) { OnPurchaseFailed("Storage unavailable"); return; }
            #if UNITY_PURCHASING
            if (productId == "restore")
            {
                RestoreTransactions();
                return;
            }
            #endif

            IAPObject obj = GetIAPObject(productId);
			if(obj == null) 
			{
			    if(isDebug) Debug.LogError("Product " + productId + " not found in IAP Settings.");
				return;
		    }

            //distinguish between virtual and real products
            if (obj.editorType == IAPType.Virtual)
            {
                PurchaseProduct(obj);
                return;
            }

            #if UNITY_PURCHASING
            if (controller == null || !instance.catalogReady)
            {
                if (controller == null) instance.Initialize();
                else if (controller.GetConnectionState() == ConnectionState.Disconnected) instance.ConnectStore(controller);
                else if (controller.GetConnectionState() == ConnectionState.Connected) instance.FetchCatalog();
                OnPurchaseFailed("Billing unavailable");
                if(ShopManager.GetInstance())
                {
                    ShopManager.ShowMessage("Billing is not available.");
                }
                Debug.LogError("Unity IAP is not initialized correctly! Please check your billing settings.");
                return;
            }

            var product = controller.GetProductById(productId);
            if (product == null || !product.availableToPurchase)
            {
                OnPurchaseFailed("Product unavailable.");
                return;
            }
            if (Busy) return;
            instance.checkoutOpen = true;
            CustomShopManager.GetInstance()?.RefreshOffers();
            DeadWave.PlayMetrics.Event("iap_attempt", obj.virtualPrice[0].amount);
            try { controller.PurchaseProduct(product); }
            catch (Exception)
            {
                instance.EndCheckout();
                DeadWave.PlayMetrics.Event("iap_failed");
                OnPurchaseFailed("Billing unavailable");
            }
            #endif
        }
		
		
		/// <summary>
        /// Overload for purchasing virtual product based on its product identifier.
        /// </summary>
        public static void PurchaseProduct(IAPObject obj)
        {	
			string productId = obj.id;
			//product is set to already owned, this should not happen
			if(obj.type != ProductType.Consumable && DBManager.GetPurchase(productId) > 0)
			{
				OnPurchaseFailed("Product already owned.");
                return;
			}

            #if PLAYFAB && !PLAYFAB_VALIDATION
                new PlayfabStore().Purchase(obj);
                return;
            #endif
		
            //check whether the player has enough funds
            if (!DBManager.Ready || SaveRecovery.Blocked || obj.editorType != IAPType.Virtual) return;
            bool didSucceed = DBManager.DebitForPurchase(obj);
            if (isDebug) Debug.Log("Purchasing virtual product " + productId + ", result: " + didSucceed);
            //on success, non-consumables are saved to the database. This automatically
			//saves the new substracted fund value, then and fire the succeeded event
            if (didSucceed)
            {
                if (obj.type == ProductType.Consumable) DBManager.IncreasePlayerData(productId, obj.usageCount);
                else DBManager.SetPurchase(obj.id);
                if (!DBManager.Ready) return;
                // The debit and item ownership have now been saved together.
                foreach (var cost in obj.virtualPrice)
                    if (cost.name == "coins" && cost.amount > 0)
                        DeadWave.PlayMetrics.Event("coin_spent", cost.amount);
                if (productId == ARFPS.DualPistolTrial.WeaponId && DeadWave.PlayMetrics.ObservedTrial)
                    DeadWave.PlayMetrics.Event("trial_purchase");
                purchaseSucceededEvent?.Invoke(productId);
            }
            else
                OnPurchaseFailed("Insufficient funds.");
        }

		
        #if UNITY_PURCHASING
        private readonly HashSet<string> pending = new();

        private static IAPObject CoinOffer(PendingOrder order)
        {
            var items = order?.CartOrdered?.Items();
            if (items == null || items.Count != 1 || items[0].Quantity != 1 ||
                string.IsNullOrWhiteSpace(order.Info?.TransactionID)) return null;
            var item = items[0];
            if (item.Product == null || !item.Product.catalogListings.TryGetValue(item.CatalogListingId, out var listing))
                return null;
            var definition = listing.definition;
            if (definition == null || definition.type != ProductType.Consumable) return null;
            var offer = GetIAPObject(definition.id);
            if (offer == null || offer.editorType != IAPType.Currency ||
                definition.storeSpecificId != StoreProductId(offer) || offer.virtualPrice.Count != 1 ||
                offer.virtualPrice[0].name != "coins" || offer.virtualPrice[0].amount <= 0) return null;
            return offer;
        }

        public static void SyncPending()
        {
            if (!instance || instance.checkoutOpen) return;
            instance.syncRequested = true;
            if (controller == null) instance.Initialize();
            else if (controller.GetConnectionState() == ConnectionState.Disconnected) instance.ConnectStore(controller);
            else if (controller.GetConnectionState() == ConnectionState.Connected)
            {
                if (instance.catalogReady) controller.FetchPurchases();
                else instance.FetchCatalog();
            }
        }

        bool syncRequested;

#if UNITY_ANDROID
        private bool VerifyPlay(PendingOrder order, IAPObject offer)
        {
            try
            {
                var validator = new UnityEngine.Purchasing.Security.CrossPlatformValidator(
                    Convert.FromBase64String(storeKeys.googleKey), Application.identifier);
                var receipts = validator.Validate(order.Info.Receipt);
                return receipts.Length == 1 &&
                    receipts[0] is UnityEngine.Purchasing.Security.GooglePlayReceipt receipt &&
                    receipt.packageName == Application.identifier &&
                    receipt.productID == StoreProductId(offer) &&
                    receipt.purchaseState == UnityEngine.Purchasing.Security.GooglePurchaseState.Purchased &&
                    receipt.purchaseToken == order.Info.TransactionID;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Play receipt rejected: " + error.GetType().Name);
                return false;
            }
        }
#endif

        private void ProcessPurchase(PendingOrder order)
        {
            EndCheckout();
            var offer = CoinOffer(order);
            if (offer == null) { OnPurchaseFailed("Purchase pending"); return; }
            string transaction = order.Info.TransactionID;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!VerifyPlay(order, offer)) { OnPurchaseFailed("Purchase pending"); return; }
#endif
            if (!pending.Add(transaction)) return;
            CustomShopManager.GetInstance()?.RefreshOffers();
#if UNITY_IOS && !UNITY_EDITOR
            verifying.Add(transaction, (order, offer));
            DWVerifyCoins(transaction, offer.id, OnVerified);
#else
            StartCoroutine(RetryPendingCoins(order, transaction, offer));
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        readonly Dictionary<string, (PendingOrder order, IAPObject offer)> verifying = new();
        delegate void VerificationResult(string transaction, int verified);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void DWVerifyCoins(string transaction, string product, VerificationResult callback);

        [AOT.MonoPInvokeCallback(typeof(VerificationResult))]
        static void OnVerified(string transaction, int verified)
        {
            if (!instance || !instance.verifying.TryGetValue(transaction, out var entry)) return;
            instance.verifying.Remove(transaction);
            if (verified != 1 || entry.order.Info.TransactionID != transaction)
            {
                instance.pending.Remove(transaction);
                CustomShopManager.GetInstance()?.RefreshOffers();
                OnPurchaseFailed("Purchase pending");
                return;
            }
            instance.StartCoroutine(instance.RetryPendingCoins(entry.order, transaction, entry.offer));
        }
#endif

        System.Collections.IEnumerator RetryPendingCoins(PendingOrder order, string transaction, IAPObject offer)
        {
            try
            {
                do
                {
                    yield return null;
                    if (order.Info.TransactionID != transaction) yield break;
                }
                while (!DBManager.Ready || controller == null || !catalogReady);
                if (!DBManager.GrantCoins(transaction, offer))
                {
                    if (DBManager.Ready) { OnPurchaseFailed("Purchase pending"); yield break; }
                    // SaveRecovery retries the whole wallet, including the transaction.
                    while (!DBManager.Ready) yield return null;
                    if (!DBManager.GrantCoins(transaction, offer)) yield break;
                }
                controller.ConfirmPurchase(order);
                purchaseSucceededEvent?.Invoke(offer.id);
            }
            finally
            {
                pending.Remove(transaction);
                CustomShopManager.GetInstance()?.RefreshOffers();
            }
        }
        #endif

        /// <summary>
        /// Sets a product to purchased after successful verification (or without).
        /// This alters the database entry for non-consumable or products with usage as well.
        /// </summary>
        public void PurchaseVerified(string id)
        {
            if (!IAPObjects.ContainsKey(id))
                id = GetIAPIdentifier(id);
            if (!IAPObjects.ContainsKey(id)) return;
            IAPObject obj = IAPObjects[id];

            switch (obj.editorType)
            {
                case IAPType.Currency:
                    // Only ProcessPurchase has a transaction ID for a paid grant.
                    return;

                default:
                    //for consumables, add the defined usage count to tracking in player data
                    //on non-consumables, don't continue if the product is already purchased,
                    //for example if we just want to verify an existing product again
                    switch(obj.type)
                    {
                        case ProductType.Consumable:
                            if(obj.usageCount > 0)
                            {
                                DBManager.IncreasePlayerData(id, obj.usageCount);

                                //update server player data
                                #if PLAYFAB && !PLAYFAB_VALIDATION
                                    PlayfabManager.SetPlayerData();
                                #endif
                            }
                            break;

                        default:
                            if (DBManager.GetPurchase(id) > 0)
                                return;
                            
                            DBManager.IncreasePurchase(id, 1);
                            break;
                    }
                    break;
            }

            purchaseSucceededEvent?.Invoke(id);
        }

        #if UNITY_PURCHASING
        /// <summary>
        /// Restore already purchased user's transactions for non consumable IAPs.
        /// </summary>
        public static void RestoreTransactions()
        {
            if (controller == null || !instance.catalogReady) { OnPurchaseFailed("Billing is not available."); return; }
            instance.isRestoringTransactions = true;
            controller.RestoreTransactions((ok, message) => OnTransactionsRestored(ok));
        }

        /// <summary>
        /// Callback invoked after initiating a restore attempt.
		/// </summary>
        public static void OnTransactionsRestored(bool success)
        {
            instance.isRestoringTransactions = false;

			if(!success)
			{
				string error = "Restore failed.";
                if (isDebug) Debug.Log("IAPManager reports: " + error);
                purchaseFailedEvent?.Invoke(error);
				return;
			}

            #if PLAYFAB && !PLAYFAB_VALIDATION
                List<string> restoreProducts = DBManager.GetAllPurchased(true);
                restoreProducts.RemoveAll(p => controller.GetProductById(p) == null);
                GetInstance().StartCoroutine(PlayfabManager.SetPurchase(restoreProducts));
            #endif
			
            purchaseSucceededEvent?.Invoke("restore");
        }


        #endif

		/// <summary>
		/// Overload for failed purchases with string error message.
		/// </summary>
        public static void OnPurchaseFailed(string error)
        {
            if (isDebug) Debug.Log("IAPManager reports: PurchaseFailed. Error: " + error);
            purchaseFailedEvent?.Invoke(error);
        }

	
		/// <summary>
        /// Returns a list of all upgrade ids associated to a product.
        /// </summary>
        public static List<string> GetIAPUpgrades(string productId)
        {
            List<string> list = new List<string>();
            IAPObject obj = GetIAPObject(productId);

            if (obj == null)
            {
                if (isDebug)
                    Debug.LogError("Product " + productId + " not found in IAP Settings. Make sure "
                                   + "to remove your app from the device before deploying it again!");
            }
            else
            {
                while (obj != null && !string.IsNullOrEmpty(obj.req.nextId))
                {
                    list.Add(obj.req.nextId);
                    obj = GetIAPObject(obj.req.nextId);
                }
            }
           
            return list;
        }


        /// <summary>
        /// Returns the last purchased upgrade id of a product,
        /// or the main product itself if it hasn't been purchased yet.
        /// </summary>
        public static string GetCurrentUpgrade(string productId)
        {
            if (DBManager.GetPurchase(productId) == 0)
                return productId;

            string id = productId;
            List<string> upgrades = GetIAPUpgrades(productId);

            for (int i = upgrades.Count - 1; i >= 0; i--)
            {
                if (DBManager.GetPurchase(upgrades[i]) > 0)
                {
                    id = upgrades[i];
                    break;
                }
            }

            return id;
        }


        /// <summary>
        /// Returns the next unpurchased upgrade id of a product.
        /// </summary>
        public static string GetNextUpgrade(string productId)
        {
            string id = GetCurrentUpgrade(productId);
            IAPObject obj = GetIAPObject(id);

            if (DBManager.GetPurchase(id) == 0 || obj == null || string.IsNullOrEmpty(obj.req.nextId)) return id;
            else return obj.req.nextId;
        }
		

        /// <summary>
        /// Returns the global identifier of an in-app product, specified in the IAP Settings editor.
        /// </summary>
        public static string GetIAPIdentifier(string storeId)
        {
            #if UNITY_PURCHASING
            if(controller != null)
            {
                Product p = controller.GetProducts().FirstOrDefault(item => item.definition.storeSpecificId == storeId);
                if (p != null)
                    return p.definition.id;
            }
            #endif

            //fallback in case Unity IAP has not been initialized yet
            foreach (IAPObject obj in instance.IAPObjects.Values)
            {
                if (obj.editorType == IAPType.Virtual)
                    continue;

                if (obj.storeIDs.Any(x => x.id == storeId))
                    return obj.id;
            }

            return storeId;
        }


        /// <summary>
        /// Returns the list of currencies defined in the IAP Settings editor.
        /// </summary>
        public static List<IAPCurrency> GetCurrencies()
        {
            return instance.currencies;
        }
        
        
        #if UNITY_PURCHASING
        /// <summary>
        /// Returns the list of products used when initializing Unity IAP.
        /// </summary>
        public static ProductDefinition[] GetProductDefinitions()
        {
            if (controller == null)
                return new ProductDefinition[0];
            else
                return controller.GetProducts().Select(p => p.definition).ToArray();
        }
        #endif


        /// <summary>
        /// Returns a string array of all IAP ids.
        /// Used by DBManager.
        /// </summary>
        public static string[] GetIAPKeys()
        {
            string[] ids = new string[instance.IAPObjects.Count];
            instance.IAPObjects.Keys.CopyTo(ids, 0);
            return ids;
        }
		
		
		/// <summary>
        /// Returns a string array of all real money IAP ids only.
        /// </summary>
        public static string[] GetRealKeys()
        {
            return instance.realIDs;
        }


        /// <summary>
        /// Returns the IAPObject with a specific id.
        /// </summary>
        public static IAPObject GetIAPObject(string id)
        {
            if (!instance || !instance.IAPObjects.ContainsKey(id))
                return null;
            return instance.IAPObjects[id];
        }


        /// <summary>
        /// Returns the group name of a specific product id.
        /// Used by DBManager.
        /// <summary>
        public static string GetIAPObjectGroupName(string id)
        {
            if (instance.IAPObjects.ContainsKey(id))
            {
                IAPObject obj = GetIAPObject(id);
                //loop over groups to find the product id,
                //then return the name of the group
                for (int i = 0; i < instance.IAPs.Count; i++)
                    if (instance.IAPs[i].items.Contains(obj))
                        return instance.IAPs[i].name;
            }
			
            //if the corresponding group has not been found
            return null;
        }

        // LHSG
        public static List<IAPObject> GetIAPObjectsInGroup(string groupName)
        {
            if( instance )
            {
                IAPGroup group = instance.IAPs.Find(item => item.name == groupName);
                return group.items;
            }
            return new List<IAPObject>();
        }

        // LHSG
        public static List<IAPObject> GetPurchasedIAPObjectsInGroup(string groupName)
        {
            if (instance)
            {
                IAPGroup group = instance.IAPs.Find(item => item.name == groupName);
                return group.items.FindAll(item => DBManager.GetPurchase(item.id) != 0);
            }
            return new List<IAPObject>();
        }

    }


    /// <summary>
    /// Supported billing stores.
    /// </summary>
    public enum IAPPlatform
    {
        None = -1,
        GooglePlay = 0,
		AppleAppStore = 1,
		MacAppStore = 2,
		WinRT = 3,
        AmazonApps = 4,
        SamsungApps = 5,
        FacebookStore = 7,
        OculusStore = 8,
        SteamStore = 9
        //MoolahAppStore = 
    }


    /// <summary>
    /// Store-specific initialization keys.
    /// </summary>
    [System.Serializable]
    public class StoreKeys
    {
        /// <summary>
        /// Google Play App developer license key.
        /// </summary>
        public string googleKey;

        //public string moolahKey;
        //public string moolahHash;
    }


    /// <summary>
    /// IAP Settings editor group properties. Each group holds a list of IAPObject.
    /// </summary>
    [System.Serializable]
    public class IAPGroup
    {
        /// <summary>
        /// The unique group id for identifying mappings to an IAPContainer in the scene.
        /// </summary>
        public string id;

        /// <summary>
        /// The unique name of the group.
        /// </summary>
        public string name;

        /// <summary>
        /// The list of IAPObject in this group.
        /// </summary>
        public List<IAPObject> items = new List<IAPObject>();

        /// <summary>
        /// Bool for collapsing/expanding display in editor.
        /// </summary>
        public bool foldout = true;
    }


    /// <summary>
    /// IAP object properties. This is a meta-class for an IAP item.
    /// </summary>
    [System.Serializable]
    public class IAPObject
    {
        public string id;
        public List<StoreID> storeIDs = new List<StoreID>();
        public ProductType type = ProductType.Consumable;
        public string refId;
        public string title;
        public string description;
        public string realPrice;
        public bool fetch = false;
        
        public Sprite icon;
        public int usageCount = 1;
        public List<IAPCurrency> virtualPrice = new List<IAPCurrency>();
        public IAPRequirement req = new IAPRequirement();

        public IAPType editorType = IAPType.Default;
        public bool platformFoldout = false;


        #if UNITY_PURCHASING
        public StoreSpecificIds GetIDs()
        {
			var productIDs = new StoreSpecificIds();
            int count = storeIDs.Count;

			for(int i = count - 1; i >= 0; i--)
			{
                IAPPlatform platform = (IAPPlatform)System.Enum.Parse(typeof(IAPPlatform), storeIDs[i].store);
                if (platform == IAPPlatform.None || string.IsNullOrEmpty(storeIDs[i].id))
                {
                    storeIDs.RemoveAt(i);
                    continue;
                }

				productIDs.Add(storeIDs[i].id, storeIDs[i].store);
			}

            if (storeIDs.Count > 0) return productIDs;
            else return null;
        }
        #endif
    }


    /*
    /// <summary>
    /// ...
    /// </summary>
    [System.Serializable]
    public class VirtualPrice
    {
        public IAPCurrency currency = new IAPCurrency();
        public int amount;
    }
    */


    #if !UNITY_PURCHASING
    public enum ProductType
    {
        Consumable = 0,
        NonConsumable = 1
    }


    public class StoreID
    {
        public string id;
        public string store;

        public StoreID(string id, string store) {}
    }


    public class Product {}
    #endif

    
    /// <summary>
    /// Type of in-app purchase triggering different workflows.
    /// </summary>
    public enum IAPType
    {
        Default,
        Currency,
        Virtual
    }
    

    /// <summary>
    /// IAP currency, defined in the IAP Setting editor.
    /// </summary>
    [System.Serializable]
    public class IAPCurrency
    {
        /// <summary>
        /// Currency name.
        /// </summary>
        public string name = "";

        /// <summary>
        /// Default starting value for new players.
        /// </summary>
        public int amount = 0;
    }


    /// <summary>
    /// IAP unlock requirement, stored in the database.
    /// </summary>
    [System.Serializable]
    public class IAPRequirement
    {
		/// <summary>
		/// Database key name for the target value.
		/// </summary>
        public string entry;
		
		/// <summary>
		/// Value to reach for unlocking this requirement.
		/// </summary>
        public int target;
		
		/// <summary>
		/// Optional label text that describes the requirement.
		/// </summary>
        public string labelText;
		
		/// <summary>
		///	Product identifier for the following upgrade.
		/// </summary>
        public string nextId;
    }
}