package com.example.myapplication.data;

import android.content.Context;
import android.content.SharedPreferences;

import com.example.myapplication.core.AppConstants;

public class SessionManager {
    private final SharedPreferences sharedPreferences;

    public SessionManager(Context context) {
        sharedPreferences = context.getSharedPreferences(AppConstants.PREFS_NAME, Context.MODE_PRIVATE);
    }

    public void saveSession(String token, String refreshToken, String role, String fullName, String email) {
        sharedPreferences.edit()
                .putString(AppConstants.KEY_TOKEN, token)
                .putString(AppConstants.KEY_REFRESH_TOKEN, refreshToken)
                .putString(AppConstants.KEY_ROLE, role)
                .putString(AppConstants.KEY_FULL_NAME, fullName)
                .putString(AppConstants.KEY_EMAIL, email)
                .apply();
    }

    public String getToken() {
        return sharedPreferences.getString(AppConstants.KEY_TOKEN, "");
    }

    public String getRole() {
        return sharedPreferences.getString(AppConstants.KEY_ROLE, "");
    }

    public String getFullName() {
        return sharedPreferences.getString(AppConstants.KEY_FULL_NAME, "");
    }

    public boolean isLoggedIn() {
        return !getToken().isEmpty();
    }

    public boolean isCustomer() {
        return "Customer".equalsIgnoreCase(getRole());
    }

    public boolean isSeller() {
        return "Seller".equalsIgnoreCase(getRole());
    }

    public void clearSession() {
        sharedPreferences.edit()
                .remove(AppConstants.KEY_TOKEN)
                .remove(AppConstants.KEY_REFRESH_TOKEN)
                .remove(AppConstants.KEY_ROLE)
                .remove(AppConstants.KEY_FULL_NAME)
                .remove(AppConstants.KEY_EMAIL)
                .apply();
    }
}
