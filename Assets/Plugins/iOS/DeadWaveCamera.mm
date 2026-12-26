#import <AVFoundation/AVFoundation.h>

extern "C" int DWCameraAuthorizationStatus()
{
    return (int)[AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeVideo];
}

// Every capture session in this process, including the one ARKit owns and stops in the background.
static NSHashTable<AVCaptureSession *> *DWCaptureSessions;

@interface DWCaptureWatch : NSObject
@end

@implementation DWCaptureWatch
+ (void)load
{
    DWCaptureSessions = [[NSHashTable alloc] initWithOptions:NSPointerFunctionsWeakMemory capacity:4];
    NSNotificationCenter *center = NSNotificationCenter.defaultCenter;
    [center addObserver:self selector:@selector(started:) name:AVCaptureSessionDidStartRunningNotification object:nil];
    [center addObserver:self selector:@selector(stopped:) name:AVCaptureSessionDidStopRunningNotification object:nil];
}

+ (void)started:(NSNotification *)note
{
    @synchronized (self) { [DWCaptureSessions addObject:note.object]; }
}

+ (void)stopped:(NSNotification *)note
{
    @synchronized (self) { [DWCaptureSessions removeObject:note.object]; }
}

+ (int)running
{
    @synchronized (self) { return (int)DWCaptureSessions.allObjects.count; }
}
@end

extern "C" int DWCaptureSessionsRunning()
{
    return [DWCaptureWatch running];
}
