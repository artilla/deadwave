import Foundation
import StoreKit

// Complete Unity IAP orders only after StoreKit has verified the exact
// unfinished consumable. Never finish it here: Unity must acknowledge it.
@_cdecl("DWVerifyCoins")
public func DWVerifyCoins(_ transaction: UnsafePointer<CChar>,
                          _ product: UnsafePointer<CChar>,
                          _ callback: @escaping @convention(c) (UnsafePointer<CChar>, Int32) -> Void) {
    let identifier = String(cString: transaction)
    let sku = String(cString: product)
    Task { @MainActor in
        var accepted: Int32 = 0
        for await result in StoreKit.Transaction.unfinished {
            guard case .verified(let order) = result, String(order.id) == identifier else { continue }
            if order.productID == sku && order.productType == .consumable &&
                order.appBundleID == Bundle.main.bundleIdentifier &&
                order.revocationDate == nil && order.purchasedQuantity == 1 {
                accepted = 1
            }
            break
        }
        identifier.withCString { callback($0, accepted) }
    }
}
