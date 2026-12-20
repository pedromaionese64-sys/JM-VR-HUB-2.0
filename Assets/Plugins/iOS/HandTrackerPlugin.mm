#import <Foundation/Foundation.h>
#import <Vision/Vision.h>
#import <CoreGraphics/CoreGraphics.h>

// Detecção de mãos (Vision). Recebe um quadro RGBA (linha 0 = topo) e devolve 2 mãos x 21 pontos x (x, y, confiança).
// x,y normalizados 0..1 com origem no canto inferior esquerdo.

static VNDetectHumanHandPoseRequest *gRequest = nil;
static dispatch_queue_t gQueue = nil;
static float gResult[126];
static int gHands = 0;
static int gFrame = 0;
static volatile int gBusy = 0;
static NSObject *gLock = nil;

static NSArray *JointNames(void) {
    static NSArray *a = nil;
    if (!a) {
        a = @[ VNHumanHandPoseObservationJointNameWrist,
               VNHumanHandPoseObservationJointNameThumbCMC, VNHumanHandPoseObservationJointNameThumbMP,
               VNHumanHandPoseObservationJointNameThumbIP, VNHumanHandPoseObservationJointNameThumbTip,
               VNHumanHandPoseObservationJointNameIndexMCP, VNHumanHandPoseObservationJointNameIndexPIP,
               VNHumanHandPoseObservationJointNameIndexDIP, VNHumanHandPoseObservationJointNameIndexTip,
               VNHumanHandPoseObservationJointNameMiddleMCP, VNHumanHandPoseObservationJointNameMiddlePIP,
               VNHumanHandPoseObservationJointNameMiddleDIP, VNHumanHandPoseObservationJointNameMiddleTip,
               VNHumanHandPoseObservationJointNameRingMCP, VNHumanHandPoseObservationJointNameRingPIP,
               VNHumanHandPoseObservationJointNameRingDIP, VNHumanHandPoseObservationJointNameRingTip,
               VNHumanHandPoseObservationJointNameLittleMCP, VNHumanHandPoseObservationJointNameLittlePIP,
               VNHumanHandPoseObservationJointNameLittleDIP, VNHumanHandPoseObservationJointNameLittleTip ];
    }
    return a;
}

extern "C" {

void HT_Init(void) {
    gLock = [[NSObject alloc] init];
    gQueue = dispatch_queue_create("jm.handtracker", DISPATCH_QUEUE_SERIAL);
    gRequest = [[VNDetectHumanHandPoseRequest alloc] init];
    gRequest.maximumHandCount = 2;
}

void HT_Process(const unsigned char *rgba, int w, int h) {
    if (gBusy || gRequest == nil) return;
    gBusy = 1;
    NSData *data = [NSData dataWithBytes:rgba length:(size_t)w * h * 4];
    dispatch_async(gQueue, ^{
        @autoreleasepool {
            CGColorSpaceRef cs = CGColorSpaceCreateDeviceRGB();
            CGDataProviderRef prov = CGDataProviderCreateWithCFData((__bridge CFDataRef)data);
            CGImageRef img = CGImageCreate(w, h, 8, 32, w * 4, cs,
                                           kCGBitmapByteOrderDefault | kCGImageAlphaNoneSkipLast,
                                           prov, NULL, false, kCGRenderingIntentDefault);
            float tmp[126]; memset(tmp, 0, sizeof(tmp)); int n = 0;
            if (img) {
                VNImageRequestHandler *handler = [[VNImageRequestHandler alloc] initWithCGImage:img options:@{}];
                NSError *err = nil;
                [handler performRequests:@[ gRequest ] error:&err];
                if (!err) {
                    for (VNHumanHandPoseObservation *obs in gRequest.results) {
                        if (n >= 2) break;
                        NSArray *names = JointNames();
                        for (int k = 0; k < 21; k++) {
                            NSError *e2 = nil;
                            VNRecognizedPoint *p = [obs recognizedPointForJointName:names[k] error:&e2];
                            if (p && !e2) {
                                tmp[n * 63 + k * 3] = (float)p.location.x;
                                tmp[n * 63 + k * 3 + 1] = (float)p.location.y;
                                tmp[n * 63 + k * 3 + 2] = (float)p.confidence;
                            }
                        }
                        n++;
                    }
                }
                CGImageRelease(img);
            }
            CGDataProviderRelease(prov);
            CGColorSpaceRelease(cs);
            @synchronized (gLock) { memcpy(gResult, tmp, sizeof(tmp)); gHands = n; gFrame++; }
        }
        gBusy = 0;
    });
}

int HT_GetResult(float *out, int *frame) {
    @synchronized (gLock) {
        memcpy(out, gResult, sizeof(gResult));
        *frame = gFrame;
        return gHands;
    }
}

}
