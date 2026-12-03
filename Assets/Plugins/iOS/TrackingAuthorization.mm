#import <AppTrackingTransparency/AppTrackingTransparency.h>

extern void UnitySendMessage(const char *objectName, const char *methodName, const char *message);

extern "C" void MineAttackRequestTrackingAuthorization()
{
    if (@available(iOS 14.0, *))
    {
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
            NSString *result = status == ATTrackingManagerAuthorizationStatusAuthorized ? @"1" : @"0";
            dispatch_async(dispatch_get_main_queue(), ^{
                UnitySendMessage("AdsManager", "OnTrackingAuthorization", result.UTF8String);
            });
        }];
    }
    else
    {
        UnitySendMessage("AdsManager", "OnTrackingAuthorization", "1");
    }
}
