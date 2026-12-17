#import <AppTrackingTransparency/AppTrackingTransparency.h>
#import <UIKit/UIKit.h>

// Called on the Unity main thread. A camera prompt can leave the app inactive.
extern "C" int DWAdTrackingStatus()
{
    return (int)ATTrackingManager.trackingAuthorizationStatus;
}

extern "C" void DWRequestAdTracking(void (*completed)(int))
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive ||
            ATTrackingManager.trackingAuthorizationStatus != ATTrackingManagerAuthorizationStatusNotDetermined) {
            completed(DWAdTrackingStatus());
            return;
        }
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
            dispatch_async(dispatch_get_main_queue(), ^{ completed((int)status); });
        }];
    });
}
