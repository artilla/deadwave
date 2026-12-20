using System;
using System.Collections.Generic;
using Unity.Services.CloudCode.Core;

namespace DeadWaveRecovery.Cloud
{
    public class CoinBackup
    {
        public int Revision { get; set; }
        public int Unspent { get; set; }
        public Dictionary<string,int> Orders { get; set; }
    }

    // Sandbox backups only. A digest establishes continuity, not proof of payment.
    // Never use a client-provided purchase list to issue live currency.
    [StateScope(Scope.Player)]
    public class CoinVault
    {
        public CoinBackup Saved = new CoinBackup { Orders = new Dictionary<string,int>() };

        static void RequireTestPlayer(IExecutionContext context)
        {
            if (context.EnvironmentId != "406d97a5-4251-466f-b8ca-4c77d7feae92" ||
                string.IsNullOrEmpty(context.PlayerId))
                throw new InvalidOperationException("Test account required");
        }

        [CloudCodeFunction("ReadCoins")]
        public CoinBackup ReadCoins([CloudCodeService] IExecutionContext context)
        {
            RequireTestPlayer(context);
            return Saved;
        }

        [CloudCodeFunction("BackupCoins")]
        public int BackupCoins([CloudCodeService] IExecutionContext context, CoinBackup next)
        {
            RequireTestPlayer(context);
            if (next == null || next.Revision != Saved.Revision || next.Unspent < 0 ||
                next.Orders == null || next.Orders.Count == 0 || next.Orders.Count > 256)
                throw new InvalidOperationException("Missing orders or stale backup");

            foreach (var order in Saved.Orders)
                if (!next.Orders.TryGetValue(order.Key, out var amount) || amount != order.Value)
                    throw new InvalidOperationException("Cannot remove or replace a purchase");

            int maximum = Saved.Unspent;
            foreach (var order in next.Orders)
            {
                if (order.Key.Length != 64 || order.Key.Trim("0123456789abcdef".ToCharArray()).Length != 0 ||
                    !(order.Value is 100 or 210 or 550 or 1200 or 7500))
                    throw new InvalidOperationException("Unknown test order");
                if (!Saved.Orders.ContainsKey(order.Key)) maximum += order.Value;
            }
            if (next.Unspent > maximum) throw new InvalidOperationException("Invalid remaining balance");
            next.Revision = checked(Saved.Revision + 1);
            Saved = next;
            return next.Revision;
        }
    }
}
