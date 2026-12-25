#import <Vision/Vision.h>
#import <Photos/Photos.h>
#import <UIKit/UIKit.h>
#import <CoreVideo/CoreVideo.h>
#include <algorithm>
extern "C" void UnitySendMessage(const char*,const char*,const char*);
extern "C" UIViewController* UnityGetGLViewController(void);

extern "C" int DWPersonMask(const uint8_t* pixels,int width,int height,uint8_t* output) {
    @autoreleasepool {
        if (@available(iOS 15.0,*)) {
            if (!pixels || !output || width<=0 || height<=0) return 0;
            CVPixelBufferRef source=NULL;
            if(CVPixelBufferCreate(NULL,width,height,kCVPixelFormatType_32BGRA,NULL,&source)!=kCVReturnSuccess) return 0;
            if(CVPixelBufferLockBaseAddress(source,0)!=kCVReturnSuccess){
                CVPixelBufferRelease(source);
                return 0;
            }
            uint8_t *base=(uint8_t *)CVPixelBufferGetBaseAddress(source);
            for(int y=0;y<height;y++){
                uint8_t* row=base+y*CVPixelBufferGetBytesPerRow(source);
                const uint8_t* input=pixels+(height-1-y)*width*4;
                for(int x=0;x<width*4;x+=4){
                    row[x]=input[x+2]; row[x+1]=input[x+1]; row[x+2]=input[x]; row[x+3]=255;
                }
            }
            CVPixelBufferUnlockBaseAddress(source,0);
            VNGeneratePersonSegmentationRequest *request=[VNGeneratePersonSegmentationRequest new];
            request.qualityLevel=VNGeneratePersonSegmentationRequestQualityLevelBalanced;
            request.outputPixelFormat=kCVPixelFormatType_OneComponent8;
            VNImageRequestHandler *handler=[[VNImageRequestHandler alloc] initWithCVPixelBuffer:source options:@{}];
            BOOL ok=[handler performRequests:@[request] error:nil];
            CVPixelBufferRelease(source);
            if(!ok || !request.results.count) return 0;
            CVPixelBufferRef result=request.results.firstObject.pixelBuffer;
            if(!result || CVPixelBufferGetPixelFormatType(result)!=kCVPixelFormatType_OneComponent8) return 0;
            const size_t w=CVPixelBufferGetWidth(result),h=CVPixelBufferGetHeight(result);
            if(!w || !h || CVPixelBufferLockBaseAddress(result,kCVPixelBufferLock_ReadOnly)!=kCVReturnSuccess) return 0;
            // Vision chooses the mask dimensions. Sample at pixel centres before Unity's
            // edge-aware pass instead of repeating the nearest confidence for whole blocks.
            const auto *mask=static_cast<const uint8_t*>(CVPixelBufferGetBaseAddress(result));
            const size_t stride=CVPixelBufferGetBytesPerRow(result);
            const float sx=float(w)/width, sy=float(h)/height;
            for(int y=0;y<height;y++){
                const float v=std::max(0.f,std::min(float(h-1),(height-y-.5f)*sy-.5f));
                const size_t y0=size_t(v);
                const float fy=v-y0;
                const auto *a=mask+y0*stride;
                const auto *b=mask+std::min(y0+1,h-1)*stride;
                for(int x=0;x<width;x++){
                    const float u=std::max(0.f,std::min(float(w-1),(x+.5f)*sx-.5f));
                    const size_t x0=size_t(u), x1=std::min(x0+1,w-1);
                    const float fx=u-x0;
                    const float top=a[x0]+(a[x1]-a[x0])*fx;
                    const float bottom=b[x0]+(b[x1]-b[x0])*fx;
                    output[y*width+x]=uint8_t(top+(bottom-top)*fy+.5f);
                }
            }
            CVPixelBufferUnlockBaseAddress(result,kCVPixelBufferLock_ReadOnly);
            return 1;
        }
        return 0;
    }
}
static void finishPhoto(NSString* key, NSString* status) {
    dispatch_async(dispatch_get_main_queue(), ^{
        UnitySendMessage(key.UTF8String,"OnPhotoResult",status.UTF8String);
    });
}
extern "C" void DWExportPhoto(const void *png,int size,int share,const char* name){
    NSData *data=[NSData dataWithBytes:png length:size];
    NSString *key=[NSString stringWithUTF8String:name];
    dispatch_async(dispatch_get_main_queue(), ^{
        if(share){
            UIViewController *host=UnityGetGLViewController();
            UIImage *image=[UIImage imageWithData:data];
            if(!image || !host.view.window || host.presentedViewController){finishPhoto(key,@"failed");return;}
            UIActivityViewController *sheet=[[UIActivityViewController alloc] initWithActivityItems:@[image] applicationActivities:nil];
            sheet.excludedActivityTypes=@[UIActivityTypeSaveToCameraRoll];
            sheet.popoverPresentationController.sourceView=host.view;
            sheet.popoverPresentationController.sourceRect=CGRectMake(CGRectGetMidX(host.view.bounds),CGRectGetMidY(host.view.bounds),1,1);
            sheet.completionWithItemsHandler=^(UIActivityType,BOOL,NSArray *,NSError *error){
                finishPhoto(key,error?@"failed":@"closed");
            };
            [host presentViewController:sheet animated:YES completion:nil];
            return;
        }
        [PHPhotoLibrary requestAuthorizationForAccessLevel:PHAccessLevelAddOnly handler:^(PHAuthorizationStatus status){
            if(status!=PHAuthorizationStatusAuthorized && status!=PHAuthorizationStatusLimited){finishPhoto(key,@"denied");return;}
            [[PHPhotoLibrary sharedPhotoLibrary] performChanges:^{
                [[PHAssetCreationRequest creationRequestForAsset] addResourceWithType:PHAssetResourceTypePhoto data:data options:nil];
            } completionHandler:^(BOOL success,NSError*){finishPhoto(key,success?@"saved":@"failed");}];
        }];
    });
}
