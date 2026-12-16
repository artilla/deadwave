#import <Foundation/Foundation.h>
#import <Security/Security.h>

static NSDictionary *DWQuery(const char *name) {
    return @{(__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
             (__bridge id)kSecAttrService: NSBundle.mainBundle.bundleIdentifier,
             (__bridge id)kSecAttrAccount: [NSString stringWithUTF8String:name]};
}

extern "C" int DWRead(const char *name, unsigned char *bytes, int capacity) {
    NSMutableDictionary *query = [NSMutableDictionary dictionaryWithDictionary:DWQuery(name)];
    query[(__bridge id)kSecReturnData] = @YES;
    CFTypeRef result = NULL;
    OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &result);
    if (status == errSecItemNotFound) return 0;
    if (status != errSecSuccess || !result) return -1;
    NSData *data = (__bridge NSData *)result;
    int length = (int)data.length;
    if (bytes && capacity >= length) [data getBytes:bytes length:length];
    CFRelease(result);
    return length > 0 ? length : -1;
}

extern "C" int DWWrite(const char *name, const unsigned char *bytes, int size) {
    NSDictionary *query = DWQuery(name);
    NSDictionary *values = @{(__bridge id)kSecValueData: [NSData dataWithBytes:bytes length:size],
        (__bridge id)kSecAttrAccessible: (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly};
    OSStatus status = SecItemUpdate((__bridge CFDictionaryRef)query, (__bridge CFDictionaryRef)values);
    if (status != errSecItemNotFound) return status;
    NSMutableDictionary *entry = [NSMutableDictionary dictionaryWithDictionary:query];
    [entry addEntriesFromDictionary:values];
    return SecItemAdd((__bridge CFDictionaryRef)entry, NULL);
}
