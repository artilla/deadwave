#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DeadWaveRecovery.Cloud;
using SIS.SimpleJSON;

namespace SIS
{
    public partial class DBManager
    {
        // The test build uses separate wallet files. Neither receipts nor account tokens
        // belong in a backup. The order key is used solely for replay detection.
        static string OrderKey(string id)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(id)))
                .Replace("-", "").ToLowerInvariant();
        }

        static JSONNode TestData(string player)
        {
            if (!Ready || IAPManager.Busy || SaveRecovery.Blocked || string.IsNullOrEmpty(player))
                throw new InvalidOperationException("Test wallet is busy");
            var data = instance.gameData;
            string bound = data["TestOwner"].Value;
            if (!string.IsNullOrEmpty(bound) && bound != OrderKey(player))
                throw new InvalidOperationException("Different account");
            return data;
        }

        internal static CoinBackup Snapshot(string player)
        {
            var data = TestData(player);
            if (!(data["TestOrders"] is JSONClass orders) || orders.Count == 0)
                throw new InvalidOperationException("No sandbox purchases");
            var result = new CoinBackup {
                Revision = data["TestRevision"].AsInt, Unspent = data["TestPaid"].AsInt,
                Orders = new Dictionary<string,int>()
            };
            foreach (var key in orders.Keys)
                result.Orders.Add(key,IAPManager.GetIAPObject(orders[key].Value).virtualPrice[0].amount);
            return result;
        }

        internal static void RememberBackup(string player,int revision)
        {
            var data = TestData(player);
            if (revision != data["TestRevision"].AsInt + 1) throw new InvalidOperationException();
            data["TestOwner"] = OrderKey(player);
            data["TestRevision"].AsInt = revision;
            Save();
            if (!Ready) throw new InvalidOperationException();
        }

        internal static bool RestoreBackup(string player,CoinBackup backup)
        {
            var data = TestData(player);
            // Never merge two devices' purchase histories or roll back local spending.
            if (data["Transactions"].Count != 0 || data["TestOrders"].Count != 0 ||
                backup?.Orders == null || backup.Orders.Count == 0 || backup.Revision < 1 ||
                backup.Unspent < 0 || backup.Unspent > backup.Orders.Values.Sum()) return false;

            var packs = IAPManager.GetInstance().IAPs.Find(g=>g.name=="IAP").items;
            var claims = new JSONClass();
            foreach (var order in backup.Orders)
            {
                var pack = packs.Find(p=>p.virtualPrice[0].amount==order.Value);
                if (pack == null || order.Key.Length != 64) return false;
                claims[order.Key] = pack.id;
            }
            int balance = checked(GetFunds("coins") + backup.Unspent);
            data[currencyKey]["coins"].AsInt = balance;
            data["TestPaid"].AsInt = backup.Unspent;
            data["TestOrders"] = claims;
            data["TestOwner"] = OrderKey(player);
            data["TestRevision"].AsInt = backup.Revision;
            data["Badges"]["Aurora"].AsInt = 1;
            Save();
            return Ready;
        }
    }
}
#endif
