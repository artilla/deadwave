#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

extern "C" UIViewController *UnityGetGLViewController(void);
static int status, generation;
extern "C" int DWWeeklyStatus(void) { return status; }

extern "C" void DWReportWeekly(int best, int achievements, int connect, int remaining, const char *owner, int live) {
    if (!owner || remaining < 5) return;
    NSString *uid = [NSString stringWithUTF8String:owner];
    dispatch_async(dispatch_get_main_queue(), ^{
        int seq = ++generation;
        NSString *key = [(live ? @"DWWeekly.live.owner." : @"DWWeekly.owner.") stringByAppendingString:uid];
        NSUserDefaults *store = NSUserDefaults.standardUserDefaults;
        status = 0;
        if (!connect && ![store stringForKey:key]) return;
        status = 1;
        NSDate *expires = [NSDate dateWithTimeIntervalSinceNow:remaining-3];
        GKLocalPlayer *player = GKLocalPlayer.localPlayer;
        __block BOOL sent = NO;
        void (^publish)(void) = ^{
            if (seq != generation || sent) return;
            NSString *pid = player.gamePlayerID;
            if (!player.isAuthenticated || !pid.length || expires.timeIntervalSinceNow <= 0) { status=-1; return; }
            NSString *reverse = [(live ? @"DWWeekly.live.native." : @"DWWeekly.native.") stringByAppendingString:pid];
            if (([store stringForKey:key] && ![[store stringForKey:key] isEqual:pid]) ||
                ([store stringForKey:reverse] && ![[store stringForKey:reverse] isEqual:uid])) { status=-2; return; }
            sent=YES;
            if (connect) { [store setObject:pid forKey:key]; [store setObject:uid forKey:reverse]; }
            NSArray<NSString *> *keys = @[@"survivor", @"hunter", @"marksman", @"streak", @"century",
                @"regular", @"record", @"veteran", @"rising", @"elite", @"champion", @"legend"];
            NSMutableArray *awards = [NSMutableArray array];
            for (NSUInteger i = 0; i < keys.count; ++i) {
                if (!(achievements & (1 << i))) continue;
                NSString *identifier = [@"com.lhsg.game.deadwave." stringByAppendingString:keys[i]];
                GKAchievement *award = [[GKAchievement alloc] initWithIdentifier:identifier];
                award.percentComplete = 100;
                [awards addObject:award];
            }
            __block int pending = (best > 0) + (awards.count > 0);
            if (!pending) status=2;
            void (^complete)(NSError *) = ^(NSError *error) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (seq != generation) return;
                    if (error) status=-1;
                    if (--pending==0 && status==1) status=2;
                });
            };
            if (best>0) [GKLeaderboard submitScore:best context:0 player:player
                leaderboardIDs:@[@"com.lhsg.game.deadwave.weekly"] completionHandler:complete];
            if (awards.count) [GKAchievement reportAchievements:awards withCompletionHandler:complete];
        };
        if (player.isAuthenticated) { publish(); return; }
        if (!connect) { status=-1; return; }
        player.authenticateHandler = ^(UIViewController *view, NSError *error) {
            if (seq != generation) return;
            UIViewController *root = UnityGetGLViewController();
            if (view && root && !root.presentedViewController) {
                [root presentViewController:view animated:YES completion:nil];
                return;
            }
            if (error) status=-1;
            else publish();
        };
    });
}
