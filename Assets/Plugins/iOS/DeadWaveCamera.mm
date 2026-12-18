#import <AVFoundation/AVFoundation.h>

extern "C" int DWCameraAuthorizationStatus()
{
    return (int)[AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeVideo];
}
