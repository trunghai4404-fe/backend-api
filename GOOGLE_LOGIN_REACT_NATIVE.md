# Google Login – React Native Integration Guide

## Tổng quan luồng

```
Mobile (React Native)
    │
    ├─► Google Sign-In SDK  ──► Lấy idToken từ Google
    │
    └─► POST /api/v1/auth/google-login  { idToken }
              │
              └─► Backend verify token ──► Trả về { accessToken, refreshToken?, user }
```

---

## 1. Cài đặt thư viện

```bash
npm install @react-native-google-signin/google-signin
```

> **iOS:** `cd ios && pod install`
>
> **Android:** Không cần thêm bước nào nếu dùng React Native >= 0.60 (auto-linking).

---

## 2. Cấu hình Google Sign-In

### 2.1 Android

Mở `android/app/build.gradle` và đảm bảo có:

```gradle
android {
    defaultConfig {
        ...
        manifestPlaceholders = [
            // Không cần thêm gì đặc biệt cho google-signin
        ]
    }
}

dependencies {
    implementation 'com.google.android.gms:play-services-auth:20.7.0'
}
```

Đặt file `google-services.json` vào thư mục `android/app/`.

### 2.2 iOS

Đặt file `GoogleService-Info.plist` vào thư mục `ios/<YourApp>/`.

Trong `ios/<YourApp>/AppDelegate.mm` (hoặc `.m`):

```objc
#import <GoogleSignIn/GoogleSignIn.h>

// Trong method application:openURL:options:
- (BOOL)application:(UIApplication *)application
            openURL:(NSURL *)url
            options:(NSDictionary<UIApplicationOpenURLOptionsKey,id> *)options {
  return [[GIDSignIn sharedInstance] handleURL:url];
}
```

---

## 3. Khởi tạo Google Sign-In

Trong file entry point của app (ví dụ: `App.tsx` hoặc khi app khởi động):

```typescript
import { GoogleSignin } from '@react-native-google-signin/google-signin';

// Gọi 1 lần khi app start
GoogleSignin.configure({
  // Web Client ID lấy từ Google Cloud Console
  // (KHÔNG phải Android/iOS Client ID)
  webClientId: '205959046138-gt1n60jqj3fohjqk74ve9p7lqq22vcs6.apps.googleusercontent.com',
  offlineAccess: false, // true nếu cần serverAuthCode
});
```

> ⚠️ `webClientId` phải trùng với `ClientId` trong `appsettings.json` của Backend.

---

## 4. Tích hợp vào app

### 4.1 Tạo `authApi.ts`

```typescript
// src/api/authApi.ts

const BASE_URL = 'http://YOUR_BACKEND_IP:5178'; // Thay bằng IP thực tế

export interface AuthResponse {
  success: boolean;
  message: string;
  errorCode?: string;
  data?: {
    accessToken: string;
    expiresAt: string;
    userId: string;
    roles: string[];
  };
}

export async function googleLoginApi(idToken: string): Promise<AuthResponse> {
  const response = await fetch(`${BASE_URL}/api/v1/auth/google-login`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ idToken }),
  });

  const json = await response.json();
  return json as AuthResponse;
}
```

### 4.2 Tạo hook `useGoogleLogin.ts`

```typescript
// src/hooks/useGoogleLogin.ts

import { useState } from 'react';
import { GoogleSignin, statusCodes } from '@react-native-google-signin/google-signin';
import { googleLoginApi, AuthResponse } from '../api/authApi';

interface UseGoogleLoginResult {
  isLoading: boolean;
  error: string | null;
  signInWithGoogle: () => Promise<AuthResponse | null>;
}

export function useGoogleLogin(): UseGoogleLoginResult {
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const signInWithGoogle = async (): Promise<AuthResponse | null> => {
    setIsLoading(true);
    setError(null);

    try {
      // Kiểm tra Play Services (Android)
      await GoogleSignin.hasPlayServices({ showPlayServicesUpdateDialog: true });

      // Thực hiện đăng nhập Google
      const userInfo = await GoogleSignin.signIn();

      // Lấy idToken
      const idToken = userInfo.data?.idToken;
      if (!idToken) {
        throw new Error('Không lấy được idToken từ Google');
      }

      // Gửi idToken lên Backend
      const result = await googleLoginApi(idToken);

      if (!result.success) {
        setError(result.message || 'Đăng nhập thất bại');
        return null;
      }

      return result;
    } catch (err: any) {
      if (err.code === statusCodes.SIGN_IN_CANCELLED) {
        // Người dùng tự hủy → không hiển thị lỗi
        setError(null);
      } else if (err.code === statusCodes.IN_PROGRESS) {
        setError('Đang xử lý đăng nhập...');
      } else if (err.code === statusCodes.PLAY_SERVICES_NOT_AVAILABLE) {
        setError('Google Play Services không khả dụng');
      } else {
        setError(err.message || 'Đăng nhập Google thất bại');
      }
      return null;
    } finally {
      setIsLoading(false);
    }
  };

  return { isLoading, error, signInWithGoogle };
}
```

### 4.3 Sử dụng trong màn hình Login

```typescript
// src/screens/LoginScreen.tsx

import React from 'react';
import { View, Text, TouchableOpacity, ActivityIndicator, Alert } from 'react-native';
import { useGoogleLogin } from '../hooks/useGoogleLogin';
import { useAuth } from '../context/AuthContext'; // Context lưu token

export default function LoginScreen({ navigation }: any) {
  const { isLoading, error, signInWithGoogle } = useGoogleLogin();
  const { saveToken } = useAuth();

  const handleGoogleLogin = async () => {
    const result = await signInWithGoogle();

    if (result?.success && result.data) {
      // Lưu accessToken vào storage / context
      await saveToken(result.data.accessToken);

      // Điều hướng sang màn hình chính
      navigation.replace('Home');
    } else if (result && !result.success) {
      // Xử lý lỗi cụ thể từ backend
      switch (result.errorCode) {
        case 'ACCOUNT_LOCKED':
          Alert.alert('Tài khoản bị khóa', 'Tài khoản của bạn đã bị vô hiệu hóa.');
          break;
        case 'EMAIL_NOT_VERIFIED':
          Alert.alert('Email chưa xác thực', 'Vui lòng xác thực email Google trước.');
          break;
        case 'INVALID_TOKEN':
          Alert.alert('Lỗi', 'Token Google không hợp lệ. Vui lòng thử lại.');
          break;
        default:
          Alert.alert('Lỗi', result.message || 'Đăng nhập thất bại');
      }
    }
  };

  return (
    <View style={{ flex: 1, justifyContent: 'center', alignItems: 'center', padding: 20 }}>
      <Text style={{ fontSize: 24, fontWeight: 'bold', marginBottom: 40 }}>
        Smart EV Charging
      </Text>

      {/* Nút đăng nhập Google */}
      <TouchableOpacity
        onPress={handleGoogleLogin}
        disabled={isLoading}
        style={{
          flexDirection: 'row',
          alignItems: 'center',
          backgroundColor: '#fff',
          paddingVertical: 12,
          paddingHorizontal: 24,
          borderRadius: 8,
          borderWidth: 1,
          borderColor: '#ddd',
          elevation: 2,
          shadowColor: '#000',
          shadowOpacity: 0.1,
          shadowRadius: 4,
        }}
      >
        {isLoading ? (
          <ActivityIndicator size="small" color="#4285F4" />
        ) : (
          <Text style={{ fontSize: 16, color: '#333', fontWeight: '500' }}>
            🔵  Đăng nhập bằng Google
          </Text>
        )}
      </TouchableOpacity>

      {/* Hiển thị lỗi */}
      {error && (
        <Text style={{ color: 'red', marginTop: 16, textAlign: 'center' }}>
          {error}
        </Text>
      )}
    </View>
  );
}
```

---

## 5. Lưu token (AuthContext)

```typescript
// src/context/AuthContext.tsx

import React, { createContext, useContext, useState } from 'react';
import AsyncStorage from '@react-native-async-storage/async-storage';

const TOKEN_KEY = 'access_token';

interface AuthContextType {
  token: string | null;
  saveToken: (token: string) => Promise<void>;
  clearToken: () => Promise<void>;
}

const AuthContext = createContext<AuthContextType>({} as AuthContextType);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [token, setToken] = useState<string | null>(null);

  const saveToken = async (newToken: string) => {
    await AsyncStorage.setItem(TOKEN_KEY, newToken);
    setToken(newToken);
  };

  const clearToken = async () => {
    await AsyncStorage.removeItem(TOKEN_KEY);
    setToken(null);
  };

  return (
    <AuthContext.Provider value={{ token, saveToken, clearToken }}>
      {children}
    </AuthContext.Provider>
  );
}

export const useAuth = () => useContext(AuthContext);
```

Cài thêm AsyncStorage nếu chưa có:

```bash
npm install @react-native-async-storage/async-storage
```

---

## 6. Đăng xuất Google

```typescript
import { GoogleSignin } from '@react-native-google-signin/google-signin';
import { useAuth } from '../context/AuthContext';

const { clearToken } = useAuth();

const handleLogout = async () => {
  await GoogleSignin.signOut();  // Đăng xuất khỏi Google
  await clearToken();             // Xóa token khỏi storage
  // navigation.replace('Login');
};
```

---

## 7. Sử dụng accessToken cho các API khác

```typescript
// src/api/apiClient.ts

import AsyncStorage from '@react-native-async-storage/async-storage';

const BASE_URL = 'http://YOUR_BACKEND_IP:5178';

export async function apiGet(endpoint: string) {
  const token = await AsyncStorage.getItem('access_token');
  const response = await fetch(`${BASE_URL}${endpoint}`, {
    method: 'GET',
    headers: {
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
  });
  return response.json();
}

export async function apiPost(endpoint: string, body: object) {
  const token = await AsyncStorage.getItem('access_token');
  const response = await fetch(`${BASE_URL}${endpoint}`, {
    method: 'POST',
    headers: {
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(body),
  });
  return response.json();
}
```

---

## 8. Response mẫu từ Backend

### ✅ Thành công

```json
{
  "success": true,
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresAt": "2026-06-06T17:44:00Z",
    "userId": "019ccd9b-43e8-783b-ab97-1ee09d8d44a6",
    "roles": ["USER"]
  },
  "message": "Đăng nhập thành công",
  "errorCode": null
}
```

### ❌ Thất bại – token không hợp lệ

```json
{
  "success": false,
  "data": null,
  "message": "Token Google không hợp lệ hoặc đã hết hạn",
  "errorCode": "INVALID_TOKEN"
}
```

### ❌ Thất bại – tài khoản bị khóa

```json
{
  "success": false,
  "data": null,
  "message": "Tài khoản đã bị khóa.",
  "errorCode": "ACCOUNT_LOCKED"
}
```

---

## 9. Lưu ý quan trọng

| Mục | Ghi chú |
|-----|---------|
| **webClientId** | Phải dùng **Web Client ID** (không phải Android/iOS Client ID) |
| **google-services.json** | Phải đặt đúng `android/app/` folder |
| **SHA-1 fingerprint** | Phải thêm vào Google Cloud Console cho Android |
| **Backend URL** | Khi test trên thiết bị thật: dùng IP máy tính (không dùng `localhost`) |
| **iOS URL Scheme** | Thêm `REVERSED_CLIENT_ID` từ `GoogleService-Info.plist` vào `Info.plist` |

---

## 10. Test nhanh bằng curl (verify backend)

```bash
# Lấy idToken từ Google trước, sau đó:
curl -X POST http://localhost:5178/api/v1/auth/google-login \
  -H "Content-Type: application/json" \
  -d '{"idToken": "YOUR_GOOGLE_ID_TOKEN_HERE"}'
```
