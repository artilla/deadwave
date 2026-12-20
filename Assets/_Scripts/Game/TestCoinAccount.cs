#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Threading.Tasks;
using DeadWaveRecovery.Client;
using SIS;
using Unity.Services.Authentication;
using Unity.Services.Authentication.PlayerAccounts;
using Unity.Services.Core;
using Unity.Services.Core.Environments;

namespace DeadWave
{
    // Explicit test actions only. Guest play does not depend on network or sign-in.
    internal static class TestCoinAccount
    {
        static bool initialized;
        internal static bool Busy { get; private set; }
        internal static bool Connected => initialized && AuthenticationService.Instance.IsAuthorized;
        internal static string Status { get; private set; } = "Test wallet only. Guest saves stay separate.";

        internal static async void Toggle()
        {
            if (Busy) return;
            Busy = true;
            try
            {
                if (!initialized)
                {
                    // Never reuse services that might have started in production.
                    if (UnityServices.State != ServicesInitializationState.Uninitialized)
                        throw new InvalidOperationException();
                    await UnityServices.InitializeAsync(new InitializationOptions()
                        .SetEnvironmentName("dw-wallet-test").SetProfile("dwtest"));
                    initialized = true;
                }

                var auth = AuthenticationService.Instance;
                var accounts = PlayerAccountService.Instance;
                if (auth.IsSignedIn)
                {
                    auth.SignOut(true);
                    accounts.SignOut();
                    Status = "Signed out. Test coins remain on this device.";
                    return;
                }

                Status = "Sign in with Unity in your browser.";
                var login = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                void Done() => login.TrySetResult(true);
                void Failed(RequestFailedException error) => login.TrySetResult(false);
                accounts.SignedIn += Done;
                accounts.SignInFailed += Failed;
                try
                {
                    await accounts.StartSignInAsync();
                    if (await Task.WhenAny(login.Task, Task.Delay(120000)) != login.Task || !await login.Task)
                        throw new InvalidOperationException();
                    await auth.SignInWithUnityAsync(accounts.AccessToken);
                    Status = "Signed in. Backup includes unspent paid coins only.";
                }
                finally
                {
                    accounts.SignedIn -= Done;
                    accounts.SignInFailed -= Failed;
                }
            }
            catch (Exception) { Status = "Sign-in unavailable. Your save is unchanged."; }
            finally { Busy = false; }
        }

        internal static async void Transfer(bool restore)
        {
            if (Busy || !Connected) return;
            Busy = true;
            try
            {
                string player = AuthenticationService.Instance.PlayerId;
                var cloud = new CoinVaultClient(player);
                if (restore)
                {
                    var snapshot = await cloud.ReadCoins();
                    Status = DBManager.RestoreBackup(player,snapshot)
                        ? $"Restored {snapshot.Unspent} test coins and Aurora."
                        : "Needs a backup and no local purchases.";
                }
                else
                {
                    var snapshot = DBManager.Snapshot(player);
                    int revision = await cloud.BackupCoins(snapshot);
                    DBManager.RememberBackup(player,revision);
                    Status = $"Saved {snapshot.Unspent} test coins. Backup {revision}.";
                }
            }
            catch (Exception) { Status = "Sync failed. Check account, purchases and network."; }
            finally { Busy = false; }
        }
    }
}
#endif
